using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using Xunit;

namespace ProjectRimFactory.Tests;

public class MachiningDisplayTests
{
    private static readonly string Root = Assembly.GetExecutingAssembly()
        .GetCustomAttributes<AssemblyMetadataAttribute>().Single(x => x.Key == "ModRoot").Value;

    private static XElement Defs(string file) => XDocument.Load(Path.Combine(Root, "Defs", file)).Root;

    private static void Image(string path, int width, int height)
    {
        using var file = File.OpenRead(Path.Combine(Root, "Textures", path + ".png"));
        Span<byte> header = stackalloc byte[26];
        file.ReadExactly(header);
        Assert.Equal(width, BinaryPrimitives.ReadInt32BigEndian(header[16..]));
        Assert.Equal(height, BinaryPrimitives.ReadInt32BigEndian(header[20..]));
        Assert.Equal(6, header[25]);
    }

    [Fact]
    public void ScannerKeepsManualBenchAndInteractionCell()
    {
        var table = Defs("ThingDefs_Buildings/Buildings_Common.xml").Elements("ThingDef")
            .Single(x => (string)x.Element("defName") == "TableRoboticMachining");
        Assert.Equal("Building_WorkTable", (string)table.Element("thingClass"));
        Assert.Equal("(3,1)", (string)table.Element("size"));
        Assert.Equal("(0,0,-1)", (string)table.Element("interactionCellOffset"));
        Assert.Single(table.Descendants("compClass"),
            c => c.Value == "ProjectRimFactory.Common.CompMachiningDisplay");
        var graphic = table.Element("graphicData");
        Assert.Equal("(3.5,1.5)", (string)graphic.Element("drawSize"));
        Assert.False((bool)graphic.Element("allowFlip"));
        Assert.False((bool)graphic.Element("drawRotated"));
        string body = graphic.Element("texPath").Value;
        Image(body + "_north", 448, 192);
        Image(body + "_south", 448, 192);
        Image(body + "_east", 192, 448);
        Image(body + "_west", 192, 448);
        Image(table.Element("uiIconPath").Value, 224, 96);
    }

    [Fact]
    public void EachFixedComponentRecipeHasItsOwnDisplayTexture()
    {
        var products = Defs("RecipeDefs/Recipes_Items.xml").Elements("RecipeDef")
            .Where(r => r.Element("recipeUsers")?.Elements("li").Any(t => t.Value == "TableRoboticMachining") == true)
            .SelectMany(r => r.Elements("products").Elements()).Select(p => p.Name.LocalName).ToArray();
        Assert.Contains("PRF_RoboticArm", products);
        Assert.Contains("PRF_DroneModule", products);
        foreach (var name in products) Image("Common/TablePart_" + name, 256, 256);
    }

    [Fact]
    public void ScanUsesGameTimeAndAProductSampler()
    {
        var defs = Defs("ShaderDefs/MachiningDisplay.xml");
        var shader = defs.Element("ShaderDef");
        Assert.Equal("Map/" + shader.Element("defName").Value, defs.Element("ShaderTypeDef").Element("shaderPath").Value);
        var program = shader.Element("shaderProgram");
        Assert.True((bool)program.Element("transparent"));
        Assert.False((bool)program.Element("depthWrite"));
        var source = File.ReadAllText(Path.Combine(Root, "Shaders/Map", program.Element("fragmentShaderFileName").Value));
        Assert.Contains("screen._GameTime", source);
        Assert.Contains("sampler2D _MainTex", source);
    }
}
