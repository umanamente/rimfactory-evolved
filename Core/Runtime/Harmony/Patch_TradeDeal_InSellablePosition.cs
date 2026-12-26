using HarmonyLib;
using ProjectRimFactory.Storage;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches
{

    [HarmonyPatch(typeof(TradeDeal), "InSellablePosition")]
    class Patch_TradeDeal_InSellablePosition
    {
        public static bool Prefix(Thing t, out string reason, ref bool __result)
        {
            if (!t.Spawned && t.MapHeld != null)
            {
                if (t.ParentHolder is Building_ColdStorage { Spawned: true, Powered: true })
                {
                    reason = null;
                    __result = true;
                    return false;
                }
            }
            else if (t.MapHeld is null)
            {
                Log.Warning($"[RimFactory Evolved] {t} is offered for trade, but it is on no map. Please use \"Report a problem\" in the options of the mod.");
            }


            reason = null;
            return true;
        }


    }
}
