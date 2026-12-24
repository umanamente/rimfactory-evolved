using HarmonyLib;
using ProjectRimFactory.Common;
using ProjectRimFactory.Drones;
using RimWorld;
using UnityEngine;
using Verse;
using static RimFactory.MachineTests.Events;

namespace RimFactory.MachineTests;

public sealed partial class InterfaceProbe
{
    private static Window Window => Panel("PortWindow");
    private static Dictionary<string,(Rect area,Action click)> Hits =>
        (Dictionary<string,(Rect,Action)>)AccessTools.Field(Window.GetType(), "hits").GetValue(Window);
    private static object Field(string id) => AccessTools.Field(Window.GetType(), id).GetValue(Window);
    private string Store(int i) => "store" + stores[i].thingIDNumber;
    private void Select(Thing t)
    {
        Find.Selector.ClearSelection();
        Buttons.Clear();
        Find.Selector.Select(t, false, false);
    }

    private void Command(string name, int button = 0)
    {
        if (!Buttons.TryGetValue(name, out var gizmo))
            throw new InvalidDataException($"Missing {name}, visible commands: {string.Join(",", Buttons.Keys)}");
        var c = gizmo.Command;
        Check("gizmo-" + name, c.icon != null && c.icon != BaseContent.BadTex && !string.IsNullOrWhiteSpace(c.Label)
            && !string.IsNullOrWhiteSpace(c.defaultDesc) && OnScreen(gizmo.Area), $"{name} {c.Label} {gizmo.Area} {c.defaultDesc}");
        Click(gizmo.Area.center, button);
    }

    private static bool OnScreen(Rect r) => r.width >= 4 && r.height >= 4 && r.xMin >= -1 && r.yMin >= -1 &&
        r.xMax <= UI.screenWidth + 1 && r.yMax <= UI.screenHeight + 1;

    private void Touch(string id)
    {
        if (Window == null || !Hits.TryGetValue(id, out var hit))
            throw new InvalidDataException($"Control {id} missing on {Window?.GetType().Name}");
        var overlap = Hits.Where(p => p.Key != id && p.Value.area.Contains(hit.area.center)).Select(p => p.Key);
        Check("target-" + id, OnScreen(hit.area) && !overlap.Any(), $"{id} {hit.area}, overlaps={string.Join(",",overlap)}");
        Click(hit.area.center);
    }

    private IEnumerable<int> PortControls()
    {
        Select(port);
        yield return 6;
        var button = Buttons["PortCommand"];
        Events.Cursor = button.Area.center;
        Hover = true;
        try
        {
            float end = Time.realtimeSinceStartup + 2f;
            while (Time.realtimeSinceStartup < end && string.IsNullOrEmpty(LastTip)) yield return 1;
            yield return 4;
            Check("tooltip", LastTip?.Contains(button.Command.defaultDesc) == true, LastTip ?? "No port tooltip drawn");
            Shot("tooltip");
            yield return 5;
        }
        finally { Hover = false; }
        Command("PortCommand");
        yield return 6;
        Check("port", Window != null && OnScreen(Window.windowRect), $"Port {Window?.windowRect}");
        Touch("expand");
        yield return 5;
        Touch("min");
        yield return 4;
        Results.Clear();
        Key(KeyCode.None,'1'); Key(KeyCode.Alpha1); Key(KeyCode.None,'2'); Key(KeyCode.Alpha2);
        yield return 4;
        Check("min", Limits.Min == 12 && UnityStubs.Internal.TextFocus.CapturesText && Results.Count == 4 &&
            Results.All(r => r.Used && r.Before == r.After), $"Minimum={Limits.Min}");
        Key(KeyCode.Return,'\n');
        yield return 3;
        Touch("max");
        yield return 4;
        Results.Clear();
        Key(KeyCode.None,'3'); Key(KeyCode.Keypad3); Key(KeyCode.None,'7'); Key(KeyCode.Keypad7);
        yield return 4;
        Check("max", Limits.Max == 37 && Results.Count == 4 && Results.All(r => r.Used && r.Before == r.After),
            $"Maximum={Limits.Max}");
        Shot("limits", Window.windowRect);
        yield return 5;
        Key(KeyCode.Return,'\n');
        yield return 5;
        Results.Clear();
        Key(KeyCode.Alpha2,'2');
        yield return 3;
        Check("speed", !UnityStubs.Internal.TextFocus.CapturesText && Results.Any(r => r.After == TimeSpeed.Fast),
            "Released focus, speed hotkey reached the game");
        Touch("stores");
        yield return 6;
        Check("top", Hits.ContainsKey(Store(0)) && !Hits.ContainsKey(Store(8)), "Initial rows");
        foreach (var w in Find.WindowStack.Windows.Where(w => w.GetType().Name.Contains("Inspect")))
            foreach (string id in new[] { "back", "unlink" })
                if (Hits.TryGetValue(id, out var hit) && hit.area.Overlaps(w.windowRect))
                    result.Warnings.Add($"Inspect pane overlaps {id}: {hit.area} vs {w.windowRect}");
        Wheel(Window.windowRect.center, 20);
        yield return 6;
        Check("scroll", ((Vector2)Field("storeScroll")).y > 0 && Hits.ContainsKey(Store(8)) &&
            !Hits.ContainsKey(Store(0)) && Results.Last().Used, $"Scrolled {Field("storeScroll")}");
        Shot("stores", Window.windowRect);
        yield return 5;
        Touch("search");
        yield return 5;
        Results.Clear();
        Key(KeyCode.Alpha0,'0'); Key(KeyCode.Alpha8,'8');
        yield return 6;
        Check("search", (string)Field("search") == "08" && ((Vector2)Field("storeScroll")).y == 0 &&
            Hits.ContainsKey(Store(8)) && !Hits.ContainsKey(Store(7)) && Results.All(r => r.Used && r.Before == r.After),
            $"Filtered {Field("search")}");
        Shot("filter", Window.windowRect);
        yield return 5;
        Touch(Store(8));
        yield return 5;
        Check("link", port.BoundStorageUnit == stores[8] && !UnityStubs.Internal.TextFocus.CapturesText, "Linked Store 08");
        Touch("stores");
        yield return 4;
        if (Window.windowRect.Contains(stores[0].DrawPos.MapToUIPosition()))
        {
            Find.CameraDriver.SetRootPosAndSize(P(-16,0).ToVector3Shifted(), 13);
            yield return 12;
        }
        var position = stores[0].DrawPos.MapToUIPosition();
        if (Window.windowRect.Contains(position)) throw new InvalidDataException("Map target obscured by panel.");
        Shot("map-pick");
        yield return 5;
        Click(position);
        yield return 5;
        Check("pick", port.BoundStorageUnit == stores[0] && Find.Selector.IsSelected(port) &&
            stores[0].StoredItems.Sum(t => t.stackCount) == 23 && !stores[0].StoredItems.Any(t => Find.Selector.IsSelected(t)),
            $"Map pick at {position} selected {port.BoundStorageUnit} without grabbing stored steel");
        // A storage unit that left the map, as on a ship.
        Camera();
        var cell = stores[8].Position;
        port.BoundStorageUnit = stores[8];
        stores[8].DeSpawn();
        // Over a storage unit, the cursor would show a preview in place of the message.
        Events.Cursor = Window.windowRect.position + new Vector2(120, 25);
        yield return 12;
        string far = "RFE_Ports_Far".Translate();
        string line = "RFE_Ports_FarShort".Translate();
        Check("far", port.GetInspectString().Contains(far) && OnScreen(Window.windowRect) && result.Labels.Any(l => l.StartsWith(line + " ")) &&
            !result.Warnings.Any(w => w.StartsWith("Truncated: " + line)), line);
        Shot("far", Window.windowRect);
        yield return 5;
        GenSpawn.Spawn(stores[8], cell, Map);
        port.BoundStorageUnit = stores[0];
        yield return 4;
        Touch("close");
        yield return 4;
        Check("closed", Window == null, "Closed port panel");
    }

    private IEnumerable<int> Output()
    {
        Select(cooker);
        yield return 6;
        Command("OutputCommand");
        yield return 5;
        var comp = cooker.GetComp<CompOutputAdjustable>();
        var from = comp.CurrentCell;
        var cell = GenAdj.CellsAdjacentCardinal(cooker).First(c => c != from && c.x > cooker.Position.x);
        if (Find.WindowStack.Windows.Any(w => w.GetType().Assembly == typeof(CompOutputAdjustable).Assembly &&
            w.windowRect.Contains(cell.ToVector3Shifted().MapToUIPosition())))
        {
            Find.CameraDriver.SetRootPosAndSize(P(0,-7).ToVector3Shifted(), 13);
            yield return 12;
        }
        Shot("output");
        yield return 4;
        Click(cell.ToVector3Shifted().MapToUIPosition());
        yield return 5;
        Check("output", comp.CurrentCell == cell && from != cell, $"From {from} expected {cell}, actual {comp.CurrentCell}");
        Camera();
    }

    private IEnumerable<int> Group()
    {
        Select(cooker);
        yield return 5;
        Command("MachineSettingsCommandGroup", 1);
        yield return 5;
        var menu = Find.WindowStack.Windows.OfType<FloatMenu>().FirstOrDefault();
        Check("context", menu != null, "Group context menu");
        menu?.Close(false);
        yield return 4;
        Command("MachineSettingsCommandGroup");
        yield return 6;
        var group = Panel("MachineGroupWindow");
        Check("group", group != null && OnScreen(group.windowRect), $"Group settings {group?.windowRect}");
        Shot("group", group?.windowRect);
        yield return 4;
        var area = group.windowRect;
        Click(new Vector2(area.x + 90, area.yMax - 97));
        yield return 5;
        var page = AccessTools.Field(group.GetType(), "page").GetValue(group).ToString();
        Check("group-create", page == "Create", "Group settings page=" + page);
        Shot("group-create", group.windowRect);
        yield return 5;
        Key(KeyCode.Escape);
        yield return 4;
        Check("dismiss", Panel("MachineGroupWindow") == null, "Group window dismissed");
    }

    private static int Count(string id) => Map.listerThings.ThingsOfDef(ThingDef.Named(id)).Sum(t => t.stackCount);
    private static void Advance(int ticks)
    {
        for (int i = 0; i < ticks; i++) Find.TickManager.DoSingleTick();
    }

    private IEnumerable<int> Production()
    {
        var recipe = DefDatabase<RecipeDef>.GetNamed("CookMealSimple");
        Bill_Production Add()
        {
            var order = new Bill_Production(recipe) { repeatMode = BillRepeatModeDefOf.RepeatCount, repeatCount = 1 };
            cooker.BillStack.AddBill(order);
            return order;
        }
        var cancelled = Add();
        cooker.BillStack.Delete(cancelled);
        Check("cancel", cooker.BillStack.Bills.Count == 0, "Order added and cancelled");
        var order = Add();
        var rice = ThingMaker.MakeThing(ThingDef.Named("RawRice"));
        rice.stackCount = 10;
        var cell = cooker.IngredientStackCells.First(c => c != cooker.OutputCell() && c.GetEdifice(Map) == null);
        GenSpawn.Spawn(rice, cell, Map);
        rice.SetForbidden(false, false);
        var field = new Zone_Growing(Map.zoneManager) { allowSow = false };
        Map.zoneManager.RegisterZone(field);
        foreach (var p in CellRect.CenteredOn(P(4,7), 3))
            if (p.GetEdifice(Map) == null) field.AddCell(p);
        if (dock.CompRefuelable is { Fuel: < 1 } fuel) fuel.Refuel(1);
        var tree = (Plant)GenSpawn.Spawn(ThingDef.Named("Plant_TreeOak"), P(6,7), Map);
        tree.Growth = .9f;
        Map.designationManager.AddDesignation(new Designation(tree, DesignationDefOf.CutPlant));
        Camera();
        Advance(10);
        yield return 5;
        Shot("work");
        yield return 4;
        Pawn_Drone drone = null;
        int start = Tick;
        // Real-time rendering matters here: on pause the pawn tweener has zero velocity,
        // even if individual simulation ticks move the pawn three tiles away.
        float limit = Time.realtimeSinceStartup + 8;
        flying = true;
        try
        {
            Find.TickManager.CurTimeSpeed = TimeSpeed.Normal;
            while (Tick - start < 400 && drone == null && Time.realtimeSinceStartup < limit)
            {
                yield return 0;
                drone = Map.mapPawns.AllPawnsSpawned.OfType<Pawn_Drone>().FirstOrDefault(p => p.BaseStation == dock &&
                    p.CurJobDef?.defName == "CutPlantDesignated" && p.DrawPos.x - dock.DrawPos.x >= 2.5f);
            }
        }
        finally { flying = false; Find.TickManager.Pause(); }
        yield return 5;
        var pos = (drone?.DrawPos ?? dock.DrawPos).MapToUIPosition();
        Shot("flight",new Rect(pos.x - 25,pos.y - 35,50,60));
        Check("airborne", drone != null && drone.DrawPos.x - dock.DrawPos.x >= 2.5f,
            $"Flight +{Tick - start} dock={dock.DrawPos}, drone={drone?.DrawPos}, screen={pos}");
        yield return 5;
        Advance(3500);
        Check("drone", drone != null && tree.Destroyed, $"Drone={drone?.ThingID} cut={tree.Destroyed}");
        Check("meal", rice.Destroyed && Count("MealSimple") == 1 && order.repeatCount == 0,
            $"Rice consumed={rice.Destroyed} meals={Count("MealSimple")} remaining={order.repeatCount}");
        yield return 5;
        Shot("done");
        yield return 4;
    }

    private IEnumerable<int> ManualOrder()
    {
        var pawn = Map.mapPawns.FreeColonists.First(p => p.CanTakeOrder && p.needs.food != null);
        pawn.Position = P(-9, 5);
        pawn.Notify_Teleported(false);
        pawn.needs.food.CurLevelPercentage = .2f;
        var snack = ThingMaker.MakeThing(ThingDef.Named("MealFine"));
        stores[0].HandleNewItem(snack);
        snack.SetForbidden(false, false);
        yield return 4;
        var options = ProjectRimFactory.Storage.UI.ITab_Items.ChoicesForThing(snack, pawn, snack.LabelShort)
            .Where(o => !o.Disabled).ToList();
        if (options.Count == 0) throw new InvalidOperationException($"No available stock order: spawned={snack.Spawned}");
        var menu = new FloatMenu(options) { vanishIfMouseDistant = false };
        Find.WindowStack.Add(menu);
        menu.windowRect = new Rect(140,110,menu.InitialSize.x, menu.InitialSize.y);
        yield return 6;
        Shot("order", menu.windowRect);
        yield return 5;
        Click(new Vector2(menu.windowRect.center.x,menu.windowRect.y + 15));
        yield return 5;
        Advance(2);
        var job = pawn.CurJob;
        string task = job?.def.defName;
        bool ordered = job?.def == JobDefOf.Ingest && job.playerForced && job.targetA.Thing == snack;
        int start = Tick;
        while (ordered && !snack.Destroyed && Tick - start < 2000) Advance(1);
        Check("order", ordered && snack.Destroyed && stores[0].StoredItems.Sum(t => t.stackCount) == 23,
            $"{options[0].Label} {pawn.ThingID}, job={task}, forced={ordered}, eaten={snack.Destroyed}, ticks={Tick - start}");
    }
}
