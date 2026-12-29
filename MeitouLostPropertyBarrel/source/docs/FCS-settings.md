# Lost Property Barrel FCS settings

The maintained package uses the following settings. Preserve building ID `100-MeitouLostPropertyBarrel.mod` for code and save compatibility.

| Setting | Value |
|---|---|
| Model | Nine local mesh parts, `300-MeitouLostPropertyBarrel.mod` through `308-MeitouLostPropertyBarrel.mod`; materials `200` through `208` |
| Inventory | 22 wide × 24 high |
| Stacking multiplier | 25 |
| Functionality | Resource Storage, `1518-gamedata.base` |
| Build category | CAMPING |
| Research | Item Storage, `1886-gamedata.base` |
| Construction | 4 Wooden Bowls, `42317-changes_otto.mod` |
| Build speed multiplier | 20 |
| Indoor / outdoor furniture | Both enabled |
| Is feature | True |
| Creates player town | False |
| Path mode | 1, Projected |
| Lock | Disabled |
| Access nodes | Four `n-use node` instances copied from vanilla Food Store, `882-gamedata.base` |

The package exports this building, the Item Storage research extension, nine mesh parts and nine material records. The arranged meshes are included under `meshes/`. Texture maps and barrel collision remain referenced from the installed game; decorative weapons and armour are passable and add no collision. The Meitou code cleans successful deposits into this player-owned building; original Kenshi uses its native resource-storage behavior.

The new model is tested in-game. The maintained `.mod` is authoritative. The legacy `tools/builder` creates the original vanilla-barrel scaffold, not this model or its current construction cost. Use the [model workflow](MODEL.md) for staged model exports; generated data remains in source/artifacts until explicitly installed.

Meitou version 1.0.1 registers an IStorageFilter that rejects StorageUse.Put for this building record only. Manual transfers bypass this filter; withdrawals and other containers remain eligible. No FCS behavior changes are required.
