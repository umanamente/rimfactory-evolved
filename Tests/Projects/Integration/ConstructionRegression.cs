using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using ProjectRimFactory.Storage;
using ProjectRimFactory.Wagons;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private void ConstructionRegression()
    {
        void Order(string method, bool postfix, params string[] expected)
        {
            var original = AccessTools.Method(typeof(Frame), method);
            var info = Harmony.GetPatchInfo(original);
            var patches = (postfix ? info.Postfixes : info.Prefixes).ToArray();
            var owned = patches.Where(p => p.PatchMethod.DeclaringType?.Assembly.GetName().Name == "ProjectRimFactory").ToArray();
            Check(owned.All(p => p.priority == Priority.Normal) &&
                owned.Select(p => p.PatchMethod.DeclaringType.Name).SequenceEqual(expected),
                $"Registration: {method} {(postfix ? "postfix" : "prefix")}");
            // Harmony's own sorter accounts for priority, registration index, and before/after constraints.
            var sorter = AccessTools.Method(AccessTools.TypeByName("HarmonyLib.PatchFunctions"), "GetSortedPatchMethods");
            var sorted = (IEnumerable<MethodInfo>)sorter.Invoke(null, [original, patches, false]);
            Check(sorted.Where(p => p.DeclaringType?.Assembly.GetName().Name == "ProjectRimFactory")
                .Select(p => p.DeclaringType.Name).SequenceEqual(expected), $"Execution: {method} {(postfix ? "postfix" : "prefix")}");
        }
        Order(nameof(Frame.CompleteConstruction), false, "FinishUpgrade", "StorageConstruction", "ConstructionTransition");
        Order(nameof(Frame.FailConstruction), false, "RetryQuote", "ConstructionTransition", "SplitterRetrySelection");
        Order(nameof(Frame.FailConstruction), true, "RetryQuote", "ConstructionTransition", "SplitterRetrySelection");

        var worker = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
        GenSpawn.Spawn(worker, At(-10, -10), map);
        Frame FrameFor(string name, IntVec3 cell)
        {
            var def = ThingDef.Named(name);
            var frame = (Frame)ThingMaker.MakeThing(def.frameDef, def.MadeFromStuff ? ThingDefOf.Steel : null);
            frame.SetFactionDirect(Faction.OfPlayer);
            return (Frame)GenSpawn.Spawn(frame, cell, map, Rot4.North);
        }
        static object Field(object target, string name) => AccessTools.Field(target.GetType(), name).GetValue(target);
        static void Set(object target, string name, object value) => AccessTools.Field(target.GetType(), name).SetValue(target, value);
        var wagon = (Wagon)Place("RFE_WagonPlatform", At(-8, 0));
        Find.ResearchManager.FinishProject(DefDatabase<ResearchProjectDef>.GetNamed("RFE_WagonUpgrades"), false);
        var installed = (IList)Field(wagon, "Installed");
        var moduleType = installed.GetType().GetGenericArguments()[0];
        foreach (var name in new[] { "Engine", "Engine", "Engine", "Steering", "Steering", "Steering", "Jacks", "Jacks" })
            installed.Add(Enum.Parse(moduleType, name));
        Frame Service(IntVec3 cell, int rank)
        {
            var frame = FrameFor("RFE_WagonService", cell);
            var upgrade = AccessTools.Field(frame.GetType(), "Upgrade");
            upgrade.SetValue(frame, Enum.Parse(upgrade.FieldType, "Hold"));
            Set(frame, "Target", wagon);
            Set(frame, "Rank", rank);
            return frame;
        }
        var missing = Service(At(-4, 0), 3);
        Check(missing.BuildDef.tradeability == Tradeability.None && !missing.BuildDef.Minifiable,
            "Wagon service is not tradable or minifiable");
        var ideology = new Ideo();
        Check(!missing.BuildDef.canGenerateDefaultDesignator && ideology.MembersCanBuild(missing),
            "Hidden service frame is available to builders of any ideology");
        missing.CompleteConstruction(worker);
        Check(!missing.Destroyed && installed.Count == 8, "Incomplete wagon service retains order");
        foreach (var cost in missing.TotalMaterialCost())
        {
            int left = cost.count;
            while (left > 0)
            {
                var thing = ThingMaker.MakeThing(cost.thingDef);
                thing.stackCount = Math.Min(left, cost.thingDef.stackLimit);
                left -= thing.stackCount;
                Check(missing.resourceContainer.TryAdd(thing), "Added service material");
            }
        }
        missing.CompleteConstruction(worker);
        Check(missing.Destroyed && installed.Count == 9, "Service installs a ninth upgrade");
        var canInstall = AccessTools.Method(typeof(Wagon), "CanInstall");
        Check(!(bool)canInstall.Invoke(wagon, [Enum.Parse(moduleType, "Engine")]),
            "An individual module still respects its maximum level");
        var retry = Service(At(-4, 4), 7);
        var upgradeValue = Field(retry, "Upgrade");
        retry.FailConstruction(worker);
        var plan = At(-4, 4).GetThingList(map).OfType<WagonBlueprint>().Single();
        Check(ReferenceEquals(Field(plan, "Target"), wagon) && (int)Field(plan, "Rank") == 7 &&
            Equals(Field(plan, "Upgrade"), upgradeValue), "Retry preserves wagon quote and target");
        Check(ideology.MembersCanBuild(plan), "Hidden service blueprint remains available after a failed build");
        var cancelled = Service(At(-4, -4), 8);
        Set(cancelled, "Target", null);
        cancelled.CompleteConstruction(worker);
        Check(cancelled.Destroyed && installed.Count == 9, "Missing service target cancels without upgrade");

        void Storage(string name, int x, ThingDef allowed)
        {
            var cell = At(x, 0);
            var frame = FrameFor(name, cell);
            bool designator = frame.BuildDef.canGenerateDefaultDesignator;
            try
            {
                frame.BuildDef.canGenerateDefaultDesignator = false;
                Check(!ideology.MembersCanBuild(frame), "Unrelated hidden construction retains ideology restrictions");
            }
            finally { frame.BuildDef.canGenerateDefaultDesignator = designator; }
            // A frame created directly by the test has not passed through Blueprint_Storage.
            frame.storageSettings = new StorageSettings();
            frame.storageSettings.CopyFrom(frame.BuildDef.building.defaultStorageSettings);
            var settings = frame.GetStoreSettings();
            settings.filter.SetDisallowAll();
            settings.filter.SetAllow(allowed, true);
            Find.Selector.ClearSelection();
            Find.Selector.Select(frame, false, false);
            var inspect = (MainTabWindow_Inspect)MainButtonDefOf.Inspect.TabWindow;
            inspect.OpenTabType = typeof(ITab_Storage);
            frame.CompleteConstruction(worker);
            var building = cell.GetThingList(map).OfType<Building>().Single(b => b.def.defName == name);
            var actual = ((IStoreSettingsParent)building).GetStoreSettings().filter;
            Check(actual.Allows(allowed) && !actual.Allows(allowed == ThingDefOf.Steel ? ThingDefOf.WoodLog : ThingDefOf.Steel),
                "Storage filter survives construction");
            Check(Find.Selector.IsSelected(building) && inspect.OpenTabType == typeof(ITab_Storage),
                "Storage construction preserves selection and the open storage tab");
            Find.Selector.ClearSelection();
            inspect.OpenTabType = null;
        }
        Storage("PRF_ColdStorageUnit_I", 0, ThingDefOf.Steel);
        Storage("PRF_WoodCrate_I", 5, ThingDefOf.WoodLog);

        void Splitter(int x, bool selected)
        {
            var cell = At(x, 5);
            var frame = FrameFor("PRF_Conveyor_Splitter_I", cell);
            var comp = frame.AllComps.Single(c => c.GetType().Name == "CompSplitterConstruction");
            var target = AccessTools.Property(comp.GetType(), "Target").GetValue(comp);
            AccessTools.Method(target.GetType(), "AddOutgoingLink").Invoke(target, [Rot4.East]);
            Find.Selector.ClearSelection();
            if (selected) Find.Selector.Select(frame, false, false);
            frame.FailConstruction(worker);
            var blueprint = cell.GetThingList(map).OfType<Blueprint_Build>().Single();
            var next = blueprint.AllComps.Single(c => c.GetType() == comp.GetType());
            var links = (IDictionary)Field(next, "Outputs");
            Check(ReferenceEquals(Field(target, "Owner"), blueprint) && links.Contains(Rot4.East) &&
                Find.Selector.IsSelected(blueprint) == selected, "Failed splitter retains outputs and selection state");
            Find.Selector.ClearSelection();
        }
        Splitter(0, true);
        Splitter(4, false);
        NetworkRefuelingRegression(wagon, worker);
    }

    private void NetworkRefuelingRegression(Wagon platform, Pawn worker)
    {
        var courier = (Wagon)Place("RFE_WagonCourier", At(-12, 10));
        var caravan = (Wagon)Place("RFE_WagonCaravan", At(-6, 10));
        var tank = courier.GetComp<CompRefuelable>();
        var installedField = AccessTools.Field(typeof(Wagon), "Installed");
        var installed = (IList)installedField.GetValue(courier);
        var module = Enum.Parse(installed.GetType().GetGenericArguments()[0], "NetworkRefuel");
        var canInstall = AccessTools.Method(typeof(Wagon), "CanInstall");
        bool CanInstall(Wagon w) => (bool)canInstall.Invoke(w, [module]);
        Check(!CanInstall(platform) && CanInstall(courier) && CanInstall(caravan),
            "Network refueling is a single upgrade for the courier and caravan");

        var links = (IList)AccessTools.Field(typeof(Wagon), "Links").GetValue(courier);
        var queue = (IList)AccessTools.Field(typeof(Wagon), "Queue").GetValue(courier);
        var refuel = AccessTools.Method(typeof(Wagon), "RefuelFromNetwork");
        void Refuel() => refuel.Invoke(courier, [Find.TickManager.TicksGame]);
        void Flag(string name, bool value) => AccessTools.Field(typeof(Wagon), name).SetValue(courier, value);
        AccessTools.Field(typeof(Wagon), "LastPark").SetValue(courier, Find.TickManager.TicksGame - 500);
        Flag("Enabled", false);
        var first = (Building_MassStorageUnit)Place("PRF_DigitalStorageUnit_I", At(9, 10));
        var second = (Building_MassStorageUnit)Place("PRF_DigitalStorageUnit_I", At(15, 10));
        var firstLink = new SupplyLink { Store = first, Reserve = 10 };
        var secondLink = new SupplyLink { Store = second, Reserve = 8 };
        links.Add(firstLink); links.Add(secondLink);
        var fuelDef = ThingDefOf.Chemfuel;
        Thing Stock(Building_MassStorageUnit storage, int count)
        {
            storage.GetStoreSettings().filter.SetAllow(fuelDef, true);
            var item = ThingMaker.MakeThing(fuelDef);
            item.stackCount = count;
            item.Position = storage.Position;
            storage.HandleNewItem(item);
            Check(storage.StoredItems.Contains(item) && item.Spawned, "Fuel loaded into digital storage");
            return item;
        }
        int Count(Building_MassStorageUnit storage) =>
            storage.StoredItems.Where(t => t.Spawned && t.def == fuelDef).Sum(t => t.stackCount);
        float multiplier = tank.Props.FuelMultiplierCurrentDifficulty;
        int required = (int)Math.Floor(tank.TargetFuelLevel / multiplier);
        Check(required > 2, "Fuel fixture has a nontrivial tank");
        var firstFuel = Stock(first, firstLink.Reserve + required - 2);
        Stock(second, secondLink.Reserve + 10);
        int firstBefore = Count(first), secondBefore = Count(second);
        Refuel();
        Check(tank.Fuel == 0 && Count(first) == firstBefore && Count(second) == secondBefore,
            "A wagon without the upgrade does not consume remote fuel");

        queue.Add(module);
        var fleet = AccessTools.Property(typeof(Wagon), "Fleet").GetValue(courier);
        AccessTools.Method(fleet.GetType(), "Service").Invoke(fleet, [courier]);
        var frame = map.listerThings.ThingsOfDef(ThingDef.Named("RFE_WagonService").frameDef).OfType<Frame>()
            .Single(f => ReferenceEquals(AccessTools.Field(f.GetType(), "Target").GetValue(f), courier));
        foreach (var cost in frame.TotalMaterialCost())
        {
            for (int left = cost.count; left > 0;)
            {
                var item = ThingMaker.MakeThing(cost.thingDef);
                item.stackCount = Math.Min(left, cost.thingDef.stackLimit);
                left -= item.stackCount;
                Check(frame.resourceContainer.TryAdd(item), "Added network refueling upgrade material");
            }
        }
        frame.CompleteConstruction(worker);
        Check(frame.Destroyed && installed.Contains(module) && queue.Count == 0 && !CanInstall(courier),
            "Network refueling is installed through the ordinary upgrade construction");

        Flag("Wireless", false);
        Refuel();
        Check(tank.Fuel == 0, "Disabling wireless delivery prevents refueling");
        Flag("Wireless", true);
        tank.allowAutoRefuel = false;
        Refuel();
        Check(tank.Fuel == 0, "Vanilla automatic refueling switch is respected");
        tank.allowAutoRefuel = true;
        firstLink.Enabled = false; secondLink.Enabled = false;
        Refuel();
        Check(tank.Fuel == 0, "Disabled links cannot refuel");
        firstLink.Enabled = true;
        first.GetComp<CompPowerTrader>().PowerOn = false;
        Refuel();
        Check(tank.Fuel == 0, "Unpowered storage cannot refuel");
        first.GetComp<CompPowerTrader>().PowerOn = true;
        var directionField = AccessTools.Field(typeof(SupplyLink), "Direction");
        directionField.SetValue(firstLink, Enum.Parse(directionField.FieldType, "Send"));
        Refuel();
        Check(tank.Fuel == 0, "Send-only connections cannot refuel");
        directionField.SetValue(firstLink, Enum.Parse(directionField.FieldType, "Receive"));
        firstFuel.SetForbidden(true, false);
        Refuel();
        Check(tank.Fuel == 0, "Forbidden fuel is not consumed");
        firstFuel.SetForbidden(false, false);
        var job = JobMaker.MakeJob(JobDefOf.HaulToCell, firstFuel, worker.Position);
        Check(map.reservationManager.Reserve(worker, job, firstFuel), "Fuel reserved by a pawn");
        Refuel();
        Check(tank.Fuel == 0, "Reserved fuel is protected");
        map.reservationManager.Release(firstFuel, worker, job);
        // The fixture's only colonist is no longer needed. Remove him before
        // advancing the simulation so vanilla hauling/refuel jobs cannot claim the test stock.
        worker.DeSpawn();
        var source = (IEnumerable)AccessTools.Method(typeof(Wagon), "SourceItems").Invoke(courier, [firstLink, fuelDef]);
        Check(source.Cast<Thing>().Contains(firstFuel) && !firstFuel.IsForbidden(Faction.OfPlayer),
            "The released fuel is available again");

        secondLink.Enabled = true;
        Advance(61);
        Report($"Refuel state: fuel={tank.Fuel}/{required * multiplier}, first={Count(first)}/{firstLink.Reserve}, second={Count(second)}/{secondBefore - 2}, power={first.Powered}/{second.Powered}");
        Check(Math.Abs(tank.Fuel - required * multiplier) < .001f &&
            Count(first) == firstLink.Reserve && Count(second) == secondBefore - 2,
            "Parked empty wagon automatically refuels in link order, respecting each reserve");
        int after = Count(second);
        Refuel();
        Check(Count(second) == after, "A full tank consumes no additional fuel");
        tank.ConsumeFuel(multiplier / 2);
        Refuel();
        Check(Count(second) == after, "A fractional deficit does not waste a whole fuel item");

        tank.ConsumeFuel(tank.Fuel);
        secondLink.Enabled = false;
        Refuel();
        Check(tank.Fuel == 0 && Count(first) == 10, "The reserve is retained even when the tank is empty");
        firstLink.Reserve = 0;
        AccessTools.Field(typeof(Wagon), "Destination").SetValue(courier, At(-10, 12));
        Refuel();
        Check(Math.Abs(tank.Fuel - 10 * multiplier) < .001f && Count(first) == 0 &&
            !first.StoredItems.Contains(firstFuel),
            "A pending move can refuel, and a fully consumed stack leaves storage");
        AccessTools.Field(typeof(Wagon), "Destination").SetValue(courier, IntVec3.Invalid);

        // Two wagons with an empty tank share one small fuel supply. The combined
        // delivery must never exceed the stock above the reserve.
        AccessTools.Method(typeof(Wagon), "Install").Invoke(caravan, [module]);
        AccessTools.Field(typeof(Wagon), "LastPark").SetValue(caravan, Find.TickManager.TicksGame - 500);
        AccessTools.Field(typeof(Wagon), "Enabled").SetValue(caravan, false);
        var caravanLinks = (IList)AccessTools.Field(typeof(Wagon), "Links").GetValue(caravan);
        firstLink.Reserve = 2;
        caravanLinks.Add(new SupplyLink { Store = first, Reserve = 2 });
        Stock(first, 7);
        tank.ConsumeFuel(tank.Fuel);
        var caravanTank = caravan.GetComp<CompRefuelable>();
        Advance(61);
        Check(Math.Abs(tank.Fuel + caravanTank.Fuel - 5 * multiplier) < .001f && Count(first) == 2,
            "Two network wagons consuming from one store preserve the shared reserve and fuel balance");
        DepartureRegression();
    }

    // Two partial stacks of one material in one cell must leave with the wagon, each as it was.
    private void DepartureRegression()
    {
        var goal = At(-2, -14);
        foreach (var cell in CellRect.FromLimits(At(-18, -18), At(4, -10)))
            foreach (var thing in cell.GetThingList(map).ToArray())
                if (thing.def.destroyable) thing.Destroy();
        var wagon = (Wagon)Place("RFE_WagonPlatform", At(-12, -14));
        AccessTools.Field(typeof(Wagon), "Enabled").SetValue(wagon, false);
        AccessTools.Field(typeof(Wagon), "LastPark").SetValue(wagon, Find.TickManager.TicksGame - 500);
        // A wagon with more stacks than its capacity stays where it is, and seven stacks need the full hold.
        var parts = (IList)AccessTools.Field(typeof(Wagon), "Installed").GetValue(wagon);
        for (int i = 0; i < 3; i++) parts.Add(Enum.Parse(parts.GetType().GetGenericArguments()[0], "Hold"));
        wagon.GetComp<CompRefuelable>().Refuel(20f);
        var marble = ThingDef.Named("BlocksMarble");
        wagon.GetStoreSettings().filter.SetAllow(marble, true);
        wagon.GetStoreSettings().filter.SetAllow(ThingDefOf.Steel, true);
        var cargo = new List<Thing>();
        void Load(ThingDef def, int count, IntVec3 cell)
        {
            var item = ThingMaker.MakeThing(def);
            item.stackCount = count;
            GenSpawn.Spawn(item, cell, map);
            cargo.Add(item);
        }
        foreach (var cell in wagon.AllSlotCellsList().Take(3))
        {
            Load(marble, 40, cell);
            Load(marble, 25, cell);
        }
        Load(ThingDefOf.Steel, 30, wagon.AllSlotCellsList().Last());
        var counts = cargo.Select(t => t.stackCount).ToArray();
        void Whole(string moment) => Check(cargo.All(t => !t.Destroyed) &&
            cargo.Select(t => t.stackCount).SequenceEqual(counts), $"Wagon cargo keeps its stacks {moment}");
        Whole("before departure");
        var fleet = AccessTools.Property(typeof(Wagon), "Fleet").GetValue(wagon);
        AccessTools.Method(fleet.GetType(), "Order").Invoke(fleet, [wagon, goal]);
        // The way is found on a worker thread.
        for (int i = 0; i < 2000 && wagon.Spawned; i++) { Advance(1); System.Threading.Thread.Sleep(1); }
        Check(!wagon.Spawned && wagon.ParentHolder != null,
            $"Loaded wagon departs {AccessTools.Field(typeof(Wagon), "Status").GetValue(wagon)}");
        Whole("at departure");
        Check(cargo.All(t => ReferenceEquals(t.holdingOwner, wagon.holdingOwner)), "The whole cargo travels with the wagon");
        for (int i = 0; i < 4000 && !wagon.Spawned; i++) Advance(1);
        Check(wagon.Spawned && wagon.Position.InHorDistOf(goal, 3), "Loaded wagon arrives");
        Whole("on arrival");
        Check(cargo.All(t => t.Spawned && wagon.OccupiedRect().Contains(t.Position)), "The cargo lies on the parked wagon");
    }
}
