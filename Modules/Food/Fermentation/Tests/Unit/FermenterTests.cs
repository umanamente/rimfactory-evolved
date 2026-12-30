using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using ProjectRimFactory.SAL3.Things.Assemblers;
using Xunit;

namespace ProjectRimFactory.Tests;

public class FermenterTests
{
    [Fact]
    public void EmptyTankAndFreshBatchHaveDifferentWindows()
    {
        var idle = FermenterState.Read(true, null, false, false, false);
        var waiting = FermenterState.Read(true, null, true, false, false);
        var fresh = FermenterState.Read(true, 0, true, false, false);
        Assert.Equal(new FermenterState(-1, TankLamp.Off, TankTap.Off, true), idle);
        Assert.Equal(idle with { Lamp = TankLamp.Waiting }, waiting);
        Assert.Equal(new FermenterState(0, TankLamp.Brewing, TankTap.Off, true), fresh);
    }

    [Fact]
    public void BeerRemainsUntilDeliveryEvenWhenAnotherBillIsWaiting()
    {
        var ready = FermenterState.Read(true, null, true, true, false);
        var full = FermenterState.Read(true, null, true, true, true);
        var next = FermenterState.Read(true, .24f, true, true, false);
        var clear = FermenterState.Read(true, .24f, true, false, false);
        Assert.Equal(new FermenterState(1, TankLamp.Off, TankTap.Ready, true), ready);
        Assert.Equal(new FermenterState(1, TankLamp.Full, TankTap.Full, true), full);
        Assert.Equal(new FermenterState(.24f, TankLamp.Brewing, TankTap.Ready, true), next);
        Assert.Equal(next with { Tap = TankTap.Off }, clear);
    }

    [Theory]
    [InlineData(null, false, false, -1f)]
    [InlineData(.45f, false, false, .45f)]
    [InlineData(.18f, true, false, .18f)]
    [InlineData(null, true, false, 1f)]
    [InlineData(null, true, true, 1f)]
    public void LossOfPowerOnlyExtinguishesLights(float? progress, bool queued, bool full, float level)
    {
        Assert.Equal(new FermenterState(level, TankLamp.Off, TankTap.Off, false),
            FermenterState.Read(false, progress, true, queued, full));
    }

    private static readonly string ModRoot = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(x => x.Key == "ModRoot").Value;

    private static XElement LoadTank() =>
        XDocument.Load(Path.Combine(ModRoot, "Defs/ThingDefs_Buildings/Buildings_Cooking.xml")).Root
            .Elements("ThingDef").Single(d => (string)d.Element("defName") == "PRF_FermentingBarrel");

    [Fact]
    public void OnlyTheHatchIsRaisedAboveTheLayerOfMachines()
    {
        // A raised housing would cut off the top of a crate in front of the tank.
        var tank = LoadTank();
        Assert.Equal("Building", (string)tank.Element("altitudeLayer"));
        Assert.Null(tank.Element("graphicData").Element("addTopAltitudeBias"));
    }

    [Fact]
    public void SteelHousingIsUsedForBothIconsAndOnlyOneDisplayIsAttached()
    {
        var tank = LoadTank();
        var defs = tank.Parent;
        var parent = defs.Elements("ThingDef").Single(d => (string)d.Attribute("Name") == (string)tank.Attribute("ParentName"));
        var group = (tank.Element("designatorDropdown") ?? parent.Element("designatorDropdown")).Value;
        Assert.Equal("Placed", defs.Elements("DesignatorDropdownGroupDef").Single(d => d.Element("defName").Value == group).Element("iconSource").Value);
        Assert.Equal("(1,1)", tank.Element("size").Value);
        Assert.Equal("(1.8,1.8)", tank.Element("graphicData").Element("drawSize").Value);
        Assert.Equal("SAL3/brewer", tank.Element("graphicData").Element("texPath").Value);
        Assert.Null(tank.Element("uiIconPath"));
        Assert.Single(tank.Descendants("li"), c => (string)c.Attribute("Class") ==
            "ProjectRimFactory.SAL3.Things.Assemblers.CompProperties_FermenterDisplay");
        Assert.True(File.Exists(Path.Combine(TestPaths.SourceRoot, "Modules/Food/Fermentation/Graphics/Art/Sources/brewer.svg")));
        Assert.True(File.Exists(Path.Combine(ModRoot, "Textures/SAL3/brewer.png")));
    }
}
