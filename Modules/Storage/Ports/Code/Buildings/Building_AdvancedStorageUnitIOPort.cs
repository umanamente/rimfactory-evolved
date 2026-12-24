using ProjectRimFactory.Common;
using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using Verse.AI;
using Verse;

namespace ProjectRimFactory.Storage
{
    // ReSharper disable once ClassNeverInstantiated.Global
    public class Building_AdvancedStorageUnitIOPort : Building_StorageUnitIOBase
    {
        protected override bool ShowLimitGizmo => false;

        private bool machineAccess = true;
        private bool pawnIntake = true;
        private MachinePortDisplay machineDisplay;

        public override void ExposeData()
        {
            base.ExposeData();
            // Existing production lines must not start draining a newly visible warehouse.
            Scribe_Values.Look(ref machineAccess, "rfeMachineAccess", false);
            Scribe_Values.Look(ref pawnIntake, "rfePawnIntake", true);
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (var gizmo in base.GetGizmos()) yield return gizmo;
            foreach (var command in AccessCommands(() => pawnIntake, () => pawnIntake = !pawnIntake,
                         () => machineAccess, () => machineAccess = !machineAccess))
                yield return command;
        }

        internal void SetAccess(bool pawns, bool machines)
        {
            pawnIntake = pawns;
            machineAccess = machines;
        }

        internal static IEnumerable<Gizmo> AccessCommands(System.Func<bool> pawns, System.Action togglePawns,
            System.Func<bool> machines, System.Action toggleMachines)
        {
            yield return new Command_Toggle
            {
                defaultLabel = "RFE_PortPawnIntake".Translate(),
                defaultDesc = "RFE_PortPawnIntakeDesc".Translate(),
                icon = ContentFinder<Texture2D>.Get("Storage/PortArrow"),
                isActive = pawns,
                toggleAction = togglePawns
            };
            yield return new Command_Toggle
            {
                defaultLabel = "RFE_PortMachineAccess".Translate(),
                defaultDesc = "RFE_PortMachineAccessDesc".Translate(),
                icon = IOModeTex,
                isActive = machines,
                toggleAction = toggleMachines
            };
        }

        // A pawn may have a physical delivery on the tray. Machines never use that slot.
        internal bool CanSupply(Building machine, Building_MassStorageUnit store) =>
            machineAccess && Spawned && machine.Spawned && machine.Map == Map && machine.Faction == Faction &&
            PowerTrader?.PowerOn == true && !this.IsBurning() && boundStorageUnit == store &&
            store.Map == Map && store.Faction == Faction && store.AdvancedIOAllowed && store.CanUseIOPort &&
            store.CanReceiveIO && !store.IsBurning();

        internal bool CanReceiveFrom(Pawn pawn, Building_MassStorageUnit store) =>
            pawnIntake && Spawned && Map == pawn.Map && Faction == pawn.Faction &&
            boundStorageUnit == store && PowerTrader?.PowerOn == true && !this.IsBurning() &&
            !this.IsForbidden(pawn) && !Position.IsForbidden(pawn);

        internal void ShowMachinePickup(Thing part, Building machine) => ShowTransfer(part, machine, false);

        internal void ShowTransfer(Thing part, Thing worker, bool incoming)
        {
            if (Map != Find.CurrentMap || part is Corpse) return;
            // Do not let custom graphics interrupt a transfer.
            try
            {
                (machineDisplay ??= new()).Emit(part, worker.DrawPos - DrawPos, incoming);
            }
            catch (System.Exception ex)
            {
                Log.WarningOnce($"[RimFactory] Skipping the port effect for {part.def.defName}: {ex.Message}",
                    0x45AE0000 + part.def.shortHash);
            }
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            base.DrawAt(drawLoc, flip);
            machineDisplay?.Draw(drawLoc);
        }

        private readonly record struct Delivery(Thing Item, Pawn Pawn, Job Job, int JobId);
        private readonly List<Delivery> placementQueue = [];
        protected override Thing QueuedDelivery => placementQueue.Count > 0 ? placementQueue[0].Item : null;

        public void AddItemToQueue(Thing thing) => AddItemToQueue(thing, null, null);

        internal void AddItemToQueue(Thing thing, Pawn pawn, Job job)
        {
            placementQueue.Add(new Delivery(thing, pawn, job, job?.loadID ?? -1));
        }

        public override void DeSpawn(DestroyMode destroyMode = DestroyMode.Vanish)
        {
            machineDisplay = null;
            placementQueue.Clear();
            Map.GetComponent<PRFMapComponent>().DeRegisteradvancedIOLocations(Position);
            base.DeSpawn(destroyMode);
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            map.GetComponent<PRFMapComponent>().RegisteradvancedIOLocations(Position, this);
        }

        public override StorageIOMode IOMode
        {
            get => StorageIOMode.Output;
            set
            {
            }
        }

        // Only the warehouse is a haul destination. Intake does not own a storage
        // priority or compete with the reserved outbound item on the physical tray.
        public override bool ForbidPawnInput => true;

        private Thing GetStoredItem()
        {
            var map = Map;
            if (map is null)
            {
                Log.Error($"PRF GetStoredItem @{Position} map is null");
                return null;
            }
            return WorkPosition.GetFirstItem(map);
        }

        public bool CanGetNewItem => GetStoredItem() == null && (PowerTrader?.PowerOn ?? false);

        protected override bool IsAdvancedPort => true;

        public void UpdateQueue()
        {
            pickupWait = default;
            if (placementQueue.Count == 0 || !CanGetNewItem || boundStorageUnit is not { Powered: true }) return;
            for (int i = 0; i < placementQueue.Count; i++)
            {
                var request = placementQueue[i];
                var item = request.Item;
                // Jobs are pooled. A recycled job or an item that has already left
                // the linked store must never trigger a delayed delivery.
                if (!IsStored(item) || (request.Job != null && (request.Pawn.Map != Map ||
                    request.Pawn.CurJob != request.Job || request.Job.loadID != request.JobId)))
                {
                    placementQueue.RemoveAt(i--);
                    continue;
                }
                if (!StockReservations.CanDeliver(Map, item, request.Pawn, request.Job))
                {
                    pickupWait.Skipped(item);
                    continue;
                }
                pickupWait = default;
                placementQueue.RemoveAt(i);
                MoveToPort(item);
                break;
            }
        }

        private bool IsStored(Thing item) => item is { Spawned: true } && item.Map == Map &&
            boundStorageUnit is { Powered: true } storage && storage.Map == Map &&
            storage.HoldsPos(item.Position) && storage.StoredItems.Contains(item);

        public void PlaceThingNow(Thing thing) => PlaceThingNow(thing, null, null);

        internal void PlaceThingNow(Thing thing, Pawn pawn, Job job)
        {
            if (CanGetNewItem && IsStored(thing) && StockReservations.CanDeliver(Map, thing, pawn, job))
                MoveToPort(thing);
        }

        private void MoveToPort(Thing thing)
        {
            thing.Position = Position;
            if (!thing.Spawned || thing.Map != Map || thing.Position != Position) return;
            // A direct move skips SpawnSetup. Restore drawing disabled by the storage unit.
            if (thing.def.drawerType is DrawerType.RealtimeOnly or DrawerType.MapMeshAndRealTime &&
                !Map.dynamicDrawManager.DrawThings.Contains(thing))
                Map.dynamicDrawManager.RegisterDrawable(thing);
            ShowDelivery();
        }

        protected override void Tick()
        {
            if (!Spawned) return;
            UpdateQueue();

            if (!this.IsHashIntervalTick(10)) return;
            var thing = GetStoredItem();
            if (thing != null && !StockReservations.Busy(Map, thing))
            {
                RefreshInput();
            }

        }

    }
}
