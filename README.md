# Meitou Client - Code Mods

<p  align="center">
  <a href="https://steamcommunity.com/id/ShiShiYami/myworkshopfiles?appid=233860">
    <img src="https://github.com/user-attachments/assets/852ea409-e481-473f-9781-bcb57a27257e" alt="Kenshi - Steam Workshop" width="100%"> 
  </a>
</p>

## Description

Gameplay and quality-of-life code mods for [MeitouClient](https://github.com/VlcekM/MeitouClient), with multiplayer support. Each mod is installed separately.

## Mods

| Mod | What it does | Requirements | Steam Workshop |
|---|---|---|---|
| [Cannibalism Port](MeitouCannibalismPort/README.md) | Lets multiple characters eat the same victim or corpse, including in cooperative multiplayer. | Meitou 0.30.2+; standalone replacement. | [Subscribe](https://steamcommunity.com/sharedfiles/filedetails/?id=3856990942) |
| [Lost Property Barrel](MeitouLostPropertyBarrel/README.md) | Removes stolen tags from deposited goods. Custom barrel model filled with weapons and armour, 22×24 storage, 25× stacking, optional uniform-tag removal and no automatic deposits in Meitou; build under Camping using four Wooden Bowls. | Meitou 0.33.0+; research Item Storage to build it. | [Subscribe](https://steamcommunity.com/sharedfiles/filedetails/?id=3858490681) |
| [Nitoryu Port](MeitouNitoryuPort/README.md) | Adds multiplayer dual-wield controls, with two persistent, adjustable inventory buttons and NUE compatibility. | Meitou 0.31.1+ and the original [Nitoryu: Dual Wielding](https://steamcommunity.com/sharedfiles/filedetails/?id=3812165089) enabled for its data and assets. | [Subscribe](https://steamcommunity.com/sharedfiles/filedetails/?id=3857167195) |
| [Skill Level Up Info Port](MeitouSkillLevelUpInfoPort/README.md) | Shows gold level-ups and blue XP gains near characters, with optional recent-training bars. | Meitou 0.33.0+; standalone replacement. | [Subscribe](https://steamcommunity.com/sharedfiles/filedetails/?id=3857956556) |
| [Sparring Port](MeitouSparringPort/README.txt) | Enables same-faction multiplayer sparring and balanced team matches, with Spar and Stop controls on the Squads page. | Meitou 0.31.1+; standalone replacement. | [Subscribe](https://steamcommunity.com/sharedfiles/filedetails/?id=3857271598) |

The listed versions are each package’s declared minimum. All five mods passed basic builds and regression checks against installed Meitou 0.43.0 and are confirmed working in multiplayer.

Cannibalism 1.0.1 (including corpse eating), Sparring 0.6.2 and Skill Level Up Info 1.0.3 are tested in multiplayer on Meitou 0.51.0.

Lost Property Barrel 1.0.4 adds a custom barrel model filled with weapons and armour, tested in-game. Includes the 1.0.3 startup compatibility fix. Tested in multiplayer on Meitou 0.56.0, including optional uniform-tag removal.

Nitoryu 1.1.3 fixes the missing second blade on newer Meitou versions. Tested in-game on Meitou 0.51.0.

## Installation

1. Subscribe through Workshop, or copy the desired mod folder into `Kenshi/mods`.
2. Enable its matching `.mod` entry in Meitou.
3. Disable older Meitou code ports of the same feature. For Nitoryu, keep the original Nitoryu data/assets mod enabled and place the port below it.
4. Restart Meitou. For multiplayer, the host/server and clients should use the same mod versions and matching load order.

RE_Kenshi and a separate Harmony installation are not required. Each mod’s README explains its settings, dependencies and limitations. Avoid enabling multiple XP/level notifiers unless you want duplicate notifications.

## Repository layout

- Each mod’s root contains its game files, README and any Workshop `.info`/`.img` metadata.
- Each mod’s `source/` uses the same layout: `src`, `tests` and `docs`, with `tools` where needed, with common build helpers and licenses. Start with its `source/README.md`.

## Credits

- **Cannibalism:** dxseba’s Meitou port, based on luckyren’s original mod.
- **Nitoryu:** dxseba’s Meitou port and enth’s original Nitoryu: Dual Wielding.
- **Sparring:** BeatTheCount’s SparringMeitou; the original RE_Kenshi Sparring supplied the gameplay idea.
- **Skill Level Up Info:** LEOPARD’s implementation and upstream XP Info by semper1dem / Alexander; dxseba’s different notifier port supplied API references and the adapted skill list.
- **Lost Property Barrel:** independent code inspired by Fixcrate’s storage-cleaning idea, using references to vanilla Kenshi assets.

Meitou ports, multiplayer changes and additions maintained by **SavageBulldog**. Original notices and detailed credits remain with each mod.

## License

The code in all five mods is distributed under the **GNU General Public License, version 3**. See [LICENSE](LICENSE) and each mod’s `source/LICENSE`.

Retained upstream copyright notices, applicable “or later” grants and included additional permissions remain in effect. Existing exception notices are preserved with the relevant source. Kenshi assets and other third-party material remain subject to their owners’ terms; this license does not relicense the game’s assets.

---

made with ❤️ by SavageBulldogOG
