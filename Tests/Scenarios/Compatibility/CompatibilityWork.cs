using ProjectRimFactory;
using ProjectRimFactory.Drones;
using ProjectRimFactory.Storage;
using RimWorld;
using Verse;
using static RimFactory.MachineTests.Packages;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private sealed partial class Factory
    {
        private readonly Dictionary<Building_DroneStation, string> duties = [];
        private readonly HashSet<string> seen = [];
        private Thing cold, warm;
        private Building_MassStorageUnitPowered store;

        private void Stations()
        {
            if (Has(Drones))
            {
                Research("PRFCaretakerDrones", "PRFConstructionDrones", "PRFGrowingDrones");
                Station("CaretakerDroneStation", -9, "Cleaning", "Clean");
                Station("ConstructionDroneStation", -4, "Mining", "Mine");
                Station("GrowingDroneStation", 1, "PlantCutting", "CutPlantDesignated");
                Station("WarDroneStation", 6, "Hauling", "HaulToCell");
            }
            else
            {
                Research("PRF_ImprovedDrones");
                Station("PRF_MiniHelperAtomic", 6, "Hauling", "HaulToCell");
                Require(duties.Keys.Single().GetWorkSettings.Keys.Any(k => k.defName == "NuclearWork"),
                    "Rimatomics work type available");
            }
            expected["Gold"] = 8;
            if (probe.loaded) return;
            var stock = new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile, Map.zoneManager);
            Map.zoneManager.RegisterZone(stock);
            stock.settings.filter.SetDisallowAll();
            stock.settings.filter.SetAllow(ThingDefOf.Gold, true);
            stock.settings.Priority = StoragePriority.Critical;
            // The mini station has a three-cell default radius.
            stock.AddCell(GoldTarget);
            Item("Gold", 8, P(6, Has(Atomic) ? 4 : 6));
            if (!Has(Drones)) return;
            Require(FilthMaker.TryMakeFilth(P(-9, 6), Map, ThingDef.Named("Filth_Dirt"), 3), "Dirt created");
            Item("MineableSteel", 1, P(-4, 6));
            Map.designationManager.AddDesignation(new Designation(P(-4, 6), DesignationDefOf.Mine));
            Map.terrainGrid.SetTerrain(P(1, 6), TerrainDefOf.Soil);
            var plant = (Plant)Item("Plant_TreeOak", 1, P(1, 6));
            plant.Growth = 0.9f;
            Map.designationManager.AddDesignation(new Designation(plant, DesignationDefOf.CutPlant));
        }

        private void Station(string id, int x, string duty, string job)
        {
            var station = Building<Building_DroneStation>(id, x, 2);
            if (!probe.loaded)
            {
                foreach (var k in station.GetWorkSettings.Keys.ToArray()) station.GetWorkSettings[k] = k.defName == duty;
                if (station.CompRefuelable.Fuel < 1) station.CompRefuelable.Refuel(1);
            }
            Require(station.GetWorkSettings.Where(kv => kv.Value).Select(kv => kv.Key.defName).SequenceEqual([duty]),
                $"{id} work={duty}");
            var fuel = station.AllComps.OfType<CompRefuelable>().Select(c => $"{c.Fuel}/{c.Props.fuelCapacity}").ToArray();
            Check(fuel.Length == 1, $"{id} fuel components={fuel.Length} ({string.Join(", ", fuel)}), expected 1");
            duties[station] = job;
        }

        private void ObserveDrones()
        {
            foreach (var drone in Map.mapPawns.AllPawnsSpawned.OfType<Pawn_Drone>())
            {
                var key = $"{drone.BaseStation?.ThingID}/{drone.CurJobDef?.defName}";
                if (seen.Add(key)) jobs.Add($"{Tick} {drone.ThingID} {key} {drone.CurJob?.targetA}");
            }
        }

        private IntVec3 GoldTarget => P(8, Has(Atomic) ? 4 : 9);

        private void DroneResults()
        {
            foreach (var pair in duties)
                Check(seen.Contains(pair.Key.ThingID + "/" + pair.Value),
                    $"{pair.Key.ThingID} expected job={pair.Value}, power={pair.Key.GetComp<CompPowerTrader>()?.PowerOn}, fuel={pair.Key.CompRefuelable.Fuel}");
            int gold = GoldTarget.GetThingList(Map).Where(t => t.def == ThingDefOf.Gold).Sum(t => t.stackCount);
            Check(gold == 8, $"Gold delivered to {GoldTarget}: {gold}/8");
            if (!Has(Drones)) return;
            Check(!P(-9, 6).GetThingList(Map).OfType<Filth>().Any(), "Dirt removed");
            Check(P(-4, 6).GetThingList(Map).All(t => t.def.defName != "MineableSteel"), "Steel mined");
            Check(P(1, 6).GetThingList(Map).All(t => t.def.defName != "Plant_TreeOak"), "Oak cut");
        }

        private void Refrigerate()
        {
            // Revived has no such port, so a map that it saved arrives without one. A lost port on a ship map is an error.
            if (probe.loaded && !Has(Odyssey) && P(12, 10).GetThingList(Map).All(t => t.def.defName != "PRF_IOPort_IFridge")) return;
            var port = Building<Building>("PRF_IOPort_IFridge", 12, 10);
            // Exactly one side cools, so a fridge mod and our own cooler never work against each other.
            bool theirs = port.AllComps.Any(c => c.GetType().Namespace == "RimFridge"), ours = port.AllComps.Any(c => c is CompTempControl);
            Check(theirs == Has(Fridge) && ours != theirs, $"Cooler of the port: RimFridge={theirs}, own={ours}");
            Thing Meal(IntVec3 pos) => probe.loaded ? pos.GetThingList(Map).Single(t => t.def.defName == "MealSimple") :
                Item("MealSimple", 1, pos);
            cold = Meal(port.Position);
            warm = Meal(P(17, 10));
            expected["MealSimple"] = 2;
        }

        private void Cooling()
        {
            float a = cold.TryGetComp<CompRottable>().RotProgress;
            float b = warm.TryGetComp<CompRottable>().RotProgress;
            Check(cold.Spawned && cold.Position == P(12, 10) && warm.Spawned && warm.Position == P(17, 10)
                && a < b && b > 0, $"Rot progress refrigerator={a}, room={b}");
        }

        private void Move()
        {
            if (probe.loaded)
            {
                store = Map.listerThings.ThingsOfDef(ThingDef.Named("PRF_DigitalStorageUnit_I"))
                    .OfType<Building_MassStorageUnitPowered>().Single();
                buildings.Add(store);
                buildings.Add(Map.listerThings.ThingsOfDef(ThingDef.Named("GravEngine")).Single());
            }
            else
            {
                foreach (var c in CellRect.CenteredOn(P(-17, 15), 6))
                {
                    if (Map.terrainGrid.CanRemoveTopLayerAt(c)) Map.terrainGrid.RemoveTopLayer(c, false);
                    Map.terrainGrid.SetFoundation(c, TerrainDef.Named("Substructure"));
                }
                store = Building<Building_MassStorageUnitPowered>("PRF_DigitalStorageUnit_I", -13, 15);
                store.PostMapInit();
                var engine = Building<Building_GravEngine>("GravEngine", -17, 15);
                probe.Place("PilotConsole", P(-17, 19));
                engine.ForceSubstructureDirty();
                foreach (var (id, count) in new[] { ("Gold", 8), ("Silver", 13) })
                {
                    var item = ThingMaker.MakeThing(ThingDef.Named(id));
                    item.stackCount = count;
                    store.HandleNewItem(item);
                }
                Cargo();
                var ship = GravshipUtility.GenerateGravship(engine);
                Require(!store.Spawned && ship.Things.Contains(store), "DSU aboard");
                // The ship crushes what stands under it. This place is free of the ports at z=10.
                GravshipPlacementUtility.PlaceGravshipInMap(ship, P(14, 18), Map, out var spawned);
                foreach (var t in spawned.Where(t => t != null && !t.Destroyed)) t.PostSwapMap();
                Current.Game.Gravship = null;
            }
            expected["Gold"] = 8;
            expected["Silver"] = 13;
            Require(store.Spawned && store.Position == P(18, 18), "DSU at landing site " + store.Position);
            Cargo();
        }

        private void Cargo()
        {
            foreach (var (id, amount) in new[] { ("Gold", 8), ("Silver", 13) })
            {
                var def = ThingDef.Named(id);
                var stacks = store.StoredItems.Where(t => t.def == def && t.Spawned && store.HoldsPos(t.Position));
                Check(stacks.Sum(t => t.stackCount) == amount && Count(id) == amount &&
                    store.ItemIsLimit(def, false, amount) && !store.ItemIsLimit(def, false, amount + 1),
                    $"{store.Position} cargo and DSU index {id}={amount}");
            }
        }
    }
}
