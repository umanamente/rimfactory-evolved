using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using ProjectRimFactory.Drones;
using Xunit;

namespace ProjectRimFactory.Tests;

public class DroneFlightTests
{
    [Fact]
    public void StraightStepsDoNotRestartTakeoffAndTwoTurnsCanOverlap()
    {
        DroneFlight flight = default;
        flight.Observe(100, 0, 0, false, 0);
        flight.Observe(101, 1, 0, false, 9);
        flight.Observe(110, 1, 0, false, 1);
        Assert.Equal(101, flight.Changed);
        Assert.Equal(default, flight.Previous);

        flight.Observe(111, 1, -1, false, 13);
        flight.Observe(124, 0, -1, false, 9);
        Assert.Equal(new DroneFlight.Step(1, 0), flight.Earlier);
        Assert.Equal(new DroneFlight.Step(1, -1), flight.Previous);
        Assert.Equal(new DroneFlight.Step(0, -1), flight.Current);
        Assert.Equal(111, flight.PreviousChange);
        Assert.Equal(124, flight.Changed);
    }

    [Fact]
    public void BrakeOnceBeforeArrivalAndRestartInTheOppositeDirection()
    {
        DroneFlight flight = default;
        flight.Observe(65, -1, 1, true, 6);
        Assert.Equal(new DroneFlight.Step(-1, 1), flight.Current);
        flight.Observe(66, -1, 1, true, 5);
        Assert.Equal(default, flight.Current);
        flight.Observe(70, -1, 1, true, 1);
        flight.Observe(71, 0, 0, false, 0);
        Assert.Equal(66, flight.Changed);
        Assert.Equal(new DroneFlight.Step(-1, 1), flight.Previous);

        flight.Observe(72, 1, -1, false, 13);
        Assert.Equal(66, flight.PreviousChange);
        Assert.Equal(default, flight.Previous);
        Assert.Equal(new DroneFlight.Step(1, -1), flight.Current);
    }

    [Fact]
    public void CarryingTheSameLoadDoesNotRestartTheLift()
    {
        DroneFlight flight = default;
        flight.ObserveCargo(0, 0f);
        Assert.Equal(0, flight.CargoChange);
        flight.ObserveCargo(0, 1f);
        flight.ObserveCargo(1, 1f);
        Assert.Equal(1, flight.CargoChange);
        flight.ObserveCargo(60, 0f);
        flight.ObserveCargo(61, 0f);
        Assert.Equal(-61, flight.CargoChange);
    }

    [Fact]
    public void DescentRetainsTheLastLoadHeightUntilTheDroneRejoinsNormalFlight()
    {
        DroneFlight flight = default;
        flight.ObserveCargo(100, 1.5f);
        flight.ObserveCargo(150, 0f);
        flight.ObserveCargo(165, 0f);
        Assert.Equal(1.5f, flight.CargoHeight);
        Assert.Equal(-151, flight.CargoChange);
        flight.ObserveCargo(180, 0f);
        Assert.Equal(0, flight.CargoChange);
        flight.ObserveCargo(181, 1f);
        Assert.Equal(182, flight.CargoChange);
        Assert.Equal(1f, flight.CargoHeight);
    }

    [Theory]
    [InlineData(200)]
    [InlineData(5)]
    public void ACameraGapOrTimeResetCannotReplayOldTurns(int tick)
    {
        DroneFlight flight = default;
        flight.Observe(100, 1, 0, false, 9);
        flight.Observe(101, 0, 1, false, 9);
        flight.Observe(tick, -1, 0, false, 9);
        Assert.Equal(flight.Current, flight.Previous);
        Assert.Equal(flight.Current, flight.Earlier);
        Assert.Equal(tick, flight.Changed);
        Assert.Equal(tick, flight.PreviousChange);
    }

    [Fact]
    public void CultivatorUsesRemainingPathStepsIncludingPartialProgress()
    {
        float distance = HatchApproach.OpenDistanceCells;
        int steps = (int)Math.Ceiling(distance);
        float progress = steps - distance;
        Assert.False(HatchApproach.InRange(0, 0f));
        Assert.False(HatchApproach.InRange(steps + 1, progress));
        Assert.True(HatchApproach.InRange(steps, progress));
        Assert.True(HatchApproach.InRange(1, 1f));
    }

    [Fact]
    public void FiveDronesShareOneOpeningThroughASlowFinalCell()
    {
        HatchApproach hatch = default;
        int updates = 0;
        for (int tick = 100; tick < 210; tick++)
        {
            for (int i = 0; i < 5; i++)
            {
                int left = 190 + i * 5 - tick;
                if (left > 0 && hatch.Signal(tick, left > 80 ? left - 80 : left)) updates++;
            }
            Assert.Equal(100, hatch.FirstTick);
            Assert.True(hatch.CloseTick > tick);
        }
        Assert.InRange(updates, 2, 5);
        Assert.InRange(hatch.CloseTick, 210, 225);
    }

    [Fact]
    public void InterruptedReturnsExpireAndClockResetStartsANewOpening()
    {
        HatchApproach hatch = default;
        Assert.True(hatch.Signal(100, 9f));
        Assert.False(hatch.Signal(100, 9f));
        int expired = hatch.CloseTick + 1;
        Assert.True(hatch.Signal(expired, 8f));
        Assert.Equal(expired, hatch.FirstTick);
        Assert.True(hatch.Signal(5, 8f));
        Assert.Equal(5, hatch.FirstTick);
    }

    [Fact]
    public void CultivatorDockArtworkMatchesTheLidAndDroneCounts()
    {
        var root = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "ModRoot").Value;
        var defs = XDocument.Load(Path.Combine(root, "Defs/ThingDefs_Buildings/Buildings_Cultivators.xml")).Root;
        var group = defs.Elements("DesignatorDropdownGroupDef")
            .Single(e => (string)e.Element("defName") == "PRF_CultivatorGroup");
        Assert.Equal("Placed", (string)group.Element("iconSource"));
        foreach (var (model, capacity, canvas) in new[] { ("I", 1, 300), ("II", 2, 300),
                     ("II_sun", 2, 350), ("III", 5, 300) })
        {
            var def = defs.Elements("ThingDef").Single(e => (string)e.Element("defName") == "PRF_DroneCultivator_" + model);
            var station = def.Element("modExtensions").Elements("li")
                .Single(e => (string)e.Attribute("Class") == "ProjectRimFactory.Drones.DefModExtension_DroneStation");
            Assert.True((bool)station.Element("displayDormantDrones"));
            Assert.Equal(capacity, (int)station.Element("maxNumDrones"));
            var graphic = def.Element("graphicData");
            Assert.Equal(model == "II_sun" ? "(1.1,1.1)" : "(1,1)", (string)graphic.Element("drawSize") ?? "(1,1)");
            var png = File.ReadAllBytes(Path.Combine(root, "Textures", graphic.Element("texPath").Value + ".png"));
            Assert.Equal(canvas, BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16)));
            Assert.Equal(canvas, BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20)));
        }
    }

    [Fact]
    public void FlightWritesDepthAfterWallShadingAndBeforeMapLighting()
    {
        var root = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "ModRoot").Value;
        var program = XDocument.Load(Path.Combine(root, "Defs/ShaderDefs/DroneFlight.xml"))
            .Root.Elements("ShaderDef").Single(e => (string)e.Element("defName") == "RFE_DroneFlight")
            .Element("shaderProgram");
        Assert.True((bool)program.Element("transparent"));
        Assert.True((bool)program.Element("depthWrite"));
        Assert.InRange((int)program.Element("renderQueue"), 2951, 3099);

        var vertex = File.ReadAllText(Path.Combine(root, "Shaders/Map", program.Element("vertexShaderFileName").Value));
        var fragment = File.ReadAllText(Path.Combine(root, "Shaders/Map", program.Element("fragmentShaderFileName").Value));
        Assert.Contains("u._ShadowAltitude", vertex);
        Assert.Contains("gl_FragDepth", fragment);
        Assert.Contains("shadowDepth", fragment);
        Assert.Contains("discard", fragment);
    }

    [Fact]
    public void ReadoutsFollowTheirScreensWithoutWritingDepthOverTheMap()
    {
        var root = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "ModRoot").Value;
        XElement Program(string file, string name) => XDocument.Load(Path.Combine(root, "Defs/ShaderDefs", file))
            .Root.Elements("ShaderDef").Single(e => (string)e.Element("defName") == name)
            .Element("shaderProgram");
        var text = Program("DisplayText.xml", "RFE_DisplayText");
        Assert.True((bool)text.Element("transparent"));
        Assert.False((bool)text.Element("depthWrite"));
        foreach (var screen in new[] { Program("Industry.xml", "RFE_Industry"),
                     Program("FieldCaseBattery.xml", "PRF_FieldCaseGlow") })
            Assert.True((int)text.Element("renderQueue") > (int)screen.Element("renderQueue"));
    }

    [Fact]
    public void OnlyTheFlyingBodyUsesTheFlightShaderAndTheCarriedNodeCanDeferToIt()
    {
        var root = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "ModRoot").Value;
        XElement Def(string file, string name) => XDocument.Load(Path.Combine(root, "Defs", file))
            .Root.Elements().Single(e => (string)e.Element("defName") == name);
        const string races = "ThingDefs_Races/Races_Base.xml";
        var drone = Def(races, "PRFDrone");
        var body = Def(races, "PRFDroneKind").Descendants("bodyGraphicData").Single();
        var module = Def("ThingDefs_Items/Things_Common.xml", "PRF_DroneModule").Element("graphicData");
        Assert.Equal("RFE_DroneFlight", body.Element("shaderType").Value);
        Assert.Equal("1", body.Element("drawSize").Value);
        Assert.Null(body.Element("shadowData"));
        var raceGraphic = drone.Element("graphicData");
        Assert.Equal("Common/DroneModule", body.Element("texPath").Value);
        Assert.Equal(body.Element("texPath").Value, raceGraphic.Element("texPath").Value);
        Assert.Null(raceGraphic.Element("shadowData"));
        Assert.Null(body.Element("shadowData"));
        Assert.NotEqual("RFE_DroneFlight", (string)raceGraphic.Element("shaderType"));
        Assert.Equal("Common/RFE_PackedDrone", module.Element("texPath").Value);
        Assert.NotEqual("RFE_DroneFlight", (string)module.Element("shaderType"));
        var packed = File.ReadAllBytes(Path.Combine(root, "Textures", module.Element("texPath").Value + ".png"));
        Assert.Equal(256, BinaryPrimitives.ReadInt32BigEndian(packed.AsSpan(16)));
        Assert.Equal(256, BinaryPrimitives.ReadInt32BigEndian(packed.AsSpan(20)));

        var tree = Def("ThingDefs_Races/DroneRenderTree.xml", drone.Element("race").Element("renderTree").Value);
        var nodes = tree.Element("root").Element("children").Elements("li");
        Assert.Single(nodes, e => (string)e.Element("workerClass") == "ProjectRimFactory.Drones.DroneFlightWorker");
        Assert.Single(nodes, e => (string)e.Element("workerClass") == "ProjectRimFactory.Drones.DroneCargoWorker");
        Assert.DoesNotContain(nodes, e => (string)e.Element("workerClass") == "PawnRenderNodeWorker_Carried");
        var png = File.ReadAllBytes(Path.Combine(root, "Textures", body.Element("texPath").Value + ".png"));
        Assert.Equal(300, BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16)));
        Assert.Equal(300, BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20)));
    }
}
