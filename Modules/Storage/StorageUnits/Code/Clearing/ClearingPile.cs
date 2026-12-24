using System.Collections.Generic;
using HarmonyLib;
using Verse;

namespace ProjectRimFactory.Storage;

/// <summary>
/// The contents of a storage unit that has gone in another way, such as an explosion or an instant removal.
/// They are saved with the map and come out little by little, as when a storage unit is unloaded.
/// </summary>
internal sealed class ClearingPile : IExposable, IThingHolder
{
    private static readonly AccessTools.FieldRef<ThingOwner, IThingHolder> HolderOf =
        AccessTools.FieldRefAccess<ThingOwner, IThingHolder>("owner");

    private readonly Map map;
    private ThingOwner<Thing> items;
    private CellRect source;

    internal ClearingCells Cells;
    internal int RetryAt;

    /// <summary>For loading.</summary>
    public ClearingPile(Map map)
    {
        this.map = map;
        items = new ThingOwner<Thing>(this);
    }

    internal ClearingPile(Map map, CellRect source, ThingOwner<Thing> contents = null)
    {
        this.map = map;
        this.source = source;
        items = contents ?? new ThingOwner<Thing>(this);
        // The whole container changes hands. Moving 10,000 stacks one by one would stop the game.
        HolderOf(items) = this;
    }

    internal CellRect Source => source;
    internal ThingOwner<Thing> Items => items;
    public IThingHolder ParentHolder => map;
    public ThingOwner GetDirectlyHeldThings() => items;
    public void GetChildHolders(List<IThingHolder> outChildren) { }

    public void ExposeData()
    {
        Scribe_Values.Look(ref source.minX, "minX");
        Scribe_Values.Look(ref source.minZ, "minZ");
        Scribe_Values.Look(ref source.maxX, "maxX");
        Scribe_Values.Look(ref source.maxZ, "maxZ");
        Scribe_Deep.Look(ref items, "items", this);
    }
}
