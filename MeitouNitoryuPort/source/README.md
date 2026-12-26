# MeitouNitoryuPort source

## Description

Editable source and build support for [MeitouNitoryuPort](../README.md). Runtime files remain in the parent mod folder.

## Layout

- `MeitouNitoryuPort.csproj`: mod library; output assembly remains `Nitoryu.dll`.
- `src/`: production C# code.
- `tests/`: existing executable checks, entered through `Tests.csproj`.
- `tools/`: development tools, present only where needed (the barrel data builder).
- `docs/`: current build instructions and mod-specific technical/upstream notes.
- `artifacts/`: ignored generated build outputs, created by the build.

Local release ZIPs are in repository-root `.releases/`, outside the mod folders and ignored by Git.

Version 1.1.2 includes the NUE final-layout hook, below-slot controls, and immediate client-local button sizing. Button visibility and sizing are confirmed in-game with NUE and regular Meitou.

Tested in multiplayer on MeitouClient 0.51.0.

Version 1.1.3 updates renderer readiness, animation-layer capture and packed bone-transform access. The second blade is visible again. Tested in-game on Meitou 0.51.0.

## Build and checks

From this directory:

```powershell
./build.ps1 -MeitouRuntimePath 'I:\.other.games\_kenshi_meitou\versions\0.51.0'
# Optional: run the existing checks too.
./build.ps1 -MeitouRuntimePath 'I:\.other.games\_kenshi_meitou\versions\0.51.0' -Check
```

Requires .NET 11. Change the runtime path to the compatible installed version you are targeting. The build does not replace the shipped DLL or installed game files. See [docs/BUILD.md](docs/BUILD.md) for outputs, portable SDK selection and the optional barrel data builder.

## License

[GNU GPL version 3](LICENSE). Retain the supplied upstream copyright notices and any additional permissions. See [LICENSING.md](LICENSING.md).

---

[Back to main page](../../README.md)

made with ❤️ by SavageBulldogOG