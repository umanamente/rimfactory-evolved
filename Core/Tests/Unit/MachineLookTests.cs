using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using ProjectRimFactory.Skins;
using Xunit;

namespace ProjectRimFactory.Tests;

// A new picture or shader must get a row in the player's table, or be listed here as not part of a machine.
public class MachineLookTests
{
    private static readonly string[] OtherModules =
        ["Core", "Modules/Components", "Modules/Infrastructure/FloorSigns", "Modules/Infrastructure/Floors", "Modules/Memorials"];

    // Buttons, window icons and items.
    private static readonly string[] OtherPictures =
    [
        "Common/RFE_PackedDrone", "Drones/Control", "Drones/LaunchControl", "Drones/RecallControl",
        "PRFUi/HarvesterModeBoth", "PRFUi/HarvesterModeMilking", "PRFUi/HarvesterModeShearing", "PRFUi/IoIcon",
        "PRFUi/Lamp", "PRFUi/LampMagenta", "PRFUi/LampMixed", "PRFUi/StorageCommand", "PRFUi/dsu", "PRFUi/dsuBlocked",
        "Resources/PRF_FishFood", "SAL3/datadisk", "SAL3/datadisk_m", "Storage/Appearance", "Transit/BatchCollect",
        "Transit/BatchCommand", "Transit/BatchFill", "Transit/BatchPass", "Transit/ExtractionCommand",
        "Transit/ExtractionWork", "Transit/JobBatches", "Transit/JobEverything", "Transit/JobKeep", "Wagons/BarIcon",
        "Wagons/MarkAdd", "Wagons/MarkArrow", "Wagons/MarkCheck", "Wagons/MarkCross", "Wagons/MarkNext", "Wagons/MarkUp",
        "Wagons/ModuleBattery", "Wagons/ModuleClearing", "Wagons/ModuleController", "Wagons/ModuleDroneBay",
        "Wagons/ModuleEngine", "Wagons/ModuleGateway", "Wagons/ModuleHold", "Wagons/ModuleJacks",
        "Wagons/ModuleNetworkRefuel", "Wagons/ModulePowerLink", "Wagons/ModuleReceiver", "Wagons/ModuleSteering",
        "Wagons/ModuleTank", "Wagons/ModuleTyres", "Wagons/TabSettings", "Wagons/TabUpgrades"
    ];

    // Drawn in the wagon window.
    private static readonly string[] OtherShaders = ["RFE_WagonPreview", "RFE_WagonStage"];

    // The item is also the picture of a flying drone.
    private const string Drone = "Common/DroneModule";

    private static readonly XElement[] Looks = SourceFiles("*.xml")
        .Where(f => f.Contains("/Data/Defs/MachineLookDefs/")).SelectMany(f => Load(f).Elements()).ToArray();

    private static string Root => TestPaths.SourceRoot;
    private static XElement Load(string file) => XDocument.Load(Path.Combine(Root, file)).Root;
    private static string[] List(string name) => Looks.SelectMany(l => List(l, name)).ToArray();
    private static string[] List(XElement look, string name) => look.Elements(name).Elements("li").Select(e => e.Value).ToArray();

    private static IEnumerable<string> SourceFiles(string pattern) => new[] { "Core", "Modules", "Compatibility" }
        .SelectMany(top => Directory.EnumerateFiles(Path.Combine(Root, top), pattern, SearchOption.AllDirectories))
        .Select(f => Path.GetRelativePath(Root, f).Replace('\\', '/'))
        .Where(f => !f.Contains("/bin/") && !f.Contains("/obj/") && !f.Contains("/Tests/"));

    // Paths as the game sees them, after the Map entries of the module.
    private static Dictionary<string, string> Pictures()
    {
        var pictures = new Dictionary<string, string>();
        foreach (string file in SourceFiles("*.png"))
        {
            int at = file.IndexOf("/Graphics/Textures/", StringComparison.Ordinal);
            if (at < 0) continue;
            string module = file[..at], local = file[(at + 1)..];
            string[] targets = [local["Graphics/".Length..]];
            string manifest = Path.Combine(Root, module, "Module.xml");
            if (File.Exists(manifest))
            {
                var maps = XDocument.Load(manifest).Descendants("Map")
                    .Where(m => local == (string)m.Attribute("From")
                        || ((string)m.Attribute("From")).EndsWith('/') && local.StartsWith((string)m.Attribute("From")))
                    .GroupBy(m => (string)m.Attribute("From")).MaxBy(m => m.Key.Length);
                if (maps != null) targets = maps.Select(m => (string)m.Attribute("To") + local[maps.Key.Length..]).ToArray();
            }
            // Some modules place their files in the folder of a game version.
            foreach (string target in targets) pictures.Add(target[(target.IndexOf("Textures/", StringComparison.Ordinal) + "Textures/".Length)..^4], module);
        }
        return pictures;
    }

    [Fact]
    public void EveryMachinePictureBelongsToOneLook()
    {
        var expected = Pictures().Where(p => p.Key == Drone || !OtherModules.Contains(p.Value)).Select(p => p.Key).Except(OtherPictures);
        AssertSame(expected.ToArray(), List("textures"));
        Assert.Empty(OtherPictures.Except(Pictures().Keys));
    }

    [Fact]
    public void EveryMachineShaderBelongsToOneLook()
    {
        var expected = SourceFiles("*.xml").Where(f => f.Contains("/Graphics/Shaders/Defs/"))
            .Where(f => !OtherModules.Any(m => f.StartsWith(m + "/", StringComparison.Ordinal)))
            .SelectMany(f => Load(f).Elements()).Where(e => e.Name.LocalName.EndsWith("ShaderDef", StringComparison.Ordinal))
            .Select(e => e.Element("defName").Value).Except(OtherShaders);
        AssertSame(expected.ToArray(), List("shaders"));
    }

    private static void AssertSame(string[] files, string[] looks)
    {
        string missing = string.Join(", ", files.Except(looks)), unknown = string.Join(", ", looks.Except(files));
        Assert.True(missing == "" && unknown == "", $"Not in any MachineLookDef: {missing}. In a MachineLookDef without a file: {unknown}.");
        Assert.Equal(looks.Distinct(), looks);
    }

    [Fact]
    public void EveryLookHasAUniqueFolderAndExistingMachines()
    {
        var buildings = SourceFiles("*.xml").Where(f => f.Contains("/Data/")).SelectMany(f => Load(f).Descendants("defName"))
            .Select(e => e.Value).ToHashSet();
        Assert.Equal(Looks.Length, Looks.Select(l => l.Element("defName").Value).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        foreach (var look in Looks)
        {
            Assert.NotEmpty(List(look, "machines"));
            Assert.NotNull(look.Element("group"));
            if (look.Element("picture") is { } picture) Assert.Contains(picture.Value, List(look, "textures"));
            Assert.All(List(look, "machines"), m => Assert.Contains(m, buildings));
            // All pictures of a look are in one folder of a pack.
            var names = List(look, "textures").Select(Path.GetFileName).ToArray();
            Assert.Equal(names.Length, names.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        }
    }

    [Fact]
    public void SidesChangeTogetherAndMasksSeparately()
    {
        string[] pictures = ["A/Case_north", "A/Case_east", "A/Case_northm", "A/Case_eastm", "A/CaseIcon", "A/Case"];
        Assert.Equal(["A/Case_north|A/Case_east", "A/Case_northm|A/Case_eastm", "A/CaseIcon", "A/Case"],
            LookSides.Sets(pictures).Select(s => string.Join("|", s)));
    }
}
