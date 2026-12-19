using HarmonyLib;
using Meitou.Data.Ui;
using Meitou.Game.Ui;

namespace Meitou.Nitoryu;

/// <summary>Reads the final inventory geometry after layout mods have arranged it, before extensions draw.</summary>
internal static class InventoryButtonBounds
{
    [ThreadStatic] static string? _screen;
    [ThreadStatic] static UiRect? _visible;
    [ThreadStatic] static bool _below;
    static System.Reflection.FieldInfo _routerPlayer = null!;
    static System.Reflection.MethodInfo _addScreen = null!;

    static Func<int> _buttonSize = () => 22;

    internal static void Install(Harmony harmony, Func<int>? buttonSize = null)
    {
        _buttonSize = buttonSize ?? (() => 22);
        var player = typeof(UiHost).Assembly.GetType("Meitou.Game.PlayerInterface", true)!;
        var target = AccessTools.Method(player, "AddModScreenControls", [typeof(string), typeof(List<UiControl>)])
            ?? throw new MissingMethodException("PlayerInterface.AddModScreenControls");
        var router = typeof(UiHost).Assembly.GetType("Meitou.Game.Ui.ScreenRouter", true)!;
        _routerPlayer = router.GetFields(AccessTools.allDeclared).Single(f => f.FieldType == player);
        _addScreen = target;
        var finish = new HarmonyMethod(typeof(InventoryButtonBounds), nameof(AfterLayout))
        { after = ["nue.unified"], priority = Priority.Last };
        harmony.Patch(AccessTools.Method(router, "AddFaithfulContent"), postfix: finish);
        harmony.Patch(target, prefix: new HarmonyMethod(typeof(InventoryButtonBounds), nameof(Capture)),
            finalizer: new HarmonyMethod(typeof(InventoryButtonBounds), nameof(Clear)));
    }

    static void Capture(string screen, List<UiControl> controls)
    {
        _screen = screen;
        _visible = null;
        if (controls.FirstOrDefault(c => c.Name == "back") is not { } slot) return;
        var window = controls.FirstOrDefault(c => c.Type == "Window");
        _visible = Fit(slot.Bounds, slot.Clip, window?.Bounds);
        _below = slot.Properties.ContainsKey("NuePrimaryRow");
        if (_below)
        {
            float bottom = slot.Bounds.Y + slot.Bounds.Height;
            float next = controls.FirstOrDefault(c => c.Name == "lbWeapon1_2")?.Bounds.Y ?? bottom + 24;
            _visible = Fit(new UiRect(slot.Bounds.X, bottom + 1, slot.Bounds.Width,
                MathF.Max(0, next - bottom - 2)), null, window?.Bounds);
        }
    }

    internal static UiRect Fit(UiRect bounds, UiRect? clip, UiRect? window)
    {
        if (clip is { } parent) bounds = bounds.Intersect(parent);
        if (window is { } frame) bounds = bounds.Intersect(frame);
        return bounds;
    }

    internal static UiRect Visible(string screen, UiRect fallback) =>
        _screen == screen && _visible is { } visible ? visible : fallback;

    internal static bool Below(string screen) => _screen == screen && _below;

    // NUE docks its native equipment in a postfix, after the engine has already built extensions.
    // Rebuild the extension layer once from the completed layout, including its action/hit-test records.
    static void AfterLayout(object __instance, string id, List<UiControl> controls)
    {
        if (id != "inventory" || !controls.Any(c => c.Name == "back" && c.Properties.ContainsKey("NuePrimaryRow"))) return;
        var player = _routerPlayer.GetValue(__instance)
            ?? throw new MissingFieldException("ScreenRouter.player");
        ReserveRow(controls, Math.Clamp(_buttonSize(), 12, 64));
        controls.RemoveAll(c => c.Properties.ContainsKey("ModOwner"));
        _addScreen.Invoke(player, [id, controls]);
    }

    internal static void ReserveRow(List<UiControl> controls, int size)
    {
        var slot = controls.FirstOrDefault(c => c.Name == "back");
        var label = controls.FirstOrDefault(c => c.Name == "lbWeapon1_2");
        if (slot is null || label is null) return;
        float delta = MathF.Max(0, slot.Bounds.Y + slot.Bounds.Height + size + 2 - label.Bounds.Y);
        if (delta <= 0) return;
        for (int i = 0; i < controls.Count; i++)
        {
            var c = controls[i];
            if (c.Properties.ContainsKey("ModOwner") || c.Bounds.Y < label.Bounds.Y || c.Bounds.X < slot.Bounds.X - 1
                || c.Bounds.X + c.Bounds.Width > slot.Bounds.X + slot.Bounds.Width + 1) continue;
            var clip = c.Clip is { } box && box.Width <= slot.Bounds.Width + 2 ? box with { Y = box.Y + delta } : c.Clip;
            controls[i] = c with { Bounds = c.Bounds with { Y = c.Bounds.Y + delta }, Clip = clip };
        }
    }
    static void Clear()
    {
        _below = false;
        _screen = null;
        _visible = null;
    }
}