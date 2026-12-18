# Meitou Nitoryu Port

## Description

A local replacement for the Meitou Nitoryu code port, with working multiplayer inventory toggles and synchronized dual-wield presentation. Based on the installed dxseba Nitoryu port with basic build and regression checks passing against MeitouClient 0.35.0. Multiplayer gameplay is confirmed working by the maintainer.

## Installation

1. Keep the original **Nitoryu.mod** enabled. It supplies Nitoryu's game data, icons, settings and animation assets.
2. Disable the previous Meitou code port, **MeitouNitoryu.mod**.
3. Enable **MeitouNitoryuPort.mod** from this folder instead.
4. Install the same replacement and original Nitoryu dependencies on the host/server and every client, use matching mod lists, and restart Meitou.

Requires MeitouClient **0.31.1 or later**. No separate Harmony installation is needed. The original Workshop packages remain unchanged. The replacement retains `dxseba.nitoryu` and the existing skill/save keys for compatibility; enable only one Meitou Nitoryu code port at a time.

## Using the toggle

Open your character's inventory. Both controls stay next to each other at the top-right end of the full Weapon I slot, even when it is empty or the equipped pair is ineligible. The left button toggles two-blade stance; the right toggles any-weapon pairing. Neither control disappears when the other is changed. Both work while paused.

The original pairing rules still apply. Ineligible pairs and unsupported two-handed weapons do not become dual-wieldable. The inventory-button master setting controls the whole group; the old weapon-dependent hiding and separate any-weapon visibility setting no longer hide individual controls.

## Changes

- Registers stance and any-weapon requests for multiplayer transport and checks character ownership and squad control on the server.
- Sends authoritative button, second-blade, arm-pose, stat-panel and mark state to clients.
- Applies stance changes without advancing a paused world and retains the original per-character save fields.
- Reconciles optimistic button feedback with server state and clears stale display state on world changes.

## Credits and license

This is a derivative of the Meitou Nitoryu port by dxseba and Nitoryu: Dual Wielding. Original attribution and detailed behavior notes are retained in [UPSTREAM-NOTES.md](source/docs/UPSTREAM-NOTES.md). Preserve the included [GPL license](source/LICENSE) and [exception notice](source/LICENSE-EXCEPTION.md). Corresponding source and regression tests are included in [source/README.md](source/README.md).

## License

Code is distributed under [GNU GPL version 3](source/LICENSE). Existing upstream notices and included additional permissions are retained.

---

[Back to main page](../README.md)

made with ❤️ by SavageBulldogOG
