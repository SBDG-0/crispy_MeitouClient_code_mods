# Meitou Lost Property Barrel

*Hippity hoppity, now it’s legitimate property.*

A general-purpose storage barrel that removes stolen ownership tags from successfully deposited items in Kenshi and MeitouClient. Features a custom arranged model of a barrel filled with weapons and armour, with a 22×24 inventory and a 25× stacking multiplier.

**Version:** 1.0.4

[Subscribe on Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3858490681)

Tested in-game on MeitouClient 0.56.0.

## Installation and use

Requires MeitouClient 0.33.0 or later. Put this folder in Kenshi/mods, enable MeitouLostPropertyBarrel.mod, and restart Meitou. In multiplayer, install the same package and load order on the host/server and clients.

Research **Item Storage**, then build **Lost Property Barrel** under **CAMPING** using **4 Wooden Bowls**. Place it indoors or outdoors without creating a player outpost. Four access markers help with placement. No Fixcrate, RE_Kenshi or custom engine build is required.

Deposit goods normally by dragging or quick transfer. Successful deposits into this player-owned barrel lose their stolen ownership tag before normal stacking. Partial leftovers and refused deposits retain their original marks. Retrieved goods keep their cleaned state; the ordinary game save records that state. Other containers and normal access/theft rules are unchanged.

25× is a multiplier of normal item stack capacity, not a universal limit of 25 items. Weapons, armour, containers and prosthetics retain Meitou’s non-stacking rules. Items still need otherwise compatible properties to merge. The barrel uses Resource Storage functionality and is marked as a feature. In Meitou, automatic deposit searches skip this barrel. Manual dragging and quick transfers still work, and automatic withdrawals remain allowed. This code exception does not apply to original Kenshi.

Original Kenshi uses the barrel's Resource Storage functionality for stolen-tag cleaning; the Meitou DLL is not required there.

## Optional uniform cleaning

In Meitou, enable **Remove faction uniform tags** in **Settings → Mods → Lost Property Barrel** to also remove uniform/disguise tags on deposit. Disabled by default. In multiplayer, the host/server setting applies. Refused deposits and untransferred leftovers keep their uniform tags. This option is not available in original Kenshi.

## Data and source

The stable building string ID is `100-MeitouLostPropertyBarrel.mod`. Keep it unchanged after release so saves and code continue to identify the barrel. Exact inherited and adjusted FCS settings are listed in [FCS-settings.md](source/docs/FCS-settings.md).

Editable C# source, the data builder and focused checks are in the [source folder](source/README.md). GitHub release downloads contain `MeitouLostPropertyBarrel-source-1.0.4.zip` instead; extract it into `source/` to use the source links and build instructions.

Build with .NET 11:

`./source/build.ps1 -MeitouRuntimePath "I:\.other.games\_kenshi_meitou\versions\0.56.0"`

The maintained `.mod` includes nine mesh parts and their materials. The custom arrangement reuses Kenshi textures and barrel collision from the installed game. Model export tools are in `source/tools/model-preview/`; see [model workflow](source/docs/MODEL.md). The older `tools/builder` creates only the original vanilla-barrel scaffold and must not replace the current model package.

## Model update

Version 1.0.4 adds the new barrel, weapons and armour arrangement. The building ID, inventory size, stacking and cleaning features are retained, so existing barrels use the new appearance. The new model is tested in-game.

## Compatibility update

Version 1.0.3 fixes a startup failure caused by Meitou changing the stolen-tag clearing method signature. The barrel's cleaning rules and settings are unchanged.

## Verification

Tested in-game on MeitouClient 0.56.0, including the optional uniform-tag removal. Basic transfer checks passed on Meitou 0.56.0, covering stolen-tag removal, optional uniform-tag removal, partial deposits, rejected deposits and the automatic-deposit block.

## Credits and license

Code by SavageBulldog. Inspired by Fixcrate’s storage-cleaning idea; no Fixcrate files or code are included. The arranged model is derived from Kenshi barrel, weapon and armour assets. Original game assets remain the property of Kenshi/Lo-Fi Games; textures and collision are referenced from the installed game. Independent code is licensed under GNU GPL version 3; see [LICENSE](source/LICENSE).

---

[Back to main page](../README.md)

made with ❤️ by SavageBulldogOG
