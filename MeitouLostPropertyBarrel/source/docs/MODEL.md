# Lost Property Barrel model

Version 1.0.4 uses nine exported mesh groups: barrel, leather armour, rags, samurai armour and five weapon material/quality groups. Runtime meshes live in the mod root's `meshes/`; the maintained `.mod` links the parts and materials. Textures and barrel collision reference installed Kenshi assets. Decorative pieces are passable.

The building ID `100-MeitouLostPropertyBarrel.mod` stays unchanged so placed barrels retain their identity. Model records use IDs 200–208 for materials and 300–308 for parts. Preserve these IDs when updating this arrangement.

## Export a model preview

Use the edited Blender file containing the collection `LOST PROPERTY BARREL - export these meshes`. The Blender source file is supplied separately and is not included in this repository. Blender, OgreXMLConverter, the .NET SDK, Kenshi and an installed Meitou runtime are required.

From `source/tools/model-preview`:

```powershell
./build-preview.ps1 -BlendPath 'edited.blend' -BlenderPath 'blender.exe' -ConverterPath 'OgreXMLConverter.exe' -KenshiPath 'H:\_steam-library-m2-d\steamapps\common\Kenshi' -MeitouRuntimePath 'I:\.other.games\_kenshi_meitou\versions\0.56.0'
```

The exporter preserves the saved object arrangement and transforms, groups meshes by material, and uses `weapon_qualities.json` for weapon textures. The tool writes a staging package under `source/artifacts/model-preview/package/MeitouLostPropertyBarrel`. It does not deploy to the game or overwrite the maintained mod.

The preview builder was written for the original two-record barrel data. When exporting from a `.mod` that already contains model records, remove or replace its previous generated part/material records in a staging copy first; do not append duplicate IDs. Compare gameplay fields before replacing the maintained `.mod`, and copy all nine meshes with it. Live-check the final package before publishing.

The legacy `tools/builder` generates the old vanilla-barrel scaffold and does not recreate this model.

## Asset rights

The arranged meshes derive from Kenshi assets and remain subject to Lo-Fi Games' rights. GPL licensing applies to independent code, not to the underlying game assets. No vanilla texture or collision files are bundled.
