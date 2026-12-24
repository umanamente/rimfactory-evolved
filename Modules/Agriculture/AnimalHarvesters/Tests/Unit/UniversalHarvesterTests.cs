using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Xml.Linq;
using ProjectRimFactory.AnimalStation;
using Xunit;

namespace ProjectRimFactory.Tests;

public class UniversalHarvesterTests
{
    private static readonly string Root = Assembly.GetExecutingAssembly()
        .GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "ModRoot").Value;

    [Theory]
    [InlineData("PRF_GenericAnimalHarvester", "Harvester", false)]
    [InlineData("PRF_GenericAnimalHarvester_II", "HarvesterT3", true)]
    public void ModelsAndBuildMenuMatchTheWorkingArea(string id, string texture, bool adjustable)
    {
        var defs = XDocument.Load(Path.Combine(Root, "Defs/ThingDefs_Buildings/Buildings_AnimalStations.xml"));
        var def = defs.Root.Elements("ThingDef").Single(d => d.Element("defName")?.Value == id);
        Assert.Equal("(2,2)", def.Element("size").Value);
        Assert.Equal("Farm/" + texture, def.Element("graphicData").Element("texPath").Value);
        Assert.Equal("Farm/" + texture + "Icon", def.Element("uiIconPath").Value);
        foreach (string suffix in new[] { ".png", "Icon.png" })
            Assert.True(File.Exists(Path.Combine(Root, "Textures/Farm", texture + suffix)));
        Assert.Equal(adjustable ? "1~4" : null, def.Descendants("floatrange_Range").SingleOrDefault()?.Value);
        if (adjustable)
            Assert.Equal("ProjectRimFactory.Common.RectRange", def.Descendants("rangeType").Single().Value);
    }

    [Theory]
    [InlineData(1.5f)]
    [InlineData(4.5f)]
    public void BothToolsReachAllCornersInTheSameCycle(float extent)
    {
        foreach (int x in new[] { -1, 1 })
        foreach (int z in new[] { -1, 1 })
        for (uint route = 0; route < 4; route++)
        {
            var socket = new Vector2(x * .68f, z > 0 ? 0f : -.40f);
            var fleece = new Vector2(x * extent, z * extent) - socket;
            var udder = fleece + new Vector2(-x * .43f, -.53f);
            var sac = fleece + new Vector2(-x * .18f, .09f);
            uint seed = 0xfffffffcu + route;
            var scissors = ShearMotion.Evaluate(fleece, 131, seed);
            Assert.Equal(1f, scissors.Extension);
            Assert.InRange(Vector2.Distance(fleece, scissors.Wrist + .23f * scissors.Aim), 0f, .0001f);
            foreach (var target in new[] { udder, sac })
            {
                var cup = ShearMotion.Suction(target, 131, seed);
                Assert.Equal(1f, cup.Extension);
                Assert.InRange(Vector2.Distance(target, cup.Wrist + .175f * cup.Aim), 0f, .0001f);
                Assert.Equal(0f, ShearMotion.Suction(target, ShearMotion.Duration - 1, seed).Extension);
            }
        }
    }
}
