using System.Numerics;
using System.Reflection;
using HarmonyLib;
using Meitou.Data.Ui;
using Meitou.Game.Host;
using Meitou.Modding;
using Meitou.Simulation;

namespace Meitou.SkillLevelUpInfo;

// Match the native projection phase, clock sample, renderer anchor and raw TextBox path.
// Drawing in hud.overlay uses coordinates computed before the current camera/poses are ready.
internal static class NativeFloaterRenderer
{
    static Display _display = null!;
    static DisplaySettings _settings = null!;
    static FieldInfo _playerField = null!, _stampField = null!, _whereField = null!;
    static PropertyInfo _session = null!, _scale = null!, _visible = null!;
    static MethodInfo _projectMethod = null!;
    static object? _player;
    static Func<CharacterSnapshot, Vector3> _where = null!;
    static Func<Vector3, Vector2?> _project = null!;

    internal static void Install(ModContext context, Display display, DisplaySettings settings)
    {
        _display = display; _settings = settings; _player = null;
        var type = AccessTools.TypeByName("Meitou.Game.Ui.DamageFloaters") ?? throw new MissingMemberException("DamageFloaters");
        _playerField = type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
            .Single(field => field.FieldType.FullName == "Meitou.Game.PlayerInterface");
        var playerType = _playerField.FieldType;
        _stampField = AccessTools.Field(type, "_lastDraw");
        _whereField = AccessTools.Field(playerType, "Where");
        _session = AccessTools.Property(playerType, "Session");
        _scale = AccessTools.Property(playerType, "UiScale");
        _visible = AccessTools.Property(playerType, "UiVisible");
        _projectMethod = AccessTools.Method(playerType, "Project", [typeof(Vector3)]);
        context.Harmony.Patch(AccessTools.Method(type, "DrawFloaters"), postfix: new HarmonyMethod(typeof(NativeFloaterRenderer), nameof(Advanced)));
        context.Harmony.Patch(AccessTools.Method(type, "AddFloaters"), postfix: new HarmonyMethod(typeof(NativeFloaterRenderer), nameof(Drawn)));
    }

    static object Player(object owner)
    {
        object player = _playerField.GetValue(owner)!;
        if (!ReferenceEquals(player, _player))
        {
            _player = player;
            _where = (Func<CharacterSnapshot, Vector3>)_whereField.GetValue(player)!;
            _project = _projectMethod.CreateDelegate<Func<Vector3, Vector2?>>(player);
        }
        return player;
    }

    static void Advanced(object __instance)
    {
        object player = Player(__instance);
        var session = (ClientSession)_session.GetValue(player)!;
        _display.AdvanceLabels((long)_stampField.GetValue(__instance)!, session.TimeScale);
    }

    static void Drawn(object __instance, List<UiControl> controls)
    {
        object player = Player(__instance);
        if (_settings.HideWithGameUi && !(bool)_visible.GetValue(player)!) return;
        float scale = (float)_scale.GetValue(player)!;
        foreach (var label in _display.PrepareDraws(_where, _project, scale)) controls.Add(Control(label, _settings.Scale));
    }

    internal static UiControl Control(LabelDraw label, float textScale)
    {
        var properties = new Dictionary<string, string>
        {
            ["FontName"] = label.Gold ? "Kenshi_FloaterFont_Medium" : "Kenshi_FloaterFont_Small",
            ["TextAlign"] = "Left Top",
        };
        int lines = label.Text.Count(c => c == '\n') + 1;
        return new("skill-floater-" + label.Id, "TextBox",
            new(label.At.X, label.At.Y, 600 * label.Scale, 40 * lines * label.Scale), label.Text, "", "", true, properties,
            Vector4.Zero, (label.Gold ? new Vector4(1, .84f, .35f, 1) : new Vector4(.62f, .86f, 1, 1)) with { W = label.Fade },
            Pickable: false, TextScale: Math.Clamp(textScale, .5f, 3));
    }
}
