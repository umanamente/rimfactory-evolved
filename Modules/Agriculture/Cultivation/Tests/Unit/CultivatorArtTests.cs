using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using Xunit;

namespace ProjectRimFactory.Tests;

public class CultivatorArtTests
{
    private static readonly string Root = Assembly.GetExecutingAssembly()
        .GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "ModRoot").Value;

    [Theory]
    [InlineData("DroneCultivator_I", "Cultivator", 300)]
    [InlineData("DroneCultivator_II", "CultivatorII", 300)]
    [InlineData("DroneCultivator_II_sun", "CultivatorWithSunLamp", 350)]
    [InlineData("DroneCultivator_III", "CultivatorIII", 300)]
    [InlineData("OldTypeCultivator_I", "Cultivator2", 300)]
    [InlineData("OldTypeCultivator_Sun", "CultivatorB18", 300)]
    [InlineData("OldTypeCultivator_Xl", "CultivatorXL", 300)]
    [InlineData("Sprinkler_I", "CultivatorTools_Sprinkler", 320)]
    [InlineData("Sprinkler_II", "CultivatorTools_SprinklerSpacer", 320)]
    public void MenuAndMapUseTheSameVectorArtwork(string id, string name, int side)
    {
        var defs = XDocument.Load(Path.Combine(Root, "Defs/ThingDefs_Buildings/Buildings_Cultivators.xml")).Root;
        var buildings = defs.Elements("ThingDef").ToList();
        var def = buildings.Single(b => (string)b.Element("defName") == "PRF_" + id);

        string Inherited(string field)
        {
            var current = def;
            while (current != null)
            {
                if (current.Element(field) is XElement value) return value.Value;
                if (current.Attribute("ParentName") is not XAttribute parent) break;
                current = buildings.SingleOrDefault(b => (string)b.Attribute("Name") == parent.Value);
            }
            return null;
        }

        Assert.Equal("PRF_CultivatorGroup", Inherited("designatorDropdown"));
        Assert.Equal("(1,1)", Inherited("size") ?? "(1,1)");
        var path = (string)def.Element("graphicData").Element("texPath");
        Assert.Equal("Farm/" + name, path);
        Assert.Equal(path, Inherited("uiIconPath") ?? path);

        var svg = XDocument.Load(Path.Combine(TestPaths.SourceRoot, "Modules/Agriculture/Cultivation/Graphics/Art/Sources", Path.GetFileName(path) + ".svg")).Root;
        Assert.Equal($"0 0 {side} {side}", (string)svg.Attribute("viewBox"));
        Assert.DoesNotContain(svg.Descendants(), element => element.Name.LocalName == "image");
        Assert.Equal(id.StartsWith("DroneCultivator_"),
            svg.Descendants().Any(element => (string)element.Attribute("id") == "sliding-doors"));

        using var png = File.OpenRead(Path.Combine(Root, "Textures", path + ".png"));
        var header = new byte[24];
        png.ReadExactly(header);
        Assert.Equal(side, BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(16)));
        Assert.Equal(side, BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(20)));
    }
}
