using HarmonyLib;
using ProjectRimFactory.Common;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using Verse;
using Verse.AI;
using Arm = ProjectRimFactory.AutoMachineTool.Building_ItemPuller;
using Port = ProjectRimFactory.Storage.Building_AdvancedStorageUnitIOPort;
using Store = ProjectRimFactory.Storage.Building_MassStorageUnitPowered;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private void RunLogistics(int id)
    {
        using var trace = new StreamWriter(Path.Combine(GenFilePaths.SaveDataFolderPath, Logistics.Cases[id].File))
            { AutoFlush = true };
        var scenario = new Warehouse(this, trace);
        try
        {
            scenario.Run(id);
            trace.WriteLine($"END {currentCase.AuditedTicks}");
        }
        catch (Exception e)
        {
            trace.WriteLine(e);
            throw;
        }
        finally { Warehouse.Active = null; }
    }

    private sealed partial class Warehouse(MachineTests probe, StreamWriter trace)
    {
        internal static Warehouse Active;
        private static bool watching;
        private readonly ResourceBalance balance = new();
        private readonly List<Port> ports = [];
        private readonly List<Arm> arms = [];
        private readonly List<Pawn> people = [];
        private readonly List<Building> loads = [];
        private readonly List<(int Tick, Port Port, Thing Actor, bool Incoming, string Def, int Amount)> transfers = [];
        private Store store;
        private Building_SimpleAssembler cooker;
        private Bill_Production bill;
        private int origin;
        private Map Map => probe.map;
        private int Age => Find.TickManager.TicksGame - origin;
        private IntVec3 Cell(int x, int z) => probe.At(x, z);
        private void Note(string text) => trace.WriteLine($"+{Age} {text}");

        // Observe the actual route, including drops immediately consumed within the same tick.
        private static void Transfer(Port __instance, Thing part, Thing worker, bool incoming)
        {
            if (Active is not { } run || !run.ports.Contains(__instance)) return;
            run.transfers.Add((run.Age, __instance, worker, incoming, part.def.defName, part.stackCount));
            run.Note($"port={__instance.ThingID} actor={worker.ThingID} incoming={incoming} {part.ThingID} x{part.stackCount}");
        }

        internal void Run(int id)
        {
            Setup();
            switch (id)
            {
                case Logistics.Capacity: Capacity(); break;
                case Logistics.Merge: Merge(); break;
                case Logistics.Duplex: foreach (var _ in DuplexSteps()) Step(); break;
                case Logistics.Interrupted: Recovery(); break;
                case Logistics.Split: Split(); break;
                case Logistics.Reroute: Reroute(); break;
                case Logistics.Protection: Protection(); break;
                case Logistics.Cooking: Cooking(); break;
                default: throw new ArgumentOutOfRangeException(nameof(id));
            }
            Finish();
        }

        internal void Setup()
        {
            if (!watching)
            {
                new Harmony("umanamente.rfe.machinetests.transfers").Patch(AccessTools.Method(typeof(Port), "ShowTransfer"),
                    postfix: new HarmonyMethod(typeof(Warehouse), nameof(Transfer)));
                watching = true;
            }
            // Dispose fixture stock before the building can spill it on despawn.
            foreach (var old in Find.CurrentMap.listerThings.ThingsOfDef(ThingDef.Named("PRF_DigitalStorageUnit_I")).OfType<Store>())
                foreach (var item in old.StoredItems.ToArray()) if (item.Spawned) item.DeSpawn();
            probe.PrepareMap(unlimitedPower: false);
            foreach (var item in Map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver).ToArray())
                if (item.def.category == ThingCategory.Item) item.DeSpawn();
            origin = Find.TickManager.TicksGame;
            Active = this;
            for (int x = -18; x <= 19; x++) Wire(Cell(x, 17));
            for (int x = -18; x <= 15; x += 3)
                Building<Building>("ChemfuelPoweredGenerator", Cell(x, 18), Rot4.North, false)
                    .GetComp<CompRefuelable>().Refuel(30f);
            store = Building<Store>("PRF_DigitalStorageUnit_I", Cell(18, -13), Rot4.North);
            store.PostMapInit();
            store.GetStoreSettings().filter.SetDisallowAll();
            store.GetStoreSettings().Priority = StoragePriority.Critical;
        }

        internal void Finish()
        {
            Audit();
            Index();
            probe.Check(ports.All(p => p.Position.GetFirstItem(Map) == null &&
                ReadMember<System.Collections.ICollection>(p, "placementQueue").Count == 0), "Empty trays and delivery queues");
            probe.Check(people.All(p => p.carryTracker.CarriedThing == null), "No cargo left in transit");
            probe.Check(!Map.reservationManager.ReservationsReadOnly.Any(r => people.Contains(r.Claimant) &&
                (r.Target.Thing is { } t ? balance.Tracks(t.def.defName) : store.HoldsPos(r.Target.Cell))),
                "All stock and DSU destination claims released");
        }

        private void Wire(IntVec3 cell)
        {
            var def = ThingDef.Named("PowerConduit");
            if (cell.GetFirstThing(Map, def) == null) Building<Building>(def.defName, cell, Rot4.North, false);
        }

        internal T Building<T>(string name, IntVec3 at, Rot4 rotation, bool connect = true) where T : Building
        {
            var def = ThingDef.Named(name);
            var building = (T)ThingMaker.MakeThing(def, def.MadeFromStuff ? ThingDefOf.Steel : null);
            building.SetFactionDirect(Faction.OfPlayer);
            if (connect)
            {
                for (int z = at.z; z <= Map.Center.z + 17; z++) Wire(new IntVec3(at.x, 0, z));
                loads.Add(building);
            }
            GenSpawn.Spawn(building, at, Map, rotation);
            return building;
        }

        private Port Connect(IntVec3 cell)
        {
            var port = Building<Port>("PRF_IOPort_II", cell, Rot4.North);
            port.BoundStorageUnit = store;
            ports.Add(port);
            return port;
        }

        private Arm Pull(int x, string resource)
        {
            var arm = Building<Arm>("PRF_SimplePuller_I", Cell(x, 0), x < 0 ? Rot4.West : Rot4.East);
            arm.settings.filter.SetDisallowAll();
            arm.settings.filter.SetAllow(ThingDef.Named(resource), true);
            arm.TakeSingleItems = false;
            AccessTools.Property(typeof(Arm), "ExtractionEnabled").SetValue(arm, true);
            arms.Add(arm);
            return arm;
        }

        private bool Powered() => !DebugSettings.unlimitedPower && loads.All(b => b.Spawned &&
            b.GetComp<CompPowerTrader>() is { PowerNet: not null, PowerOn: true });

        private void PowerUp(params string[] allowed)
        {
            foreach (string name in allowed)
            {
                store.GetStoreSettings().filter.SetAllow(ThingDef.Named(name), true);
                balance.Change(name, 0);
            }
            Map.regionAndRoomUpdater.RebuildAllRegionsAndRooms();
            Map.reachability.ClearCache();
            // This suite advances ticks synchronously, so flush the normal frame's pending connections.
            Map.powerNetManager.UpdatePowerNetsAndConnections_First();
            for (int i = 0; i < 1600 && !Powered(); i++) Advance(1);
            Note(string.Join(", ", loads.Select(b => $"{b.ThingID} net={b.GetComp<CompPowerTrader>().PowerNet != null} on={b.GetComp<CompPowerTrader>().PowerOn}")));
            probe.Check(Powered() && store.Powered, $"Live generator grid, {loads.Count} consumers, power on at +{Age}");
            probe.currentCase.AuditStartTick = Age;
        }

        private Pawn Colonist(int x, int z, bool free = false, Thing fullLoad = null)
        {
            for (int attempt = 0; attempt < 50; attempt++)
            {
                var p = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
                if (p.Downed || p.WorkTypeIsDisabled(WorkTypeDefOf.Hauling) ||
                    (fullLoad != null && p.carryTracker.MaxStackSpaceEver(fullLoad.def) < fullLoad.stackCount) ||
                    p.WorkTypeIsDisabled(WorkTypeDefOf.Construction) ||
                    !p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) ||
                    p.GetStatValue(StatDefOf.MoveSpeed) is < 4.4f or > 4.8f) continue;
                GenSpawn.Spawn(p, Cell(x, z), Map);
                p.inventory.innerContainer.ClearAndDestroyContents();
                foreach (var n in p.needs.AllNeeds) n.CurLevelPercentage = 0.95f;
                for (int hour = 0; hour < 24; hour++) p.timetable.SetAssignment(hour, TimeAssignmentDefOf.Work);
                p.workSettings.EnableAndInitializeIfNotAlreadyInitialized();
                p.workSettings.DisableAll();
                if (free)
                {
                    p.workSettings.SetPriority(WorkTypeDefOf.Hauling, 1);
                    if (!Map.areaManager.TryMakeNewAllowed(out var area)) throw new InvalidOperationException("No allowed area.");
                    foreach (var cell in CellRect.CenteredOn(Map.Center, 10)) area[cell] = true;
                    foreach (var cell in CellRect.CenteredOn(Cell(13, -10), 4)) area[cell] = true;
                    foreach (var cell in CellRect.CenteredOn(store.Position, 2)) area[cell] = true;
                    p.playerSettings.AreaRestrictionInPawnCurrentMap = area;
                }
                people.Add(p);
                Note($"{p.ThingID} free={free} speed={p.GetStatValue(StatDefOf.MoveSpeed)} at {p.Position}");
                return p;
            }
            throw new InvalidOperationException("Could not generate an able hauler.");
        }

        private Thing Supply(string name, int amount, IntVec3? cell = null)
        {
            var item = ThingMaker.MakeThing(ThingDef.Named(name));
            item.stackCount = amount;
            balance.Change(name, amount);
            if (cell.HasValue) GenSpawn.Spawn(item, cell.Value, Map);
            else store.HandleNewItem(item);
            item.SetForbidden(false, false);
            if (!item.Spawned || !cell.HasValue && !store.StoredItems.Contains(item))
                throw new InvalidOperationException("Could not stage " + name);
            return item;
        }

        private void Step()
        {
            Advance(1);
            AfterTick();
        }

        internal void AfterTick()
        {
            Audit();
            probe.currentCase.AuditedTicks++;
        }

        private void Observe(int ticks)
        {
            for (int i = 0; i < ticks; i++) Step();
        }

        private void Until(Func<bool> ready, int limit, string reason)
        {
            for (int i = 0; !ready() && i < limit; i++) Step();
            if (!ready()) throw new TimeoutException($"+{Age} after {limit} ticks: {reason}. {last}");
        }

        private void Mark(string key, bool condition, string detail)
        {
            Audit();
            probe.Check(condition, $"+{Age} {detail}");
            probe.currentCase.Milestones.Add(key);
        }
    }
}
