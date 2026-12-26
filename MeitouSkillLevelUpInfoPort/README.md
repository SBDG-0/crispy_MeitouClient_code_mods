# MeitouSkillLevelUpInfoPort

Displays Skill Level Up Info-style floating notifications near your controllable characters: gold reached levels and pale-blue accumulated XP gains. Text follows the character's world position, rises and fades like damage numbers, rather than appearing as corner toasts.

**Version:** 1.0.3

Tested in multiplayer on MeitouClient 0.51.0.

## Installation

Requires Meitou 0.33.0 or later. Put this folder in Kenshi/mods and enable MeitouSkillLevelUpInfoPort.mod. Disable MeitouLevelUpNotify.mod or other level/XP notifiers to avoid duplicate notices. Restart after changing code mods. Original Workshop files are not changed.

This is self-contained: the RE_Kenshi SkillLevelUpInfo plugin, MCM, and the previous Meitou Level Up Notifications port are not required. Uses fonts already supplied by Kenshi.

## Multiplayer

Install the same version on the host/server and every participating client. The server observes trained skill changes; each client draws its own interface with independent display settings. Only squads that the local player can control produce labels and recent-training bars. No character stats, XP formulas, orders, saves or gameplay state are modified. A new session establishes baselines silently instead of replaying old gains.

Normal Meitou snapshots only carry detailed trained skills for selected/inspected characters; the observer feed makes gains available for unselected controllable characters too. It is not a client-only mod in multiplayer. Its bounded feed transports skill changes; it is not an authoritative permissions/security filter for network payloads. The interface filters which characters are shown.

## Settings

Open Settings > Mods > this mod. Gold whole-level text, blue fractional-XP text, and recent-training bars have independent toggles. Defaults keep all three enabled, with two recent rows, a 5% minimum accumulated XP gain, a five-second collection interval, a ten-second blue-text cooldown per character and a 120-second recent activity lifetime. Gains accumulate during the cooldown; multiple labels may remain visible. Existing saved settings are preserved; adjust these values in Mod Settings to use the quieter defaults. Whole levels appear without waiting for the fractional threshold or interval. Simultaneous skills merge into up to four lines plus an overflow count. The final reached level is displayed when several levels are gained together.

Selected characters only restricts floating labels without replaying hidden gains after selection changes. Text duration, scale, torso-anchor height and hiding with the HUD are adjustable. Show floating preview displays sample gold and blue text on a selected character after closing Settings. Log reached levels writes to Meitou's log, rather than creating corner notification boxes.

Recent-training rows appear below character-panel statistics, with a divider, skill name and fractional progress bar. Rows retain their slots while actively training and may be replaced after five seconds without gains. Their precise layout follows Meitou's character panel rather than reproducing the original game's panel skins.

Tracks the 33 normal trained skill fields; temporary equipment/injury modifiers, Mass Combat, Survival and duplicate Medic aliases do not generate notifications. Floating labels require a character visible in the client's scene. The gain feed is sampled at approximately four times per simulation second and bounded; whole-level notifications are therefore delivered on the next available sample/network frame. Exact RE_Kenshi animation timing is not claimed.

## Build and source

Current C# source, focused checks and build instructions are in [source/README.md](source/README.md). Build with .NET 11:

`./source/build.ps1 -MeitouRuntimePath "I:\.other.games\_kenshi_meitou\versions\0.51.0"`

Basic checks cover immediate whole-level notifications, fractional thresholds, decreases, gain-feed serialization and the floating label node. Build and basic checks passed against installed Meitou 0.51.0. Focused checks cover retained XP during cooldown, immediate gold levels, raw native-style controls, multiple labels, current draw-pass projection, pausing and fast-speed lifetime. Native drawing integration uses isolated Harmony hooks and requires the built-in DamageFloaters layout from Meitou 0.33.0. Tested in multiplayer.

## Credits and license

Skill Level Up Info by LEOPARD: https://steamcommunity.com/sharedfiles/filedetails/?id=3829848328
Original source: https://github.com/xxxLEOPARDxxx/LEOPARD-Kenshi-Plugins/tree/main/SkillLevelUpInfo
The upstream credits semper1dem / Alexander's XP Info for the original feature design.

The existing Meitou Level Up Notifications port by dxseba was used as an API/settings reference; the normal skill list was adapted from its source: https://steamcommunity.com/sharedfiles/filedetails/?id=3841647147
Its different RE_Kenshi source mod is https://steamcommunity.com/sharedfiles/filedetails/?id=3701534964

Meitou port by SavageBulldog. GPL-3.0; see LICENSE. The existing Meitou reference source's exception notice is retained in LICENSE-EXCEPTION.md. No original native DLLs or mod assets are redistributed.

## License

Code is distributed under [GNU GPL version 3](source/LICENSE). Existing upstream notices and included additional permissions are retained.

---

[Back to main page](../README.md)

made with ❤️ by SavageBulldogOG


