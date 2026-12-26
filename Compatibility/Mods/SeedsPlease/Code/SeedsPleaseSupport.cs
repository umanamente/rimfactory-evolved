using RimWorld;
using Verse;

namespace ProjectRimFactory.Common;

internal static class SeedsPleaseSupport
{
    public static CellRect InputArea(Building building) => building.OccupiedRect().ExpandedBy(1);

    public static void CreatePlantSeeds(Plant p, Building machine, IntVec3 outputCell)
    {
        // Lite supplies the harvest via PlantCollected, including when both mods are present.
        if (!LegacySeedYield.OwnsHarvest(ProjectRimFactory_ModComponent.ModSupport_SeedsPlease,
                ProjectRimFactory_ModComponent.ModSupport_SeedsPleaseLite) ||
            machine?.Map is not { } map || !outputCell.InBounds(map) ||
            p?.def?.blueprintDef is not { category: ThingCategory.Item } seed) return;

        if (!LegacySeedYield.TryRead(seed, out var yield))
        {
            Log.WarningOnce($"RimFactory Evolved: no supported SeedsPlease yield data for {seed.defName}.",
                Gen.HashCombineInt(13587519, seed.shortHash));
            return;
        }

        var count = yield.Sample(() => Rand.Value);
        if (count == 0) return;
        var harvest = ThingMaker.MakeThing(seed);
        harvest.stackCount = count;
        map.GetComponent<PRFMapComponent>().Deliver(machine, harvest, outputCell);
    }
}
