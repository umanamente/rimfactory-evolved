using ProjectRimFactory.Drones;
using RimWorld;
using Verse;
using Verse.AI;
using Dock = ProjectRimFactory.Drones.Building_WorkGiverDroneStation;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private sealed partial class RecoveryRun
    {
        private Zone_Growing field, plot;
        private static readonly string[] Models = ["I", "II", "II_sun", "III"];
        private readonly HashSet<int> carried = [];
        private readonly ResourceBalance gold = new();
        private int StoredGold => At(2, 0).GetThingList(Map).Where(t => t.def == ThingDefOf.Gold).Sum(t => t.stackCount);

        private void FieldTest()
        {
            Watch();
            Map.Biome.constantOutdoorTemperature = 21;
            if (resume == null)
            {
                var builder = new Warehouse(test, trace);
                Grid(builder);
                field = new Zone_Growing(Map.zoneManager) { allowSow = false };
                Map.zoneManager.RegisterZone(field);
                foreach (var cell in CellRect.CenteredOn(Map.Center, 30))
                    if (cell.z != Map.Center.z) field.AddCell(cell);
                if (issue is Recovery.Field)
                {
                    for (int n = 0; n < 4; n++)
                    {
                        int x = n * 16 - 24;
                        var dock = Station(builder, Models[n], x);
                        dock.DroneAllowedArea = n == 0 ? null : FieldArea(dock, At(x + 4, 0));
                    }
                }
                else
                {
                    var dock = Station(builder, issue == Recovery.Edge ? "I" : "III", 0);
                    dock.DroneAllowedArea = FieldArea(dock, At(4, 0));
                    if (issue == Recovery.Cargo) PrepareCargo(dock);
                }
                WarmUp(stations.ToArray());
                foreach (var dock in stations)
                    Note($"station {dock.ThingID} area={dock.DroneAllowedArea?.TrueCount} sleeping={ReadMember<bool>(dock, "IsSleeping")}");
            }
            else
            {
                field = Map.zoneManager.AllZones.OfType<Zone_Growing>().Single();
                stations.AddRange(Map.listerThings.AllThings.OfType<Building_DroneCultivator>().OrderBy(d => d.Position.x));
                Require(stations.Count == 4, "Station count changed on reload");
                Note($"First station area on load: {stations[0].DroneAllowedArea?.TrueCount}");
                foreach (var dock in stations)
                {
                    var tree = (dock.Position + new IntVec3(4, 0, 0)).GetPlant(Map);
                    Require(tree?.def.defName == "Plant_TreeOak", "Lost a designated oak on reload");
                    oaks.Add(tree);
                    ordered.Add(tree.thingIDNumber, 0);
                }
                VerifyLoaded(FlightState());
                ObserveField();
            }

            string details = $"101x101 map, {field.Cells.Count} farm cells with sowing off, {stations.Count} stations";
            if (issue is Recovery.Field or Recovery.Cargo)
                Mark("field", field.Cells.Count == 3660 && !field.allowSow &&
                    (issue == Recovery.Cargo || (stations[0].DroneAllowedArea == null &&
                    stations.Skip(1).All(b => b.DroneAllowedArea != null))), details);
            if (issue == Recovery.Cargo) Cargo();
            else if (issue == Recovery.Edge) Edge();
            else Waves();
            Note($"search slices={slices} empty probes={emptyProbes} retry waits={waits} admissions={admissions} " +
                $"launches={launches} work={worked.Count} cuts={cut.Count}");
        }

        private Dock Station(Warehouse builder, string model, int x)
        {
            var dock = builder.Building<Building_DroneCultivator>("PRF_DroneCultivator_" + model, At(x, 0), Rot4.North, false);
            stations.Add(dock);
            return dock;
        }

        private Area_Allowed FieldArea(Dock dock, IntVec3 tree)
        {
            Require(Map.areaManager.TryMakeNewAllowed(out var area), "Could not allocate a drone area");
            foreach (var c in field.Cells) area[c] = true;
            area[dock.Position] = area[tree] = true;
            return area;
        }

        private Plant OrderTree(IntVec3 cell)
        {
            Require(cell.GetPlant(Map) == null, $"Target cell still occupied by a plant at {cell}");
            var tree = (Plant)GenSpawn.Spawn(ThingDef.Named("Plant_TreeOak"), cell, Map);
            tree.Growth = 0.9f;
            Map.designationManager.AddDesignation(new Designation(tree, DesignationDefOf.CutPlant));
            oaks.Add(tree);
            ordered.Add(tree.thingIDNumber, Age);
            Note($"ordered {tree.ThingID} at {cell}");
            return tree;
        }

        private bool Complete(Plant tree) => tree.Destroyed && cut.ContainsKey(tree.thingIDNumber) &&
            started.ContainsKey(tree.thingIDNumber) && worked.ContainsKey(tree.thingIDNumber) &&
            !Map.reservationManager.IsReserved(tree) && !Map.physicalInteractionReservationManager.IsReserved(tree) &&
            Map.designationManager.DesignationOn(tree, DesignationDefOf.CutPlant) == null;

        private string FlightState() =>
            $"trees={string.Join(",", oaks.Select(t => t.ThingID))} cells={field.Cells.Count} sow={field.allowSow} " +
            $"stations={string.Join(",", stations.Select(d => d.ThingID))} " +
            $"assigned={string.Join(",", stations.Skip(1).Select(d => $"{d.DroneAllowedArea?.ID}/{d.DroneAllowedArea?.TrueCount}"))} " +
            "flights=" + string.Join(",", Drones.Where(d => d.CurJob?.targetA.Thing is Plant p && oaks.Contains(p))
                .OrderBy(d => d.thingIDNumber).Select(d => $"{d.BaseStation.ThingID}/{d.ThingID}/{d.Position}/" +
                    $"{d.CurJob.GetUniqueLoadID()}/{d.CurJob.targetA.Thing.ThingID}/{Map.reservationManager.ReservedBy(d.CurJob.targetA, d, d.CurJob)}"));

        private void Waves()
        {
            if (resume == null)
            {
                PauseIndex();
                foreach (var dock in stations) OrderTree(dock.Position + new IntVec3(4, 0, 0));
                Until(() => Drones.Any(d => d.pather.Moving && d.Position != d.BaseStation.Position && d.CurJob?.targetA.Thing is Plant p &&
                    oaks.Contains(p) && Map.reservationManager.ReservedBy(p, d, d.CurJob)), 1500, "no drone in flight");
                Require(cut.Count == 0, "First tree already cut before checkpoint");
                Save(Recovery.FlightLoad, FlightState);
            }
            Until(() => oaks.All(Complete), 3275, "first four unique cuts with released claims");
            Mark("first", cut.Count == 4 && oaks.Count == 4, $"First four oaks cut, oldest order {cut.Values.Max()} ticks");
            int atEmpty = emptyProbes, atWait = waits, atSlice = slices, atAdmission = admissions;
            Through(3275);
            Mark("retry", emptyProbes > atEmpty && waits > atWait && slices > atSlice && admissions > atAdmission,
                $"Between waves: {emptyProbes - atEmpty} empty probes, {waits - atWait} waits, " +
                $"{slices - atSlice} search slices, {admissions - atAdmission} admissions");
            int previous = launches;
            foreach (var dock in stations) OrderTree(dock.Position + new IntVec3(4, 0, 0));
            Until(() => oaks.All(Complete), 5400, "late orders not completed");
            int finish = Age;
            Through(5400);
            Mark("second", launches > previous && cut.Count == 8 && oaks.Count == 8 && oaks.All(Complete) &&
                ordered.Keys.All(t => ordered[t] <= started[t] && started[t] <= worked[t] && worked[t] <= cut[t]),
                $"8 distinct completed cuts, latest +{finish}, oldest late order {finish - 3275} ticks, no remaining claims");
        }

        private void Edge()
        {
            var dock = stations.Single();
            var near = OrderTree(At(4, 0));
            bool Sleeping() => ReadMember<bool>(dock, "IsSleeping");
            Require(Sleeping(), "Station was not asleep at setup");
            Through(300);
            Mark("rest", Sleeping() && launches == 0 && started.Count == 0 && near.Spawned,
                "Designated work left untouched during rest");
            Until(() => !Sleeping() && Complete(near), 3400, "first job after waking");
            var cell = At(-27, 0);
            var far = OrderTree(cell);
            Through(Age + 650);
            Mark("outside", !dock.DroneAllowedArea[cell] && far.Spawned && !started.ContainsKey(far.thingIDNumber) &&
                !Map.reservationManager.IsReserved(far), "Out-of-area order ignored while awake");
            dock.DroneAllowedArea[cell] = true;
            int opened = Age;
            Until(() => Complete(far), opened + 3000, "far edge not rediscovered");
            Mark("edge", cut.Count == 2 && started[far.thingIDNumber] >= opened,
                $"Same order reached after expanding the area, {Age - opened} ticks");
        }

        private void PrepareCargo(Dock dock)
        {
            for (int x = -30; x <= 30; x++) dock.DroneAllowedArea[At(x, 0)] = true;
            plot = new Zone_Growing(Map.zoneManager) { allowSow = false };
            Map.zoneManager.RegisterZone(plot);
            plot.AddCell(At(-9, 0));
            var stock = new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile, Map.zoneManager);
            Map.zoneManager.RegisterZone(stock);
            stock.settings.filter.SetDisallowAll();
            stock.settings.filter.SetAllow(ThingDefOf.Gold, true);
            stock.settings.Priority = StoragePriority.Critical;
            stock.AddCell(At(2, 0));
            gold.Change("Gold", 0);
        }

        private void ObserveCargo()
        {
            gold.Begin();
            void Count(Thing t, string place)
            {
                if (t?.def == ThingDefOf.Gold) gold.Count(t.thingIDNumber, "Gold", t.stackCount, place);
            }
            foreach (var t in Map.listerThings.ThingsOfDef(ThingDefOf.Gold)) Count(t, t.Position.ToString());
            foreach (var pawn in Map.mapPawns.AllPawnsSpawned)
            {
                var item = pawn.carryTracker?.CarriedThing;
                Count(item, pawn.ThingID);
                if (pawn.inventory != null)
                    foreach (var thing in pawn.inventory.innerContainer) Count(thing, pawn.ThingID);
                if (pawn is Pawn_Drone && item?.def == ThingDefOf.Gold && carried.Add(item.thingIDNumber))
                    Note($"drone {pawn.ThingID} carrying {item.ThingID} x{item.stackCount}");
            }
            gold.Verify();
        }

        private void Cargo()
        {
            for (int batch = 1; batch <= 2; batch++)
            {
                Through(batch == 1 ? 210 : 1980);
                var item = GenSpawn.Spawn(ThingDefOf.Gold, At(-2, 0), Map);
                item.stackCount = 7;
                item.SetForbidden(false, false);
                gold.Change("Gold", 7);
                Note($"added {item.ThingID} x7");
                Until(() => StoredGold == 7 * batch, batch == 1 ? 1979 : 3919, "undelivered gold");
                Mark("cargo" + batch, carried.Contains(item.thingIDNumber) && !Map.reservationManager.IsReserved(item),
                    $"{StoredGold} gold delivered to the stockpile, batch {batch} carried by a drone");
            }
            Through(3920);
            var cell = plot.Cells.Single();
            Require(cell.GetPlant(Map) == null, "Plot planted while sowing disabled");
            plot.allowSow = true;
            Until(() => cell.GetPlant(Map)?.def == ThingDefOf.Plant_Potato, 5400, "sowing not rediscovered");
            Through(5400);
            Mark("sow", field.Cells.Count == 3660 && plot.Cells.Single() == cell && StoredGold == 14 && sowStarted >= 3920 &&
                cell.GetPlant(Map)?.def == ThingDefOf.Plant_Potato, $"14 gold intact, drone sowing at +{sowStarted} on unchanged plot");
        }
    }
}
