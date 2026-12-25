using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ProjectRimFactory.Storage;

/// <summary>
/// The ports linked to one storage unit. A link lasts until the unit is destroyed or its map is gone.
/// It sleeps while the unit is on another map or not placed.
/// </summary>
internal sealed class PortLinks(ILinkableStorageParent owner)
{
    private List<Building_StorageUnitIOBase> ports = [];

    /// <summary>The one rule for every transfer: both buildings stand on the same map.</summary>
    internal static bool Reaches(Thing device, Thing store) =>
        device is { Spawned: true } && store is { Spawned: true } && device.Map == store.Map;

    internal void Add(Building_StorageUnitIOBase port)
    {
        if (!ports.Contains(port)) ports.Add(port);
    }

    internal void Remove(Building_StorageUnitIOBase port) => ports.Remove(port);

    internal void ExposeData()
    {
        Scribe_Collections.Look(ref ports, "ports", LookMode.Reference);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        // Older saves can hold missing ports, duplicates and ports that use another unit now.
        ports = ports?.Where(port => port != null && port.boundStorageUnit == owner).Distinct().ToList() ?? [];
    }

    internal void Release()
    {
        foreach (var port in ports.ToArray()) port.StorageLost();
        ports.Clear();
    }
}
