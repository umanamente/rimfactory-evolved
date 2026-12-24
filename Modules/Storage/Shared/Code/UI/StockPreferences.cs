using System.Collections.Generic;
using Verse;

namespace ProjectRimFactory.Storage.UI;

// Pins belong to the building, including when the tab is opened through its I/O ports.
// Navigation data stays in the current game session.
public sealed class StockPreferences : GameComponent
{
    public StockPreferences(Game game) { }
    private List<StockView> views = [];

    internal StockView For(Thing storage)
    {
        foreach (var view in views)
            if (view.Id == storage.thingIDNumber) return view;
        var created = new StockView { Id = storage.thingIDNumber };
        views.Add(created);
        return created;
    }

    public override void ExposeData()
    {
        var saved = Scribe.mode == LoadSaveMode.Saving ? views.FindAll(v => v.Pins.Count > 0) : null;
        Scribe_Collections.Look(ref saved, "inventoryPins", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.LoadingVars) views = saved ?? [];
    }
}

internal sealed class StockView : IExposable
{
    internal int Id;
    internal List<string> Pins = [];
    internal StockSection Section;
    internal StockOrder Order;
    internal bool Compact;
    internal bool Favorites;
    internal readonly StockLocation[] Tabs = new StockLocation[7];
    public void ExposeData()
    {
        Scribe_Values.Look(ref Id, "storage");
        Scribe_Collections.Look(ref Pins, "pins", LookMode.Value);
        Pins ??= [];
    }
}

internal struct StockLocation
{
    internal float Offset;
    internal int Columns, Pitch;
    internal ThingCategoryDef Family;
    internal ThingDef Selection;
}
