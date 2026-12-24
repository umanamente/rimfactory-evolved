using System;
using HarmonyLib;
using ProjectRimFactory.Drones;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches;

// GenSpawn randomizes a stone chunk again when it returns to the map.
// Preserve its orientation only on a direct drone delivery of that same
// item. Let the normal spawn run, including its random number consumption.
[HarmonyPatch(typeof(Pawn_CarryTracker), nameof(Pawn_CarryTracker.TryDropCarriedThing),
    new[] { typeof(IntVec3), typeof(ThingPlaceMode), typeof(Thing), typeof(Action<Thing, int>) },
    new[] { ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Out, ArgumentType.Normal })]
internal static class Patch_DroneChunkDelivery
{
    private static void Prefix(Pawn_CarryTracker __instance, ThingPlaceMode mode, out (Thing item, Rot4 rotation) __state)
    {
        __state = default;
        if (mode == ThingPlaceMode.Direct && __instance.pawn is Pawn_Drone drone &&
            drone.CurJobDef == JobDefOf.HaulToCell && __instance.CarriedThing is { } item &&
            DroneCargo.KeepRotation(item.def))
            __state = (item, item.Rotation);
    }

    private static void Postfix(bool __result, Thing resultingThing, (Thing item, Rot4 rotation) __state)
    {
        if (__result && __state.item != null && ReferenceEquals(resultingThing, __state.item) && resultingThing.Spawned)
            resultingThing.Rotation = __state.rotation;
    }
}
