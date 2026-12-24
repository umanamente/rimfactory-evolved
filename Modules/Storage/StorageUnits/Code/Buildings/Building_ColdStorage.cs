using HarmonyLib;
using ProjectRimFactory.Common.HarmonyPatches;
using ProjectRimFactory.Storage.Editables;
using ProjectRimFactory.Storage.UI;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ProjectRimFactory.Common;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Storage
{
    [StaticConstructorOnStartup]
    public abstract class Building_ColdStorage : Building, IRenameable, IHaulDestination, IStoreSettingsParent, ILinkableStorageParent, IThingHolderTickable, IThingHolderEvents<Thing>, IHaulEnroute, IClearableStorage
    {
        private static readonly Texture2D RenameTex = ContentFinder<Texture2D>.Get("UI/Buttons/Rename");

        protected ThingOwner<Thing> thingOwner;

        // Colonists put items straight into the owner, so the owner itself has to know the limit.
        private static readonly AccessTools.FieldRef<ThingOwner, int> OwnerLimit =
            AccessTools.FieldRefAccess<ThingOwner, int>("maxStacks");

        private List<Thing> Items => thingOwner.InnerListForReading;

        private readonly PortLinks ports;

        private readonly StoredContents contents;

        private readonly StorageClearing clearing;
        StorageClearing IClearableStorage.Clearing => clearing;

        // The game would visit every stored item every tick. The archive visits those that are due.
        bool IThingHolderTickable.ShouldTickContents => false;

        void IThingHolderEvents<Thing>.Notify_ItemAdded(Thing item) => contents.Added(item);

        void IThingHolderEvents<Thing>.Notify_ItemRemoved(Thing item) => contents.Removed(item);

        internal StorageStackIndex<Thing, ThingDef> OutputIndex() => contents.Index;

        protected override void Tick()
        {
            base.Tick();
            if (!Destroyed) contents.Tick();
        }

        public override void Notify_ThingSelected()
        {
            base.Notify_ThingSelected();
            if (Faction == Faction.OfPlayer && Find.Selector.SingleSelectedThing == this &&
                !StorageConstruction.KeepStorageTab(this))
                InspectPaneUtility.OpenTab(typeof(ITab_Items));
        }

        
        private string uniqueName;
        //IRenameable
        public string RenamableLabel
        {
            get => uniqueName ?? LabelCapNoCount;
            set => uniqueName = value;
        }
        //IRenameable
        public string BaseLabel => LabelCapNoCount;
        //IRenameable
        public string InspectLabel => LabelCap;

        private StorageSettings settings;

        //Initialized at spawn
        protected DefModExtension_Crate ModExtensionCrate;

        // The contents are not on the map, so the size of the building does not matter.
        protected int MaxNumberItemsInternal => ModExtensionCrate?.limit ?? 999999;
        private int FreeSlots => Mathf.Max(MaxNumberItemsInternal - Items.Count, 0);
        public List<Thing> StoredItems => Items;
        public int StoredItemsCount => Items.Count;
        public virtual bool CanReceiveIO => true;
        public virtual bool Powered => true;

        public bool ForbidPawnAccess => ModExtensionCrate?.forbidPawnAccess ?? false;

        IntVec3 IHaulDestination.Position => Position;

        Map IHaulDestination.Map => Map;
        public virtual bool HaulDestinationEnabled => Spawned && CanReceiveIO && !ForbidPawnAccess && !clearing.Ordered;

        bool IStoreSettingsParent.StorageTabVisible => true;

        public bool AdvancedIOAllowed => false;

        public IntVec3 GetPosition => Position;

        public StorageSettings GetSettings => settings;

        public LocalTargetInfo GetTargetInfo => this;

        public bool CanUseIOPort => true;

        private StorageOutputUtil outputUtil;

        protected Building_ColdStorage()
        {
            ports = new PortLinks(this);
            contents = new StoredContents(this);
            clearing = new StorageClearing(this);
        }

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
            foreach (Gizmo item in StorageSettingsClipboard.CopyPasteGizmosFor(settings))
            {
                yield return item;
            }
            if (CanUseIOPort && Find.Selector.SingleSelectedThing == this)
            {
                yield return new UI.Ports.PortCommand(this);
                yield break;
            }
            yield return new Command_Action
            {
                icon = RenameTex,
                action = () => Find.WindowStack.Add(new Dialog_RenameColdStorage(this)),
                hotKey = KeyBindingDefOf.Misc1,
                defaultLabel = "PRFRenameMassStorageUnitLabel".Translate(),
                defaultDesc = "PRFRenameMassStorageUnitDesc".Translate()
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
            if (newItem.holdingOwner == thingOwner) return;

            // A part that a port split off lies nowhere. It must not get lost, even above the limit.
            bool loose = !newItem.Spawned && newItem.holdingOwner == null;
            if (!loose && clearing.Ordered) return;
            if (newItem.stackCount < newItem.def.stackLimit)
                foreach (var item in contents.Index.OfDef(newItem.def))
                {
                    if (newItem.Destroyed) break;
                    if (item.stackCount < item.def.stackLimit && !StockReservations.Busy(Map, item))
                        item.TryAbsorbStack(newItem, true);
                }

            if (newItem.Destroyed) return;
            // The rest stays where it is until there is room.
            if (FreeSlots == 0 && !loose) return;
            newItem.holdingOwner?.Remove(newItem);
            // The loop above has already merged what fits.
            OwnerLimit(thingOwner) = Mathf.Max(MaxNumberItemsInternal, Items.Count + 1);
            thingOwner.TryAdd(newItem, false);
            ApplyLimit();

            if (Spawned) newItem.Position = Position;
            if (newItem.Spawned) newItem.DeSpawn();
        }

        // An older save can hold more. Those items stay, but no new stack enters.
        private void ApplyLimit()
        {
            if (thingOwner != null) OwnerLimit(thingOwner) = MaxNumberItemsInternal;
        }

        private bool HasRoomFor(Thing item) => item is { stackCount: > 0 } && !clearing.Ordered && (FreeSlots > 0 ||
            contents.Index.OfDef(item.def).Any(held => held.stackCount < held.def.stackLimit && held.CanStackWith(item)));

        // Lets several colonists deliver at the same time. The game subtracts what is on the way.
        public int SpaceRemainingFor(ThingDef stuff)
        {
            if (clearing.Ordered) return 0;
            // A free slot is enough for any load. Only a full archive has to look for partial stacks.
            if (FreeSlots > 0) return (int)Math.Min((long)FreeSlots * stuff.stackLimit, int.MaxValue);
            int space = 0;
            foreach (var item in contents.Index.OfDef(stuff))
                space += Mathf.Max(stuff.stackLimit - item.stackCount, 0);
            return space;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            ports.ExposeData();
            clearing.ExposeData();
            Scribe_Deep.Look(ref thingOwner, "thingowner", this);
            if (Scribe.mode is LoadSaveMode.LoadingVars or LoadSaveMode.PostLoadInit) contents.Forget();
            Scribe_Values.Look(ref uniqueName, "uniqueName");
            Scribe_Deep.Look(ref settings, "settings", this);
            ModExtensionCrate ??= def.GetModExtension<DefModExtension_Crate>();
            if (Scribe.mode == LoadSaveMode.PostLoadInit) ApplyLimit();
        }

        public override string GetInspectString()
        {
            var original = base.GetInspectString();
            var stringBuilder = new StringBuilder();
            if (!string.IsNullOrEmpty(original)) stringBuilder.AppendLine(original);
            stringBuilder.Append("PRF_TotalStacksNum".Translate(Items.Count));
            return stringBuilder.ToString();
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            PortConstruction.ReplaceStore(Map, this, null);
            if (!ProjectRimFactory_ModComponent.ModSupport_SOS2_MoveShip && !GravshipTransfer.Departing)
            {
                // The map keeps the contents and lays them out little by little.
                StorageClearings.On(Map).Keep(this.OccupiedRect(), thingOwner);
                thingOwner = new ThingOwner<Thing>(this);
                contents.Forget();
                ApplyLimit();
            }

            StorageClearings.On(Map).Deregister(clearing);
            // A ship keeps the cargo, but the archive leaves this map.
            PatchStorageUtil.GetPRFMapComponent(Map).DeRegisterColdStorageBuilding(this);
            base.DeSpawn(mode);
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
            base.SpawnSetup(map, respawningAfterLoad);
            PatchStorageUtil.GetPRFMapComponent(Map).RegisterColdStorageBuilding(this);
            StorageClearings.On(Map).Register(clearing);
            ModExtensionCrate ??= def.GetModExtension<DefModExtension_Crate>();
            ApplyLimit();
            outputUtil = new StorageOutputUtil(this);
        }

        public override void DrawGUIOverlay()
        {
            base.DrawGUIOverlay();
            if (Current.CameraDriver.CurrentZoom > CameraZoomRange.Close) return;
            if (GetComp<CompStorageDisplay>() == null)
                GenMapUI.DrawThingLabel(this, RenamableLabel + "\n\r" + GetUIThingLabel());
            else if (!uniqueName.NullOrEmpty())
                GenMapUI.DrawThingLabel(this, uniqueName);
        }

        public bool OutputItem(Thing item)
        {
            return outputUtil.OutputItem(item);
        }

        //-----------    For compatibility with Pick Up And Haul:    -----------
        //                  (not used internally in any way)
        // true if can store, capacity is how many can store (more than one stack possible)
        public bool CapacityAt(Thing thing, IntVec3 cell, Map map, out int capacity)
        {
            //Some Sanity Checks
            capacity = 0;
            if (thing == null || map == null || map != Map || !Spawned)
            {
                Log.Error("PRF DSU CapacityAt Sanity Check Error");
                return false;
            }
            if (!HaulDestinationEnabled || !settings.AllowedToAccept(thing)) return false;

            long room = (long)FreeSlots * thing.def.stackLimit;
            foreach (var item in contents.Index.OfDef(thing.def))
                if (item.stackCount < item.def.stackLimit && item.CanStackWith(thing))
                    room += item.def.stackLimit - item.stackCount;
            capacity = (int)Math.Min(room, int.MaxValue);
            return capacity > 0;
        }

        // ...The above? I think?  But without needing to know how many
        public bool StackableAt(Thing thing, IntVec3 cell, Map map)
        {
            return CapacityAt(thing, cell, map, out _);
        }

        public bool Accepts(Thing t)
        {
            if (!settings.AllowedToAccept(t)) return false;
            return t.ParentHolder == this || HaulDestinationEnabled && HasRoomFor(t);
        }

        StorageSettings IStoreSettingsParent.GetStoreSettings()
        {
            return settings;
        }

        StorageSettings IStoreSettingsParent.GetParentStoreSettings()
        {
            var fixedStorageSettings = def.building.fixedStorageSettings;
            if (fixedStorageSettings != null)
            {
                return fixedStorageSettings;
            }
            return StorageSettings.EverStorableFixedSettings();
        }

        public override void PostMake()
        {
            base.PostMake();
            settings = new StorageSettings(this);
            if (def.building.defaultStorageSettings != null)
            {
                settings.CopyFrom(def.building.defaultStorageSettings);
            }
        }

        public void HandleNewItem(Thing item)
        {
            if (!StockReservations.Busy(Map, item)) RegisterNewItem(item);
        }

        public void HandleMoveItem(Thing item)
        {
            if (item.holdingOwner == thingOwner) thingOwner.Remove(item);
        }

        public bool CanReceiveThing(Thing item)
        {
            return settings.AllowedToAccept(item) && CanReceiveIO && HasRoomFor(item);
        }

        public void GetChildHolders(List<IThingHolder> outChildren)
        {

        }

        public ThingOwner GetDirectlyHeldThings()
        {
            return thingOwner;
        }


        //Only used for Advanced IO
        public bool HoldsPos(IntVec3 pos)
        {
            return false;
        }

        public void Notify_SettingsChanged()
        {
            // Might allow us to cache StorageSettings
            // unsure about the potential gains / current load
        }
    }
}
