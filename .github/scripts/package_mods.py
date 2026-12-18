"""Package the checked-in mod binaries and corresponding source; no game SDK needed."""
import argparse
import io
import json
from pathlib import Path
import re
from zipfile import ZipFile, ZIP_DEFLATED

EXCLUDED_DIRS = {"artifacts", "bin", "obj", "__pycache__", ".git", ".vs", ".idea"}


def files(folder):
    for path in sorted(folder.rglob("*")):
        relative = path.relative_to(folder)
        if any(part.lower() in EXCLUDED_DIRS for part in relative.parts):
            continue
        if path.is_symlink():
            raise ValueError(f"Symlinks are not supported: {path}")
        if path.is_file() and path.name not in {".gitkeep", ".DS_Store", "Thumbs.db"}:
            yield path, relative


def package(root, output):
    mods = sorted(p.parent for p in root.glob("Meitou*/meitou.json"))
    if not mods:
        raise ValueError("No mod manifests found")
    output.mkdir(parents=True, exist_ok=True)
    results = []
    for mod in mods:
        manifest = json.loads((mod / "meitou.json").read_text(encoding="utf-8-sig"))
        version = manifest["version"]
        if not re.fullmatch(r"\d+\.\d+\.\d+(?:\.[0-9]+)?(?:-[A-Za-z0-9.-]+)?", version):
            raise ValueError(f"Invalid mod version: {mod.name}: {version}")
        for required in [f"{mod.name}.mod", *manifest["assemblies"], "source/LICENSE"]:
            path = mod / required
            if not path.resolve().is_relative_to(mod.resolve()) or not path.is_file():
                raise ValueError(f"Missing or invalid package file: {path}")
        source_files = list(files(mod / "source"))
        if not any(path.suffix == ".cs" for path, _ in source_files):
            raise ValueError(f"Missing C# source: {mod}")
        source_name = f"{mod.name}-source-{version}.zip"
        buffer = io.BytesIO()
        with ZipFile(buffer, "w", ZIP_DEFLATED) as source_zip:
            for path, relative in source_files:
                source_zip.write(path, relative.as_posix())
        destination = output / f"{mod.name}-{version}.zip"
        with ZipFile(destination, "w", ZIP_DEFLATED) as archive:
            for path, relative in files(mod):
                if relative.parts[0] == "source":
                    continue
                # Steam publishing metadata is not needed for manual installation.
                if path.suffix.lower() in {".info", ".img"}:
                    continue
                archive.write(path, f"{mod.name}/{relative.as_posix()}")
            archive.writestr(f"{mod.name}/{source_name}", buffer.getvalue())
        with ZipFile(destination) as archive:
            if archive.testzip() is not None:
                raise ValueError(f"Corrupt archive: {destination}")
            with ZipFile(io.BytesIO(archive.read(f"{mod.name}/{source_name}"))) as source_zip:
                if source_zip.testzip() is not None:
                    raise ValueError(f"Corrupt source archive: {destination}")
        results.append(destination)
        print(destination.name)
    return results


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[2])
    parser.add_argument("--output", type=Path, help="Defaults to <root>/.releases")
    args = parser.parse_args()
    package(args.root.resolve(), args.output or args.root / ".releases")
