using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Xml.Linq;
using Xunit;

namespace ProjectRimFactory.Tests;

public class SalDisplayTests
{
    private static readonly string Root = Assembly.GetExecutingAssembly()
        .GetCustomAttributes<AssemblyMetadataAttribute>().Single(x => x.Key == "ModRoot").Value;

    private static XElement Definitions(string file) =>
        XDocument.Load(Path.Combine(Root, "Defs/ThingDefs_Buildings", file)).Root;

    private static string Sprite(string path, int width, int height)
    {
        var bytes = File.ReadAllBytes(Path.Combine(Root, "Textures", path + ".png"));
        Assert.Equal(width, BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16)));
        Assert.Equal(height, BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20)));
        Assert.Equal(6, bytes[25]);
        return Convert.ToHexString(SHA256.HashData(bytes));
    }

    [Fact]
    public void AllNineMachinesHaveFourPaintedViewsAndDedicatedPlacedIcons()
    {
        var defs = Definitions("Buildings_SAL_Like.xml");
        var parent = defs.Elements("ThingDef").Single(d => (string)d.Attribute("Name") == "PRF_SAL_Base");
        var graphics = parent.Element("graphicData");
        Assert.Equal("Graphic_Multi", (string)graphics.Element("graphicClass"));
        Assert.Equal("(1,1)", (string)graphics.Element("drawSize"));
        Assert.Equal("(1,1)", (string)parent.Element("size"));
        Assert.False((bool)graphics.Element("allowFlip"));
        Assert.False((bool)graphics.Element("drawRotated"));
        var groups = defs.Elements("DesignatorDropdownGroupDef")
            .Concat(Definitions("Buildings_Cooking.xml").Elements("DesignatorDropdownGroupDef"))
            .ToDictionary(d => (string)d.Element("defName"));
        var images = new HashSet<string>();
        var machines = defs.Elements("ThingDef").Where(d => (string)d.Attribute("ParentName") == "PRF_SAL_Base").ToList();
        Assert.Equal(9, machines.Count);
        foreach (var machine in machines)
        {
            var group = (string)(machine.Element("designatorDropdown") ?? parent.Element("designatorDropdown"));
            Assert.Equal((string)machine.Element("defName") == "PRF_SALAutoCooker" ? "PRF_CookingGroup" : "PRF_SALGroup", group);
            Assert.Equal("Placed", (string)groups[group].Element("iconSource"));
            var body = machine.Element("graphicData");
            Assert.Null(body.Element("color"));
            Assert.True(images.Add(Sprite((string)machine.Element("uiIconPath"), 128, 128)));
            foreach (var view in new[] { "_north", "_east", "_south", "_west" })
                Assert.True(images.Add(Sprite(body.Element("texPath").Value + view, 256, 256)));
        }
    }

    [Fact]
    public void PackedArtIsLimitedToAssemblersAndFollowsTheirBuildIcons()
    {
        var expected = new Dictionary<string, string>
        {
            ["PRF_TypeOneAssembler_I"] = "SAL3/Displays/UniversalIcon",
            ["PRF_TypeTwoAssembler_I"] = "SAL3/Displays/AdaptiveIcon",
            ["PRF_TypeTwoAssembler_II"] = "SAL3/Displays/ImprovedIcon",
            ["PRF_TypeTwoAssembler_III"] = "SAL3/Displays/OverclockedIcon",
            ["PRF_PartAssembler"] = "Industry/Machines/PartsIcon",
            ["PRF_AutoCrafterSimple"] = "SAL3/Series/CrafterIIcon",
            ["PRF_AutoCrafter"] = "SAL3/Series/CrafterIIIcon",
            ["PRF_OverclockedAutoAssembler"] = "SAL3/Series/OverclockedIIcon",
            ["PRF_OverclockedAutoAssemblerII"] = "SAL3/Series/OverclockedIIIcon",
            ["PRF_GodlyCrafter"] = "SAL3/Series/PrimeIcon"
        };
        var images = new HashSet<string>();
        foreach (var file in new[] { "Buildings_SAL_Like.xml", "Buildings_Assemblers.xml", "Buildings_Industry.xml" })
        foreach (var def in Definitions(file).Elements("ThingDef"))
        {
            var extension = def.Element("modExtensions")?.Elements("li").SingleOrDefault(x =>
                (string)x.Attribute("Class") == "ProjectRimFactory.Common.PackedAssemblerGraphic");
            if (extension == null) continue;
            Assert.True(expected.Remove(def.Element("defName").Value, out var icon));
            Assert.Equal(icon, (string)def.Element("uiIconPath"));
            Assert.True(File.Exists(Path.Combine(Root, "Textures", icon + ".png")));
            if (file == "Buildings_SAL_Like.xml")
            {
                var packed = (string)extension.Element("texPath");
                Assert.Equal(icon[..^4] + "Packed", packed);
                Assert.True(images.Add(Sprite(packed, 256, 256)));
                Assert.NotEqual(Sprite(def.Element("graphicData").Element("texPath").Value + "_south", 256, 256),
                    Sprite(packed, 256, 256));
            }
            else Assert.Null(extension.Element("texPath"));
        }
        Assert.Empty(expected);
    }

    [Fact]
    public void ScreenUsesGameTimeInTheStaticMapMesh()
    {
        Sprite("SAL3/Series/Symbols", 1024, 512);
        var defs = XDocument.Load(Path.Combine(Root, "Defs/ShaderDefs/SalDisplay.xml")).Root;
        Assert.Equal("Map/RFE_SalDisplay", (string)defs.Element("ShaderTypeDef").Element("shaderPath"));
        var program = defs.Element("ShaderDef").Element("shaderProgram");
        string Shader(string name) => File.ReadAllText(Path.Combine(Root, "Shaders/Map", program.Element(name).Value));
        var vertex = Shader("vertexShaderFileName");
        Assert.Contains("clockData._GameTime", vertex);
        Assert.Contains("inUv0.z", vertex);
        Assert.Contains("status.y", Shader("fragmentShaderFileName"));
        Assert.False((bool)program.Element("depthWrite"));
        var source = File.ReadAllText(Path.Combine(TestPaths.SourceRoot, "Modules/Production/SAL/Code/Rendering/SalDisplay.cs"));
        Assert.Contains("Printer_Plane.PrintPlane", source);
        foreach (string callback in new[] { "DrawAt(", "DrawGUIOverlay(", "CompTick(", "Tick(", "Update(", ".SetFloat(" })
            Assert.DoesNotContain(callback, source);
    }
}
