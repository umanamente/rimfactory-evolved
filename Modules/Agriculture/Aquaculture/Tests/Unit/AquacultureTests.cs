using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using Xunit;

namespace ProjectRimFactory.Tests;

public class AquacultureTests
{
    private static readonly string Root = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(x => x.Key == "ModRoot").Value;

    private static (int Width, int Height) TextureSize(string path)
    {
        using var file = File.OpenRead(Path.Combine(Root, "Textures", path + ".png"));
        Span<byte> header = stackalloc byte[24];
        file.ReadExactly(header);
        Assert.True(header[12..16].SequenceEqual("IHDR"u8));
        return (BinaryPrimitives.ReadInt32BigEndian(header[16..]), BinaryPrimitives.ReadInt32BigEndian(header[20..]));
    }

    [Theory]
    [InlineData(1, "PRF_FreshwaterFish", 10, false)]
    [InlineData(2, "PRF_OceanwaterFish", 15, true)]
    public void EachTankPairsItsDisplayWithItsOriginalOrder(int tier, string recipe, int count, bool saltwater)
    {
        var patch = XDocument.Load(Path.Combine(Root, "Patches/Fishing/00_OnlyIfFish.xml"));
        var farm = patch.Descendants("ThingDef").Single(d => (string)d.Element("defName") == $"PRF_T{tier}_Aquaculture");
        var display = farm.Element("comps").Elements("li").Single(c =>
            (string)c.Attribute("Class") == "ProjectRimFactory.Industry.Aquaculture.CompProperties_FishTank");
        Assert.Equal(saltwater, (bool?)display.Element("saltwater") ?? false);
        Assert.Equal("(5,5)", (string)farm.Element("size"));
        Assert.Equal("(5,5)", (string)farm.Element("graphicData").Element("drawSize"));
        Assert.Equal(recipe, farm.Element("recipes").Elements("li").Single().Value);
        var order = patch.Descendants("RecipeDef").Single(d => (string)d.Element("defName") == recipe);
        var food = order.Element("ingredients").Elements("li").Single();
        Assert.Equal(count, (int)food.Element("count"));
        Assert.Equal("PRF_FishFood", food.Descendants("thingDefs").Single().Elements("li").Single().Value);

        // The shader uses artwork coordinates and a two-row atlas of straight swimming poses.
        Assert.Equal((887, 887), TextureSize(farm.Element("graphicData").Element("texPath").Value));
        Assert.Equal((512, 512), TextureSize("Industry/AquaFish"));
    }

    [Fact]
    public void SharedConstructionMenuShowsDifferentFarmIcons()
    {
        var patch = XDocument.Load(Path.Combine(Root, "Patches/Fishing/00_OnlyIfFish.xml"));
        var farms = patch.Descendants("ThingDef").Where(d => (string)d.Element("designatorDropdown") == "PRF_AnimalStationsGroup");
        var icons = farms.Select(d => d.Element("uiIconPath").Value).Distinct().ToArray();
        Assert.Equal(2, icons.Length);
        foreach (string icon in icons) Assert.Equal((256, 256), TextureSize(icon));
        var stations = XDocument.Load(Path.Combine(Root, "Defs/ThingDefs_Buildings/Buildings_AnimalStations.xml"));
        var group = stations.Descendants("DesignatorDropdownGroupDef")
            .Single(d => (string)d.Element("defName") == "PRF_AnimalStationsGroup");
        Assert.Equal("Placed", (string)group.Element("iconSource"));
    }
}
