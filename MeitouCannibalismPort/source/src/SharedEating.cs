using System.Reflection;
using HarmonyLib;
using Meitou.Simulation;
using Meitou.Simulation.Kidnap;

namespace Meitou.Cannibalism;

/// <summary>
/// Allows ordered meals to share a victim, retaining the engine's eligibility,
/// walking, medical damage, animation, cancellation and replication.
/// </summary>
static class SharedEating
{
    // These internals have no public mod API in stable 0.30.2. Bind once at mod
    // initialization, before Meitou warms its JIT, and fail explicitly if changed.
    static readonly Type Owner = typeof(CaptiveSystem).Assembly.GetType("Meitou.Simulation.Kidnap.CaptiveOrders", true)!;
    static readonly MethodInfo Conflict = Owner.GetMethod("OthersJob", BindingFlags.Instance | BindingFlags.NonPublic,
        null, [typeof(CharacterId), typeof(CharacterId), typeof(string)], null)
        ?? throw new MissingMethodException("Cannibalism Shared: this Meitou version has no supported captive-job conflict check.");
    static readonly FieldInfo Captives = Owner.GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
        .Single(f => f.FieldType == typeof(CaptiveSystem));
    static readonly Func<CaptiveJob, bool> Ordered = (typeof(CaptiveJob).GetProperty("Ordered", BindingFlags.Instance | BindingFlags.NonPublic)
        ?.GetGetMethod(true) ?? throw new MissingMethodException("Cannibalism Shared: cannot identify ordered captive jobs."))
        .CreateDelegate<Func<CaptiveJob, bool>>();

    public static void Install(Harmony harmony) => harmony.Patch(Conflict,
        postfix: new HarmonyMethod(typeof(SharedEating), nameof(AfterConflict)));

    static void AfterConflict(object __instance, CharacterId worker, CharacterId captive, string? cage, ref bool __result)
    {
        if (!__result || !CannibalismMod.Settings.Enabled) return;

        foreach (var job in ((CaptiveSystem)Captives.GetValue(__instance)!).Jobs)
        {
            if (job.Worker == worker || !(job.Captive == captive || job.Worker == captive || cage is not null && job.Cage == cage)) continue;

            // Only another ordered meal on this same victim/fixture may coexist.
            // Keep reservations for NPC goals, hauling, torture, processing, a
            // different cage occupant, and a victim performing another job.
            bool sharesMeal = job.Worker != captive && job.Captive == captive && Ordered(job)
                && (job.Kind == CaptiveJobKind.EatBody && string.IsNullOrEmpty(cage)
                    || job.Kind == CaptiveJobKind.Eat && job.Cage == cage);
            if (!sharesMeal) return;
        }

        __result = false;
    }
}
