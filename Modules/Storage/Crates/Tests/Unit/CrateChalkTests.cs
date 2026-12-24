using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using ProjectRimFactory.Storage;
using Xunit;

namespace ProjectRimFactory.Tests;

public sealed class CrateChalkTests
{
    private static readonly string Root = typeof(CrateChalkTests).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "ModRoot").Value;
    private static readonly XElement Storage = XDocument.Load(Path.Combine(Root,
        "Defs/ThingDefs_Buildings/Buildings_Storage.xml")).Root;

    [Theory]
    [InlineData(8)]
    [InlineData(16)]
    [InlineData(32)]
    [InlineData(64)]
    public void OnlyTheLastStackCrossesTheFourMarks(int capacity)
    {
        var previous = 0;
        for (int used = 0; used <= capacity + 1; used++)
        {
            var layout = new CrateChalkLayout(used, capacity, capacity is 16 or 64, capacity >= 32, false);
            int expected = used >= capacity ? 5 : (int)System.Math.Ceiling(4.0 * used / capacity);
            Assert.Equal(expected, layout.Strokes);
            Assert.InRange(layout.Strokes - previous, 0, 1);
            Assert.Equal(used.ToString().Length, layout.UsedDigits);
            Assert.Equal(capacity.ToString().Length, layout.LimitDigits);
            previous = layout.Strokes;
        }
    }

    [Theory]
    [InlineData(8, false)]
    [InlineData(16, false)]
    [InlineData(32, false)]
    [InlineData(64, false)]
    [InlineData(8, true)]
    [InlineData(32, true)]
    public void TiltedMarksAndUprightCountsStaySeparateOnTheLid(int capacity, bool narrow)
    {
        bool large = capacity is 16 or 64, steel = capacity >= 32;
        var full = new CrateChalkLayout(capacity, capacity, large, steel, narrow);
        float halfWidth = narrow ? 46 : 100;
        Assert.True(full.MarksX < 0 && full.MarksX - 33 >= -halfWidth);
        Assert.True(full.NumberX > 0 && full.NumberX + full.NumberWidth / 2 <= halfWidth);
        Assert.True(full.MarksX + 33 < full.NumberX - full.NumberWidth / 2 ||
                    full.MarksY + 24 < full.NumberY - full.NumberHeight / 2);
        var empty = new CrateChalkLayout(0, capacity, large, steel, narrow);
        Assert.Equal(empty.NumberX, full.NumberX);
        Assert.Equal(empty.NumberY, full.NumberY);
    }

    [Theory]
    [InlineData("WoodCrate_I", "Wood", 1, 8, "WoodCrateSmall")]
    [InlineData("WoodCrate_II", "Wood", 2, 16, "Wood_Crate6")]
    [InlineData("SteelCrate_I", "Steel", 1, 32, "SteelCrateSmall")]
    [InlineData("SteelCrate_II", "Steel", 2, 64, "Steel_Crate")]
    public void ExistingCratesKeepTheirIdentityAndStorage(string name, string lid, int depth, int limit, string image)
    {
        var def = Storage.Elements("ThingDef").Single(x => (string)x.Element("defName") == "PRF_" + name);
        Assert.Equal("PRF_MassStorageBase", (string)def.Attribute("ParentName"));
        Assert.Equal($"(2,{depth})", (string)def.Element("size"));
        Assert.Equal(depth == 1, (string)def.Element("rotatable") == "true");
        var extension = def.Element("modExtensions").Elements("li").Single();
        Assert.Equal(lid, (string)extension.Element("chalkLid"));
        Assert.Equal(limit, (int)extension.Element("limit"));
        Assert.True((bool)extension.Element("hideItems"));
        var graphic = def.Element("graphicData");
        Assert.Equal("Storage/" + image, (string)graphic.Element("texPath"));
        Assert.Equal(depth == 1 ? "(2.8,1.3)" : "(2.8,2.6)", (string)graphic.Element("drawSize"));
        if (depth == 1 || lid == "Steel")
        {
            var icon = depth == 1 ? lid + "CrateSmallIcon" : "SteelCrateIcon";
            Assert.Equal("Storage/" + icon, (string)def.Element("uiIconPath"));
            CheckPng(icon, 128, 128);
        }
        if (lid == "Wood") CheckPng(image, 628, depth * 292);
        else
        {
            Assert.Equal("(102,102,105,256)", (string)graphic.Element("color"));
            // All three draw sizes must have the same pixel density on both axes.
            if (depth == 1)
            {
                Assert.Equal("Graphic_Multi", (string)graphic.Element("graphicClass"));
                Assert.False((bool)graphic.Element("drawRotated"));
                CheckPng(image + "_north", 560, 260);
                CheckPng(image + "_east", 260, 560);
            }
            else CheckPng(image, 560, 520);
        }
    }

    [Fact]
    public void ShortSteelLidKeepsTheWritingBetweenTheRivets()
    {
        var full = new CrateChalkLayout(32, 32, false, true, false);
        // The inner edges of the fasteners are at x=31 and x=108 on a 140-unit plate.
        const float scale = CrateChalkLayout.Units / 50f;
        Assert.True(full.NumberX + full.NumberWidth / 2 < (108 - 70) * scale);
        Assert.True(full.MarksX - 30 > (31 - 70) * scale);
    }

    [Fact]
    public void TheCommonStorageBaseDoesNotOptInOtherBuildings()
    {
        var parent = Storage.Elements("ThingDef").Single(x => (string)x.Attribute("Name") == "PRF_MassStorageBase");
        Assert.Equal("ProjectRimFactory.Storage.Building_Crate", (string)parent.Element("thingClass"));
        Assert.Empty(parent.Descendants("chalkLid"));
        Assert.Equal(4, Storage.Descendants("chalkLid").Count());
        var group = Storage.Elements("DesignatorDropdownGroupDef").Single(x =>
            (string)x.Element("defName") == (string)parent.Element("designatorDropdown"));
        Assert.Equal("Placed", (string)group.Element("iconSource"));
    }

    [Fact]
    public void ChalkAtlasAndOverlayArePackagedTogether()
    {
        CheckPng("CrateChalk", 1024, 512);
        var defs = XDocument.Load(Path.Combine(Root, "Defs/ShaderDefs/CrateChalk.xml")).Root;
        var program = defs.Element("ShaderDef").Element("shaderProgram");
        Assert.True((bool)program.Element("transparent"));
        Assert.False((bool)program.Element("depthWrite"));
        Assert.Equal("Map/RFE_CrateChalk", (string)defs.Element("ShaderTypeDef").Element("shaderPath"));
        Assert.True(File.Exists(Path.Combine(Root, "Shaders/Map", (string)program.Element("fragmentShaderFileName"))));
    }

    private static void CheckPng(string name, int width, int height)
    {
        using var source = File.OpenRead(Path.Combine(Root, "Textures/Storage", name + ".png"));
        var header = new byte[24];
        source.ReadExactly(header);
        Assert.Equal(width, BinaryPrimitives.ReadInt32BigEndian(header[16..]));
        Assert.Equal(height, BinaryPrimitives.ReadInt32BigEndian(header[20..]));
    }
}
