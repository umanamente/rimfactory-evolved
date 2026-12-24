using ProjectRimFactory.Storage;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Common.HarmonyPatches;

class Patch_Reachability_CanReach
{
    public static void Postfix(IntVec3 start, LocalTargetInfo dest, TraverseParms traverseParams,
        ref bool __result, Map ___map)
    {
        if (__result || dest.Thing is not { def.category: ThingCategory.Item } thing) return;
        __result = FindPort(thing, ___map, start, traverseParams) != null;
    }

    // A virtual route is only usable if the same item can be issued from a
    // powered, free tray the requesting pawn can actually reach.
    internal static Building_AdvancedStorageUnitIOPort FindPort(Thing item, Map map, IntVec3 start,
        TraverseParms traverseParams)
    {
        return traverseParams.pawn?.Faction?.IsPlayer == true && StoreOf(item, map) is { } store
            ? FindPort(store, map, start, traverseParams)
            : null;
    }

    internal static Building_AdvancedStorageUnitIOPort FindPort(Building_MassStorageUnit store, Map map,
        IntVec3 start, TraverseParms traverseParams)
    {
        var pawn = traverseParams.pawn;
        if (pawn?.Faction?.IsPlayer != true || pawn.Map != map || !store.Spawned || store.Map != map ||
            store.Faction != pawn.Faction || !store.CanReceiveIO || !store.AdvancedIOAllowed ||
            store.ForbidPawnOutput || store.IsBurning()) return null;

        Building_AdvancedStorageUnitIOPort best = null;
        float distance = float.PositiveInfinity;
        foreach (var port in PatchStorageUtil.GetPRFMapComponent(map).GetAdvancedIOLocations.Values)
        {
            if (port.BoundStorageUnit != store || !port.CanGetNewItem) continue;
            float candidateDistance = start.DistanceToSquared(port.Position);
            if (candidateDistance >= distance ||
                !AdvancedIO_PatchHelper.CanUse(port, pawn, start, traverseParams)) continue;
            distance = candidateDistance;
            best = port;
        }
        return best;
    }

    // Whether a stored item can only be handed over by a port because the pawn cannot walk to it.
    internal static bool NeedsPort(Thing item, Pawn pawn)
    {
        return StoreOf(item, pawn.Map) != null &&
               !AdvancedIO_PatchHelper.CanWalkTo(pawn.Map, item.Position, pawn.Position, TraverseParms.For(pawn));
    }

    private static Building_MassStorageUnit StoreOf(Thing item, Map map)
    {
        return item is { Spawned: true } && item.Map == map &&
               PatchStorageUtil.GetPRFMapComponent(map)?.ShouldHideItemsAtPos(item.Position) == true &&
               item.GetSlotGroup()?.parent is Building_MassStorageUnit store && store.StoredItems.Contains(item)
            ? store
            : null;
    }
}
