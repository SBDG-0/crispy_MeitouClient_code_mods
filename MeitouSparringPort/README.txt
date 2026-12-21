MeitouSparringPort 0.6.1

Requires Meitou stable 0.31.1 or later. GPL-3.0; original attribution and notes in source/docs/UPSTREAM-NOTES.txt. Current source and build instructions in source/README.md.

INSTALL
Enable MeitouSparringPort.mod and disable SparringMeitou.mod. Host and all clients need the same replacement and must restart. No RE_Kenshi plugin required. Original Workshop files are preserved. Original mod identity, save format and public integration API are retained.

SPARRING
For one-on-one training, select a character and right-click another eligible character in your faction, then choose Spar.
For automatic teams, open Squads, select 2–16 fighters and press Spar beside Drag here to dismiss. The server ranks selected fighters by strength, dexterity, toughness, the higher of melee attack/martial arts and the higher of melee defence/dodge. Fighters are assigned to approximately balanced teams; an odd extra fighter joins the weaker side. Equipment and health are not part of this estimate. Each team supports at most eight fighters. Existing health and eligibility checks still apply to every participant.

The caller must control at least one selected fighter; the other selected fighters may belong to another player's squad in the same faction. Select a participating fighter and press Stop beside Spar in the Squads footer to stop their whole match. Stop is greyed out unless a selected character is sparring. The right-click Stop Sparring option remains available. Starts and stops work while paused. Existing safety, damage and XP settings remain available. Team setup context-menu entries and the former Show team sparring checkbox have been removed.

COMPATIBILITY
Version 0.6.1 fixes the Squads-tab crash on Meitou 0.39.1+ by supplying optional engine button parameters.
Prisoner-bout API commands remain server-side integrations; this update does not itself make Proving Grounds multiplayer compatible. The Squads button integrates with the built-in Meitou Squads page; basic integration checks passed against 0.43.0.

VALIDATION
Basic checks cover command encoding, permissions across different players' squads, replicated client state, paused start/stop and automatic team balancing. Build and basic checks passed against MeitouClient 0.43.0. Multiplayer gameplay is confirmed working by the maintainer.

LICENSE
Code is distributed under GNU GPL version 3; see source/LICENSE. Upstream notices remain in effect.

Tested in-game and verified working in multiplayer on MeitouClient 0.43.0 by the maintainer. Basic compatibility checks also passed against 0.43.0.
