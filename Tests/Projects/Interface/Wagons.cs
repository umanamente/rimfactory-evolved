using System;
using HarmonyLib;
using ProjectRimFactory.Storage;
using ProjectRimFactory.Wagons;
using RimWorld;
using UnityEngine;
using Verse;
using static RimFactory.MachineTests.Events;

namespace RimFactory.MachineTests;

public sealed partial class InterfaceProbe
{
    private static string W(string key, params NamedArgument[] values) => ("RFE_Wagon" + key).Translate(values);

    private Wagon Wagon(string kind, int x, int z, float charge, float fuel, params (Module Module, int Level)[] upgrades)
    {
        var wagon = Place<Wagon>("RFE_Wagon" + kind, x, z);
        foreach (var (module, level) in upgrades)
            for (int i = 0; i < level; i++) wagon.Installed.Add(module);
        wagon.Charge = charge;
        wagon.Tank.Refuel(fuel);
        wagon.LastPark = Tick - 1000;
        return wagon;
    }

    // Every view of the wagon window. The controls are clicked by their texts.
    private IEnumerable<int> Wagons()
    {
        foreach (var project in new[] { WagonDefs.RFE_WagonUpgrades, ProjectRimFactory.Wagons.Wagon.DroneResearch(1), ProjectRimFactory.Wagons.Wagon.DroneResearch(2) })
            Find.ResearchManager.FinishProject(project, doCompletionDialog: false);
        var names = new[] { "Central storage", "Industrial storage", "Reserve storage" };
        for (int i = 0; i < 3; i++) stores[i].RenamableLabel = names[i];
        for (int x = 9; x <= 26; x++) Place<Building>("PowerConduit", x, -9);
        var traveller = Wagon("Courier", 12, -14, 11, 20, (Module.Engine, 2), (Module.Hold, 1), (Module.Steering, 1));
        var courier = Wagon("Courier", 15, -5, 14, 20, (Module.Engine, 1), (Module.Hold, 1), (Module.Receiver, 1));
        var caravan = Wagon("Caravan", 19, -5, 18, 17, (Module.Hold, 2), (Module.Engine, 3), (Module.Steering, 3), (Module.Tank, 2),
            (Module.Controller, 2), (Module.PowerLink, 1), (Module.DroneBay, 2), (Module.Clearing, 1));
        var empty = Wagon("Caravan", 23, -16, 0, 0, (Module.Hold, 2), (Module.Jacks, 1));
        var platform = Wagon("Platform", 24, -5, 0, 16, (Module.Hold, 1), (Module.Tyres, 1));
        var all = new[] { traveller, courier, caravan, empty, platform };
        foreach (var w in new[] { courier, caravan })
        {
            w.Pins.Add(new StockPin { Material = ThingDefOf.Steel, Minimum = 20, Maximum = 75 });
            w.Pins.Add(new StockPin { Material = ThingDefOf.ComponentIndustrial, Minimum = 4, Maximum = 12 });
            w.Links.Add(new SupplyLink { Store = stores[0], Reserve = 40 });
            w.Links.Add(new SupplyLink { Store = stores[1], Reserve = 5 });
        }
        caravan.Links.Add(new SupplyLink { Store = Map.listerBuildings.AllBuildingsColonistOfClass<Building_ColdStorage>().First() });
        var bed = courier.AllSlotCellsList();
        foreach (var (def, cell) in new[] { (ThingDefOf.Steel, 0), (ThingDefOf.ComponentIndustrial, 1), (ThingDefOf.WoodLog, 2) })
        {
            var cargo = ThingMaker.MakeThing(def);
            cargo.stackCount = def == ThingDefOf.ComponentIndustrial ? 4 : 60;
            GenSpawn.Spawn(cargo, bed[cell % bed.Count], Map);
        }
        for (int i = 0; i < 4; i++)
            GenConstruct.PlaceBlueprintForBuild(ThingDefOf.Wall, P(12 + i, -1), Map, Rot4.North, Faction.OfPlayer, ThingDefOf.WoodLog);
        traveller.Fleet.Order(traveller, P(12, 2));
        for (int i = 0; i < 300 && traveller.Spawned; i++)
        {
            Map.powerNetManager.UpdatePowerNetsAndConnections_First();
            Find.TickManager.DoSingleTick();
            Thread.Sleep(2);
        }
        for (int i = 0; i < 130; i++)
        {
            Map.powerNetManager.UpdatePowerNetsAndConnections_First();
            Find.TickManager.DoSingleTick();
        }
        foreach (var (def, count) in new[] { ("Steel", 31200), ("Silver", 64500), ("ComponentIndustrial", 52), ("Plasteel", 480), ("ComponentSpacer", 4), ("Gold", 310), ("WoodLog", 1460) })
            Map.resourceCounter.AllCountedAmounts[ThingDef.Named(def)] = count;

        Messages.Clear();
        CameraJumper.TryJump(courier);
        Find.CameraDriver.SetRootPosAndSize(P(17, -7).ToVector3Shifted(), 13);
        // The conduit ends at x = 26, and the first battery reaches six cells.
        var distant = Wagon("Courier", 35, -7, 5, 20);
        var lost = Wagon("Courier", 40, -12, 5, 20);
        yield return 8;
        // A parked wagon lights its conduit when it arrives and while it is selected.
        bool resting = courier.Glow.Shown;
        int parked = courier.LastPark;
        courier.LastPark = Tick;
        yield return 8;
        bool arrived = courier.Glow.Shown;
        courier.LastPark = parked;
        yield return 8;
        bool after = courier.Glow.Shown;
        Select(courier);
        yield return 8;
        Check("wagon-calm-light", !resting && arrived && !after && courier.Glow.Shown && courier.Charging, $"{resting}, {arrived}, {after}, {courier.Glow.Shown}");
        Check("wagon-short-wire", distant.Glow.TooShort && !distant.Charging && !lost.Glow.TooShort && !courier.Glow.TooShort && courier.Charging,
            $"{distant.Glow.TooShort}, {lost.Glow.TooShort}, {courier.Glow.TooShort}");
        Shot("wagon-glow", new Rect(0, 0, UI.screenWidth, UI.screenHeight));
        yield return 5;
        distant.Destroy();
        lost.Destroy();
        yield return 8;
        // The button in the bottom bar, for a player who does not see a wagon.
        Rect Bar()
        {
            var buttons = DefDatabase<MainButtonDef>.AllDefs.Where(b => b.Worker.Visible).OrderBy(b => b.order).ToList();
            int whole = (int)(UI.screenWidth / buttons.Sum(b => b.minimized ? .5f : 1f)), x = 0;
            foreach (var b in buttons.TakeWhile(b => b != WagonDefs.RFE_Wagons)) x += b.minimized ? whole / 2 : whole;
            return new Rect(x, UI.screenHeight - 35, whole / 2, 35);
        }
        var bar = Bar();
        Shot("wagon-button", new Rect(bar.x - 260, bar.y - 60, UI.screenWidth - bar.x + 260, 95));
        yield return 5;
        var barClock = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 10000; i++) _ = WagonDefs.RFE_Wagons.Worker.Visible;
        double each = barClock.Elapsed.TotalMilliseconds / 10;
        Places.Clear();
        Click(bar.center);
        yield return 10;
        bool listed = all.All(w => Places.ContainsKey(w.State.Text));
        Click(bar.center);
        yield return 10;
        Check("wagon-button", listed && Find.WindowStack.WindowOfType<WagonWindow>() == null && WagonDefs.RFE_Wagons.hotKey == WagonDefs.RFE_WagonsKey,
            $"{bar}, list {listed}, one look {each:F2} us");
        Events.Cursor = new Vector2(20, 160);
        Places.Clear();
        var open = courier.GetGizmos().OfType<Command_Action>().Single(c => c.defaultLabel == W("Open"));
        open.action();
        yield return 10;
        var window = Find.WindowStack.WindowOfType<WagonWindow>();
        var area = window.windowRect;
        bool Shown(string text) => Places.TryGetValue(text, out var r) && area.Contains(r.center);
        Check("wagon-window", OnScreen(area) && Shown(W("ModuleEngine")) && all.All(w => Shown(w.Title)) && !traveller.Spawned,
            $"{area}, {string.Join(", ", all.Select(w => w.Title + ": " + w.State.Text))}");
        Shot("wagon-upgrades", area);
        yield return 5;

        IEnumerable<int> Press(string text)
        {
            if (Places.TryGetValue(text, out var place)) Click(place.center);
            else result.Failures.Add("wagon window has no " + text);
            // The mouse leaves the window, so that no control looks chosen.
            yield return 2;
            Events.Cursor = new Vector2(20, 160);
            Places.Clear();
            yield return 6;
        }

        foreach (int i in Press(W("Upgrade"))) yield return i;
        foreach (int i in Press(W("ModuleHold"))) yield return i;
        foreach (int i in Press(W("Upgrade"))) yield return i;
        Check("wagon-queue", courier.Queue.SequenceEqual([Module.Engine, Module.Hold]) && Shown(W("QueueTitle")), string.Join(", ", courier.Queue));
        Shot("wagon-queue", area);
        yield return 5;

        foreach (int i in Press(W("SettingsTab"))) yield return i;
        foreach (int i in Press(W("Materials"))) yield return i;
        Check("wagon-supplies", Shown(W("RefillBelow")) && courier.Targets.ContainsKey(ThingDefOf.WoodLog), string.Join(", ", courier.Targets.Select(t => t.Key + " " + t.Value)));
        Shot("wagon-supplies", area);
        yield return 5;
        foreach (int i in Press(W("AddMaterial"))) yield return i;
        Check("wagon-picker", Shown(W("Search")), W("Search"));
        Shot("wagon-picker", area);
        yield return 5;

        // The words of the tab are also on the button that leads back.
        foreach (int i in Press(caravan.Title)) yield return i;
        foreach (int i in Press(W("SettingsTab"))) yield return i;
        Check("wagon-settings", Shown(W("DriveSites")) && Shown(W("CutTrees")) && Shown(W("More")), W("DriveSites"));
        Shot("wagon-settings", area);
        yield return 5;
        foreach (int i in Press(W("DriveSites"))) yield return i;
        Check("wagon-automatic", caravan.Drive, $"{caravan.Drive}");
        foreach (int i in Press(W("Storages"))) yield return i;
        Check("wagon-links", caravan.Links.Count == 3 && Shown(W("LeaveInStorage")), $"{caravan.Links.Count} links");
        Shot("wagon-links", area);
        yield return 5;
        foreach (int i in Press(W("SettingsTab"))) yield return i;
        foreach (int i in Press(W("More"))) yield return i;
        Check("wagon-more", Shown(W("HaulPriority")), W("HaulPriority"));
        Shot("wagon-more", area);
        yield return 5;
        foreach (int i in Press(W("Upgrades"))) yield return i;
        foreach (int i in Press(W("ModuleDroneBay"))) yield return i;
        Shot("wagon-research", area);
        yield return 5;
        // The gauge of the battery has the same name as the upgrade, so the card is not clicked by its text.
        AccessTools.Field(typeof(WagonWindow), "module").SetValue(window, Module.Battery);
        yield return 5;
        Shot("wagon-battery", area);
        yield return 5;
        foreach (int i in Press(platform.Title)) yield return i;
        foreach (int i in Press(W("ModuleTyres"))) yield return i;
        Shot("wagon-platform", area);
        yield return 5;
        foreach (int i in Press(W("Fleet"))) yield return i;
        yield return 60;
        Check("wagon-fleet", all.All(w => Shown(w.State.Text)), string.Join(", ", all.Select(w => w.State.Text)));
        Shot("wagon-fleet", area);
        yield return 5;

        // The map may not cost a visible part of a frame.
        using (var map = new WagonMap())
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            double worst = 0, first = 0;
            int frames = 0;
            bool partial = false;
            for (; frames < 400; frames++)
            {
                double start = clock.Elapsed.TotalMilliseconds;
                map.Update(Map);
                double spent = clock.Elapsed.TotalMilliseconds - start;
                first += spent;
                worst = Math.Max(worst, spent);
                if (map.Complete) break;
                partial |= map.Picture != null;
            }
            double later = clock.Elapsed.TotalMilliseconds, peak = 0;
            for (int i = 0; i < 1000; i++)
            {
                double start = clock.Elapsed.TotalMilliseconds;
                map.Update(Map);
                peak = Math.Max(peak, clock.Elapsed.TotalMilliseconds - start);
            }
            later = (clock.Elapsed.TotalMilliseconds - later) / 1000;
            Check("wagon-map", map.Complete && map.Picture != null && !partial && later < .5 && caravan.Fleet.Picture.Complete, $"{Map.Size}: first picture {first:F1} ms in {frames + 1} frames, worst {worst:F2} ms; later {later:F3} ms a frame, worst {peak:F2} ms");
        }
        // A wagon with too little energy keeps the order, says why it waits, and leaves when the battery has enough.
        foreach (int i in Press(caravan.Title)) yield return i;
        foreach (int i in Press(W("Upgrades"))) yield return i;
        caravan.Tank.ConsumeFuel(caravan.Tank.Fuel);
        // The way north leaves the conduit at once, and the storages give nothing, so it has to charge first.
        foreach (var link in caravan.Links) link.Power = false;
        caravan.Fleet.Order(caravan, P(19, 6));
        void Run(Func<bool> done)
        {
            for (int i = 0; i < 400 && !done(); i++)
            {
                Map.powerNetManager.UpdatePowerNetsAndConnections_First();
                Find.TickManager.DoSingleTick();
                Thread.Sleep(2);
            }
        }
        Run(() =>
        {
            if (caravan.TripCost > 0 || !caravan.Spawned) return true;
            caravan.Charge = .1f;
            return false;
        });
        Places.Clear();
        yield return 8;
        Check("wagon-waits", caravan.WaitsForEnergy && caravan.Explanation != null && Shown(caravan.State.Text),
            $"{caravan.State.Text}, {caravan.Explanation}, trip {caravan.TripCost:F2}");
        Shot("wagon-waits", area);
        yield return 5;
        caravan.Charge = 10;
        Run(() => !caravan.Spawned);
        Check("wagon-leaves", caravan.Trip != null, $"{caravan.State.Text}, {caravan.Status}");
        window.Close(false);
        for (int i = 0; i < 3; i++) stores[i].RenamableLabel = $"Store {i:D2}";
        foreach (var w in all)
        {
            if (w.Trip is { } trip) trip.Destroy();
            else w.Destroy();
        }
        Places.Clear();
        Find.CameraDriver.SetRootPosAndSize(P(0, 0).ToVector3Shifted(), 17);
        yield return 60;
    }
}
