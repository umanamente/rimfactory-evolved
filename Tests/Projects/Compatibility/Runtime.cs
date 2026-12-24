using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;
using RimWorld;
using Verse;
using static RimFactory.MachineTests.Packages;

namespace RimFactory.MachineTests;

internal static class Runtime
{
    internal static string Profile => GenFilePaths.SaveDataFolderPath;
    internal static void Write(string name, object value) =>
        File.WriteAllText(Path.Combine(Profile, name + ".json"),
            JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }));

    internal static void Observe(string run)
    {
        var states = LoadedModManager.RunningModsListForReading.Select(pack =>
        {
            var meta = ModLister.GetModWithIdentifier(pack.PackageId, true);
            return new PackageState(pack.PackageId, pack.RootDir,
                pack.foldersToLoadDescendingOrder.Select(p => Path.GetRelativePath(pack.RootDir, p).Replace('\\', '/')).ToArray(),
                pack.assemblies.loadedAssemblies.Select(a =>
                {
                    using var file = File.OpenRead(a.Location);
                    return new Module(a.Location, Convert.ToHexString(SHA256.HashData(file)));
                }).ToArray(), meta.VersionCompatible, DefDatabase<ThingDef>.AllDefsListForReading.Count(d => d.modContentPack == pack),
                meta.Dependencies.Where(d => !d.IsSatisfied).Select(d => d.packageId).ToArray());
        }).ToArray();
        if (GenCommandLine.TryGetCommandLineArg("rfe-language", out var language)) VerifyLocalization(language);
        Write("runtime", new RuntimeState(run, Environment.ProcessId, Profile, VersionControl.CurrentVersionStringWithRev,
            states, ModLister.AllInstalledMods.Select(m => m.PackageId).ToArray(),
            DefDatabase<ThingDef>.GetNamedSilentFail("PRF_IOPort_I")?.modContentPack.PackageId));
    }

    private static void VerifyLocalization(string expectedLanguage)
    {
        var active = LanguageDatabase.activeLanguage;
        if (active.folderName != expectedLanguage)
            throw new InvalidDataException($"Expected language {expectedLanguage}, got {active.folderName}");
        var evolved = LoadedModManager.RunningModsListForReading.SingleOrDefault(p => p.PackageId == Evolved);
        if (evolved == null) return;
        string language = expectedLanguage.Split(" (")[0];
        var keyed = new HashSet<string>();
        var fields = new HashSet<string>();
        foreach (string folder in evolved.foldersToLoadDescendingOrder)
        {
            string english = Path.Combine(folder, "Languages", "English", "Keyed");
            if (Directory.Exists(english))
                foreach (var path in Directory.EnumerateFiles(english, "*.xml", SearchOption.AllDirectories))
                    keyed.UnionWith(XDocument.Load(path).Root.Elements().Select(e => e.Name.LocalName));
            string injected = Path.Combine(folder, "Languages", language, "DefInjected");
            if (!Directory.Exists(injected)) continue;
            foreach (var path in Directory.EnumerateFiles(injected, "*.xml", SearchOption.AllDirectories))
            {
                string type = Path.GetRelativePath(injected, path).Split(Path.DirectorySeparatorChar)[0];
                if (type.EndsWith("Defs", StringComparison.Ordinal)) type = type[..^1];
                foreach (var field in XDocument.Load(path).Root.Elements()) fields.Add(type + "/" + field.Name.LocalName);
            }
        }
        var loaded = active.keyedReplacements.Where(kv => !kv.Value.isPlaceholder).Select(kv => kv.Key).ToHashSet();
        var missing = keyed.Except(loaded).Order().ToArray();
        var definitions = GenDefDatabase.AllDefTypesWithDatabases().SelectMany(type =>
            GenDefDatabase.GetAllDefsInDatabaseForDef(type).Select(def => type.Name + "/" + def.defName)).ToHashSet();
        var activeFields = fields.Where(field => definitions.Contains(field.Split('.')[0])).ToHashSet();
        var applied = active.defInjections.SelectMany(package => package.injections.Values
            .Where(injection => injection.injected && !injection.isPlaceholder)
            .Select(injection => package.defType.Name + "/" + injection.path)).ToHashSet();
        var unconfirmed = activeFields.Except(applied).Order().ToArray();
        Write("localization", new { Language = active.folderName, RequiredKeys = keyed.Count,
            LoadedKeys = keyed.Count - missing.Length, MissingKeys = missing,
            ActiveFields = activeFields.Count, AppliedFields = activeFields.Count - unconfirmed.Length,
            UnconfirmedFields = unconfirmed, OtherFields = fields.Except(activeFields).Order().ToArray() });
        if (missing.Length != 0) throw new InvalidDataException("Missing localization keys: " + string.Join(", ", missing));
        // Insanity historically shipped these optional adjectives in the Chinese catalog.
        string[] historical = ["ThingDef/PRFXComposite.stuffProps.stuffAdjective",
            "ThingDef/PRFYComposite.stuffProps.stuffAdjective", "ThingDef/PRFZComposite.stuffProps.stuffAdjective"];
        var unresolved = unconfirmed.Except(historical).ToArray();
        if (unresolved.Length != 0) throw new InvalidDataException("Unapplied translations: " + string.Join(", ", unresolved));
    }

    internal static void VerifyAddons(IEnumerable<string> ids, Action<bool, string> check)
    {
        foreach (string id in ids.Intersect(Addons))
        {
            var addon = ModLister.GetModWithIdentifier(id, true);
            var dep = addon.Dependencies.SingleOrDefault(d => Revived.Equals(d.packageId, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidDataException($"{id} expected Revived dependency, got: {string.Join(",", addon.Dependencies.Select(d => d.packageId))}");
            var provider = (ModMetaData)HarmonyLib.AccessTools.PropertyGetter(typeof(ModDependency), "Mod").Invoke(dep, null);
            check(dep.IsSatisfied && provider?.PackageId == Evolved &&
                dep.alternativePackageIds?.Contains(Evolved, StringComparer.OrdinalIgnoreCase) == true,
                $"{id} legacy requirement satisfied={dep.IsSatisfied} provider={provider?.PackageId}");
        }
    }
}
