using System.IO;
using System.Linq;
using System.Xml.Linq;
using ProjectRimFactory.Common;
using Xunit;

namespace ProjectRimFactory.Tests;

/// <summary>What stands closer to the player covers what stands behind it.</summary>
public class OverlapTests
{
    [Theory]
    [InlineData("PRF_Shearer")]
    [InlineData("PRF_Milker")]
    [InlineData("PRF_GenericAnimalHarvester")]
    [InlineData("PRF_GenericAnimalHarvester_II")]
    [InlineData("PRF_FurnaceI")]
    [InlineData("PRF_FermentingBarrel")]
    public void MachineStaysInTheLayerOfOrdinaryBuildings(string defName)
    {
        // In a higher layer the machine cuts off the top of a crate in front of it.
        string layer = Machine(defName).Select(def => (string)def.Element("altitudeLayer")).FirstOrDefault(value => value != null);
        Assert.True(layer is null or "Building", layer);
    }

    [Theory]
    [InlineData("PRF_MiniDroneColumn")]
    [InlineData("PRF_WoodCrate_I")]
    [InlineData("PRF_WoodCrate_II")]
    [InlineData("PRF_SteelCrate_I")]
    [InlineData("PRF_SteelCrate_II")]
    public void TallBuildingCoversBeltsBehindIt(string defName) =>
        Assert.Contains(Machine(defName), def => def.Element("comps")?.Elements("li")
            .Any(comp => (string)comp.Element("compClass") == "ProjectRimFactory.Common.CompTallTop") == true);

    // These draw their own meshes: the tank raises its hatch, and wagons sort themselves on the road.
    private static readonly string[] OwnOrder = ["PRF_FermentingBarrel", "RFE_WagonPlatform", "RFE_WagonCourier", "RFE_WagonCaravan"];

    [Fact]
    public void MachineDrawnEveryFrameSlopesWhenItsSpriteLeavesItsCells()
    {
        // The game sorts printed buildings. Without the slope, others cover each other in the order of their construction.
        var defs = Defs("");
        var flat = defs.Where(def => def.Element("defName") != null).Select(def => Chain(def, defs))
            .Where(chain => Value(chain, "drawerType") == "RealtimeOnly" && Value(chain, "altitudeLayer") == "Building")
            .Where(chain => Overhangs(chain) && Graphic(chain, "addTopAltitudeBias") != "true")
            .Select(chain => (string)chain[0].Element("defName")).Except(OwnOrder).ToArray();
        Assert.True(flat.Length == 0, "Add addTopAltitudeBias to graphicData: " + string.Join(", ", flat));
    }

    private static bool Overhangs(XElement[] chain)
    {
        float[] size = Pair(Value(chain, "size")), sprite = Pair(Graphic(chain, "drawSize"));
        return sprite[1] > size[1] || Value(chain, "rotatable") != "false" && sprite[0] > size[0];
    }

    private static string Value(XElement[] chain, string name) =>
        chain.Select(def => (string)def.Element(name)).FirstOrDefault(value => value != null);
    private static string Graphic(XElement[] chain, string name) =>
        chain.Select(def => (string)def.Element("graphicData")?.Element(name)).FirstOrDefault(value => value != null);

    private static float[] Pair(string value)
    {
        float[] parts = [.. (value ?? "1").Trim('(', ')', ' ').Split(',').Select(part => float.Parse(part, System.Globalization.CultureInfo.InvariantCulture))];
        return parts.Length == 1 ? [parts[0], parts[0]] : parts;
    }

    [Theory]
    [InlineData(.5f, 1f, 1f, 0f)]
    [InlineData(.5f, .8f, 1f, 0f)]
    [InlineData(.5f, 2f, 1f, .4f)]
    [InlineData(1f, 1f, 1f, .8f)]
    public void TopIsThePartBehindTheBackEdge(float center, float height, float edge, float share) =>
        Assert.Equal(share, SpriteRows.Share(center, height, edge), 5);

    private static XElement[] Machine(string defName)
    {
        var defs = Defs("/ThingDefs_Buildings/");
        return Chain(defs.Single(d => (string)d.Element("defName") == defName), defs);
    }

    // Includes the buildings that a patch adds for another mod.
    private static XElement[] Defs(string folder) => [.. new[] { "Core", "Modules", "Compatibility" }
        .SelectMany(root => Directory.EnumerateFiles(Path.Combine(TestPaths.SourceRoot, root), "*.xml", SearchOption.AllDirectories))
        .Select(path => path.Replace('\\', '/')).Where(path => path.Contains("/Data/") && path.Contains(folder))
        .SelectMany(path => XDocument.Load(path).Descendants("ThingDef"))];

    // The def followed by its parents.
    private static XElement[] Chain(XElement def, XElement[] defs)
    {
        var chain = new System.Collections.Generic.List<XElement>();
        for (; def != null; def = defs.FirstOrDefault(d => (string)d.Attribute("Name") == (string)def.Attribute("ParentName") && d.Attribute("Name") != null))
            chain.Add(def);
        return [.. chain];
    }
}
