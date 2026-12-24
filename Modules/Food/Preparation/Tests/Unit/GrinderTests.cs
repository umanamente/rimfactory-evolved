using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using ProjectRimFactory.SAL3.Things.Assemblers;
using Xunit;

namespace ProjectRimFactory.Tests;

public class GrinderTests
{
    [Theory]
    [InlineData(10)]
    [InlineData(60)]
    [InlineData(130)]
    public void NextOrderKeepsRotorAndFeedPhaseEvenAfterDeferredSearch(int gap)
    {
        var drive = new GrinderMotion();
        drive.Start(100);
        int next = 550 + gap;
        for (int t = 550; t <= next; ++t)
        {
            if (t == next) drive.Start(t);
            Assert.True(drive.Sample(t, out float angle, out float feed, out float light));
            int elapsed = t - 100 - 24;
            Assert.Equal((float)(elapsed % 72 * Math.Tau / 72), angle, 5);
            Assert.Equal(elapsed % 105 / 105f, feed, 5);
            Assert.Equal(1f, light);
        }
    }

    [Fact]
    public void OldOrdersKeepBothMotorPeriodsWithoutReplayingTheRamp()
    {
        var drive = new GrinderMotion();
        drive.Start(10);
        foreach (int age in new[] { 47, 48, 2519, 2520, 2568, 100_000_001, 1_500_000_000 })
        {
            Assert.True(drive.Clock(10 + age, out int packed, out int coast));
            Assert.Equal(0, coast);
            Assert.InRange(packed, 0, 2567);
            Assert.Equal(age < 48, packed < 48);
            Assert.Equal(age % 72, packed % 72);
            Assert.Equal(age % 105, packed % 105);
        }
    }

    [Fact]
    public void ConfirmedIdleCoastsOnceAndPowerLossClearsMotion()
    {
        var drive = new GrinderMotion();
        Assert.False(drive.Sample(20, out _, out _, out _));
        drive.Start(100);
        drive.Idle(550);
        Assert.True(drive.Sample(550, out float before, out _, out _));
        drive.Idle(560);
        Assert.True(drive.Sample(574, out float later, out _, out float light));
        Assert.NotEqual(before, later);
        Assert.Equal(.5f, light);
        Assert.False(drive.Sample(598, out _, out _, out _));
        drive.Start(620);
        Assert.True(drive.Sample(644, out _, out _, out light));
        Assert.Equal(1f, light);
        drive = default;
        Assert.False(drive.Sample(645, out _, out _, out _));
    }

    [Fact]
    public void GrinderHasOneHousingForBothBuildIconsAndOneOverlay()
    {
        string root = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(x => x.Key == "ModRoot").Value;
        var defs = XDocument.Load(Path.Combine(root, "Defs/ThingDefs_Buildings/Buildings_Cooking.xml")).Root;
        var grinder = defs.Elements("ThingDef").Single(d => (string)d.Element("defName") == "PRF_MeatGrinder");
        var parent = defs.Elements("ThingDef").Single(d => (string)d.Attribute("Name") == (string)grinder.Attribute("ParentName"));
        var group = (grinder.Element("designatorDropdown") ?? parent.Element("designatorDropdown")).Value;
        Assert.Equal("Placed", defs.Elements("DesignatorDropdownGroupDef").Single(d => d.Element("defName").Value == group).Element("iconSource").Value);
        Assert.Equal("(2,2)", (grinder.Element("size") ?? parent.Element("size")).Value);
        Assert.Equal("(2.1,2.1)", grinder.Element("graphicData").Element("drawSize").Value);
        Assert.Equal("SAL3/smart_butcher", grinder.Element("graphicData").Element("texPath").Value);
        Assert.Null(grinder.Element("uiIconPath"));
        Assert.Empty(grinder.Descendants("workingGraphicData"));
        Assert.Single(grinder.Descendants("li"), c => (string)c.Attribute("Class") ==
            "ProjectRimFactory.SAL3.Things.Assemblers.CompProperties_GrinderDisplay");
        foreach (var asset in new[] { "smart_butcher", "smart_butcher_working" })
            Assert.True(File.Exists(Path.Combine(root, "Textures/SAL3", asset + ".png")));
    }
}
