using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.Common;
using ProjectRimFactory.Common.HarmonyPatches;
using ProjectRimFactory.Storage.UI.Ports;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Storage;

[StaticConstructorOnStartup]
public abstract class Building_StorageUnitIOBase : Building_Storage, IForbidPawnInputItem, IRenameable
{
    protected static readonly Texture2D IOModeTex = ContentFinder<Texture2D>.Get("PRFUi/IoIcon");

    public StorageIOMode Mode;
    private Building linkedStorageParentBuilding;
    private Thing waitingFor;
    internal Thing WaitingFor => waitingFor;
    internal Thing Destination => waitingFor ?? linkedStorageParentBuilding;
    private StorageSettings blocked;
    // The conditional hauling patches may still be inactive when the first
    // storage unit on this map is only a blueprint.
    bool IHaulDestination.HaulDestinationEnabled => !Closed && HaulDestinationEnabled;
    public ILinkableStorageParent boundStorageUnit => linkedStorageParentBuilding as ILinkableStorageParent;
    /// <summary>The linked unit if the port can reach it now. Every transfer uses this one.</summary>
    internal ILinkableStorageParent ReachableStorage =>
        PortLinks.Reaches(this, linkedStorageParentBuilding) ? boundStorageUnit : null;
    /// <summary>The unit is on another map or not placed. The link works again when both are on one map.</summary>
    internal bool Asleep => Spawned && linkedStorageParentBuilding != null && ReachableStorage == null;
    // Colonists must not bring items to a port that cannot send them on.
    private bool Closed => waitingFor != null || IOMode == StorageIOMode.Input && Asleep;
    private StorageSettings outputStoreSettings;
    private OutputSettings outputSettings;

    protected virtual IntVec3 WorkPosition => Position;

    protected CompPowerTrader PowerTrader;
    private int lastOutputTick = -1;
    private bool refreshingOutput;
    private PortDisplay display;
    private Thing refusedInput;
    private protected PickupWait pickupWait;
    protected virtual Thing QueuedDelivery => null;

    public override void DrawGUIOverlay()
    {
        base.DrawGUIOverlay();
        if (!PowerTrader.PowerOn) return;
        var issue = ReachableStorage?.CanReceiveIO != true
            ? MachineIssue.Link : MachineIssue.None;
        if (issue == MachineIssue.None && pickupWait.Draw(this)) return;
        var waiting = IOMode == StorageIOMode.Input ? refusedInput : QueuedDelivery;
        if (waiting?.Spawned != true || (IOMode == StorageIOMode.Input && waiting.Position != Position))
            waiting = null;
        MachineOverlay.Draw(this, issue, waiting == null ? MachineIssue.None : MachineIssue.Output, product: waiting);
    }

    protected abstract bool IsAdvancedPort { get; }

    protected virtual bool ShowLimitGizmo => true;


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
    /* TODO Check if we still need that
        public override string LabelNoCount => uniqueName ?? base.LabelNoCount;
        public override string LabelCap => uniqueName ?? base.LabelCap;
        */

    private bool forbidOnPlacement;
    protected bool ForbidOnPlacement => forbidOnPlacement;


    public override Graphic Graphic => IOMode == StorageIOMode.Input ?
        base.Graphic.GetColoredVersion(base.Graphic.Shader, def.GetModExtension<DefModExtension_StorageUnitIOPortColor>().inColor, Color.white) :
        base.Graphic.GetColoredVersion(base.Graphic.Shader, def.GetModExtension<DefModExtension_StorageUnitIOPortColor>().outColor, Color.white);

    public virtual StorageIOMode IOMode
    {
        get => Mode;
        set
        {
            if (Mode == value) return;
            Mode = value;
            Notify_NeedRefresh();
        }
    }

    public ILinkableStorageParent BoundStorageUnit
    {
        get => boundStorageUnit;
        set
        {
            LinkStorage(value);
            Notify_NeedRefresh();
        }
    }

    protected OutputSettings OutputSettings => outputSettings ??= new OutputSettings("IOPort_Minimum_UseTooltip", "IOPort_Maximum_UseTooltip");
        
    public virtual bool ForbidPawnInput
    {
        get
        {
            if (Closed) return true;
            if (IOMode != StorageIOMode.Output || !OutputSettings.UseMax) return false;
            //Only get currentItem if needed
            var currentItem = WorkPosition.GetFirstItem(Map);
            if (currentItem != null)
            {
                return OutputSettings.CountNeededToReachMax(currentItem.stackCount, currentItem.def.stackLimit) <= 0;
            }
            return false;
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref Mode, "mode");
        Scribe_References.Look(ref linkedStorageParentBuilding, "boundStorageUnit");
        Scribe_References.Look(ref waitingFor, "rfeWaitingForStorage");
        Scribe_Deep.Look(ref outputStoreSettings, "outputStoreSettings", this);
        Scribe_Deep.Look(ref outputSettings, "outputSettings", "IOPort_Minimum_UseTooltip", "IOPort_Maximum_UseTooltip");
        Scribe_Values.Look(ref uniqueName, "uniqueName");
        Scribe_Values.Look(ref forbidOnPlacement, "forbidOnPlacement");
    }
    public override string GetInspectString()
    {
        if (waitingFor != null) return base.GetInspectString() + "\n" + PortWindow.T("Waiting");
        if (Asleep) return base.GetInspectString() + "\n" + PortWindow.T("Far");
        if (OutputSettings.UseMin && OutputSettings.UseMax) 
            return base.GetInspectString() + "\n" + "IOPort_Minimum".Translate(OutputSettings.Min) + "\n" + "IOPort_Maximum".Translate(OutputSettings.Max);
        if (OutputSettings.UseMin && !OutputSettings.UseMax) 
            return base.GetInspectString() + "\n" + "IOPort_Minimum".Translate(OutputSettings.Min);
        if (!OutputSettings.UseMin && OutputSettings.UseMax) 
            return base.GetInspectString() + "\n" + "IOPort_Maximum".Translate(OutputSettings.Max);
        return base.GetInspectString();
    }


    public override void PostMake()
    {
        base.PostMake();
        PowerTrader = GetComp<CompPowerTrader>();
        outputStoreSettings = new StorageSettings(this);
    }

    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        if (!respawningAfterLoad) ConstructionTransition.Created(this, map);
        base.SpawnSetup(map, respawningAfterLoad);
        PowerTrader = GetComp<CompPowerTrader>();
        display = PortDisplay.For(def);

        // The unit can be on another map. The link then sleeps and wakes up when both are together again.
        if (linkedStorageParentBuilding is { Destroyed: true }) BoundStorageUnit = null;
        else boundStorageUnit?.RegisterPort(this);

        def.building.groupingLabel = LabelCapNoCount;
    }

    public override void PostMapInit()
    {
        base.PostMapInit();
        if (waitingFor == null) return;
        if (!PortConstruction.Available(waitingFor, Map) || !PortEndpoint.For(this).Accepts(waitingFor))
            waitingFor = null;
        RefreshStoreSettings();
    }

    protected override void ReceiveCompSignal(string signal)
    {
        base.ReceiveCompSignal(signal);
        if (signal == CompPowerTrader.PowerTurnedOnSignal)
        {
            Notify_NeedRefresh();
        }
    }

    public override void DeSpawn(DestroyMode destroyMode = DestroyMode.Vanish)
    {
        waitingFor = null;
        display?.Release();
        display = null;
        base.DeSpawn(destroyMode);
    }

    // A packed port keeps its link. Only a port that is gone for good leaves the storage unit.
    public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
    {
        base.Destroy(mode);
        if (Destroyed) boundStorageUnit?.DeregisterPort(this);
    }

    public override void Notify_MyMapRemoved()
    {
        base.Notify_MyMapRemoved();
        if (Destroyed) boundStorageUnit?.DeregisterPort(this);
    }

    internal void StorageLost()
    {
        linkedStorageParentBuilding = null;
        RefreshStoreSettings();
    }

    protected override void DrawAt(Vector3 drawLoc, bool flip = false)
    {
        if (display == null || !Spawned)
        {
            base.DrawAt(drawLoc, flip);
            return;
        }

        // Cover the map mesh only while we draw a replacement inside the recess.
        // The stack stays in its slot group with its normal labels and interactions.
        var item = Position.GetFirstItem(Map);
        var transfer = display.Prepare(IOMode, PowerTrader.PowerOn, item, out var sprite);
        if (display.CanBeReplaced && MachineView.Replaces(this))
        {
            base.DrawAt(drawLoc, flip);
            MachineView.Renderer.DrawPort(this, display.View(transfer, item, ReachableStorage as Building));
            return;
        }
        if (transfer.CoversItem(sprite.Material != null))
            drawLoc.y = AltitudeLayer.ItemImportant.AltitudeFor(1);
        base.DrawAt(drawLoc, flip);
        display.Draw(drawLoc, Rotation, transfer, item, sprite,
            ReachableStorage as Building);
    }

    private void RefreshInputWithLift()
    {
        var item = ReachableStorage != null && PowerTrader.PowerOn
            ? Position.GetFirstItem(Map) : null;
        // A merge can consume the entire stack. Resolve its graphic before that happens.
        var sprite = item != null && display != null ? PortSprite.Capture(item) : default;
        int count = item?.stackCount ?? 0;
        RefreshInput();
        refusedInput = item is { Spawned: true } && item.Position == Position ? item : null;
        if (item != null && (!item.Spawned || item.Position != Position || item.stackCount < count))
            display?.Receive(sprite, item);
    }

    protected void ShowDelivery() => display?.Deliver();

    protected void Notify_NeedRefresh()
    {
        RefreshStoreSettings();
        switch (IOMode)
        {
            case StorageIOMode.Input:
                RefreshInputWithLift();
                break;
            case StorageIOMode.Output:
                RefreshOutputOnce();
                break;
        }
    }

    public override void Notify_ReceivedThing(Thing newItem)
    {
        base.Notify_ReceivedThing(newItem);
        if (Mode == StorageIOMode.Input)
        {
            RefreshInputWithLift();
        }
        else if (!refreshingOutput && IOMode == StorageIOMode.Output && this is not Building_IOPusher &&
                 Scribe.mode == LoadSaveMode.Inactive && Current.ProgramState == ProgramState.Playing)
            ShowDelivery();
    }

    public override void Notify_LostThing(Thing newItem)
    {
        base.Notify_LostThing(newItem);
        if (Mode == StorageIOMode.Output)
        {
            RefreshOutputOnce();
        }
    }


    protected override void Tick()
    {
        base.Tick();
        if (!Spawned) return;
        if (this.IsHashIntervalTick(10) && (Mode != StorageIOMode.Output || lastOutputTick != Find.TickManager.TicksGame))
        {
            Notify_NeedRefresh();
        }
    }

    private void RefreshOutputOnce()
    {
        if (!Spawned || refreshingOutput) return;
        lastOutputTick = Find.TickManager.TicksGame;
        refreshingOutput = true;
        try
        {
            bool observe = display != null && PowerTrader.PowerOn && ReachableStorage != null;
            var before = observe ? WorkPosition.GetFirstItem(Map) : null;
            int count = before?.stackCount ?? 0;
            RefreshOutput();
            if (observe && Spawned && WorkPosition.GetFirstItem(Map) is { } after &&
                (after != before || after.stackCount > count))
                ShowDelivery();
        }
        finally
        {
            refreshingOutput = false;
        }
    }

    private void RefreshStoreSettings()
    {
        if (Closed)
        {
            settings = blocked ??= new StorageSettings(this);
        }
        else if (IOMode == StorageIOMode.Output)
        {
            settings = outputStoreSettings;
            if (boundStorageUnit != null && settings.Priority != boundStorageUnit.GetSettings.Priority)
            {
                //the setter of settings.Priority is expensive
                settings.Priority = boundStorageUnit.GetSettings.Priority;
            }
        }
        else if (boundStorageUnit != null)
        {
            settings = boundStorageUnit.GetSettings;
        }
        else
        {
            settings = new StorageSettings(this);
        }
    }

    protected virtual void RefreshInput()
    {
        pickupWait = default;
        if (!PowerTrader.PowerOn || Mode != StorageIOMode.Input || ReachableStorage is not { } storage) return;
        foreach (var item in WorkPosition.GetThingList(Map))
        {
            if (item.def.category != ThingCategory.Item || !storage.CanReceiveThing(item)) continue;
            if (StockReservations.Busy(Map, item))
            {
                pickupWait.Skipped(item);
                continue;
            }
            pickupWait = default;
            storage.HandleNewItem(item);
            return;
        }
    }

    protected bool ItemsThatSatisfyMin(ref List<Thing> itemCandidates, Thing currentItem)
    {
        if (currentItem != null)
        {
            itemCandidates = itemCandidates.Where(currentItem.CanStackWith).ToList();
            var minRequired = OutputSettings.UseMin ? outputSettings.Min : 0;
            var count = currentItem.stackCount;
            var i = 0;
            while (i < itemCandidates.Count && count < minRequired)
            {
                count += itemCandidates[i].stackCount;
                i++;
            }
            return OutputSettings.SatisfiesMin(count);
        }
        if (!OutputSettings.UseMin) return itemCandidates.Count != 0;
        // Do not drain an unrelated short stack just because a later type
        // can meet the minimum without the reserved stock.
        var group = itemCandidates.GroupBy(t => t.def)
            .FirstOrDefault(g => OutputSettings.SatisfiesMin(g.Sum(t => t.stackCount)));
        if (group == null) return false;
        itemCandidates = group.ToList();
        return true;
    }


    protected bool IsLiveOutputStack(Thing item, Thing current)
    {
        if (item == null || item.Destroyed || item.stackCount <= 0 || item == current || !settings.AllowedToAccept(item))
            return false;
        if (item.ParentHolder is Pawn_CarryTracker) return false;
        if (boundStorageUnit is Building_MassStorageUnit massStorage)
            return item.Spawned && item.Map == Map && massStorage.Map == Map
                && (item.Position == massStorage.Position || massStorage.HoldsPos(item.Position));
        if (boundStorageUnit is Building_ColdStorage coldStorage)
            return item.ParentHolder == coldStorage;
        return true;
    }

    // The filter looks inside a packed building, so the kind of the package decides nothing.
    private bool MayAllow(ThingDef def) => settings.filter.OnlySpecialFilters || settings.filter.Allows(def) ||
        typeof(MinifiedThing).IsAssignableFrom(def.thingClass);

    protected List<Thing> LiveOutputCandidates(Thing current)
    {
        var scan = new StockReservations.Scan(Map);
        bool Available(Thing item) => IsLiveOutputStack(item, current) &&
            (current == null || current.CanStackWith(item)) && pickupWait.Available(ref scan, item);

        IEnumerable<Thing> candidates = boundStorageUnit.StoredItems;
        var index = boundStorageUnit switch
        {
            Building_MassStorageUnit digital => digital.OutputIndex(),
            Building_ColdStorage archive => archive.OutputIndex(),
            _ => null
        };
        if (index != null) candidates = current != null ? index.OfDef(current.def) : index.Matching(MayAllow);

        if (current != null) return candidates.Where(Available).ToList();
        if (OutputSettings.UseMin) return candidates.Where(Available).ToList();

        // Once the first stack is placed, only stacks of its type can top it up.
        var first = index == null
            ? candidates.FirstOrDefault(Available)
            : index.First(MayAllow, Available);
        if (first == null) return [];
        if (first.stackCount >= OutputSettings.CountNeededToReachMax(0, first.def.stackLimit)) return [first];
        IEnumerable<Thing> sameDef = index?.OfDef(first.def) ?? candidates.Where(item => item?.def == first.def);
        return sameDef.Where(Available).ToList();
    }

    protected virtual void RefreshOutput()
    {
        pickupWait = default;
        if (!PowerTrader.PowerOn || GravshipTransfer.Landing || GravshipTransfer.Departing) return;
        var currentItem = WorkPosition.GetFirstItem(Map);
        if (ReachableStorage is not { CanReceiveIO: true }) return;
        if (currentItem != null && StockReservations.Busy(Map, currentItem))
        {
            pickupWait.Skipped(currentItem);
            return;
        }
        if (currentItem == null || (settings.AllowedToAccept(currentItem) &&
            OutputSettings.SatisfiesMax(currentItem.stackCount, currentItem.def.stackLimit)))
        {
            var candidates = LiveOutputCandidates(currentItem);
            if (ItemsThatSatisfyMin(ref candidates, currentItem))
            {
                foreach (var item in candidates)
                {
                    if (!IsLiveOutputStack(item, currentItem)) continue;
                    if (currentItem != null && !currentItem.CanStackWith(item)) continue;
                    int count = Math.Min(item.stackCount, OutputSettings.CountNeededToReachMax(
                        currentItem?.stackCount ?? 0, item.def.stackLimit));
                    if (count <= 0) break;
                    if (StockReservations.Busy(Map, item)) continue;
                    if (currentItem != null && StockReservations.Busy(Map, currentItem)) return;

                    pickupWait = default;
                    var cargo = item.SplitOff(count);
                    if (cargo == item) boundStorageUnit.HandleMoveItem(item);
                    if (currentItem == null)
                    {
                        currentItem = GenSpawn.Spawn(cargo, WorkPosition, Map);
                    }
                    else if (StockReservations.Busy(Map, currentItem) || !currentItem.TryAbsorbStack(cargo, true))
                    {
                        // Return any unabsorbed remainder, including partial refusals.
                        boundStorageUnit.HandleNewItem(cargo);
                        break;
                    }
                    if (currentItem.Destroyed || !OutputSettings.SatisfiesMax(currentItem.stackCount, currentItem.def.stackLimit))
                        break;
                }
            }
        }
        if (currentItem is not { Spawned: true } || currentItem.Position != WorkPosition ||
            currentItem.Map != Map || StockReservations.Busy(Map, currentItem)) return;
        // Return stock outside the filter or below the minimum.
        if ((!settings.AllowedToAccept(currentItem) || !OutputSettings.SatisfiesMin(currentItem.stackCount))
            && boundStorageUnit.CanReceiveThing(currentItem))
        {
            pickupWait = default;
            currentItem.SetForbidden(false, false);
            boundStorageUnit.HandleNewItem(currentItem);
            return;
        }
        // Return the excess only while storage has room.
        if (!OutputSettings.SatisfiesMax(currentItem.stackCount, currentItem.def.stackLimit) && boundStorageUnit.CanReceiveThing(currentItem))
        {
            var splitCount = -OutputSettings.CountNeededToReachMax(currentItem.stackCount, currentItem.def.stackLimit);
            if (splitCount > 0)
            {
                var returnThing = currentItem.SplitOff(splitCount);
                returnThing.SetForbidden(false, false);
                boundStorageUnit.HandleNewItem(returnThing);
            }
        }

        if (!StockReservations.Busy(Map, currentItem)) currentItem.SetForbidden(ForbidOnPlacement, false);
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (var gizmo in base.GetGizmos()) yield return gizmo;
        yield return new PortCommand(this, IOModeTex);
    }

    internal StorageSettings SettingsForCopy => outputStoreSettings;
    internal bool CanChangeDirection => this is Building_StorageUnitIOPort;
    internal bool SupportsLimits => ShowLimitGizmo;
    internal bool Accepts(ILinkableStorageParent store) =>
        store == null || store.CanUseIOPort && (!IsAdvancedPort || store.AdvancedIOAllowed);

    internal PortOptions Options => new(IOMode, OutputSettings.UseMin, OutputSettings.Min,
        OutputSettings.UseMax, OutputSettings.Max, forbidOnPlacement);

    // Both public setters refresh immediately. Commit the whole group before
    // any transfer can consult a mixture of old links and new directions.
    internal void ConfigurePort(ILinkableStorageParent store, PortOptions options)
    {
        if (CanChangeDirection) Mode = options.Direction;
        if (SupportsLimits && (IOMode == StorageIOMode.Output || !Spawned))
        {
            OutputSettings.UseMin = options.UseMin;
            OutputSettings.UseMax = options.UseMax;
            OutputSettings.Min = options.Min;
            OutputSettings.Max = options.Max;
            forbidOnPlacement = options.Forbid;
        }
        if (store != boundStorageUnit) LinkStorage(store);
    }

    private void LinkStorage(ILinkableStorageParent store)
    {
        waitingFor = null;
        boundStorageUnit?.DeregisterPort(this);
        linkedStorageParentBuilding = (Building)store;
        store?.RegisterPort(this);
    }

    internal void ConfigureDestination(Thing destination, PortOptions options)
    {
        ConfigurePort(destination as ILinkableStorageParent, options);
        waitingFor = destination is Blueprint_Build or Frame ? destination : null;
    }

    internal void RefreshPort() => Notify_NeedRefresh();

    public virtual bool OutputItem(Thing thing)
    {
        if (ReachableStorage?.CanReceiveIO != true) return false;
        return StorageOutputUtil.TryEject(thing, WorkPosition, Map, pos =>
        {
            if (pos == WorkPosition && settings.AllowedToAccept(thing) && OutputSettings.SatisfiesMin(thing.stackCount))
                return true;
            foreach (var t in Map.thingGrid.ThingsListAt(pos))
                if (t is Building_StorageUnitIOPort) return false;
            return true;
        });
    }
}
