using System.Collections.Concurrent;
using System.Globalization;
using Meitou.Game.Ui;
using Meitou.Simulation;

namespace Meitou.Nitoryu;

/// <summary>What a character's inventory buttons show: whether it carries a pair, its dual stance is on, and the any-weapon pair's state.</summary>
/// <param name="AnyCandidate">It carries two blunt weapons or hackers (or one with a katana or sabre) that the second button pairs.</param>
readonly record struct ButtonState(bool Pair, bool On, bool AnyCandidate, bool AnyOn);

/// <summary>
/// Two persistent controls at the visible back weapon slot's top-right corner, once per inventory rather than once per equipped item.
/// The stance control is on the left and the any-weapon control on the right, with a two-pixel gap. Both stay visible for player
/// characters regardless of pair eligibility and stance. Each is B x B pixels (<c>[UI] button_size</c>, 12 to 64, else 22).
/// <c>[UI] toggle_button=0</c> hides both; <c>[UI] button_tips</c> gives each its hint. A click queues the order (the picture swaps at once);
/// the serial update says the speech line. Display and input only.
/// </summary>
sealed class InventoryButtons(NitoryuSession session, string folder) : IUiExtension
{
    static readonly string[] Screens = ["inventory"];

    public static IReadOnlyDictionary<CharacterId, ButtonState> States => ReplicaDisplay.Buttons;

    /// <summary>The state a click asked for, shown until the serial update reports it.</summary>
    readonly ConcurrentDictionary<CharacterId, ButtonState> _asked = new();
    readonly ConcurrentDictionary<CharacterId, long> _expires = new();

    readonly Dictionary<string, string> _images = [];
    string _button = "", _press = "", _pressAny = "";
    UiScreenContext? _last;

    public string Id => "dxseba.nitoryu.buttons";

    public void Register(UiRegistration registration)
    {
        _button = registration.RegisterStyle("button", new() { Skin = "Kenshi_Button1Skin", TextAlign = "Center" });
        _press = registration.RegisterAction("toggle", a => Press(a, any: false));
        _pressAny = registration.RegisterAction("any", a => Press(a, any: true));
        foreach (string screen in Screens) registration.AddScreenControls(screen, "back", UiAnchorPlacement.Right, Build);
    }

    UiNode? Build(UiScreenContext context)
    {
        var config = session.Config;
        if (!config.ToggleButton || context.AnchorWidget != "back" || context.Character is not { IsPlayer: true } c) return null;
        if (Shown(c.Id) is not { } state) return null;

        _last = context;
        int b = Math.Clamp(session.Settings.UiButtonSize, 12, 64);
        var visible = InventoryButtonBounds.Visible(context.Screen, context.Anchor);
        if (visible.Width < 26 || visible.Height < 12) return null;

        float w = MathF.Max(visible.Width, 2 * b + 2);
        float x = visible.X + visible.Width - w;
        float left = InventoryButtonBounds.Below(context.Screen) ? (w - 2 * b - 2) / 2 : w - 2 - 2 * b;
        string who = c.Id.Slot.ToString(CultureInfo.InvariantCulture) + "." + c.Id.Generation.ToString(CultureInfo.InvariantCulture);
        var root = new UiNode("nitoryu-buttons")
        {
            Pickable = false,
            Placement = new UiPlacement(w, MathF.Max(visible.Height, b),
                Left: x - context.Anchor.X - context.Anchor.Width, Top: visible.Y - context.Anchor.Y),
        };
        string stanceTip = session.Text["tip.stance_button", StanceTip];
        root.Children.Add(Button("nitoryu-dual", _press, who, state.On ? "Nitoryu_two_blades.png" : "Nitoryu_one_blade.png", stanceTip, b, left));
        string image = state.AnyOn ? "Nitoryu_any_weapon.png" : "Nitoryu_any_weapon_off.png";
        string anyTip = session.Text["tip.any_weapon_button", AnyTip];
        root.Children.Add(Button("nitoryu-any", _pressAny, who, image, anyTip, b, left + b + 2));

        return root;
    }

    const string StanceTip = "Two blades\nOn: the character fights with both carried weapons."
        + "\nOff: with one, as in vanilla. Saved with the character.";

    const string AnyTip = "Any weapon\nLets this character pair blunt weapons and hackers."
        + "\nThey have no moves of their own. Saved with the character."
        + "\nOther weapon types are not supported:\nheavy weapons, polearms and bows are two-handed.";

    /// <summary>The character's state, a click's asked state first until the serial update shows it.</summary>
    ButtonState? Shown(CharacterId id)
    {
        if (!States.TryGetValue(id, out var state)) return null;
        if (!_asked.TryGetValue(id, out var asked)) return state;
        if ((asked.On != state.On || asked.AnyOn != state.AnyOn)
            && _expires.TryGetValue(id, out long expiry) && Environment.TickCount64 < expiry) return asked;

        _asked.TryRemove(id, out _);
        _expires.TryRemove(id, out _);
        return state;
    }

    UiNode Button(string id, string action, string who, string image, string tip, float b, float left)
    {
        bool tips = session.Config.ButtonTips;
        var button = new UiNode(id, UiNodeKind.Button)
        {
            Placement = new UiPlacement(b, b, Left: left, Top: 0),
            Style = _button,
            Action = action,
            Argument = who,
            Tooltip = tips ? tip : "",
        };
        if (Image(image) is { } path)
        {
            var place = new UiPlacement(b - 4, b - 4, Left: 2, Top: 2);
            var icon = new UiNode(id + "-icon", UiNodeKind.Image) { Placement = place, Image = path, Pickable = false, Tooltip = button.Tooltip };
            button.Children.Add(icon);
        }

        return button;
    }

    /// <summary>The full path of one of the original's pictures (looked up once); null when it is not found.</summary>
    string? Image(string name)
    {
        if (_images.TryGetValue(name, out var path)) return path.Length > 0 ? path : null;

        path = OriginalFiles.Find(folder, name, session.Log) ?? "";
        _images[name] = path;
        return path.Length > 0 ? path : null;
    }

    void Press(UiActionContext action, bool any)
    {
        if (_last is not { } context || Who(action.Argument) is not { } id || !States.TryGetValue(id, out var state)) return;

        long tick = context.Tick;
        var shown = Shown(id) ?? state;
        _asked[id] = any ? shown with { AnyOn = !shown.AnyOn } : shown with { On = !shown.On };
        _expires[id] = Environment.TickCount64 + 3000;
        SimCommand order = any ? new ToggleAnyWeaponOrder(id) { Tick = tick } : new ToggleDualOrder([id]) { Tick = tick };
        context.Enqueue(order);
    }

    static CharacterId? Who(string argument)
    {
        string[] parts = argument.Split('.');
        if (parts.Length != 2) return null;
        if (!int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int slot)) return null;
        if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int generation)) return null;

        return new CharacterId(slot, generation);
    }
}

/// <summary>The character fights with its blunt weapons or hackers as a pair, or stops (the original's second button).</summary>
public sealed record ToggleAnyWeaponOrder(CharacterId Character) : SimCommand, IPausedCommand;

