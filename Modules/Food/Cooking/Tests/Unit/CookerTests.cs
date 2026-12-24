using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using ProjectRimFactory.SAL3.Things.Assemblers;
using Xunit;

namespace ProjectRimFactory.Tests;

public class CookerTests
{
    [Fact]
    public void RealTimeExitSurvivesPauseAndFastForward()
    {
        Assert.Equal(0f, CookerTiming.ExitPhase(0, false));
        Assert.Equal(.5f, CookerTiming.ExitPhase(.075, false));
        Assert.Equal(1f, CookerTiming.ExitPhase(.15, false));
        Assert.Equal(1f, CookerTiming.ExitPhase(30, true));
        Assert.Equal(.5f, CookerTiming.ExitPhase(.12, true));
        Assert.Equal(1f, CookerTiming.ExitPhase(.24, true));
        Assert.True(CookerTiming.ExitPhase(.03, false) < .25f);
    }

    [Theory]
    [InlineData(0, 2, 620, 654, 744, 600)]
    [InlineData(1, 3, 450, 466, 700, 672)]
    [InlineData(2, 3, 625, 463, 666, 518)]
    public void EachExitRayPassesThroughTheOutputCellCenter(int model, int tiles, float cx, float cy, float width, float height)
    {
        var glass = new[] { CookerGlass.Steamer, CookerGlass.Range, CookerGlass.Oven }[model];
        int cells = 0;
        float outer = (tiles + 1) / 2f;
        float unit = tiles / 1254f;
        for (float x = -outer; x <= outer; x++)
        for (float z = -outer; z <= outer; z++)
        {
            if (Math.Abs(x) < outer && Math.Abs(z) < outer) continue;
            cells++;
            var target = glass.Target(x, z, 1);
            Assert.Equal(1f, target.Size * height * unit, 5);
            foreach (var y in new[] { .417f, .445f, .42f, .5f })
            {
                // Reconstruct the shader ray in world units independently from the artwork.
                float iconX = (cx - 627) * unit;
                float iconZ = (627 - cy + (.5f - y) * height) * unit;
                float dx = (target.X - .5f * width / height) * height * unit;
                float dz = (y - target.Y) * height * unit;
                Assert.Equal(x, iconX + dx, 5);
                Assert.Equal(z, iconZ + dz, 5);
            }
        }
        Assert.Equal(tiles == 2 ? 12 : 16, cells);
    }

    [Theory]
    [InlineData(90, 300, .7f)]
    [InlineData(600, 1200, .5f)]
    [InlineData(-15, 450, 1)]
    [InlineData(10, 0, 0)]
    [InlineData(320, 300, 0)]
    [InlineData(float.NaN, 800, 0)]
    public void FractionUsesInitialWork(float remaining, float total, float expected)
        => Assert.Equal(expected, CookerTiming.Fraction(remaining, total), 5);

    [Fact]
    public void OnlyExistingCookersUseTheScreenAndTheirOriginalFootprints()
    {
        string root = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(x => x.Key == "ModRoot").Value;
        var defs = XDocument.Load(Path.Combine(root, "Defs/ThingDefs_Buildings/Buildings_Cooking.xml")).Root;
        var machines = defs.Elements("ThingDef").SelectMany(def => def.Elements("comps").Elements("li")
            .Where(c => ((string)c.Attribute("Class"))?.EndsWith(".CompProperties_CookerDisplay") == true)
            .Select(c => (def, model: c.Element("model").Value))).ToArray();
        Assert.Equal(3, machines.Length);
        var parent = defs.Elements("ThingDef").Single(e => (string)e.Attribute("Name") == "PRF_CookingBase");
        foreach (var (tier, model, size) in new[] { ("I", "Steamer", 2), ("II", "Range", 3), ("III", "Oven", 3) })
        {
            var (def, actual) = machines.Single(x => (string)x.def.Element("defName") == "PRF_SelfCooker" + tier);
            Assert.Equal(model, actual);
            Assert.Equal("PRF_CookingBase", def.Attribute("ParentName").Value);
            var groupName = (def.Element("designatorDropdown") ?? parent.Element("designatorDropdown")).Value;
            var dropdown = defs.Elements("DesignatorDropdownGroupDef").Single(g => (string)g.Element("defName") == groupName);
            Assert.Equal("Placed", (string)dropdown.Element("iconSource"));
            Assert.Equal($"{size},{size}", (def.Element("size") ?? parent.Element("size")).Value.Trim('(', ')'));
            var art = def.Element("graphicData");
            Assert.Equal($"({size},{size})", (art.Element("drawSize") ?? parent.Element("graphicData").Element("drawSize")).Value);
            Assert.True(File.Exists(Path.Combine(root, "Textures", art.Element("texPath").Value + ".png")));
            Assert.Empty(def.Descendants("workingGraphicData"));
            Assert.Empty(def.Descendants("powerOffGraphicData"));
        }
        var shaders = XDocument.Load(Path.Combine(root, "Defs/ShaderDefs/Cookers.xml")).Root;
        Assert.Equal(3, shaders.Elements("ShaderDef").Count());
        foreach (var node in shaders.Descendants().Where(x => x.Name.LocalName.EndsWith("ShaderFileName")))
            Assert.True(File.Exists(Path.Combine(root, "Shaders", "Map", node.Value)));
    }
}
