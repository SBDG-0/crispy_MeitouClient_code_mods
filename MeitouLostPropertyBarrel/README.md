# Meitou Lost Property Barrel

*Hippity hoppity, now it’s legitimate property.*

A general-purpose storage barrel that removes stolen ownership tags from successfully deposited items in Kenshi and MeitouClient. Uses vanilla Barrel A’s model, with a 22×24 inventory and a 25× stacking multiplier.

**Version:** 1.0.3

[Subscribe on Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3858490681)

Tested in-game on MeitouClient 0.56.0.

## Installation and use

Requires MeitouClient 0.33.0 or later. Put this folder in Kenshi/mods, enable MeitouLostPropertyBarrel.mod, and restart Meitou. In multiplayer, install the same package and load order on the host/server and clients.

Research **Item Storage**, then build **Lost Property Barrel** under **CAMPING** using **2 Wooden Bowls**. Place it indoors or outdoors without creating a player outpost. Four access markers help with placement. No Fixcrate, RE_Kenshi or custom engine build is required.

Deposit goods normally by dragging or quick transfer. Successful deposits into this player-owned barrel lose their stolen ownership tag before normal stacking. Partial leftovers and refused deposits retain their original marks. Retrieved goods keep their cleaned state; the ordinary game save records that state. Other containers and normal access/theft rules are unchanged.

25× is a multiplier of normal item stack capacity, not a universal limit of 25 items. Weapons, armour, containers and prosthetics retain Meitou’s non-stacking rules. Items still need otherwise compatible properties to merge. The barrel uses Resource Storage functionality and is marked as a feature. In Meitou, automatic deposit searches skip this barrel. Manual dragging and quick transfers still work, and automatic withdrawals remain allowed. This code exception does not apply to original Kenshi.

Original Kenshi uses the barrel's Resource Storage functionality for stolen-tag cleaning; the Meitou DLL is not required there.

## Optional uniform cleaning

In Meitou, enable **Remove faction uniform tags** in **Settings → Mods → Lost Property Barrel** to also remove uniform/disguise tags on deposit. Disabled by default. In multiplayer, the host/server setting applies. Refused deposits and untransferred leftovers keep their uniform tags. This option is not available in original Kenshi.

## Data and source

The stable building string ID is `100-MeitouLostPropertyBarrel.mod`. Keep it unchanged after release so saves and code continue to identify the barrel. Exact inherited and adjusted FCS settings are listed in [FCS-settings.md](source/docs/FCS-settings.md).

Editable C# source, the data builder and focused checks are in the [source folder](source/README.md). GitHub release downloads contain `MeitouLostPropertyBarrel-source-1.0.3.zip` instead; extract it into `source/` to use the source links and build instructions.

Build with .NET 11:

`./source/build.ps1 -MeitouRuntimePath "I:\.other.games\_kenshi_meitou\versions\0.56.0"`

The builder reads the user's vanilla game data via KENSHI_PATH, merges the normal base files and creates a two-record .mod patch. It does not redistribute vanilla meshes, collision files or textures.

## Compatibility update

Version 1.0.3 fixes a startup failure caused by Meitou changing the stolen-tag clearing method signature. The barrel's cleaning rules and settings are unchanged.

## Verification

Tested in-game on MeitouClient 0.56.0, including the optional uniform-tag removal. Basic transfer checks passed on Meitou 0.56.0, covering stolen-tag removal, optional uniform-tag removal, partial deposits, rejected deposits and the automatic-deposit block.

## Credits and license

Code by SavageBulldog. Inspired by Fixcrate’s storage-cleaning idea; no Fixcrate files or code are included. Vanilla barrel assets belong to Kenshi/Lo-Fi Games and remain in the game installation. Independent code is licensed under GNU GPL version 3; see [LICENSE](source/LICENSE).

---

[Back to main page](../README.md)

made with ❤️ by SavageBulldogOG
