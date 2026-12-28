using System.Reflection;
using HarmonyLib;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Items;
using Meitou.Simulation.Locks;
using Meitou.Simulation.Player;

namespace Meitou.LostProperty;

public sealed class LostPropertyMod : IMod
{
    public void Initialize(ModContext context)
    {
        var settings = new BarrelSettings();
        context.AddSettings(settings);
        UniformCleaning.Install(context.Harmony, settings);
        BarrelTransfers.Install(context.Harmony);
        context.AddSystem("manual-deposits", _ => new BarrelDepositFilter(), SystemAnchor.End);
        context.Log("Lost Property Barrel ready: cleans successful deposits into its own player-owned storage only.");
    }
}

// Hooks only the incoming mark chosen by existing authoritative transfer paths.
// Vanilla still validates access, executes the transfer, preserves leftovers and
// invalidates the inventory snapshot. No scanning, custom commands or item copies.
internal static class BarrelTransfers
{
    internal const string BuildingId = "100-MeitouLostPropertyBarrel.mod";
    [ThreadStatic] static bool _cleaningContainer;

    internal static void Install(Harmony harmony)
    {
        Type theft = AccessTools.TypeByName("Meitou.Simulation.Player.HeldItemTheft")
            ?? throw new MissingMemberException("HeldItemTheft");
        Type production = typeof(Meitou.Simulation.Production.ProductionSystem);
        // Newer Meitou passes the acting faction directly; older releases pass its seat.
        // Our prefix only reads world/site, so it supports either signature unchanged.
        var clears = AccessTools.Method(theft, "ClearsMarks", [typeof(World), typeof(PlayerFaction), typeof(string)])
            ?? AccessTools.Method(theft, "ClearsMarks", [typeof(World), typeof(PlayerSeat), typeof(string)])
            ?? throw new MissingMethodException("Supported HeldItemTheft.ClearsMarks overload not found.");
        var container = AccessTools.Method(production, "PutInContainer") ?? throw new MissingMethodException("PutInContainer");
        var putGrid = AccessTools.Method(production, "PutInGrid") ?? throw new MissingMethodException("PutInGrid");
        // Patch the callee first so JIT compilation of the container wrapper cannot inline an unpatched transfer.
        harmony.Patch(putGrid, prefix: new HarmonyMethod(typeof(BarrelTransfers), nameof(GridPrefix)));
        harmony.Patch(clears, prefix: new HarmonyMethod(typeof(BarrelTransfers), nameof(ClearsPrefix)));
        harmony.Patch(container, prefix: new HarmonyMethod(typeof(BarrelTransfers), nameof(ContainerPrefix)),
            finalizer: new HarmonyMethod(typeof(BarrelTransfers), nameof(ContainerFinalizer)));

    }

    internal static bool IsBarrel(World world, string site)
    {
        if (world.Fixtures.Find(site) is { } fixture)
            return fixture.RecordId == BuildingId && fixture.Contents is not null && world.Players.Of(fixture.Owner) is not null;
        return world.Machines.Find(site) is { Storage: not null } machine
            && machine.Data.Id == BuildingId && world.Buildings.Find(site) is { } building && world.Players.Of(building.Owner) is not null;
    }

    static bool ClearsPrefix(World world, string site, ref bool __result)
    {
        if (!IsBarrel(world, site)) return true;
        __result = true;
        return false;
    }

    static void ContainerPrefix(World world, Fixture container, out bool __state)
    {
        __state = _cleaningContainer;
        _cleaningContainer = container.RecordId == BuildingId && world.Players.Of(container.Owner) is not null;
    }

    static void ContainerFinalizer(bool __state) => _cleaningContainer = __state;

    // PutInGrid saves the original item mark, applies 'arriving' to units transferred,
    // and restores that original mark on source leftovers, including partial stacks.
    static void GridPrefix(ref StolenMark arriving)
    {
        if (_cleaningContainer) arriving = StolenMark.None;
    }
}



