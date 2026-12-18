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

    internal static void Register(ModContext context)
    {
        var tab = AccessTools.TypeByName("Meitou.Game.Ui.Hud.OverviewSquadsTab");
        var player = AccessTools.TypeByName("Meitou.Game.PlayerInterface");
        var canvas = AccessTools.TypeByName("Meitou.Game.Ui.Kit.KitCanvas");
        _selected = AccessTools.Method(player, "SelectedIds");
        _say = AccessTools.Method(player, "Say");
        _session = AccessTools.Property(player, "Session");
        _tick = AccessTools.Property(_session.PropertyType, "CommandTick");
        _button = AccessTools.Method(canvas, "ForgedButton");
        context.Harmony.Patch(AccessTools.Method(tab, "Draw"),
            prefix: new HarmonyMethod(typeof(SquadsSparButton), nameof(Begin)),
            finalizer: new HarmonyMethod(typeof(SquadsSparButton), nameof(End)));
        context.Harmony.Patch(AccessTools.Method(tab, "DrawFooter"),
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
            { instruction.operand = 152f; replaced++; }
            yield return instruction;
        }
        if (replaced != 1) throw new InvalidOperationException("Unsupported Squads footer layout.");
    }

    static void Draw(object canvas, UiRect footR, UiRect dismissR, bool draggingPortrait, float s)
    {
        if (_player is not { } player) return;
        var selected = ((IReadOnlyList<CharacterId>)_selected.Invoke(player, null)!).Distinct().ToArray();
        var rect = new UiRect(dismissR.X - 140f * s, footR.Y, 132f * s, footR.Height);
        bool disabled = draggingPortrait || selected.Length is < 2 or > 16;
        string tip = "Select 2–16 fighters in your faction. The server balances two teams using combat skills and physical stats; an extra fighter joins the weaker team.";
        bool clicked = (bool)_button.Invoke(canvas, [0x53504152504F5254UL, rect, "Spar", false, false, disabled, 12f, true, tip])!;
        if (!clicked) return;
        long tick = (long)_tick.GetValue(_session.GetValue(player))!;
        _say.Invoke(player, [new AutoSparCommand(selected) { Tick = tick }]);
    }
}
