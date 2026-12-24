using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using ProjectRimFactory.Drones;
using Xunit;

namespace ProjectRimFactory.Tests;

public class MiniDockTests
{
    private static readonly string Root = Assembly.GetExecutingAssembly()
        .GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "ModRoot").Value;

    private static XElement Load(string path) => XDocument.Load(Path.Combine(Root, path)).Root;

    private static void CheckArtwork(string path, int side)
    {
        var svg = XDocument.Load(Path.Combine(TestPaths.SourceRoot, $"Modules/Drones/Graphics/Art/Sources/{Path.GetFileName(path)}.svg")).Root;
        Assert.Equal(side, (int)svg.Attribute("width"));
        Assert.Equal(side, (int)svg.Attribute("height"));
        using var texture = File.OpenRead(Path.Combine(Root, $"Textures/{path}.png"));
        var header = new byte[24];
        texture.ReadExactly(header);
        Assert.Equal(side, BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(16)));
        Assert.Equal(side, BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(20)));
    }

    [Theory]
    [InlineData("PRF_MiniHelper", null, "MiniDroneStation", 2)]
    [InlineData("PRF_MiniHelperFishing", "Vanilla_Fishing_Expanded", "MiniDroneStationFishing", 1)]
    [InlineData("PRF_MiniHelperAtomic", "RimAtomics", "MiniDroneStationAtomic", 2)]
    [InlineData("PRF_MiniDroneColumn", null, "DroneColumn", 2)]
    public void ArtAndMenuMatchTheSingleCellDock(string name, string patch, string asset, int slots)
    {
        var defs = Load("Defs/ThingDefs_Buildings/Buildings_Drones.xml");
        var source = patch == null ? defs : Load($"Patches/Drones/{patch}.xml");
        var building = source.Descendants("ThingDef").Single(e => (string)e.Element("defName") == name);
        var parent = defs.Elements("ThingDef").Single(e => (string)e.Attribute("Name") == "PRF_MiniDroneStation");
        Assert.Equal("PRF_MiniDroneStation", (string)building.Attribute("ParentName"));
        Assert.Equal("(1,1)", (string)(building.Element("size") ?? parent.Element("size")));
        Assert.Equal(slots, (int)building.Descendants("fuelCapacity").Single());
        var graphic = building.Element("graphicData");
        var path = (string)graphic.Element("texPath");
        Assert.Equal("Drones/" + asset, path);
        if (name == "PRF_MiniDroneColumn")
        {
            Assert.Equal("(1.5,1.5)", (string)graphic.Element("drawSize"));
            Assert.Equal("(0,0,0.2)", (string)graphic.Element("drawOffset"));
            Assert.Equal("CutoutComplex", (string)graphic.Element("shaderType"));
            CheckArtwork(path, 256);
            CheckArtwork(path + "_m", 256);
            CheckArtwork((string)building.Element("uiIconPath"), 256);
        }
        else
        {
            var group = (string)building.Element("designatorDropdown");
            Assert.Equal("PRF_MiniDroneStationGroup", group);
            var menu = defs.Elements("DesignatorDropdownGroupDef").Single(e => (string)e.Element("defName") == group);
            Assert.Equal("Placed", (string)menu.Element("iconSource"));
            CheckArtwork(path, 300);
        }
    }

    [Fact]
    public void ExpiredLaunchInputCannotRestartAfterClockRollback()
    {
        var flight = new DroneFlight { LaunchTick = 120 };
        flight.Observe(135, 0, 1, false, 9);
        Assert.Equal(120, flight.LaunchTick);
        flight.Observe(180, 0, 1, false, 9);
        Assert.Null(flight.LaunchTick);
        flight.LaunchTick = 240;
        flight.Observe(0, 0, 0, false, 0);
        Assert.Null(flight.LaunchTick);
    }
}
