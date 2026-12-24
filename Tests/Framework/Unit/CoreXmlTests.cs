using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml;
using System.Xml.Linq;
using Xunit;
using static RimFactoryEvolved.CoreProvider;

namespace ProjectRimFactory.Tests
{
    public class CoreXmlTests
    {
        private const string DroneStationClass = "ProjectRimFactory.Drones.Building_DroneStationRefuelable";
        private const string DroneStationExtension = "ProjectRimFactory.Drones.DefModExtension_DroneStation";

        private static readonly string ModRoot = typeof(CoreXmlTests).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(attribute => attribute.Key == "ModRoot").Value;

        public static IEnumerable<object[]> SupportedVersions =>
            XDocument.Load(Path.Combine(ModRoot, "About", "About.xml")).Root
                .Element("supportedVersions").Elements("li")
                .Select(version => new object[] { version.Value.Trim() });

        [Theory]
        [InlineData("Defs", "Defs")]
        [InlineData("Patches", "Patch")]
        public void CoreXmlHasTheExpectedRoot(string section, string expectedRoot)
        {
            var files = LoadFolders().Elements().Elements("li").Select(FolderPath).Distinct()
                .SelectMany(folder => XmlFiles(Path.Combine(folder, section)));
            var errors = new List<string>();

            foreach (string file in files)
            {
                string relativePath = Path.GetRelativePath(ModRoot, file);
                try
                {
                    var root = XDocument.Load(file).Root.Name;
                    if (root != expectedRoot)
                    {
                        errors.Add($"{relativePath}: expected <{expectedRoot}>, found <{root}>.");
                    }
                }
                catch (XmlException error)
                {
                    errors.Add($"{relativePath}: {error.Message}");
                }
            }

            Assert.True(errors.Count == 0, string.Join(Environment.NewLine, errors));
        }

        [Theory]
        [MemberData(nameof(SupportedVersions))]
        public void CoreDroneDefsAreWiredTogether(string version)
        {
            var defs = CoreDefs(version);
            var drone = RequireDef(defs, "ThingDef", "PRFDrone");
            Assert.Equal("ProjectRimFactory.Drones.Pawn_Drone", ThingClass(defs, drone));
            Assert.Equal("PRFDrone", Value(RequireDef(defs, "PawnKindDef", "PRFDroneKind").Element("race")));

            var race = drone.Element("race");
            RequireDef(defs, "ThinkTreeDef", Value(race?.Element("thinkTreeMain")));
            RequireDef(defs, "ThinkTreeDef", Value(race?.Element("thinkTreeConstant")));

            Assert.Equal("ProjectRimFactory.Drones.AI.JobDriver_ReturnToStation",
                Value(RequireDef(defs, "JobDef", "PRFDrone_ReturnToStation").Element("driverClass")));
            Assert.Equal("ProjectRimFactory.Drones.AI.JobDriver_SelfTerminate",
                Value(RequireDef(defs, "JobDef", "PRFDrone_SelfTerminate").Element("driverClass")));

            foreach (string name in new[] { "PRF_MiniHelper", "PRF_MiniDroneColumn" })
            {
                var station = RequireDef(defs, "ThingDef", name);
                Assert.Equal(DroneStationClass, ThingClass(defs, station));
                Assert.Contains(station.Elements("modExtensions").Elements("li"),
                    extension => (string)extension.Attribute("Class") == DroneStationExtension);
            }
        }

        [Theory]
        [MemberData(nameof(SupportedVersions))]
        public void CoreStorageDefsUseTheirStorageClasses(string version)
        {
            var defs = CoreDefs(version);
            var crate = RequireDef(defs, "ThingDef", "PRF_WoodCrate_I");
            Assert.Equal("ProjectRimFactory.Storage.Building_Crate", ThingClass(defs, crate));

            var digitalStorage = RequireDef(defs, "ThingDef", "PRF_DigitalStorageUnit_I");
            Assert.Equal("ProjectRimFactory.Storage.Building_MassStorageUnitPowered", ThingClass(defs, digitalStorage));
            Assert.Contains(digitalStorage.Elements("modExtensions").Elements("li"),
                extension => (string)extension.Attribute("Class") ==
                    "ProjectRimFactory.Storage.Editables.DefModExtension_CanUseStorageIOPorts");

            var port = RequireDef(defs, "ThingDef", "PRF_IOPort_I");
            Assert.Equal("ProjectRimFactory.Storage.Building_StorageUnitIOPort", ThingClass(defs, port));
        }

        [Theory]
        [InlineData("ExtraStoneShared", "Kura.ExtraStone,Kura.ExtraStoneCupro", null, null, "PRF_Excavate_Anorthosite.label")]
        [InlineData("VanillaBrewingExpanded", "VanillaExpanded.VBrewE", null, null, "Brew_VBE_Gin.label")]
        [InlineData("VanillaBrewingAndPlants", null, "VanillaExpanded.VBrewE,VanillaExpanded.VPlantsE", null, "Brew_VBE_Cider.label")]
        [InlineData("VanillaFishingExpanded", "VanillaExpanded.VCEF", null, "Ludeon.RimWorld.Odyssey", "PRF_MiniHelperFishing.label")]
        [InlineData("Fridges", "rimfridge.kv.rw,Owlchemist.FridgeUtilities", null, null, "PRFCoolDSU.label")]
        [InlineData("Insanity", "com.spdskatr.projectrimfactory.insanity", null, null, "PaperclipProduction.label")]
        [InlineData("Drones", "spdskatr.projectrimfactory.drones", null, null, "CaretakerDroneStation.label")]
        public void CompatibilityTranslationsRequireTheSameModsAsTheirDefs(
            string folder, string any, string all, string excluded, string key)
        {
            var versionFolders = LoadFolders().Element("v1.7").Elements("li");
            var entry = Assert.Single(versionFolders, item => Value(item) == $"Compatibility/{folder}");
            Assert.Equal(any, (string)entry.Attribute("IfModActive"));
            Assert.Equal(all, (string)entry.Attribute("IfModActiveAll"));
            Assert.Equal(excluded == null ? [] : new[] { excluded },
                Ids(entry, "IfModNotActive").Except(new[] { Revived, Lite }));
            Assert.Contains(key, RussianDefKeys(FolderPath(entry)));
            Assert.DoesNotContain(key, versionFolders.Where(item => Loads(item))
                .SelectMany(item => RussianDefKeys(FolderPath(item))));
        }

        private static string[] Ids(XElement entry, string condition) =>
            ((string)entry.Attribute(condition) ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries);

        private static bool Loads(XElement entry, params string[] active)
        {
            bool Active(string id) => active.Contains(id, StringComparer.OrdinalIgnoreCase);
            var any = Ids(entry, "IfModActive");
            return (any.Length == 0 || any.Any(Active)) && Ids(entry, "IfModActiveAll").All(Active) &&
                   !Ids(entry, "IfModNotActive").Any(Active);
        }

        [Fact]
        public void ConflictsIsolateEveryGameplayFolderIncludingAllIntegrations()
        {
            var entries = LoadFolders().Element("v1.7").Elements("li").ToArray();
            var conflict = Assert.Single(entries, e => Value(e) == "Conflict");
            var ids = new[] { Revived, Lite };
            Assert.Equal(ids, Ids(conflict, "IfModActive"));
            foreach (var file in new[] { "About.xml", "Manifest.xml" })
            {
                var root = XDocument.Load(Path.Combine(ModRoot, "About", file)).Root;
                Assert.Equal(ids, root.Element("incompatibleWith").Elements("li").Select(Value));
            }

            var integrations = entries.Except(new[] { conflict })
                .SelectMany(e => Ids(e, "IfModActive").Concat(Ids(e, "IfModActiveAll")))
                .Where(id => id != "Ludeon.RimWorld.Odyssey").Append(Evolved).ToArray();
            string[] Folders(params string[] active) => entries.Where(e => Loads(e, active)).Select(Value).ToArray();
            Assert.Equal(new[] { "/", "1.7" }, Folders(Evolved, Revived + ".other"));
            Assert.Equal(new[] { "/", "1.7", "Compatibility/Drones" }, Folders(Evolved, Revived + ".drones"));
            Assert.Equal(entries.Where(e => e != conflict).Select(Value), Folders(integrations));
            Assert.DoesNotContain("Compatibility/VanillaFishingExpanded",
                Folders(integrations.Append("Ludeon.RimWorld.Odyssey").ToArray()));
            foreach (string id in ids)
            {
                Assert.Equal(new[] { "Conflict" }, Folders(Evolved, id));
                Assert.Equal(new[] { "Conflict" }, Folders(integrations.Prepend(id).ToArray()));
            }
            Assert.Equal(new[] { "Conflict" }, Folders(Lite, Evolved, Revived));
        }

        [Fact]
        public void ConflictDialogUsesMatchingIndependentCatalogs()
        {
            Dictionary<string, string> Catalog(string language) => XDocument.Load(
                Path.Combine(ModRoot, "Conflict", "Languages", language, "Keyed", "Conflict.xml"))
                .Root.Elements().ToDictionary(e => e.Name.LocalName, Value);

            var english = Catalog("English");
            var russian = Catalog("Russian");
            Assert.Equal(english.Keys.Order(), russian.Keys.Order());
            Assert.Equal("Отключить Revived и перезапустить", russian["RFE.Conflict.Disable"]);
            foreach (var (key, value) in english)
            {
                Assert.StartsWith("RFE.Conflict.", key);
                Assert.False(string.IsNullOrWhiteSpace(value) || string.IsNullOrWhiteSpace(russian[key]));
                Assert.Equal(value.Contains("{0}"), russian[key].Contains("{0}"));
            }
        }

        [Fact]
        public void LoadFoldersNameOnlySupportedVersions()
        {
            // The game refuses to upload the mod otherwise.
            var supported = XDocument.Load(Path.Combine(ModRoot, "About", "About.xml")).Root
                .Element("supportedVersions").Elements("li").Select(version => "v" + version.Value.Trim());
            Assert.Equal(supported, LoadFolders().Elements().Select(version => version.Name.LocalName));
        }

        [Fact]
        public void LegacyTranslationsAreAbsentFromTheLoadFolders()
        {
            var currentKeys = LoadFolders().Element("v1.7").Elements("li")
                .SelectMany(item => RussianDefKeys(FolderPath(item))).ToHashSet();
            Assert.DoesNotContain("Brew_VBE_AmbrandyNormal.label", currentKeys);
            Assert.DoesNotContain("IndustrialStorageUnit.label", currentKeys);
            Assert.DoesNotContain("AIResearchBench.label", currentKeys);
        }

        private static IEnumerable<string> RussianDefKeys(string folder) =>
            XmlFiles(Path.Combine(folder, "Languages", "Russian", "DefInjected"))
                .SelectMany(file => XDocument.Load(file).Root.Elements())
                .Select(key => key.Name.LocalName);


        private static XElement LoadFolders() => XDocument.Load(Path.Combine(ModRoot, "LoadFolders.xml")).Root;

        private static string FolderPath(XElement folder) => Path.Combine(ModRoot, Value(folder).TrimStart('/'));

        private static IEnumerable<string> XmlFiles(string directory) => Directory.Exists(directory)
            ? Directory.EnumerateFiles(directory, "*.xml", SearchOption.AllDirectories)
            : Array.Empty<string>();

        private static XElement[] CoreDefs(string version)
        {
            var files = new Dictionary<string, string>(StringComparer.Ordinal);
            var folders = Assert.Single(LoadFolders().Elements($"v{version}")).Elements("li");

            // A later load folder replaces an earlier file at the same relative path.
            foreach (string folder in folders.Where(entry => Loads(entry)).Select(FolderPath))
            {
                string defsPath = Path.Combine(folder, "Defs");
                foreach (string file in XmlFiles(defsPath))
                {
                    files[Path.GetRelativePath(defsPath, file)] = file;
                }
            }

            return files.Values.SelectMany(file => XDocument.Load(file).Root.Elements()).ToArray();
        }

        private static XElement RequireDef(IEnumerable<XElement> defs, XName type, string name)
        {
            var matches = defs.Where(def => def.Name == type && Value(def.Element("defName")) == name &&
                !string.Equals((string)def.Attribute("Abstract"), "true", StringComparison.OrdinalIgnoreCase)).ToArray();
            Assert.True(!string.IsNullOrEmpty(name) && matches.Length == 1,
                $"Expected one concrete {type} named '{name}', found {matches.Length}.");
            return matches[0];
        }

        private static string ThingClass(IEnumerable<XElement> defs, XElement def)
        {
            var parents = new HashSet<string>(StringComparer.Ordinal);
            var name = Value(def.Element("defName"));

            while (def.Element("thingClass") == null)
            {
                string parentName = (string)def.Attribute("ParentName");
                Assert.True(!string.IsNullOrWhiteSpace(parentName) && parents.Add(parentName),
                    $"Could not resolve thingClass for {name} at parent '{parentName}'.");
                var matches = defs.Where(candidate => candidate.Name == "ThingDef" &&
                    (string)candidate.Attribute("Name") == parentName).ToArray();
                Assert.True(matches.Length == 1,
                    $"Expected one ThingDef parent '{parentName}' for {name}, found {matches.Length}.");
                def = matches[0];
            }

            return Value(def.Element("thingClass"));
        }

        private static string Value(XElement element) => element?.Value.Trim();
    }
}
