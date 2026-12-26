using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Industry;
using System.Collections.Generic;
using ProjectRimFactory.SAL3.Things;
using ProjectRimFactory.SAL3.Things.Assemblers;
using ProjectRimFactory.SAL3.Things.Assemblers.Special;
using Verse;

namespace ProjectRimFactory.Common
{
    public partial class PRFMapComponent : MapComponent, System.IDisposable
    {
        // Loading another save can dispose a map without despawning its buildings.
        internal event System.Action Disposing;
        internal OutputCells OutputCells { get; } = new();

        public void Dispose()
        {
            DroneFarms.Dispose();
            var release = Disposing;
            Disposing = null;
            release?.Invoke();
        }

        private List<ITicker> tickers = [];





        

        // Keep undelivered items on the original map even if the building leaves it.
        private List<Thing> unplacedCargo;
        private HashSet<int> pendingRefunds;
        private Dictionary<int, int> deliverySources;
        private readonly Dictionary<int, Thing> pendingBySource = [];

        // Near placement normally succeeds immediately. If even the surrounding
        // cells are full, keep the remaining stack in the existing map retry queue.
        internal void KeepProduct(Building source, Thing item, IntVec3 destination)
        {
            if (item.Destroyed || item.Spawned || item.holdingOwner != null || item.stackCount <= 0) return;
            deliverySources ??= [];
            deliverySources[item.thingIDNumber] = source.thingIDNumber;
            pendingBySource.TryAdd(source.thingIDNumber, item);
            KeepUnplacedItem(item, destination);
        }

        // A belt that has no room for a moment is not a fault yet.
        internal Thing PendingProduct(Building source) => pendingBySource.TryGetValue(source.thingIDNumber, out var item)
            && (WaitsFor(item) == null || OutputBlocked(source)) ? item : null;

        private void RefreshPendingProducts()
        {
            pendingBySource.Clear();
            if (deliverySources is not { Count: > 0 } || unplacedCargo == null) return;
            foreach (var item in unplacedCargo)
                if (deliverySources.TryGetValue(item.thingIDNumber, out int id))
                    pendingBySource.TryAdd(id, item);
            if (pendingBySource.Count == 0) waitingMachines.Clear();
        }

        internal void KeepUnplacedDroneCargo(ThingOwner cargo, IntVec3 position)
        {
            while (cargo.Count > 0)
                KeepUnplacedItem(cargo.Take(cargo[0]), position);
        }

        // A surface belt picks up loose items as soon as it has room.
        // Exclude it on both the initial refund and retries after loading.
        private bool CanReturnIngredientAt(IntVec3 cell)
        {
            foreach (var thing in cell.GetThingList(map))
                if (thing is IBeltConveyorLinkable { IsUnderground: false }) return false;
            return true;
        }

        internal void ReturnIngredient(Thing item, IntVec3 position)
        {
            if (PlaceThingUtility.TryPlaceNear(item, position, map, CanReturnIngredientAt)) return;
            (pendingRefunds ??= []).Add(item.thingIDNumber);
            KeepUnplacedItem(item, position);
        }

        internal void KeepUnplacedItem(Thing item, IntVec3 position)
        {
            unplacedCargo ??= [];
            item.Position = position;
            unplacedCargo.Add(item);
            if (unplacedCargo.Count == 1) ScheduleCargoDrop();
        }

        private void ScheduleCargoDrop()
        {
            if (unplacedCargo is { Count: > 0 })
                map.GetComponent<MapTickManager>().AfterAction(WaitingForBelt() ? BeltRetryTicks : 60, RetryCargoDrop);
        }

        // The drill may have been removed or packed while its product waited.
        private void NotifyDelivered(Thing product, Thing placed)
        {
            if (deliverySources?.TryGetValue(product.thingIDNumber, out int id) != true) return;
            map.listerBuildings.allBuildingsColonist.Find(b => b.thingIDNumber == id)
                ?.GetComp<CompChunkHauling>()?.Delivered(placed);
        }

        private void RetryCargoDrop()
        {
            for (int i = unplacedCargo.Count - 1; i >= 0; i--)
            {
                var item = unplacedCargo[i];
                if (RetryBelt(item) is { } onBelt)
                {
                    if (!onBelt) continue;
                    deliverySources.Remove(item.thingIDNumber);
                    unplacedCargo.RemoveAt(i);
                    continue;
                }
                bool refund = pendingRefunds?.Contains(item.thingIDNumber) == true;
                if (PlaceThingUtility.TryPlaceNear(item, item.Position, map, refund ? CanReturnIngredientAt : null,
                    (placed, _) => NotifyDelivered(item, placed)))
                {
                    if (refund) pendingRefunds.Remove(item.thingIDNumber);
                    deliverySources?.Remove(item.thingIDNumber);
                    unplacedCargo.RemoveAt(i);
                }
            }
            RefreshPendingProducts();
            ScheduleCargoDrop();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Quantum.ExposeData();
            Clearings.ExposeData();
            Scribe_Collections.Look(ref unplacedCargo, "unplacedDroneCargo", LookMode.Deep);
            Scribe_Collections.Look(ref pendingRefunds, "rfePendingRefunds", LookMode.Value);
            Scribe_Collections.Look(ref deliverySources, "rfeDeliverySources", LookMode.Value, LookMode.Value);
        }

        public override void FinalizeInit()
        {
            base.FinalizeInit();
            RefreshPendingProducts();
            ScheduleCargoDrop();
            map.events.RoofChanged -= RefreshMemorialShadow;
            map.events.RoofChanged += RefreshMemorialShadow;
        }














        public PRFMapComponent(Map map) : base(map)
        {
            DroneFarms = new(index => map.zoneManager.ZoneAt(map.cellIndices.IndexToCell(index)) as RimWorld.Zone_Growing);
        }

        public override void MapRemoved()
        {
            base.MapRemoved();
            // RimWorld renumbers spawned things on the remaining maps. Recipe workers
            // live inside their machines and are absent from the map's spawn list.
            foreach (var queue in Current.Game.GetComponent<PRFGameComponent>().AssemblerQueue)
                if (queue is Building_ProgrammableAssembler { Spawned: true } machine)
                    machine.SyncWorkerMap();
        }

        public override void MapComponentTick()
        {
            base.MapComponentTick();
            tickers.ForEach(t => t.Tick());
            Clearings.Tick();
            BeltSpeeds.Refresh();
        }

        public void AddTicker(ITicker ticker)
        {
            tickers.Add(ticker);
        }

        public void RemoveTicker(ITicker ticker)
        {
            tickers.Remove(ticker);
        }
    }

    public interface ITicker
    {
        void Tick();
    }
    // NOTE: You might register AND deregister via Map.GetComponent<PRFMapComponent>().iHideRightMenus.Add(this);
    public interface IHideRightClickMenu
    {
        bool HideRightClickMenus { get; }
    }
}
