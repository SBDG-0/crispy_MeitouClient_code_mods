# MeitouLostPropertyBarrel source

## Description

Editable source and build support for [MeitouLostPropertyBarrel](../README.md). Runtime files remain in the parent mod folder.

## Layout

- `MeitouLostPropertyBarrel.csproj`: mod library; output assembly remains `MeitouLostPropertyBarrel.dll`.
- `src/`: production C# code.
- `tests/`: existing executable checks, entered through `Tests.csproj`.
- `tools/model-preview/`: Blender export and staged model packaging; see [model workflow](docs/MODEL.md).
- `tools/builder/`: legacy vanilla-barrel scaffold generator; does not reproduce the current model.
- `docs/`: current build instructions and mod-specific technical/upstream notes.
- `artifacts/`: ignored generated build outputs, created by the build.

Local release ZIPs are in repository-root `.releases/`, outside the mod folders and ignored by Git.

Tested in-game on MeitouClient 0.56.0.

Version 1.0.4 adds the tested custom barrel model, with weapons and armour. Runtime model files live in `../meshes/`; its exported part/material records are in the maintained `.mod`.

Version 1.0.3 supports both the newer faction-based and older seat-based `HeldItemTheft.ClearsMarks` signatures, fixing startup on Meitou 0.56.0.

Version 1.0.2 adds disabled-by-default uniform cleaning for successful deposits. The authoritative host/server setting applies in multiplayer.

## Build and checks

From this directory:

```powershell
./build.ps1 -MeitouRuntimePath 'I:\.other.games\_kenshi_meitou\versions\0.56.0'
# Optional: run the existing checks too.
./build.ps1 -MeitouRuntimePath 'I:\.other.games\_kenshi_meitou\versions\0.56.0' -Check
```

Requires .NET 11. Change the runtime path to the compatible installed version you are targeting. The build does not replace the shipped DLL or installed game files. See [docs/BUILD.md](docs/BUILD.md) for outputs, portable SDK selection and the optional barrel data builder.

## License

[GNU GPL version 3](LICENSE). Retain the supplied upstream copyright notices and any additional permissions. See [LICENSING.md](LICENSING.md).

---

[Back to main page](../../README.md)

made with ❤️ by SavageBulldogOG