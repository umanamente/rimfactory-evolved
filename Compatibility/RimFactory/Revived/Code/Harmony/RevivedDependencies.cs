using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using static ProjectRimFactory.Common.RevivedCompatibility;
using static RimFactoryEvolved.CoreProvider;

namespace ProjectRimFactory.Common.HarmonyPatches;

[HarmonyPatch]
internal static class RevivedDependencies
{
    private static readonly Stack<Action> Undo = new();
    private static readonly HashSet<ModDependency> Supplied = new();
    private static readonly HashSet<ModMetaData> LegacyDefs = new();
    private static ModMetaData provider;
    private static bool refreshing;

    private static ModMetaData Active(string id) =>
        ModLister.GetActiveModWithIdentifier(id, ignorePostfix: true);

    private static IEnumerable<string> Before(ModMetaData mod) => mod.LoadBefore.Concat(mod.ForceLoadBefore);
    private static IEnumerable<string> After(ModMetaData mod) => mod.LoadAfter.Concat(mod.ForceLoadAfter);

    private static void Reset()
    {
        provider = null;
        Supplied.Clear();
        LegacyDefs.Clear();
        while (Undo.TryPop(out var undo))
            undo();
    }

    // Rebuild replaces the metadata objects. Recache also runs when a player edits
    // the active set without reopening the manager.
    [HarmonyPostfix, HarmonyPatch(typeof(ModLister), nameof(ModLister.RebuildModList))]
    private static void Rebuilt() => Refresh();

    [HarmonyPostfix, HarmonyPatch(typeof(ModsConfig), "RecacheActiveMods")]
    private static void ActiveSetChanged() => Refresh();

    internal static void Refresh()
    {
        if (refreshing)
            return;
        refreshing = true;
        try
        {
            Reset();
            var evolved = Active(Evolved);
            if (VersionControl.CurrentVersionStringWithoutBuild != "1.7" ||
                evolved == null || Active(Revived) != null || Active(Lite) != null)
                return;

            var mods = ModLister.AllInstalledMods.Where(m => m.Active).ToList();
            var candidates = mods.Where(m => m != evolved && !m.Official && m.Dependencies.Exists(NeedsProvider) &&
                !Contains(m.IncompatibleWith, Evolved) && !Contains(evolved.IncompatibleWith, m.PackageIdNonUnique))
                .ToList();
            if (candidates.Count == 0 ||
                mods.GroupBy(m => m.PackageIdNonUnique, StringComparer.OrdinalIgnoreCase).Any(g => g.Count() > 1))
                return;

            provider = evolved;
            var order = new AddonLoadOrder(mods.Select(m => m.PackageIdNonUnique));
            foreach (var mod in mods)
            {
                foreach (var id in Before(mod))
                    order.Add(mod.PackageIdNonUnique, id);
                foreach (var id in After(mod))
                    order.Add(id, mod.PackageIdNonUnique);
            }

            foreach (var mod in candidates)
                Resolve(mod, order);
        }
        catch (Exception ex)
        {
            Reset();
            Log.Error($"RimFactory Evolved could not resolve Revived dependencies: {ex}");
        }
        finally
        {
            refreshing = false;
        }
    }

    private static bool NeedsProvider(ModDependency dependency) =>
        CanSupply(dependency.packageId, dependency.alternativePackageIds,
            id => !string.IsNullOrWhiteSpace(id) && Active(id) != null);

    private static bool HasEvolvedSupport(ModMetaData mod)
    {
        if (Contains(Before(mod), Evolved) || Contains(After(mod), Evolved) ||
            mod.Dependencies.Any(d => Matches(d.packageId, Evolved) || Contains(d.alternativePackageIds, Evolved)))
            return true;

        var folders = mod.loadFolders;
        return folders != null && folders.DefinedVersions().SelectMany(folders.FoldersForVersion).Any(f =>
            Contains(f.requiredAnyOfPackageIds, Evolved) || Contains(f.requiredAllOfPackageIds, Evolved) ||
            Contains(f.disallowedAnyOfPackageIds, Evolved));
    }

    private static void Resolve(ModMetaData mod, AddonLoadOrder order)
    {
        var before = Contains(Before(mod), Revived);
        var after = Contains(After(mod), Revived);
        if (before && after)
            return;
        var knowsEvolved = HasEvolvedSupport(mod);
        if (!before && !after)
            before = Contains(Before(mod), Evolved);

        if (!order.TryOrder(mod.PackageIdNonUnique, before, out var needsRule))
            return;
        if (needsRule)
        {
            var normal = before ? mod.LoadBefore : mod.LoadAfter;
            var forced = before ? mod.ForceLoadBefore : mod.ForceLoadAfter;
            Include(Contains(forced, Revived) ? forced : normal);
        }

        foreach (var dependency in mod.Dependencies.Where(NeedsProvider))
        {
            // A fallback provider alone does not establish that this mod uses Revived's XML.
            if (!knowsEvolved && Matches(dependency.packageId, Revived))
                LegacyDefs.Add(mod);
            if (dependency.alternativePackageIds == null)
            {
                var created = dependency.alternativePackageIds = new List<string>();
                Undo.Push(() =>
                {
                    if (dependency.alternativePackageIds == created && created.Count == 0)
                        dependency.alternativePackageIds = null;
                });
            }
            Include(dependency.alternativePackageIds);
            var original = dependency.displayName;
            var label = $"{provider.Name} ({original})";
            dependency.displayName = label;
            Undo.Push(() =>
            {
                if (dependency.displayName == label)
                    dependency.displayName = original;
            });
            Supplied.Add(dependency);
        }
    }

    private static void Include(List<string> ids)
    {
        if (Contains(ids, Evolved))
            return;
        ids.Add(Evolved);
        Undo.Push(() => ids.Remove(Evolved));
    }

    // The game's UI prefers the installed primary package even when it is disabled.
    [HarmonyPostfix, HarmonyPatch(typeof(ModDependency), "Mod", MethodType.Getter)]
    private static void DisplayProvider(ModDependency __instance, ref ModMetaData __result)
    {
        if (provider != null && Supplied.Contains(__instance))
            __result = provider;
    }

    [HarmonyPostfix, HarmonyPatch(typeof(DirectXmlLoader), nameof(DirectXmlLoader.XmlAssetsInModFolder))]
    private static void AdaptDefinitions(ModContentPack mod, string folderPath, LoadableXmlAsset[] __result)
    {
        if (folderPath == "Defs/" && __result != null && LegacyDefs.Count != 0 && LegacyDefs.Contains(mod.ModMetaData))
            AdaptRequirements(__result.Select(asset => asset.xmlDoc));
    }
}
