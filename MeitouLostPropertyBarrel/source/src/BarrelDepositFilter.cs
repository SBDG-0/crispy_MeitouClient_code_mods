using Meitou.Simulation;
using Meitou.Simulation.Items;

namespace Meitou.LostProperty;

// The engine asks this only for automatic storage selection, never manual transfers.
// A pure read: safe when AI searches run on worker threads; no polling or inventory scans.
internal sealed class BarrelDepositFilter : IStorageFilter
{
    public bool Allows(World world, CharacterId who, string storage, StorageUse use, string? record)
    {
        if (use != StorageUse.Put) return true;
        return world.Fixtures.Find(storage)?.RecordId != BarrelTransfers.BuildingId
            && world.Machines.Find(storage)?.Data.Id != BarrelTransfers.BuildingId;
    }
}