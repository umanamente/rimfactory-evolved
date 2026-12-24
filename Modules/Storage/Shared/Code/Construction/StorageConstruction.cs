using System;
using System.Collections.Generic;
using System.Xml;
using HarmonyLib;
using ProjectRimFactory.Common;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Storage;

// Frame normally copies its filter after SpawnSetup, and only to IStorageGroupMember.
// Seed the actual destination before it registers with the map. An archive has no slot group.
[HarmonyPatch(typeof(Frame), nameof(Frame.CompleteConstruction))]
internal static class StorageConstruction
{
    [ThreadStatic] private static (Frame Frame, Map Map) completing;

    private static void Prefix(Frame __instance, out (Frame, Map) __state)
    {
        __state = completing;
        completing = __instance.DrawStorageTab ? (__instance, __instance.Map) : default;
    }

    private static void Finalizer((Frame, Map) __state) => completing = __state;

    private static bool Matches(Building building, Map map) =>
        completing.Frame is { } frame && completing.Map == map &&
        frame.BuildDef == building.def && frame.Position == building.Position;

    internal static void Apply(Building building, Map map, StorageSettings destination)
    {
        ConstructionTransition.Created(building, map);
        if (Matches(building, map) && completing.Frame.GetStoreSettings() is { } source)
            destination.CopyFrom(source);
    }

    internal static bool KeepStorageTab(Building building) =>
        Matches(building, building.Map) &&
        ((MainTabWindow_Inspect)MainButtonDefOf.Inspect.TabWindow).OpenTabType == typeof(ITab_Storage);
}

[HarmonyPatch]
internal static class ArchiveConstruction
{
    private const string ArchiveTag = "RFE_Archive";

    // The tag enables the frame's stock filter. An archive cannot join a slot group.
    [HarmonyPrefix, HarmonyPatch(typeof(StorageGroupUtility), nameof(StorageGroupUtility.StorageGroupMemberGizmos))]
    private static bool ShowGroupCommands(IStorageGroupMember member, ref IEnumerable<Gizmo> __result)
    {
        if (member.StorageGroupTag != ArchiveTag) return true;
        __result = [];
        return false;
    }

    // Existing saves specify the old blueprint class explicitly, overriding the new def.
    [HarmonyPostfix, HarmonyPatch(typeof(BackCompatibility), nameof(BackCompatibility.GetBackCompatibleType))]
    private static void UpgradeBlueprint(XmlNode node, ref Type __result)
    {
        if (__result == typeof(Blueprint_Build) && node?["def"]?.InnerText == "Blueprint_PRF_ColdStorageUnit_I")
            __result = typeof(Blueprint_Storage);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Blueprint_Storage), nameof(Blueprint_Storage.ExposeData))]
    private static void LoadBlueprint(Blueprint_Storage __instance)
    {
        if (Scribe.mode == LoadSaveMode.PostLoadInit && __instance.settings == null &&
            __instance.BuildDef?.building?.storageGroupTag == ArchiveTag)
            __instance.settings = Defaults(__instance.BuildDef, __instance);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Frame), nameof(Frame.ExposeData))]
    private static void LoadFrame(Frame __instance)
    {
        if (Scribe.mode == LoadSaveMode.PostLoadInit && __instance.storageSettings == null &&
            __instance.StorageGroupTag == ArchiveTag)
            __instance.storageSettings = Defaults(__instance.BuildDef, null);
    }

    private static StorageSettings Defaults(ThingDef def, IStoreSettingsParent owner)
    {
        var settings = new StorageSettings(owner);
        if (def.building.defaultStorageSettings is { } defaults) settings.CopyFrom(defaults);
        return settings;
    }
}
