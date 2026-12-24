using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using Xunit;

namespace ProjectRimFactory.Tests;

public class FloorSignTests
{
    [Fact]
    public void AllFloorSignsUseTheirMapArtInTheBuildMenu()
    {
        var root = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "ModRoot").Value;
        var defs = XDocument.Load(Path.Combine(root, "Defs/ThingDefs_Buildings/Lighting_FloorLamp.xml")).Root;
        var parent = defs.Elements("ThingDef").Single(d => (string)d.Attribute("Name") == "PRF_FloorIconBase");
        var group = defs.Elements("DesignatorDropdownGroupDef")
            .Single(g => (string)g.Element("defName") == "PRF_FloorIconGroup");
        Assert.Equal("Placed", (string)group.Element("iconSource"));
        var signs = defs.Elements("ThingDef")
            .Where(d => (string)d.Attribute("ParentName") == "PRF_FloorIconBase").ToArray();
        Assert.Equal(21, signs.Length);
        Assert.All(signs, sign =>
        {
            Assert.Equal("PRF_FloorIconGroup", (string)(sign.Element("designatorDropdown") ?? parent.Element("designatorDropdown")));
            Assert.Null(sign.Element("uiIconPath") ?? parent.Element("uiIconPath"));
            var path = (string)sign.Element("graphicData").Element("texPath");
            Assert.StartsWith("Misc/", path);
            Assert.True(File.Exists(Path.Combine(TestPaths.SourceRoot, "Modules/Infrastructure/FloorSigns/Graphics/Art/Sources", Path.GetFileName(path) + ".svg")), path);
            Assert.True(File.Exists(Path.Combine(root, "Textures", path + ".png")), path);
        });
    }
}
