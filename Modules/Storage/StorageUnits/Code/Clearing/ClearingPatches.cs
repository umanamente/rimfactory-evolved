using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Storage;

// Nobody takes a storage unit apart while something is inside. The order itself stays.
[HarmonyPatch(typeof(WorkGiver_RemoveBuilding), nameof(WorkGiver_RemoveBuilding.HasJobOnThing))]
internal static class ClearingHoldsRemoval
{
    private static void Postfix(Thing t, ref bool __result)
    {
        if (__result && Holds(t)) __result = false;
    }

    internal static bool Holds(Thing thing)
    {
        if (thing is not IClearableStorage { Clearing: { Holds: true } clearing }) return false;
        JobFailReason.Is("RFE_Clearing_NotEmpty".Translate(ClearingText.Number(clearing.Left)));
        return true;
    }
}

// An order to move the building elsewhere packs it first.
[HarmonyPatch(typeof(WorkGiver_ConstructDeliverResources), "InstallJob")]
internal static class ClearingHoldsMove
{
    private static bool Prefix(Blueprint_Install install, ref Job __result)
    {
        if (!ClearingHoldsRemoval.Holds(install.MiniToInstallOrBuildingToReinstall)) return true;
        __result = null;
        return false;
    }
}
