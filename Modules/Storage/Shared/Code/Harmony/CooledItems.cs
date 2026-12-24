using HarmonyLib;
using ProjectRimFactory.Storage;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches;

// Items on a refrigerated storage unit or port have its temperature. Everything else keeps the one of the room.
[HarmonyPatch(typeof(Thing), nameof(Thing.AmbientTemperature), MethodType.Getter)]
internal static class CooledItems
{
    // ReSharper disable once UnusedMember.Local
    private static void Postfix(Thing __instance, ref float __result)
    {
        if (__instance.def.category != ThingCategory.Item || !__instance.Spawned) return;
        var building = __instance.Position.GetEdifice(__instance.Map);
        if (building is Building_MassStorageUnitPowered or Building_StorageUnitIOPort &&
            building.GetComp<CompStorageCooler>() is { } cooler) __result = cooler.Temperature;
    }
}
