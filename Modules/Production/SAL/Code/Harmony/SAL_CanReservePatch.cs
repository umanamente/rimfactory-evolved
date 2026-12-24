using HarmonyLib;
using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Common.HarmonyPatches;

[HarmonyPatch]
internal static class Patch_CanReserve_SAL
{
    private static Building_AutoMachineTool OperatorFor(Thing thing)
    {
        if (thing is not Building { Spawned: true } bench) return null;
        var cell = bench.InteractionCell;
        if (!cell.InBounds(bench.Map)) return null;

        var machine = cell.GetFirstThing<Building_AutoMachineTool>(bench.Map);
        return machine != null && machine.IsTarget(bench) ? machine : null;
    }

    [HarmonyPostfix, HarmonyPatch(typeof(BreakdownManager), nameof(BreakdownManager.Notify_BrokenDown))]
    private static void BrokenDown(Thing thing) => OperatorFor(thing)?.NotifyBenchConditionChanged();

    [HarmonyPostfix, HarmonyPatch(typeof(BreakdownManager), nameof(BreakdownManager.Notify_Repaired))]
    private static void Repaired(Thing thing) => OperatorFor(thing)?.NotifyBenchConditionChanged();

    [HarmonyPostfix, HarmonyPatch(typeof(Blueprint_Install), nameof(Blueprint_Install.SpawnSetup))]
    private static void InstallOrdered(Blueprint_Install __instance, bool respawningAfterLoad)
    {
        if (!respawningAfterLoad && __instance.Spawned)
            OperatorFor(__instance.MiniToInstallOrBuildingToReinstall)?.RefreshReservation();
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Blueprint_Install), nameof(Blueprint_Install.DeSpawn))]
    private static void InstallRemoved(Blueprint_Install __instance) =>
        OperatorFor(__instance.MiniToInstallOrBuildingToReinstall)?.RefreshReservation();

    [HarmonyPostfix, HarmonyPatch(typeof(DesignationManager), nameof(DesignationManager.AddDesignation))]
    private static void RemovalOrdered(Designation newDes) => RemovalChanged(newDes);

    [HarmonyPostfix, HarmonyPatch(typeof(DesignationManager), nameof(DesignationManager.RemoveDesignation))]
    private static void RemovalCancelled(Designation des) => RemovalChanged(des);

    private static void RemovalChanged(Designation order)
    {
        if (order.def == DesignationDefOf.Uninstall || order.def == DesignationDefOf.Deconstruct)
            OperatorFor(order.target.Thing)?.RefreshReservation();
    }

    [HarmonyPrefix, HarmonyPatch(typeof(MinifyUtility), nameof(MinifyUtility.MakeMinified))]
    private static void BeforePacking(Thing thing, out Building_AutoMachineTool __state)
    {
        // Both uninstalling and hauling a bench to a new site go through MakeMinified.
        __state = !GravshipTransfer.Departing && thing.def.hasInteractionCell ? OperatorFor(thing) : null;
    }

    [HarmonyPostfix, HarmonyPatch(typeof(MinifyUtility), nameof(MinifyUtility.MakeMinified))]
    private static void AfterPacking(MinifiedThing __result, Building_AutoMachineTool __state)
    {
        if (__result != null) __state?.PackWithBench();
    }

    [HarmonyPrefix, HarmonyPatch(typeof(MinifyUtility), nameof(MinifyUtility.Uninstall))]
    private static void BeforeUninstall(Thing th, out Map __state)
    {
        __state = th is Building_AutoMachineTool || OperatorFor(th) != null ? th.Map : null;
    }

    [HarmonyPostfix, HarmonyPatch(typeof(MinifyUtility), nameof(MinifyUtility.Uninstall))]
    private static void AfterUninstall(Thing th, Map __state, MinifiedThing __result)
    {
        // Uninstall can return an unplaced package when the other package or the
        // refunded ingredients took the last free cell. Keep both on the source map.
        if (__state != null && __result is { Spawned: false, Destroyed: false, ParentHolder: null })
            __state.GetComponent<PRFMapComponent>().KeepUnplacedItem(__result, th.Position);
    }

    [HarmonyPrefix, HarmonyPatch(typeof(Building), nameof(Building.DeSpawn))]
    private static void Detach(Building __instance, DestroyMode mode)
    {
        if (GravshipTransfer.Departing || !__instance.def.hasInteractionCell) return;
        var machine = OperatorFor(__instance);
        if (machine == null) return;
        machine.NotifyBenchRemoved();
        if (mode == DestroyMode.Deconstruct) machine.PackWithBench();
    }

    // While a worker is coming to pack the bench, its bills still belong to the assembler.
    [HarmonyPrefix, HarmonyPatch(typeof(WorkGiver_DoBill), nameof(WorkGiver_DoBill.JobOnThing))]
    private static bool CanStartBill(Thing thing) => thing is not Building_WorkTable || OperatorFor(thing) == null;

    // Forced orders bypass the reservation list. Keep the vanilla result for repairs and moves.
    [HarmonyPostfix, HarmonyPatch(typeof(ReservationUtility), nameof(ReservationUtility.CanReserve))]
    private static void CanReserve(Pawn p, LocalTargetInfo target, bool ignoreOtherReservations, ref bool __result)
    {
        if (__result && ignoreOtherReservations && p != PRFGameComponent.PRF_StaticPawn
            && OperatorFor(target.Thing) != null && !SAL_TargetBench.NeedsWorker(target.Thing))
            __result = false;
    }
}
