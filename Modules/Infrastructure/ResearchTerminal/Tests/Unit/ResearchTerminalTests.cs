using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Xml.Linq;
using Xunit;

namespace ProjectRimFactory.Tests;

public class ResearchTerminalTests
{
    private static readonly string Root = Assembly.GetExecutingAssembly()
        .GetCustomAttributes<AssemblyMetadataAttribute>().Single(x => x.Key == "ModRoot").Value;

    [Fact]
    public void TerminalHasFourDistinctViewsAndKeepsItsBenchAndFacilityContracts()
    {
        var defs = XDocument.Load(Path.Combine(Root, "Defs/ThingDefs_Buildings/Buildings_Common.xml")).Root;
        var def = defs.Elements("ThingDef").Single(d => (string)d.Element("defName") == "PRF_ResearchTerminal");
        Assert.Equal("Building_ResearchBench", def.Element("thingClass").Value);
        Assert.Equal("(2,2)", def.Element("size").Value);
        Assert.Equal("(0,0,-1)", def.Element("interactionCellOffset").Value);
        Assert.True((bool)def.Element("rotatable"));
        var graphic = def.Element("graphicData");
        Assert.Equal("Graphic_Multi", graphic.Element("graphicClass").Value);
        Assert.Equal("(2,2)", graphic.Element("drawSize").Value);
        Assert.False((bool)graphic.Element("drawRotated"));
        // The side views have different control layouts and light direction.
        Assert.False((bool)graphic.Element("allowFlip"));
        var comps = def.Element("comps").Elements("li").ToArray();
        Assert.Single(comps, c => (string)c.Element("compClass") == "ProjectRimFactory.Common.CompResearchDisplay");
        Assert.Single(comps, c => (string)c.Element("compClass") == "CompPowerTrader");
        Assert.Single(comps, c => (string)c.Attribute("Class") == "CompProperties_Facility");
        Assert.Single(comps, c => (string)c.Attribute("Class") == "CompProperties_AffectedByFacilities");
        var body = graphic.Element("texPath").Value;
        var icon = def.Element("uiIconPath").Value;
        Assert.NotEqual(body, icon);
        var directions = new[] { "north", "east", "south", "west" };
        var images = directions.Select(d => CheckSprite(body + "_" + d, 512));
        Assert.Equal(4, images.Distinct().Count());
        CheckSprite(icon, 256);
    }

    private static string CheckSprite(string path, int side)
    {
        using var file = File.OpenRead(Path.Combine(Root, "Textures", path + ".png"));
        var header = new byte[26];
        file.ReadExactly(header);
        Assert.Equal(side, BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(16)));
        Assert.Equal(side, BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(20)));
        Assert.Equal(6, header[25]); // RGBA
        file.Position = 0;
        return Convert.ToHexString(SHA256.HashData(file));
    }

    [Fact]
    public void TerminalUsesTheGameClockAndKeepsResearchSoundWithoutPaper()
    {
        var shaders = XDocument.Load(Path.Combine(Root, "Defs/ShaderDefs/ResearchTerminal.xml")).Root;
        var type = shaders.Elements("ShaderTypeDef").Single();
        Assert.Equal("RFE_ResearchDisplay", type.Element("defName").Value);
        var shader = shaders.Elements("ShaderDef").Single();
        Assert.Equal("Map/" + shader.Element("defName").Value, type.Element("shaderPath").Value);
        var program = shader.Element("shaderProgram");
        Assert.True((bool)program.Element("transparent"));
        Assert.False((bool)program.Element("depthWrite"));
        var file = Path.Combine(Root, "Shaders/Map", program.Element("fragmentShaderFileName").Value);
        Assert.Contains("screen._GameTime", File.ReadAllText(file));
        var effects = XDocument.Load(Path.Combine(Root, "Defs/Effects/ResearchTerminal.xml")).Root;
        var effect = effects.Elements("EffecterDef").Single(d => (string)d.Element("defName") == "RFE_TerminalResearch");
        Assert.Equal("Interact_Research", effect.Descendants("soundDef").Single().Value);
        Assert.Empty(effect.Descendants("fleckDef"));
    }
}
