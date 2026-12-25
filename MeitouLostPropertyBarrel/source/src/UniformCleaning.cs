using HarmonyLib;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Items;
using Meitou.Simulation.Player;
using Meitou.Simulation.Production;

namespace Meitou.LostProperty;

public sealed class BarrelSettings
{
    [Setting("Remove faction uniform tags", Hint = "Also remove faction uniform/disguise tags from items deposited into your barrel. In multiplayer, the host/server setting applies.")]
    public bool RemoveUniformTags { get; set; } = false;
}

internal static class UniformCleaning
{
    static BarrelSettings _settings = new();
    [ThreadStatic] static World? _world;

    internal static void Install(Harmony harmony, BarrelSettings settings)
    {
        _settings = settings;
        var production = typeof(Meitou.Simulation.Production.ProductionSystem);
        var theft = AccessTools.TypeByName("Meitou.Simulation.Player.HeldItemTheft")!;
        var hands = AccessTools.TypeByName("Meitou.Simulation.Player.HeldItems")!;
        harmony.Patch(AccessTools.Method(production, "PutInGrid"),
            prefix: new HarmonyMethod(typeof(UniformCleaning), nameof(Grid)),
            finalizer: new HarmonyMethod(typeof(UniformCleaning), nameof(GridDone)));
        foreach (string name in new[] { "PutInContainer", "PutInStorage" })
            harmony.Patch(AccessTools.Method(production, name),
                prefix: new HarmonyMethod(typeof(UniformCleaning), nameof(Scope)),
                finalizer: new HarmonyMethod(typeof(UniformCleaning), nameof(ScopeDone)));
        harmony.Patch(AccessTools.Method(theft, "MarkFor"),
            prefix: new HarmonyMethod(typeof(UniformCleaning), nameof(DragMark)));
        harmony.Patch(AccessTools.Method(hands, "Place"),
            prefix: new HarmonyMethod(typeof(UniformCleaning), nameof(Drag)),
            finalizer: new HarmonyMethod(typeof(UniformCleaning), nameof(DragDone)));
    }

    static void Scope(World world, out World? __state) { __state = _world; _world = world; }
    static void ScopeDone(World? __state) => _world = __state;

    static void Grid(ItemInstance item, PutInMachine put, out string? __state)
    {
        __state = null;
        if (!_settings.RemoveUniformTags || _world is not { } world || !BarrelTransfers.IsBarrel(world, put.Site)) return;
        __state = item.Uniform;
        item.Uniform = "";
    }

    static void GridDone(Inventory owner, ItemInstance item, string? __state)
    {
        if (__state is not null && owner.Items.Contains(item)) item.Uniform = __state;
    }

    internal sealed record DragState(World World, ItemInstance Item, string Uniform, string Site);

    static void Drag(World world, PlayerSeat seat, PlaceHeld place, out DragState? __state)
    {
        __state = _settings.RemoveUniformTags && seat.Held is { } held && place.Into.Site is { Length: > 0 } site && BarrelTransfers.IsBarrel(world, site)
            ? new(world, held.Item, held.Item.Uniform, site) : null;
    }

    static void DragMark(World world, HeldItem held, string? site)
    {
        if (_settings.RemoveUniformTags && site is not null && BarrelTransfers.IsBarrel(world, site)) held.Item.Uniform = "";
    }

    static void DragDone(DragState? __state)
    {
        if (__state is not { } state) return;
        var grid = state.World.Fixtures.Find(state.Site)?.Contents ?? state.World.Machines.Find(state.Site)?.Storage;
        if (grid is null || !grid.Items.Contains(state.Item)) state.Item.Uniform = state.Uniform;
    }
}
