# Building and checking

## Requirements

- .NET SDK 11.0.200 or a newer .NET 11 feature band (`global.json`).
- An installed Meitou version compatible with the mod. Pass that version folder, not the launcher folder or a source checkout.
- The runtime supplies MeitouClient, Simulation, Core, Data and Harmony. These references are not copied into build outputs.

## Build

From this mod's `source` folder, run:

```powershell
./build.ps1 -MeitouRuntimePath 'I:\.other.games\_kenshi_meitou\versions\0.56.0'
```

Change the runtime path to the version you are targeting. `MEITOU_RUNTIME` can supply the same value. Use `-DotnetPath` to select a portable SDK executable and `-Configuration Debug` for a debug build.

The DLL is written to `artifacts/bin/<mod-folder-name>/Release/net11.0/`. The project and output assembly names are intentionally different for some ports: keep the DLL filename listed in the mod's `meitou.json`.

The helper does not overwrite the shipped DLL, `.mod` data or installed game files. Copy a verified DLL into the mod root only when intentionally updating the runtime package. Never copy Meitou's own assemblies or Harmony beside it.

## Existing checks

```powershell
./build.ps1 -MeitouRuntimePath 'I:\.other.games\_kenshi_meitou\versions\0.56.0' -Check
```

The executable checks are in `tests/Tests.csproj`; they are not a `dotnet test` project. The helper supplies their runtime resolver and package paths. No game session is launched automatically. A failed check after changing Meitou versions may require reviewing compatibility with that version.

## Barrel data builder

Lost Property Barrel has a legacy data builder. It generates the original vanilla-barrel scaffold, not the current custom model or current construction cost. Do not use its output to replace the maintained `.mod`. For model updates, use [MODEL.md](MODEL.md).

To generate the legacy scaffold for reference:

```powershell
./build.ps1 -MeitouRuntimePath 'I:\.other.games\_kenshi_meitou\versions\0.56.0' `
    -BuildData -KenshiPath 'H:\_steam-library-m2-d\steamapps\common\Kenshi'
```

It reads the installed vanilla records and writes the generated `.mod` into `artifacts/data/`, leaving the shipped data unchanged. Review [FCS-settings.md](../../../MeitouLostPropertyBarrel/source/docs/FCS-settings.md) in the barrel's `docs` folder before replacing a data file used by saves.

## Archives

Repository-root `.releases` contains local-only release ZIPs and is ignored by Git. Releases are not build inputs; the current source files and projects are authoritative.

---

[Back to main page](../../../README.md)

made with ❤️ by SavageBulldogOG

