using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Xml.Linq;
using ProjectRimFactory.AnimalStation;
using Xunit;

namespace ProjectRimFactory.Tests;

public class MilkingTests
{
    private static readonly string Root = Assembly.GetExecutingAssembly()
        .GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "ModRoot").Value;

    [Fact]
    public void SuctionHoldsTheSameContactThroughoutThePumpCycle()
    {
        var target = new Vector2(-.85f, 1.25f);
        for (uint route = 0; route < 4; route++)
        {
            uint seed = 0xfffffffcu + route;
            Assert.Equal(Vector2.Zero, ShearMotion.Suction(target, 0, seed).Wrist);
            var contact = ShearMotion.Suction(target, 65, seed);
            Assert.Equal(0f, contact.Phase);
            Assert.Equal(1f, ShearMotion.Suction(target, 185, seed).Phase);
            for (int age = 65; age <= 185; age++)
            {
                var pose = ShearMotion.Suction(target, age, seed);
                Assert.Equal(1f, pose.Extension);
                Assert.Equal(contact.Wrist, pose.Wrist);
                Assert.InRange(Vector2.Distance(pose.Wrist + .175f * pose.Aim, target), 0f, .0001f);
            }
            Assert.Equal(Vector2.Zero, ShearMotion.Suction(target, ShearMotion.Duration - 1, seed).Wrist);
        }
    }

    [Fact]
    public void EachHoseCanChooseItsOwnApproachAndFollowAMovingAnimal()
    {
        var target = new Vector2(1.2f, -1.5f);
        var seeds = Enumerable.Range(1, 128).Select(id => ShearMotion.Seed(71, id, 1800)).ToArray();
        Assert.Equal(4, seeds.Select(ShearMotion.Path).Distinct().Count());
        Assert.Equal(4, Enumerable.Range(0, 4).Select(i => ShearMotion.Suction(target, 29, (uint)i).Wrist).Distinct().Count());
        foreach (var seed in seeds)
        {
            var pose = ShearMotion.Suction(target, 114, seed);
            target.X -= .005f;
            var next = ShearMotion.Suction(target, 115, seed);
            Assert.NotEqual(pose.Wrist, next.Wrist);
            Assert.InRange(Vector2.Distance(next.Wrist + .175f * next.Aim, target), 0f, .0001f);
        }
    }

    [Fact]
    public void MilkerHasDedicatedArtAndDistinctProductColors()
    {
        var defs = XDocument.Load(Path.Combine(Root, "Defs/ThingDefs_Buildings/Buildings_AnimalStations.xml"));
        var milker = defs.Root.Elements("ThingDef").Single(d => (string)d.Element("defName") == "PRF_Milker");
        Assert.Equal("Farm/MilkerIcon", (string)milker.Element("uiIconPath"));
        Assert.Equal("Farm/Milker", (string)milker.Element("graphicData").Element("texPath"));
        Assert.DoesNotContain(milker.Descendants("texPath"), n => n.Value == "Farm/Floor2");
        foreach (string sprite in new[] { "Milker", "MilkerIcon", "MilkingCup" })
            Assert.True(File.Exists(Path.Combine(Root, "Textures/Farm", sprite + ".png")));
        var colors = XDocument.Load(Path.Combine(Root, "Defs/ShaderDefs/Milking.xml")).Root
            .Elements("ProjectRimFactory.AnimalStation.MilkingFluidDef")
            .ToDictionary(d => d.Element("product").Value, d => d.Element("color").Value);
        Assert.NotEqual(colors["Milk"], colors["Chemfuel"]);
    }
}
