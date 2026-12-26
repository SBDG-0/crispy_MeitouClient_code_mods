# Nitoryu multiplayer repair — 2026-12-16

## 1.1.3 — second-blade rendering compatibility

- Uses the active character renderer and accepts optional trailing arguments in the engine's asset-readiness method, allowing a prepared blade look to be submitted for drawing.
- Captures animation layers from PoseScratch instead of removed renderer layer fields. Supports current packed bone transforms through the engine's layout accessors.
- Keeps the existing dual-wield simulation, XP, inventory controls and save keys.

Tested in-game on Meitou 0.51.0: the second blade is visible again. Focused checks cover hook installation, asset readiness, packed-transform round trips and existing multiplayer behavior.

## 1.1.2 — NUE compatibility and live button sizing

- Rebuilds the extension controls after NUE finishes its native inventory layout, preserving action and hit-test registration.
- Places both controls beneath NUE Primary I and reserves a row matching the selected size. Standard Meitou retains the upper-right weapon-slot placement.
- Reads button size directly from the local settings so changes apply without a simulation tick, including while paused or connected as a client.
- Preserves both controls when no eligible weapon pair is equipped. NUE detection uses its native slot marker; no NUE dependency or load-order adjustment is required.

Verified in-game with NUE and regular Meitou: both buttons appear and the size setting works. Existing multiplayer and focused geometry/sizing checks pass against Meitou 0.35.0.

## 1.1.1 — stable slot controls and local mod rename

The installed mod is now MeitouNitoryuPort. Its manifest ID, skill IDs and save keys are unchanged. Both buttons are built once against the full `back` inventory section, rather than per weapon item. The stance control stays on the left and any-weapon control on the right, with a two-pixel gap at the section's right edge. Every player character publishes button state even without an eligible pair, so neither control disappears or moves when either flag changes. The master button setting still controls the group. Build and the existing focused UI check passed, including all four on/off combinations with no eligible pair. No additional live harness was run for this UI edit.

Based on Workshop 3845650929 version 1.0.0, with its source and license notices preserved. New local package version 1.1.0. Keep original Workshop 3812165089 for data, images, language files and animations.

The prior inventory builder required process-local ButtonState. A hosted server and its visible replica client do not share that dictionary, and ToggleDualOrder/ToggleAnyWeaponOrder were not registered for network transport. The repair registers both bounded command codecs, authenticates the connection's seat, verifies faction and squad control, and repeats validation before mutating state. Duplicate actor IDs, stale identities and foreign factions are refused.

NitoryuSystem now publishes an immutable typed snapshot extra. The game's compact binary record codec carries button state plus the existing second-blade, pose, marks, sheath and pane records. Client frame callbacks atomically replace immutable lookup tables; they never mutate the authoritative simulation dictionaries. The default packet limit is 4 MiB. A fully populated single-character test packet was 122 bytes. Real packet size scales with active display entries.

Both commands implement IPausedCommand, and the system implements IPausedCommandHandler. Inputs changes the saved stance and button state immediately; combat updates remain in the simulation. The next schedule refreshes eligibility immediately instead of waiting up to 32 ticks. Off-state blade/pose entries are omitted even in a paused snapshot. All original attack, XP, weapon-pair and skill formulas are retained. The stable mod ID and save field names are unchanged.

Regression coverage uses installed stable 0.31.1 assemblies: command wire round trips and sender identity; compact snapshot round trip for every display field; empty-view cleanup; real Nitoryu toggle/save application; other-clan and duplicate-actor rejection; shared-faction acceptance through CommandGate; real inventory button build and original icon resolution; off/on clicks through command admission, server state, snapshot transport and icon rebuild; paused command handling without advancing world time.

The code also clears old simulation display caches when attaching a new world and expires unacknowledged optimistic button feedback after three seconds. UI settings and original pair eligibility still control visibility.

These are engine/UI control regression checks, not a visual screenshot test or a complete live multiplayer playthrough. Startup testing and any socket-session validation are recorded separately.

The packaged replacement initialized with the full enabled mod set on installed 0.31.1 (67 data mods loaded, zero load problems). A temporary real UDP client connected to a separate headless server, received NitoryuView in its snapshot extras, and sent ToggleDualOrder; server-side logging confirmed the saved off-state changed for that remote seat. The temporary probe did not complete its returned-state acknowledgement test. Extended probe work was stopped at the user's request to keep validation basic. No claim is made that live on-screen icon behavior has been visually confirmed. The test-only addon and processes were removed; a normal gameplay check is the next step.
