using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using Xunit;

namespace ProjectRimFactory.Tests;

public class FactoryFloorTests
{
    private static readonly string Root = Assembly.GetExecutingAssembly()
        .GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "ModRoot").Value;
    private static readonly XElement Defs =
        XElement.Load(Path.Combine(Root, "Defs/ThingDefs_Buildings/Terrain_Floors.xml"));

    private static XElement Parent(string name) =>
        Defs.Elements("TerrainDef").Single(d => (string)d.Attribute("Name") == name);

    [Fact]
    public void BothTerrainStatesUseOneProgramAboveSoilAndBelowWater()
    {
        var common = Parent("RFE_FactoryFloorBase");
        var program = XElement.Load(Path.Combine(Root, "Defs/ShaderDefs/FactoryFloor.xml"));
        string shader = (string)program.Element("ShaderDef").Element("defName");
        Assert.Equal(shader, (string)common.Element("customShader"));
        Assert.Equal(shader, (string)common.Element("pollutionShaderType"));
        Assert.Equal("Map/" + shader, (string)program.Element("ShaderTypeDef").Element("shaderPath"));
        Assert.Equal("Hard", (string)common.Element("edgeType"));
        Assert.Equal(.6f, (float)common.Element("customShaderParameters").Element("_Wear"));
        Assert.Equal("MapWorldUV.vert.glsl", program.Descendants("vertexShaderFileName").Single().Value);
        var path = Path.Combine(Root, "Shaders/Map", program.Descendants("fragmentShaderFileName").Single().Value);
        string source = File.ReadAllText(path);
        Assert.DoesNotContain("_GameTime", source);
        Assert.DoesNotContain("texture(_MainTex", source);

        var tiles = Defs.Elements("TerrainDef").Where(d => d.Element("defName") != null).ToArray();
        Assert.Equal(6, tiles.Length);
        int Queue(XElement tile) => (int)(tile.Element("renderPrecedence") ?? common.Element("renderPrecedence"));
        Assert.All(tiles, tile => Assert.InRange(Queue(tile), 371, 393));
        // TerrainDef applies custom parameters after resolving the shared material.
        // Materials with the same overlay, color and queue would share a slope.
        Assert.Equal(6, tiles.Select(t => (Queue(t), (string)t.Element("color"))).Distinct().Count());
    }

    [Theory]
    [InlineData("ConcreteYellow", "Concrete", 0)]
    [InlineData("ConcreteBlack", "Concrete", 0)]
    [InlineData("ConcreteDarkGrey", "Concrete", 0)]
    [InlineData("ConcreteWhite", "Concrete", 0)]
    [InlineData("StripedTileRight", "Right", 1)]
    [InlineData("StripedTileLeft", "Left", -1)]
    public void ExistingFloorsHaveMatchingSwatchesAndConstructionCosts(string name, string icon, int slope)
    {
        var tile = Defs.Elements("TerrainDef").Single(d => (string)d.Element("defName") == "PRF_" + name);
        var parent = Parent((string)tile.Attribute("ParentName"));
        Assert.Equal("RFE_FactoryFloorBase", (string)parent.Attribute("ParentName"));
        Assert.Equal(slope, (int?)tile.Element("customShaderParameters")?.Element("_Slope") ?? 0);
        Assert.Equal(slope == 0 ? 1 : 7, (int)parent.Element("costList").Element("Steel"));
        Assert.Equal(slope == 0 ? 125 : 800, (int)parent.Element("statBases").Element("WorkToBuild"));
        var group = Defs.Elements("DesignatorDropdownGroupDef").Single(d =>
            (string)d.Element("defName") == (string)parent.Element("designatorDropdown"));
        Assert.Equal("Placed", (string)group.Element("iconSource"));
        var swatch = (string)(tile.Element("texturePath") ?? parent.Element("texturePath"));
        Assert.Equal("UI/FactoryFloor/" + icon, swatch);
        // RimWorld crops terrain dropdown entries to the first 64 pixels on each axis.
        byte[] png = File.ReadAllBytes(Path.Combine(Root, "Textures", swatch + ".png"));
        Assert.Equal(64, BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16)));
        Assert.Equal(64, BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20)));
    }
}
