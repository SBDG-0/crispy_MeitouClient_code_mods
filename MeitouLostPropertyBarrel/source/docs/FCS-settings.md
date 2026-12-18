# Lost Property Barrel FCS settings

The maintained package uses the following settings. Preserve building ID `100-MeitouLostPropertyBarrel.mod` for code and save compatibility.

| Setting | Value |
|---|---|
| Model | Barrel A parts, `653-gamedata.base` |
| Inventory | 22 wide × 24 high |
| Stacking multiplier | 25 |
| Functionality | Resource Storage, `1518-gamedata.base` |
| Build category | CAMPING |
| Research | Item Storage, `1886-gamedata.base` |
| Construction | 2 Wooden Bowls, `42317-changes_otto.mod` |
| Build speed multiplier | 20 |
| Indoor / outdoor furniture | Both enabled |
| Is feature | True |
| Creates player town | False |
| Path mode | 1, Projected |
| Lock | Disabled |
| Access nodes | Four `n-use node` instances copied from vanilla Food Store, `882-gamedata.base` |

Only this building and the Item Storage research extension are exported. Vanilla meshes, materials and collision remain referenced from the installed game. The Meitou code cleans successful deposits into this player-owned building; original Kenshi uses its native resource-storage behavior.

In-game testing is confirmed by the maintainer. The source builder reproduces the maintained settings; generated data remains in source/artifacts until explicitly installed.

Meitou version 1.0.1 registers an IStorageFilter that rejects StorageUse.Put for this building record only. Manual transfers bypass this filter; withdrawals and other containers remain eligible. No FCS behavior changes are required.
