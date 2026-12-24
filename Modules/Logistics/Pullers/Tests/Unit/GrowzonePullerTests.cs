using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using Xunit;

namespace ProjectRimFactory.Tests;

public class GrowzonePullerTests
{
    private static readonly string Root = Assembly.GetExecutingAssembly()
        .GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "ModRoot").Value;

    [Fact]
    public void SproutKeepsItsOwnIconInTheSharedArmMenu()
    {
        var defs = XDocument.Load(Path.Combine(Root, "Defs/ThingDefs_Buildings/Buildings_Logistics.xml")).Root;
        var puller = defs.Elements("ThingDef").Single(d => (string)d.Element("defName") == "PRF_GrowzonePuller_I");
        var parent = defs.Elements("ThingDef").Single(d => (string)d.Attribute("Name") == puller.Attribute("ParentName").Value);
        var group = defs.Elements("DesignatorDropdownGroupDef").Single(d =>
            (string)d.Element("defName") == parent.Element("designatorDropdown").Value);
        Assert.Equal("Placed", (string)group.Element("iconSource"));
        Assert.Equal("(1,1)", (string)parent.Element("size"));
        Assert.Equal("Belts/SproutPullerIcon", (string)puller.Element("uiIconPath"));
        Assert.True(File.Exists(Path.Combine(Root, "Textures", puller.Element("uiIconPath").Value + ".png")));
        var working = puller.Descendants("Working").Single().Element("graphicData");
        foreach (var state in new[] { puller.Element("graphicData"), working })
        {
            Assert.Equal("Graphic_Multi", (string)state.Element("graphicClass"));
            Assert.Equal("(1.1,1.1)", (string)state.Element("drawSize"));
            foreach (string side in new[] { "east", "north", "south", "west" })
                Assert.True(File.Exists(Path.Combine(Root, "Textures", state.Element("texPath").Value + "_" + side + ".png")));
        }
    }
}
