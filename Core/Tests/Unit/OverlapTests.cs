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
            .Any(comp => (string)comp.Element("compClass") == typeof(CompTallTop).FullName) == true);

    [Theory]
    [InlineData(.5f, 1f, 1f, 0f)]
    [InlineData(.5f, .8f, 1f, 0f)]
    [InlineData(.5f, 2f, 1f, .4f)]
    [InlineData(1f, 1f, 1f, .8f)]
    public void TopIsThePartBehindTheBackEdge(float center, float height, float edge, float share) =>
        Assert.Equal(share, TallTop.Share(center, height, edge), 5);

    // The def followed by its parents.
    private static XElement[] Machine(string defName)
    {
        var defs = Directory.EnumerateFiles(Path.Combine(TestPaths.SourceRoot, "Modules"), "*.xml", SearchOption.AllDirectories)
            .Where(path => path.Replace('\\', '/').Contains("/Data/Defs/ThingDefs_Buildings/"))
            .SelectMany(path => XDocument.Load(path).Root.Elements("ThingDef")).ToArray();
        var chain = new System.Collections.Generic.List<XElement>();
        for (var def = defs.Single(d => (string)d.Element("defName") == defName); def != null;
             def = defs.FirstOrDefault(d => (string)d.Attribute("Name") == (string)def.Attribute("ParentName") && d.Attribute("Name") != null))
            chain.Add(def);
        return [.. chain];
    }
}
