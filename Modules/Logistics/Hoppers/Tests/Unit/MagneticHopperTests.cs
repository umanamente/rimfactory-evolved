using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using Xunit;

namespace ProjectRimFactory.Tests;

public class MagneticHopperTests
{
    private static readonly string Root = Assembly.GetExecutingAssembly()
        .GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "ModRoot").Value;

    [Fact]
    public void MagneticPadHasFourOrientationsAndItsOwnBuildIcon()
    {
        var defs = XDocument.Load(Path.Combine(Root, "Defs/ThingDefs_Buildings/Buildings_Logistics.xml"));
        var hopper = defs.Root.Elements("ThingDef").Single(d => (string)d.Element("defName") == "PRF_SmartHopper");
        var graphic = hopper.Element("graphicData");
        Assert.Equal("Graphic_Multi", (string)graphic.Element("graphicClass"));
        Assert.Equal("Storage/MagneticHopperIcon", (string)hopper.Element("uiIconPath"));
        Assert.True(File.Exists(Path.Combine(Root, "Textures", hopper.Element("uiIconPath").Value + ".png")));
        foreach (string suffix in new[] { "_north", "_east", "_south", "_west" })
            Assert.True(File.Exists(Path.Combine(Root, "Textures", graphic.Element("texPath").Value + suffix + ".png")));
    }

    [Fact]
    public void PickupStagesShareTheSameClockAndMaterialLayout()
    {
        var defs = XDocument.Load(Path.Combine(Root, "Defs/ShaderDefs/MagneticHopper.xml")).Root;
        var type = defs.Element("ShaderTypeDef");
        var shader = defs.Element("ShaderDef");
        Assert.Equal("RFE_MagneticHopper", (string)type.Element("defName"));
        Assert.Equal(type.Element("defName").Value, shader.Element("defName").Value);
        var program = shader.Element("shaderProgram");
        Assert.Equal("true", (string)program.Element("useTexture"));
        Assert.Equal("false", (string)program.Element("depthWrite"));
        foreach (string stage in new[] { "vertexShaderFileName", "fragmentShaderFileName" })
        {
            var file = program.Element(stage).Value;
            Assert.StartsWith(type.Element("shaderPath").Value + ".", "Map/" + file);
            var source = File.ReadAllText(Path.Combine(Root, "Shaders/Map", file));
            Assert.Contains("#include \"RFE_MagneticHopper.glsl\"", source);
        }
        var layout = File.ReadAllText(Path.Combine(Root, "Shaders/RFE_MagneticHopper.glsl"));
        Assert.Contains("vec4 _RFETransitTick;", layout);
    }
}
