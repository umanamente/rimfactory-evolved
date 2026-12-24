using ProjectRimFactory.Common;
using ProjectRimFactory.Common.HarmonyPatches;
using ProjectRimFactory.Storage.Editables;
using ProjectRimFactory.Storage.UI;
using RimWorld;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Storage
{
    [StaticConstructorOnStartup]
    public abstract class Building_MassStorageUnit : Building_Storage, IHideItem, IHideRightClickMenu,
        IForbidPawnOutputItem, IForbidPawnInputItem, IRenameable,  ILinkableStorageParent, ILimitWatcher
    {
        private static readonly Texture2D RenameTex = ContentFinder<Texture2D>.Get("UI/Buttons/Rename");

        private readonly PortLinks ports;

        public override void Notify_ThingSelected()
        {
            base.Notify_ThingSelected();
            if (Faction == Faction.OfPlayer && Find.Selector.SingleSelectedThing == this &&
                !StorageConstruction.KeepStorageTab(this))
                InspectPaneUtility.OpenTab(typeof(ITab_Items));
        }
        
        public IntVec3 GetPosition => Position;
        public StorageSettings GetSettings => GetStoreSettings();
        
        public bool CanUseIOPort => def.GetModExtension<DefModExtension_CanUseStorageIOPorts>() != null;

        public LocalTargetInfo GetTargetInfo => this;

        //Initialized at spawn
        public DefModExtension_Crate ModExtensionCrate;

        protected abstract bool CanStoreMoreItems { get; }
        // The maximum number of item stacks at this.Position:
        //   One item on each cell and the rest multi-stacked on Position?
        protected virtual int MaxNumberItemsInternal => (ModExtensionCrate?.limit ?? int.MaxValue)
                                              - def.Size.Area + 1;
        public List<Thing> StoredItems { get; } = [];

        public int StoredItemsCount => StoredItems.Count;
        // A delivered stack can still belong to the hauling job for a few ticks.
        // Count its slot now, but do not expose it as available stock yet.
        private HashSet<Thing> pendingIntakes;
        protected int PendingIntakeCount => pendingIntakes?.Count ?? 0;
        private readonly StorageStackIndex<Thing, ThingDef> outputIndex = new();
        private int outputRevision;

        internal StorageStackIndex<Thing, ThingDef> OutputIndex()
        {
            outputIndex.Refresh(StoredItems, item => item.def, outputRevision, Find.TickManager.TicksGame);
            return outputIndex;
        }
        
        public virtual bool CanReceiveIO => true;
        public virtual bool Powered => true;

        protected bool ForbidPawnAccess => ModExtensionCrate?.forbidPawnAccess ?? false;

        public virtual bool ForbidPawnInput => ForbidPawnAccess;

        private StorageOutputUtil outputUtil;

        private string uniqueName;
        //IRenameable
        public string RenamableLabel
        {
            get => uniqueName ?? LabelCapNoCount;
            set => uniqueName = value;
        }
        //IRenameable
        public string  BaseLabel => LabelCapNoCount;
        //IRenameable
        public string InspectLabel => LabelCap;

        public override void Notify_ReceivedThing(Thing newItem)
        {
            base.Notify_ReceivedThing(newItem);
            // SOS2 restores stacks one at a time after the building spawns.
            // RefreshStorage stops scanning as soon as it sees a nonempty index.
            if (newItem.Position == Position && newItem.def.category == ThingCategory.Item &&
                ProjectRimFactory_ModComponent.ModSupport_SOS2_MoveShip)
            {
                if (!StoredItems.Contains(newItem)) IndexStoredItem(newItem);
                return;
            }
            if (newItem.Position != Position && !GravshipTransfer.Landing)
            {
                HandleNewItem(newItem);
            }
            RefreshStorage();
        }

        public override void Notify_LostThing(Thing newItem)
        {
            base.Notify_LostThing(newItem);
            pendingIntakes?.Remove(newItem);
            if (StoredItems.Remove(newItem))
            {
                outputIndex.Remove(newItem);
                ItemCountsRemoved(newItem.def, newItem.stackCount);
            }
            RefreshStorage();
        }

        public virtual bool ForbidPawnOutput => ForbidPawnAccess;

        public virtual bool HideItems => ModExtensionCrate?.hideItems ?? false;

        public virtual bool HideRightClickMenus =>
            ModExtensionCrate?.hideRightClickMenus ?? false;

        public bool AdvancedIOAllowed => true;

        protected Building_MassStorageUnit() => ports = new PortLinks(this);

        public void DeregisterPort(Building_StorageUnitIOBase port)
        {
            ports.Remove(port);
        }

        public void RegisterPort(Building_StorageUnitIOBase port)
        {
            ports.Add(port);
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (var g in base.GetGizmos())
                yield return g;
            if (CanUseIOPort && Find.Selector.SingleSelectedThing == this)
            {
                yield return new UI.Ports.PortCommand(this);
                yield break;
            }
            yield return new Command_Action
            {
                icon = RenameTex,
                action = () => Find.WindowStack.Add(new Dialog_RenameMassStorageUnit(this)),
                hotKey = KeyBindingDefOf.Misc1,
                defaultLabel = "PRFRenameMassStorageUnitLabel".Translate(),
                defaultDesc = "PRFRenameMassStorageUnitDesc".Translate()
            };
            yield return new Command_Action
            {
                icon = TexUI.RotRightTex,
                action = () =>
                {
                    RefreshStorage(true);
                    Messages.Message("PRFReorganize_Message".Translate(), MessageTypeDefOf.NeutralEvent);
                },
                defaultLabel = "PRFReorganize".Translate(),
                defaultDesc = "PRFReorganize_Desc".Translate()
            };
        }

        protected virtual string GetUIThingLabel()
        {
            return "PRFMassStorageUIThingLabel".Translate(StoredItemsCount);
        }

        public virtual string GetITabString(int itemsSelected)
        {
            return "PRFItemsTabLabel".Translate(StoredItemsCount, itemsSelected);
        }

        private void RegisterNewItem(Thing newItem)
        {
            ItemCountsAdded(newItem.def, newItem.stackCount);
            var things = Position.GetThingList(Map);
            for (var i = 0; i < things.Count; i++)
            {
                var item = things[i];
                if (item == newItem)
                {
                    continue;
                }

                if (item.def.category == ThingCategory.Item && item.stackCount < item.def.stackLimit && item.CanStackWith(newItem)
                    && !StockReservations.Busy(Map, item) && !StockReservations.Busy(Map, newItem))
                {
                    item.TryAbsorbStack(newItem, true);
                }
                
                // It is fully absorbed
                if (newItem.Destroyed) return;
            }
            
            //Add a new stack of a thing
            if (newItem.Destroyed) return;
            
            // A powered DSU uses StoredItems.Count for capacity. Decide before
            // publishing the new stack, including the last slot (511 -> 512).
            bool moveToCenter = CanStoreMoreItems;
            if (!StoredItems.Contains(newItem))
            {
                StoredItems.Add(newItem);
                outputIndex.Append(newItem, newItem.def);
            }
            
            if (moveToCenter) newItem.Position = Position;
            if (!newItem.Spawned) newItem.SpawnSetup(Map, false);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            ports.ExposeData();
            Scribe_Values.Look(ref uniqueName, "uniqueName");
            ModExtensionCrate ??= def.GetModExtension<DefModExtension_Crate>();
        }

        public override string GetInspectString()
        {
            var original = base.GetInspectString();
            var stringBuilder = new StringBuilder();
            if (!string.IsNullOrEmpty(original)) stringBuilder.AppendLine(original);
            stringBuilder.Append("PRF_TotalStacksNum".Translate(StoredItems.Count));
            return stringBuilder.ToString();
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            if (CanUseIOPort) PortConstruction.ReplaceStore(Map, this, null);
            pendingIntakes?.Clear();
            var thingsToSplurge = new List<Thing>(Position.GetThingList(Map));
            var kept = this is IClearableStorage ? new ThingOwner<Thing>(null, false) : null;
            foreach (var item in thingsToSplurge)
            {
                if (item.def.category != ThingCategory.Item || !item.Spawned) continue;
                if (StockReservations.Busy(Map, item))
                {
                    // The item stays in place while the building hiding it goes away.
                    if (item.def.drawerType is DrawerType.RealtimeOnly or DrawerType.MapMeshAndRealTime &&
                        !Map.dynamicDrawManager.DrawThings.Contains(item))
                        Map.dynamicDrawManager.RegisterDrawable(item);
                    continue;
                }
                item.DeSpawn();
                // The map keeps the contents and lays them out little by little.
                if (kept != null) kept.TryAdd(item, false);
                else if (!PlaceThingUtility.TryPlaceNear(item, Position, Map))
                    Map.GetComponent<PRFMapComponent>().KeepUnplacedItem(item, Position);
            }
            if (kept != null) StorageClearings.On(Map).Keep(this.OccupiedRect(), kept);
            Map.GetComponent<PRFMapComponent>().RemoveIHideRightClickMenu(this);
            foreach (var cell in this.OccupiedRect().Cells)
            {
                Map.GetComponent<PRFMapComponent>().DeRegisterIHideItemPos(cell, this);
                Map.GetComponent<PRFMapComponent>().DeRegisterIForbidPawnOutputItem(cell, this);
            }
            base.DeSpawn(mode);
            ConditionalPatchHelper.Deregister(this);
        }

        public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
        {
            base.Destroy(mode);
            if (Destroyed) ports.Release();
        }

        public override void Notify_MyMapRemoved()
        {
            base.Notify_MyMapRemoved();
            if (Destroyed) ports.Release();
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            if (!respawningAfterLoad) StorageConstruction.Apply(this, map, settings);
            ConditionalPatchHelper.Register(this);
            base.SpawnSetup(map, respawningAfterLoad);
            Map.GetComponent<PRFMapComponent>().AddIHideRightClickMenu(this);
            outputUtil = new StorageOutputUtil(this);
            foreach (var cell in this.OccupiedRect().Cells)
            {
                map.GetComponent<PRFMapComponent>().RegisterIHideItemPos(cell, this);
                map.GetComponent<PRFMapComponent>().RegisterIForbidPawnOutputItem(cell, this);
            }
            ModExtensionCrate ??= def.GetModExtension<DefModExtension_Crate>();
            RefreshStorage();
            def.building.groupingLabel = LabelCapNoCount;
        }

        public override void DrawGUIOverlay()
        {
            base.DrawGUIOverlay();
            if (Current.CameraDriver.CurrentZoom > CameraZoomRange.Close) return;
            var detail = GetComp<CompStorageDisplay>() == null ? GetUIThingLabel() : null;
            if (detail != null)
                DrawStorageLabel(RenamableLabel + "\n\r" + detail);
            else if (!uniqueName.NullOrEmpty())
                GenMapUI.DrawThingLabel(this, uniqueName);
        }

        protected virtual void DrawStorageLabel(string label) => GenMapUI.DrawThingLabel(this, label);

        public bool OutputItem(Thing item)
        {
            return outputUtil.OutputItem(item);
        }

        //TODO Why do we need to clear Items here?
        public void RefreshStorage(bool fullRefresh = false)
        {
            if (fullRefresh) StoredItems.Clear();
            // We certainly need it after Load to fill items initially
            // But we might not need it afterwards
            if (StoredItems.Count > 0) return;
            
            StoredItems.Clear();
            outputRevision++;
            itemCounts.Clear();
            var thisPos = Position;
            var thisMap = Map;
            if (!Spawned) return; // don't want to try getting lists of things when not on a map (see 155)

            List<Thing> pending = null;
            var distinct = new HashSet<Thing>();

            foreach (var cell in AllSlotCells())
            {
                foreach (var item in cell.GetThingList(thisMap))
                {
                    if (item.def.category != ThingCategory.Item || !distinct.Add(item)) continue;
                    if (cell != thisPos && !GravshipTransfer.Landing)
                    {
                        (pending ??= []).Add(item);
                    }
                    else
                    {
                        IndexStoredItem(item);
                    }
                }
            }

            // Register existing central stacks before moving or merging any
            // arrivals. Otherwise a later scan of the centre counts them twice.
            if (pending != null)
                foreach (var item in pending)
                    if (item.Spawned && item.Map == thisMap && !StoredItems.Contains(item)) HandleNewItem(item);

            // Notifying the ports from here can recursively update the same storage unit.
        }

        private void IndexStoredItem(Thing item)
        {
            StoredItems.Add(item);
            outputIndex.Append(item, item.def);
            ItemCountsAdded(item.def, item.stackCount);
            DeregisterDrawItem(item);
        }
        
        /// <summary>
        /// Calls <see cref="RegisterNewItem"/> And <see cref="DeregisterDrawItem"/>
        /// for the Item.
        /// </summary>
        /// <param name="item"></param>
        public void HandleNewItem(Thing item)
        {
            // A rejected, already spawned stack must stay visible at its source.
            if (item.Spawned && (item.Map != Map ||
                (item.Position != Position && !HoldsPos(item.Position) && !CanStoreMoreItems))) return;
            if (StockReservations.Busy(Map, item))
            {
                // A pawn can drop a still-claimed stack on an outer storage cell.
                // Leave it there until release. A port retries its own input.
                if (item.Spawned && item.Position != Position && HoldsPos(item.Position)) RetryIntake(item);
                return;
            }
            pendingIntakes?.Remove(item);
            RegisterNewItem(item);
            DeregisterDrawItem(item);
        }

        private void RetryIntake(Thing item)
        {
            if (!(pendingIntakes ??= []).Add(item)) return;
            var map = Map;
            map.GetComponent<AutoMachineTool.MapTickManager>().AfterAction(30, () =>
            {
                if (Map == map && pendingIntakes.Remove(item) && item.Map == map && item.Position != Position &&
                    HoldsPos(item.Position) && !StoredItems.Contains(item)) HandleNewItem(item);
            });
        }

        /// <summary>
        /// Hides Things that get drawn with a RealTime Drawer
        /// </summary>
        /// <param name="item"></param>
        private void DeregisterDrawItem(Thing item)
        {
            if (item.def.drawerType is DrawerType.MapMeshAndRealTime or DrawerType.RealtimeOnly)
            {
                Map.dynamicDrawManager.DeRegisterDrawable(item);
            }
        }

        public void HandleMoveItem(Thing item)
        {
            //throw new System.NotImplementedException();
        }

        public bool CanReceiveThing(Thing item)
        {
            return GetStoreSettings().AllowedToAccept(item) && CanReceiveIO && CanStoreMoreItems;
        }

        public bool HoldsPos(IntVec3 pos)
        {
            return AllSlotCells()?.Contains(pos) ?? false;
        }

        internal void ItemCountsRemoved(ThingDef removedDef, int cnt)
        {
            if(itemCounts.TryGetValue(removedDef, out var count))
            {
                if (cnt > count)
                {
                    Log.Error($"ItemCountsRemoved attempted to remove {cnt}/{count} Items of {removedDef}");
                    itemCounts[removedDef] = 0;
                    return;
                }
                itemCounts[removedDef] -= cnt;
            }
            else
            {
                Log.Error($"ItemCountsRemoved attempted to remove nonexistent def {removedDef}");
            }
        }
        
        public void ItemCountsAdded(ThingDef addedDef , int cnt)
        {
            if (!itemCounts.TryAdd(addedDef, cnt))
            {
                itemCounts[addedDef] += cnt;
            }
        }

        readonly Dictionary<ThingDef, int> itemCounts = new();
        internal int CountOf(ThingDef item) => itemCounts.GetValueOrDefault(item);

        private protected void CollectPartialStacks(StorageStackMerger<Thing, ThingDef> partialStacks)
        {
            // A port can take part of a stack without adding or removing a Thing.
            // Reconcile quantities in the same pass as collecting the candidates.
            itemCounts.Clear();
            var map = Map;
            var center = Position;
            foreach (var item in StoredItems)
            {
                if (item is not { Spawned: true } || item.stackCount <= 0 || item.Map != map ||
                    (item.Position != center && item.GetSlotGroup()?.parent != this)) continue;
                ItemCountsAdded(item.def, item.stackCount);
                if (item.stackCount < item.def.stackLimit)
                    partialStacks.Add(item.def, item);
            }
        }

        public bool ItemIsLimit(ThingDef thing,bool cntStacks, int limit)
        {
            if (limit < 0)
            {
                return true;
            }

            itemCounts.TryGetValue(thing, out var cnt);
            if (cntStacks)
            {
                cnt = Mathf.CeilToInt(((float)cnt) / thing.stackLimit);
            }
            
            return cnt >= limit;
        }
    }
}
