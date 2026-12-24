using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ProjectRimFactory.Common;
using Xunit;

namespace ProjectRimFactory.Tests;

public class MemorialArtTests
{
    private static readonly string Root = Assembly.GetExecutingAssembly()
        .GetCustomAttributes<AssemblyMetadataAttribute>().Single(x => x.Key == "ModRoot").Value;

    private static XElement Load(string path) => XDocument.Load(Path.Combine(Root, path)).Root;
    private static XElement Catalog => Load("Settings/SpecialSculpture.xml");
    private static XElement Steles => Load("Defs/ThingDefs_Buildings/MemorialSteles.xml");

    [Fact]
    public void CollectionProgressIsIndependentAndPreservesOlderRecords()
    {
        var designs = Catalog.Elements("li")
            .Where(item => (string)item.Element("collection") == MemorialProgress.Original)
            .Select(item => ((string)item.Element("id"), MemorialProgress.Original)).ToList();
        Assert.True(designs.Count >= 5);
        var printed = designs.Select(item => item.Item1).Reverse().ToList();
        var archive = new MemorialProgress(printed, printed);
        designs.AddRange([("b1", "Factory"), ("c1", "Empty"), ("b2", "Factory"), ("b3", "Factory")]);
        printed.AddRange(["b2", "unknown", "b1", "b2"]);

        var groups = MemorialProgress.Group(designs, printed);
        Assert.Equal([MemorialProgress.Original, "Factory", "Empty"], groups.Select(g => g.CollectionId));
        Assert.True(groups[0].Complete);
        Assert.Equal(archive.Created, groups[0].Created);
        Assert.Equal(["b2", "b1"], groups[1].Created);
        Assert.Equal("b1", groups[1].Latest);
        Assert.Equal(1, groups[1].Remaining);
        Assert.Empty(groups[2].Created);
        Assert.Equal(archive.Total + 2, groups.Sum(g => g.Count));
        Assert.Equal(archive.Total + 4, groups.Sum(g => g.Total));
        Assert.Equal(MemorialProgress.Original, archive.CollectionId);
    }

    [Fact]
    public void UnassignedDesignsUseTheOriginalCollectionAndIdsRemainUnique()
    {
        var groups = MemorialProgress.Group([("a", null), ("b", " "), ("a", "Other"), ("", "Other")], ["a", "a"]);
        var only = Assert.Single(groups);
        Assert.Equal(MemorialProgress.Original, only.CollectionId);
        Assert.Equal(2, only.Total);
        Assert.Equal(1, only.Count);
        Assert.Empty(MemorialProgress.Group([], ["unknown"]));
    }

    [Fact]
    public void PagingInEitherDirectionAlwaysLandsOnAnExistingTab()
    {
        Assert.Equal(0, MemorialPages.Count(0));
        Assert.Equal(3, MemorialPages.Size);
        for (int total = 1; total <= 201; total++)
        {
            int pages = (total + 2) / 3;
            Assert.Equal(pages, MemorialPages.Count(total));
            for (int i = 0; i < total; i++)
            {
                Assert.InRange(i - MemorialPages.First(i), 0, 2);
                foreach (int direction in new[] { -1, 1 })
                {
                    int next = MemorialPages.Move(i, total, direction);
                    Assert.InRange(next, 0, total - 1);
                    Assert.Equal((i / 3 + pages + direction) % pages, next / 3);
                    Assert.Equal(System.Math.Min(i % 3, total - 1 - MemorialPages.First(next)), next % 3);
                }
            }
        }
    }

    [Fact]
    public void ProgressSurvivesGrowthReorderingAndRetiredDesigns()
    {
        var designs = Catalog.Elements("li").Select(x => x.Element("id").Value).ToList();
        var printed = designs.AsEnumerable().Reverse().ToList();
        var letter = new MemorialProgress(designs, printed);
        Assert.True(letter.Complete);
        Assert.Equal(0, letter.Remaining);
        Assert.Equal(designs.First(), letter.Latest);

        designs.AddRange(["new-A", "new-B", "new-C"]);
        var gallery = new MemorialProgress(designs, printed);
        Assert.Equal(3, gallery.Remaining);
        Assert.False(gallery.Complete);
        Assert.Equal(printed.Count, letter.Total);

        var hidden = printed[^1];
        designs.Remove(hidden);
        Assert.Equal(printed.Count - 1, new MemorialProgress(designs, printed).Count);
        designs.Add(hidden);
        Assert.Equal(hidden, new MemorialProgress(designs, printed).Latest);
    }

    [Fact]
    public void DuplicateAndUnknownIdsCannotInflateProgress()
    {
        var progress = new MemorialProgress(["one", "one", null, " ", "two"], ["old", "two", "two"]);
        Assert.Equal(2, progress.Total);
        Assert.Equal(1, progress.Count);
        Assert.Equal(1, progress.Remaining);
        Assert.Equal("two", progress.Latest);
        var empty = new MemorialProgress([], ["old"]);
        Assert.Null(empty.Latest);
        Assert.False(empty.Complete);
    }

    [Fact]
    public void CollectionLetterAndPrinterTabAreRegisteredAndLocalized()
    {
        var machines = Load("Defs/ThingDefs_Buildings/Buildings_Industry.xml").Elements("ThingDef");
        var printer = machines.Single(m => m.Elements("inspectorTabs").Elements("li")
            .Any(tab => tab.Value == "ProjectRimFactory.Common.ITab_MemorialCollection"));
        Assert.Equal("PRF_MrTsArtMachine", printer.Element("defName").Value);
        Assert.Contains(printer.Element("inspectorTabs").Elements("li"), tab => tab.Value == "ITab_Bills");
        var def = Load("Defs/LetterDefs/Memorial.xml").Element("LetterDef");
        Assert.Equal("RFE_MemorialCreated", def.Element("defName").Value);
        Assert.Equal("ProjectRimFactory.Common.MemorialLetter", def.Element("letterClass").Value);
        var english = Load("Languages/English/Keyed/Memorials.xml");
        foreach (var dir in Directory.GetDirectories(Path.Combine(Root, "Languages")))
        {
            var data = Load(Path.Combine(dir, "Keyed/Memorials.xml"));
            foreach (var text in english.Elements())
            {
                string value = data.Element(text.Name)?.Value;
                Assert.False(string.IsNullOrWhiteSpace(value));
                Assert.Equal(Arguments(text.Value), Arguments(value));
            }
        }
        static string[] Arguments(string s) => Regex.Matches(s, @"\{\d+\}").Select(m => m.Value).Order().ToArray();
    }

    [Fact]
    public void LegendaryNoticesNameThePrinterAndWorkAndDistinguishCompletion()
    {
        foreach (var language in Directory.GetDirectories(Path.Combine(Root, "Languages")))
        {
            var data = Load(Path.Combine(language, "Keyed/Memorials.xml"));
            string Message(string key) => data.Element("RFE.Collection." + key).Value;
            Assert.DoesNotContain("{", Message("Legendary"));
            var creation = string.Format(Message("Created"), "TEST_MACHINE", "TEST_WORK");
            Assert.Contains("TEST_MACHINE", creation);
            Assert.Contains("TEST_WORK", creation);
            Assert.NotEqual(Message("Collect"), Message("Collected"));
            Assert.Contains("TEST_TAB", string.Format(Message("Collected"), "TEST_TAB"));
            Assert.Contains("TEST_MACHINE", string.Format(Message("Credit"), "TEST_MACHINE"));
        }
    }

    [Fact]
    public void EditionsHaveStableIdsAndOnlyStelesAreBuildable()
    {
        var designs = Catalog.Elements("li").ToList();
        Assert.True(designs.Count >= 5);
        Assert.Equal(designs.Count, designs.Select(x => x.Element("id").Value).Distinct().Count());
        var pegasus = designs.Single(x => x.Element("id").Value == "ThornsworthMemorial");
        Assert.Equal("RFE/Memorial/Pegasus", pegasus.Element("graphicData").Element("texPath").Value);

        var defs = Steles;
        var group = defs.Element("DesignatorDropdownGroupDef");
        Assert.Equal("Placed", group.Element("iconSource").Value);
        var basis = defs.Elements("ThingDef").Single(d => (string)d.Attribute("ParentName") == "SteleBase");
        Assert.Equal(group.Element("defName").Value, basis.Element("designatorDropdown").Value);
        Assert.Equal("CutoutComplex", basis.Element("graphicData").Element("shaderType").Value);
        var buildable = defs.Elements("ThingDef").Where(d => d.Element("defName") != null).ToArray();
        Assert.Equal(3, buildable.Length);
        foreach (var def in buildable)
            Assert.Equal(def.Element("graphicData").Element("texPath").Value, def.Element("uiIconPath").Value);
    }

    [Fact]
    public void ThornsworthFinishesUseTheSameFixedPaletteInTheWorldAndGallery()
    {
        var names = new[] { "SharedPlan", "Printer", "Pegasus", "InfinityBelt", "Handover" };
        var designs = Catalog.Elements("li").Select(x => x.Element("graphicData")).ToList();
        for (int i = 0; i < names.Length; i++)
        {
            var art = designs.Single(x => (string)x.Element("texPath") == "RFE/Memorial/" + names[i]);
            Assert.Equal("RFE_MemorialFinish", (string)art.Element("shaderType"));
            Assert.True((bool)art.Element("ignoreThingDrawColor"));
            Assert.Equal(i + 1, (int)art.Element("shaderParameters").Element("_Design"));
        }

        var defs = Load("Defs/ShaderDefs/MemorialFinish.xml");
        var shaders = defs.Elements("ShaderDef").ToDictionary(x => "Map/" + (string)x.Element("defName"),
            x => x.Element("shaderProgram"));
        var types = defs.Elements("ShaderTypeDef").ToDictionary(x => (string)x.Element("defName"));
        var finish = types["RFE_MemorialFinish"];
        var world = shaders[(string)finish.Element("shaderPath")];
        var ui = shaders[(string)finish.Element("uiShaderPath")];
        Assert.Equal((string)world.Element("fragmentShaderFileName"), (string)ui.Element("fragmentShaderFileName"));
        Assert.False((bool)ui.Element("depthTest"));
        var dust = shaders[(string)types["RFE_MemorialDust"].Element("shaderPath")];
        Assert.True((bool)dust.Element("transparent"));
        Assert.False((bool)dust.Element("depthWrite"));
        Assert.True((int)dust.Element("renderQueue") > (int)world.Element("renderQueue"));
        foreach (var file in new[] { world.Element("fragmentShaderFileName"), dust.Element("vertexShaderFileName"),
                     dust.Element("fragmentShaderFileName") })
            Assert.True(File.Exists(Path.Combine(Root, "Shaders/Map", file.Value)));
    }

    [Fact]
    public void MemorialsUseTheSilhouetteRendererAndShipBothShaderStages()
    {
        const string renderer = "ProjectRimFactory.Common.Graphic_Memorial";
        var defs = Steles;
        var basis = defs.Elements("ThingDef").Single(d => (string)d.Attribute("ParentName") == "SteleBase");
        Assert.Equal("false", basis.Element("castEdgeShadows").Value);
        Assert.Equal(renderer, basis.Element("graphicData").Element("graphicClass").Value);
        Assert.All(defs.Descendants("graphicClass"), node => Assert.Equal(renderer, node.Value));
        Assert.All(Catalog.Elements("li"), item =>
            Assert.Equal(renderer, item.Element("graphicData").Element("graphicClass").Value));

        var shaders = Load("Defs/ShaderDefs/MemorialShadow.xml");
        var type = shaders.Element("ShaderTypeDef");
        var shader = shaders.Element("ShaderDef");
        Assert.Equal("RFE_MemorialShadow", type.Element("defName").Value);
        Assert.Equal("Map/" + shader.Element("defName").Value, type.Element("shaderPath").Value);
        var program = shader.Element("shaderProgram");
        Assert.Equal("MultiplyDestination", program.Element("blendMode").Value);
        Assert.Equal("false", program.Element("depthWrite").Value);
        foreach (var stage in new[] { "vertexShaderFileName", "fragmentShaderFileName" })
            Assert.True(File.Exists(Path.Combine(Root, "Shaders/Map", program.Element(stage).Value)));
    }

    [Fact]
    public void EveryGraphicHasAMatchingMaskAndLocalizedArt()
    {
        var catalog = Catalog;
        var steles = Steles;
        var paths = catalog.Descendants("texPath").Concat(steles.Descendants("texPath"))
            .Select(x => x.Value).Distinct().ToArray();
        Assert.Equal(catalog.Elements("li").Count() + 3, paths.Length);
        foreach (var path in paths)
        {
            var basePath = Path.Combine(Root, "Textures", path);
            var art = File.ReadAllBytes(basePath + ".png");
            var mask = File.ReadAllBytes(basePath + "_m.png");
            Assert.Equal(art[16..24], mask[16..24]);
            Assert.True(BinaryPrimitives.ReadInt32BigEndian(art[16..20]) >= 256);
        }

        foreach (var lang in Directory.GetDirectories(Path.Combine(Root, "Languages")))
        {
            var data = Load(Path.Combine(lang, "Keyed/Memorials.xml"));
            Assert.Contains(data.Nodes().OfType<XComment>(), c => c.Value.Contains("grey goo"));
            var memorials = catalog.Elements("li").Where(x => (string)x.Element("collection") == MemorialProgress.Original)
                .Descendants("texPath").Concat(steles.Descendants("texPath"));
            foreach (var path in memorials.Select(e => e.Value).Distinct())
            {
                var key = "RFE.Memorial." + Path.GetFileName(path);
                Assert.NotEmpty(data.Element(key + ".Title").Value);
                var dedication = data.Element(key + ".Description").Value.Split(@"\n\n").Last();
                Assert.Contains("Thornsworth", dedication);
                Assert.Contains("Project RimFactory Revived", dedication);
            }
            var keys = Directory.GetFiles(Path.Combine(lang, "Keyed"), "*.xml")
                .SelectMany(file => XDocument.Load(file).Root.Elements()).Select(e => e.Name.LocalName).ToHashSet();
            foreach (var key in catalog.Descendants().Where(e => e.Name.LocalName is "titleKey" or "descKey"))
                Assert.Contains(key.Value, keys);

            if (Path.GetFileName(lang) == "English") continue;
            var menu = Load(Path.Combine(lang, "DefInjected/ThingDef/Memorials.xml"));
            foreach (var name in steles.Elements("ThingDef").Elements("defName"))
            {
                Assert.NotEmpty(menu.Element(name.Value + ".label").Value);
                Assert.NotEmpty(menu.Element(name.Value + ".description").Value);
            }
        }
    }
}
