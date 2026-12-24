using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using ProjectRimFactory.SAL3.Things.Assemblers;
using Xunit;

namespace ProjectRimFactory.Tests;

public class PrepperTests
{
    [Theory]
    [InlineData(10)]
    [InlineData(50)]
    [InlineData(60)]
    public void ConsecutiveBatchesKeepTheDriveClock(int gap)
    {
        PrepperCycle cycle = default;
        Assert.True(cycle.Update(100, true, true, false));
        Assert.True(cycle.Update(1099, true, true, false));
        Assert.True(cycle.Update(1099 + gap, false, true, true));
        Assert.True(cycle.Update(1100 + gap, true, true, false));
        Assert.Equal(100, cycle.Clock);
    }

    [Fact]
    public void AnUnfilledRequestCannotLeaveTheMixerRunning()
    {
        PrepperCycle cycle = default;
        Assert.False(cycle.Update(20, false, true, true));
        Assert.True(cycle.Update(30, true, true, false));
        Assert.False(cycle.Update(91, false, true, true));
        Assert.True(cycle.Update(100, true, true, false));
        Assert.Equal(100, cycle.Clock);
        Assert.False(cycle.Update(101, false, true, false));
    }

    [Fact]
    public void PowerLossFreezesThenResumesThePaddle()
    {
        PrepperCycle cycle = default;
        cycle.Update(500, true, true, false);
        Assert.True(cycle.Update(625, true, false, false));
        Assert.Equal(125, cycle.Clock);
        Assert.True(cycle.Update(9625, true, false, false));
        Assert.Equal(125, cycle.Clock);
        Assert.True(cycle.Update(9700, true, true, false));
        Assert.Equal(125, 9700 - cycle.Clock);
        Assert.False(cycle.Update(9800, false, false, true));
    }

    [Fact]
    public void ProcessorKeepsBreweryRecipesAndUsesItsKettleForBothIcons()
    {
        string root = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "ModRoot").Value;
        var defs = XDocument.Load(Path.Combine(root, "Defs/ThingDefs_Buildings/Buildings_Cooking.xml")).Root;
        var processor = defs.Elements("ThingDef").Single(d => (string)d.Element("defName") == "PRF_SelfPrepper");
        var parent = defs.Elements("ThingDef").Single(d => (string)d.Attribute("Name") == (string)processor.Attribute("ParentName"));
        var group = (processor.Element("designatorDropdown") ?? parent.Element("designatorDropdown")).Value;
        Assert.Equal("Placed", defs.Elements("DesignatorDropdownGroupDef").Single(d => d.Element("defName").Value == group).Element("iconSource").Value);
        Assert.Contains(processor.Descendants("importRecipesFrom").Elements("li"), e => e.Value == "Brewery");
        Assert.Equal("(2,2)", (processor.Element("size") ?? parent.Element("size")).Value);
        Assert.Equal("(2,2)", processor.Element("graphicData").Element("drawSize").Value);
        Assert.Equal("SAL3/smart_prepper", processor.Element("graphicData").Element("texPath").Value);
        Assert.Null(processor.Element("uiIconPath"));
        Assert.Single(processor.Descendants("li"), c => (string)c.Attribute("Class") ==
            "ProjectRimFactory.SAL3.Things.Assemblers.CompProperties_PrepperDisplay");
        foreach (var asset in new[] { "smart_prepper", "smart_prepper_working" })
        {
            Assert.True(File.Exists(Path.Combine(TestPaths.SourceRoot, "Modules/Food/Preparation/Graphics/Art/Sources", asset + ".svg")));
            Assert.True(File.Exists(Path.Combine(root, "Textures/SAL3", asset + ".png")));
        }
    }
}
