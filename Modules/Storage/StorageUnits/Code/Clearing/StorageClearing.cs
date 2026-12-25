using System.Collections.Generic;
using ProjectRimFactory.Storage.Editables;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Storage;

internal enum ClearingMode { Wait, Unload, Destroy }

/// <summary>A storage unit that asks what to do with its contents before it is deconstructed or packed.</summary>
internal interface IClearableStorage
{
    StorageClearing Clearing { get; }
    List<Thing> StoredItems { get; }
    string RenamableLabel { get; }
}

/// <summary>
/// The answer of the player for one storage unit. An order to deconstruct or pack it closes the storage.
/// The order waits until the contents are gone, whichever way the player chose.
/// </summary>
internal sealed class StorageClearing(Building building)
{
    private bool ordered;
    private ClearingMode mode;
    private int total;

    internal Building Building => building;
    internal IClearableStorage Storage => (IClearableStorage)building;
    internal ClearingMode Mode => mode;
    internal int Left => Storage.StoredItems.Count;
    /// <summary>Stacks at the moment when the current work began.</summary>
    internal int Total => total;

    /// <summary>The free cells around, for the preview and for unloading.</summary>
    internal ClearingCells Cells;
    internal int RetryAt;
    /// <summary>Nothing around has room for the rest. The search starts again after a while.</summary>
    internal bool Blocked;

    /// <summary>Packing covers both the order to pack and the order to move the building elsewhere.</summary>
    internal bool Packing => building.Spawned &&
        building.Map.designationManager.DesignationOn(building, DesignationDefOf.Deconstruct) == null;

    /// <summary>There is an order. The storage takes nothing new, but it still gives everything out.</summary>
    internal bool Ordered
    {
        get
        {
            if (!building.Spawned || building.Faction != Faction.OfPlayer) return false;
            var orders = building.Map.designationManager;
            return orders.DesignationOn(building, DesignationDefOf.Deconstruct) != null ||
                orders.DesignationOn(building, DesignationDefOf.Uninstall) != null ||
                InstallBlueprintUtility.ExistingBlueprintFor(building) != null;
        }
    }

    /// <summary>The order has to wait, because there is still something inside.</summary>
    internal bool Holds => Left > 0 && Ordered;

    // The player can choose in the mod settings that every order starts to unload at once.
    private ClearingMode StartMode => building.def.GetModExtension<DefModExtension_Crate>()?.destroyContainsItems == true
        ? ClearingMode.Wait : ClearingMode.Unload;

    /// <summary>Follows orders that the player or another mod gave or took back.</summary>
    internal void Follow()
    {
        bool now = Ordered;
        if (now != ordered)
        {
            ordered = now;
            Choose(now ? StartMode : ClearingMode.Wait);
        }
        // A late stack must not share the fate of the others without a new answer.
        if (mode != ClearingMode.Wait && Left == 0) Choose(ClearingMode.Wait);
    }

    internal void Choose(ClearingMode choice)
    {
        // The player may answer while the game is paused, before the storage noticed the order.
        ordered = Ordered;
        mode = choice;
        total = Left;
        Blocked = false;
        RetryAt = 0;
        Cells = null;
    }

    internal void CancelOrder()
    {
        var orders = building.Map.designationManager;
        foreach (var def in new[] { DesignationDefOf.Deconstruct, DesignationDefOf.Uninstall })
            if (orders.DesignationOn(building, def) is { } order) orders.RemoveDesignation(order);
        InstallBlueprintUtility.CancelBlueprintsFor(building);
        Follow();
    }

    internal void ExposeData()
    {
        Scribe_Values.Look(ref ordered, "rfeClearingOrdered");
        Scribe_Values.Look(ref mode, "rfeClearingMode");
        Scribe_Values.Look(ref total, "rfeClearingTotal");
    }
}
