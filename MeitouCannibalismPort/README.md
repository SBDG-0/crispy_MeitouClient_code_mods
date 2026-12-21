# MeitouCannibalismPort

## Description

Lets multiple selected characters eat the same victim at the same time in MeitouClient, including cooperative multiplayer. Each eater walks to the victim, plays the eating animation, and regains hunger while biting. More eaters deal more combined bite damage.

## Requirements and installation

- MeitouClient stable 0.30.2 or later. Basic build and regression checks passed against MeitouClient 0.43.0. Multiplayer gameplay is confirmed working by the maintainer.
- Copy the complete `MeitouCannibalismPort` folder into Kenshi's `mods` folder and enable `MeitouCannibalismPort.mod` in Meitou's mod list.
- Disable the previous Cannibalism port (`Cannibalism.mod`). This package declares it incompatible to prevent duplicate menus and hunger recovery.
- Install the identical package and enable the same mod list on the host/server and every client, then restart Meitou.

This is a standalone replacement. RE_Kenshi, the original Cannibalism mod, the earlier Meitou port, and a separate Harmony installation are not required. Meitou supplies the patching library.

## Usage

Select your eaters, right-click an unconscious organic character on the ground or a living organic cage occupant, and choose **Eat Alive**. More characters can join a meal already in progress. Giving an eater another order stops that character's meal independently.

The engine still rejects unsuitable targets, including robots, carried characters and characters in beds. Other captive jobs can reserve a victim or cage. Normal engine behavior for death and eating bodies remains in use.

## Settings

- **Enable Cannibalism:** enables the menu and shared eating.
- **Hunger per hour:** hunger restored to each biting eater per game hour; default 0.7, capped at full hunger.

Build and development instructions: [source guide](source/README.md).

## License

Code is distributed under [GNU GPL version 3](source/LICENSE). Existing upstream notices and included additional permissions are retained.

Tested in-game and verified working in multiplayer on MeitouClient 0.43.0 by the maintainer. Basic compatibility checks also passed against 0.43.0.

---

[Back to main page](../README.md)

made with ❤️ by SavageBulldogOG
