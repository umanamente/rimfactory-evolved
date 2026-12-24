using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using Xunit;

namespace ProjectRimFactory.Tests;

public class ItemSlideTests
{
    private static readonly string Root = Assembly.GetExecutingAssembly()
        .GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "ModRoot").Value;

    [Fact]
    public void ChuteRetainsStorageContractAndUsesDirectionalArt()
    {
        var defs = XDocument.Load(Path.Combine(Root, "Defs/ThingDefs_Buildings/Buildings_Storage.xml")).Root;
        var slide = defs.Elements("ThingDef").Single(d => (string)d.Element("defName") == "PRF_ItemSlide");
        var parent = defs.Elements("ThingDef").Single(d => (string)d.Attribute("Name") == slide.Attribute("ParentName").Value);
        var group = defs.Elements("DesignatorDropdownGroupDef").Single(d =>
            (string)d.Element("defName") == parent.Element("designatorDropdown").Value);
        Assert.Equal("Placed", (string)group.Element("iconSource"));
        Assert.Equal("(1,1)", (string)slide.Element("size"));
        Assert.Equal("Normal", (string)slide.Element("tickerType"));
        Assert.Equal(4, (int)slide.Descendants("limit").Single());
        Assert.True((bool)slide.Descendants("hideItems").Single());
        Assert.Equal("RealtimeOnly", (string)slide.Element("drawerType"));
        Assert.Equal("Graphic_Multi", (string)slide.Element("graphicData").Element("graphicClass"));
        var texture = slide.Element("graphicData").Element("texPath").Value;
        Assert.Equal("Storage/ItemSlide", (string)slide.Element("uiIconPath"));
        foreach (var suffix in new[] { "", "_north", "_south", "_east", "_west" })
            Assert.True(File.Exists(Path.Combine(Root, "Textures", texture + suffix + ".png")));
        Assert.True(File.Exists(Path.Combine(Root, "Textures/Storage/ChuteParts.png")));
    }
}
