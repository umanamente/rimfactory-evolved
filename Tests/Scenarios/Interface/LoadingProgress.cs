using System.Runtime.CompilerServices;
using HarmonyLib;
using ProjectRimFactory.Common;
using ProjectRimFactory.Storage.Editables;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

internal static class LoadingProgress
{
    public static void Run(Action<string> report)
    {
        var mod = LoadedModManager.GetMod<ProjectRimFactory_ModComponent>();
        var operations = mod.Settings.Patches.ToList();
        var type = AccessTools.TypeByName(
            "ilyvion.LoadingProgress.StartupImpact.Patches.ModContentPack_LoadPatches_Patches");
        if (type == null || operations.Count != 8)
            throw new InvalidOperationException("Expected Loading Progress and eight enabled XML settings operations.");

        // Startup Impact removes its Harmony hooks before the map opens. Check recorded ownership instead.
        var owners = (ConditionalWeakTable<PatchOperation, ModContentPack>)
            AccessTools.Field(type, "modContentPackTable").GetValue(null);
        int assigned = operations.Count(op => owners.TryGetValue(op, out var owner) && owner == mod.Content);
        int errors = Log.Messages.Count(m => m.text.Contains("Could not find mod content pack for"));
        report($"Loading Progress assigned={assigned}/{operations.Count} missing-owner errors={errors}");

        var store = ThingDef.Named("PRF_DigitalStorageUnit_I");
        var furnace = ThingDef.Named("PRF_FurnaceII");
        var quarries = new[] { ThingDef.Named("PRF_DeepQuarry_mkI"), ThingDef.Named("PRF_DeepQuarry_mkII") };
        if (store.GetModExtension<DefModExtension_Crate>().destroyContainsItems ||
            furnace.comps.Any(c => c is CompProperties_Refuelable) ||
            quarries.Any(q => q.comps.Any(c => c is CompProperties_CreatesInfestations) ||
                q.GetModExtension<ModExtension_Miner>().excludeOres?.Count > 0))
            throw new InvalidOperationException("Factory XML settings were not applied.");
        report("Storage, furnace and quarry settings applied");
        if (assigned != operations.Count || errors != 0)
            throw new InvalidOperationException("Loading Progress could not attribute the factory settings patches.");
    }
}
