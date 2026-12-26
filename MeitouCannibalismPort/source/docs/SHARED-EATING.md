# Shared eating implementation - 2026-12-15

Variant: dxseba.cannibalism.shared, version 1.0.1, MeitouCannibalismPort.mod.
Built and tested against the installed MeitouClient stable 0.51.0 assemblies.

The port still sends the registered EatAliveOrder to the authoritative world,
where CannibalismSystem gives each eater native task 220. SharedEating installs
a Harmony postfix during mod initialization, before Meitou's JIT warm-up, on
CaptiveOrders.OthersJob. A conflicting job may be ignored only when it is an
ordered eating job on the same victim and matching cage/ground location.
NPC goal jobs, non-eating jobs, another cage occupant's jobs and jobs performed
by the victim remain blockers. Disabled settings restore the original check.

Reflection binds the captive owner and Ordered property once, without offsets.
If the private engine members disappear, initialization fails explicitly. This
is a mod-only patch; no installed Meitou assemblies or client repository files
are modified. Future stable versions that change these internals need review.

Native jobs retain movement, animations, medical effects, per-eater bite damage,
death/corpse behavior, cancellation, snapshots and replication. The existing
feeding system already tracks each biting worker separately. There is no custom
damage loop, shared victim timer or replacement pathfinding. More eaters apply
more native damage. Existing ground meals may continue on a corpse; caged meals
end when the occupant dies. Removal of the victim ends every job.

Regression executable uses actual stable assemblies and game-supplied Harmony:
- reproduces unpatched exclusivity, then starts two native jobs on one victim;
- exercises both ground and cage jobs through World.RunTicks;
- checks both eating clips and independent hunger recovery;
- cancels one eater, then adds it back while the other continues;
- removes the victim and checks every job and clip is cleared;
- verifies two eaters inflict twice one eater's bite damage in the test interval;
- verifies both eaters walk to a distant victim and reach the work phase;
- kills a cage occupant through MedicalState.BeingEaten and checks both jobs end;
- preserves non-eating and NPC reservations, and disabled-mod exclusivity;
- retains command wire round-trip, connection seat and bounded-payload tests.

Basic checks passed against Meitou 0.51.0, including two eaters feeding on an
already-dead victim. Tested in multiplayer on Meitou 0.51.0.

The context menu accepts dead organic targets on the ground as well as
unconscious targets and living cage occupants. Carried or caged corpses must
be placed on the ground first.

The previous source tree, distributable and live Kenshi/mods/Cannibalism copy
are preserved. The new package declares the old manifest id incompatible. It
has no dependencies on the original mod, RE_Kenshi or a separate Harmony DLL.
