using ProjectRimFactory.Storage;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Common.HarmonyPatches;

class Patch_Reachability_CanReach
{
    // The caller can distinguish a virtual route from a physical route.
    private static Thing canReachThing;

    public static bool CanReachThing(Thing thing)
    {
        bool result = thing == canReachThing;
        canReachThing = null;
        return result;
    }

    public static void Postfix(IntVec3 start, LocalTargetInfo dest, PathEndMode peMode, TraverseParms traverseParams,
        ref bool __result, Map ___map)
    {
        if (dest.Thing is not { def.category: ThingCategory.Item } thing) return;
        canReachThing = null;
        if (__result) return;

        if (FindPort(thing, ___map, start, traverseParams) == null) return;
        canReachThing = thing;
        __result = true;
    }

    // A virtual route is only usable if the same item can be issued from a
    // powered, free tray the requesting pawn can actually reach.
    internal static Building_AdvancedStorageUnitIOPort FindPort(Thing item, Map map, IntVec3 start,
        TraverseParms traverseParams)
    {
        var pawn = traverseParams.pawn;
        if (pawn?.Faction?.IsPlayer != true) return null;

        var component = PatchStorageUtil.GetPRFMapComponent(map);
        if (component == null || !item.Spawned || item.Map != map ||
            !component.ShouldHideItemsAtPos(item.Position) ||
            item.GetSlotGroup()?.parent is not Building_MassStorageUnit store ||
            store.Faction != pawn.Faction || !store.CanReceiveIO || !store.AdvancedIOAllowed ||
            store.ForbidPawnOutput || store.IsBurning() ||
            !store.StoredItems.Contains(item)) return null;

        Building_AdvancedStorageUnitIOPort best = null;
        float distance = float.PositiveInfinity;
        foreach (var port in component.GetAdvancedIOLocations.Values)
        {
            if (port.BoundStorageUnit != store || !port.Spawned || port.Map != map ||
                port.Faction != pawn.Faction || !port.CanGetNewItem || port.IsBurning() ||
                port.IsForbidden(pawn) || port.Position.IsForbidden(pawn)) continue;

            float candidateDistance = start.DistanceToSquared(port.Position);
            if (candidateDistance >= distance ||
                !map.reachability.CanReach(start, port.Position, PathEndMode.Touch, traverseParams)) continue;
            distance = candidateDistance;
            best = port;
        }
        return best;
    }
}
