using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Meitou.Data.Ui;
using Meitou.Modding;
using Meitou.Simulation;

namespace SparringMeitou;

// Meitou's built-in Squads footer has no public extension anchor in 0.31.1.
// Patch only its presentation; all sparring decisions still run on the server.
internal static class SquadsSparButton
{
    [ThreadStatic] static object? _player;
    static MethodInfo _selected = null!, _say = null!, _button = null!;
    static PropertyInfo _session = null!, _tick = null!;

    internal static void Register(ModContext context) => Install(context.Harmony);

    internal static void Install(Harmony harmony)
    {
        var tab = AccessTools.TypeByName("Meitou.Game.Ui.Hud.OverviewSquadsTab");
        var player = AccessTools.TypeByName("Meitou.Game.PlayerInterface");
        var canvas = AccessTools.TypeByName("Meitou.Game.Ui.Kit.KitCanvas");
        _selected = AccessTools.Method(player, "SelectedIds");
        _say = AccessTools.Method(player, "Say");
        _session = AccessTools.Property(player, "Session");
        _tick = AccessTools.Property(_session.PropertyType, "CommandTick");
        _button = AccessTools.Method(canvas, "ForgedButton");
        harmony.Patch(AccessTools.Method(tab, "Draw"),
            prefix: new HarmonyMethod(typeof(SquadsSparButton), nameof(Begin)),
            finalizer: new HarmonyMethod(typeof(SquadsSparButton), nameof(End)));
        harmony.Patch(AccessTools.Method(tab, "DrawFooter"),
            transpiler: new HarmonyMethod(typeof(SquadsSparButton), nameof(ReserveSpace)),
            postfix: new HarmonyMethod(typeof(SquadsSparButton), nameof(Draw)));
    }

    static void Begin(object player) => _player = player;
    static void End() => _player = null;

    static IEnumerable<CodeInstruction> ReserveSpace(IEnumerable<CodeInstruction> instructions)
    {
        // Shorten the footer hint to leave room for the new button and its gap.
        int replaced = 0;
        foreach (var instruction in instructions)
        {
            if (instruction.opcode == OpCodes.Ldc_R4 && instruction.operand is float value && value == 12f)
            { instruction.operand = 324f; replaced++; }
            yield return instruction;
        }
        if (replaced != 1) throw new InvalidOperationException("Unsupported Squads footer layout.");
    }

    // Reflection requires every argument even when trailing parameters are optional.
    // Use the installed method's defaults so both old and extended button signatures work.
    internal static object?[] WithOptionalDefaults(MethodInfo method, params object?[] supplied)
    {
        var parameters = method.GetParameters();
        if (parameters.Length < supplied.Length) throw new TargetParameterCountException("Unsupported button signature.");
        var arguments = new object?[parameters.Length];
        Array.Copy(supplied, arguments, supplied.Length);
        for (int i = supplied.Length; i < parameters.Length; i++)
        {
            if (!parameters[i].HasDefaultValue) throw new MissingMethodException("New button argument has no default: " + parameters[i].Name);
            arguments[i] = parameters[i].DefaultValue;
        }
        return arguments;
    }
    static void Draw(object canvas, UiRect footR, UiRect dismissR, bool draggingPortrait, float s)
    {
        if (_player is not { } player) return;
        var selected = ((IReadOnlyList<CharacterId>)_selected.Invoke(player, null)!).Distinct().ToArray();
        var rect = new UiRect(dismissR.X - 312f * s, footR.Y, 132f * s, footR.Height);
        bool disabled = draggingPortrait || selected.Length is < 2 or > 16;
        string tip = "Select 2–16 fighters in your faction. The server balances two teams using combat skills and physical stats; an extra fighter joins the weaker team.";
        bool clicked = (bool)_button.Invoke(canvas, WithOptionalDefaults(_button, 0x53504152504F5254UL, rect, "Spar", false, false, disabled, 12f, true, tip))!;
        var view = Multiplayer.View ?? SparSystem.Current?.ApiView ?? SparSystem.SparApiView.Empty;
        var stopRect = new UiRect(dismissR.X - 172f * s, footR.Y, 164f * s, footR.Height);
        bool stopClicked = (bool)_button.Invoke(canvas, WithOptionalDefaults(_button, 0x5350415253544F50UL,
            stopRect, "Stop", false, false, draggingPortrait || !CanStop(selected, view), 12f, true,
            "Stop the sparring matches involving the selected characters. Select one fighter to stop their whole match."))!;
        if (!clicked && !stopClicked) return;
        long tick = (long)_tick.GetValue(_session.GetValue(player))!;
        if (clicked) _say.Invoke(player, [new AutoSparCommand(selected) { Tick = tick }]);
        if (stopClicked)
            foreach (var order in StopOrders(selected, tick)) _say.Invoke(player, [order]);
    }
    internal static bool CanStop(IEnumerable<CharacterId> selected, SparSystem.SparApiView view) =>
        selected.Any(id => view.Opponents.ContainsKey(id) || view.BoutOpponents.ContainsKey(id));

    internal static StopSparCommand[] StopOrders(IEnumerable<CharacterId> selected, long tick) =>
        [.. selected.Distinct().Select(id => new StopSparCommand(id) { Tick = tick })];
}
