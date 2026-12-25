using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using ProjectRimFactory.AutoMachineTool;
using Xunit;

namespace ProjectRimFactory.Tests;

public sealed class TransitTests
{
    private static string Root => typeof(TransitTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(a => a.Key == "ModRoot").Value;

    [Fact]
    public void BeltsAndSplittersUseStandaloneGraphicsForBuildingsIconsAndBlueprints()
    {
        var defs = XDocument.Load(Path.Combine(Root, "Defs/ThingDefs_Buildings/Buildings_Logistics.xml"));
        var conveyors = defs.Root.Elements("ThingDef")
            .Where(def => ((string)def.Element("defName"))?.StartsWith("PRF_Conveyor_", StringComparison.Ordinal) == true)
            .ToArray();
        Assert.Equal(10, conveyors.Length);
        foreach (var def in conveyors)
        {
            var graphic = def.Element("graphicData");
            var path = graphic.Element("texPath").Value;
            Assert.Equal("Graphic_Single", (string)graphic.Element("graphicClass"));
            Assert.Equal(path, (string)def.Element("uiIconPath"));
            Assert.True(File.Exists(Path.Combine(Root, "Textures", path + ".png")), path);
            if (def.Element("building")?.Element("blueprintGraphicData") is { } blueprint)
            {
                Assert.Equal("Graphic_Single", (string)blueprint.Element("graphicClass"));
                Assert.Equal(path, (string)blueprint.Element("texPath"));
            }
        }
    }

    [Fact]
    public void ShortClockPreservesSubTickPrecisionAndContinuityOnOldMaps()
    {
        Assert.Equal(4567.75f, TransitMotion.Clock(1300004568, -.25f));
        Assert.Equal(4568, TransitMotion.Clock(1300004568, 0));
        Assert.Equal(.27f, TransitMotion.Travel(10001, 9998, 0, .09f), .00001f);
        Assert.Equal(.30f, TransitMotion.Travel(3000, 10, .30f, 0));
        Assert.Equal(.30f, TransitMotion.Travel(9, 10, .30f, .03f));
        Assert.Equal(1f, TransitMotion.Travel(50, 0, 0, .03f));
        Assert.Equal(0f, TransitMotion.Travel(10000, 0, 1, -1f / 12f));
        Assert.Equal(0f, TransitMotion.Travel(12, 0, 1, -1f / 12f));
    }

    [Theory]
    [InlineData(1, .60, .90, 1.20)]
    [InlineData(3, .75, 1.125, 1.50)]
    [InlineData(6, .90, 1.35, 1.80)]
    [InlineData(12, .90, 1.35, 1.80)]
    [InlineData(15, .90, 1.35, 1.80)]
    [InlineData(20000, .90, 1.35, 1.80)]
    public void BeltSpeedsStayReadableAcrossGameAndFrameRates(float multiplier, double slow, double medium, double fast)
    {
        foreach (int fps in new[] { 20, 30, 60, 144, 240 })
        {
            var clock = new BeltClock();
            double[] distance = new double[3];
            for (int frame = 0; frame < 10 * fps; frame++)
            {
                var previous = clock;
                clock.Advance(1f / fps, multiplier);
                for (int i = 0; i < 3; i++)
                {
                    double step = clock.Phase(i + 1) - previous.Phase(i + 1);
                    if (step < 0) step++;
                    Assert.InRange(step, 0, .090001);
                    distance[i] += step;
                }
            }
            Assert.Equal(slow, distance[0] / 10, 5);
            Assert.Equal(medium, distance[1] / 10, 5);
            Assert.Equal(fast, distance[2] / 10, 5);
        }
    }

    [Fact]
    public void SpeedChangesPauseAndStallsPreserveBeltPhase()
    {
        var clock = new BeltClock();
        clock.Advance(.05f, 1);
        float before = clock.Phase(3);
        clock.Advance(.05f, 12);
        Assert.InRange(clock.Phase(3) - before, .06001f, .08999f);
        var paused = clock;
        for (int i = 0; i < 300; i++) clock.Advance(.016f, 0);
        Assert.Equal(paused.Cycle, clock.Cycle);
        clock.Advance(5, 15);
        paused.Advance(.05f, 6);
        Assert.Equal(paused.Cycle, clock.Cycle);
        before = clock.Phase(3);
        clock.Advance(.01f, 1);
        Assert.InRange(clock.Phase(3) - before, .01201f, .01799f);
    }

    [Fact]
    public void SpeedRampsIntegrateTheSameDistanceAtDifferentFrameRates()
    {
        static float Run(int fps)
        {
            var clock = new BeltClock();
            foreach (int speed in new[] { 1, 3, 6, 0, 12, 3, 1 })
                for (int f = 0; f < fps / 2; f++) clock.Advance(1f / fps, speed);
            return clock.Cycle;
        }
        Assert.Equal(Run(30), Run(144), .00001f);
    }

    [Fact]
    public void TwoHalvesOfACornerFormAContinuousQuarterCircle()
    {
        Assert.Equal((-.5f, 0f), TransitMotion.Corner(0));
        var last = TransitMotion.Corner(1);
        Assert.Equal(0f, last.Incoming, .00001f);
        Assert.Equal(.5f, last.Outgoing, .00001f);
        for (int n = 0; n <= 100; ++n)
        {
            var (a, b) = TransitMotion.Corner(n * .01f);
            Assert.Equal(.25f, (a + .5f) * (a + .5f) + (b - .5f) * (b - .5f), .00001f);
        }
    }

    private static int Period(float rate) => 2 + (int)MathF.Ceiling((1 - rate) / rate);

    [Theory]
    [InlineData(.03f, .03f)]
    [InlineData(.06f, .06f)]
    [InlineData(.09f, .09f)]
    [InlineData(.03f, .09f)]
    [InlineData(.09f, .03f)]
    public void CargoKeepsMovingAcrossTheHandoff(float first, float second)
    {
        float a = 1f / Period(first), b = 1f / Period(second);
        var before = CargoMotion.Arrive(0, a, Period(first), a);
        var after = CargoMotion.Arrive(0, a, Period(second), b);
        Assert.Equal(1, before.At(Period(first)), .0001f);
        Assert.Equal(1, after.At(Period(second)), .0001f);
        // The displayed clock runs behind the tick of the handoff, so the next belt shows the end of the approach.
        for (float late = 0; late <= 1; late += .125f)
            Assert.Equal(before.At(Period(first) - late), 1 + after.At(-late), .021f);
        float slow = .5f * Math.Min(a, b), last = -a;
        for (float tick = -.75f; tick <= Period(second); tick += .25f)
        {
            float at = after.At(tick);
            Assert.True(at - last >= .25f * slow, $"The stack waits at tick {tick}");
            last = at;
        }
    }

    [Theory]
    [InlineData(.03f)]
    [InlineData(.06f)]
    [InlineData(.09f)]
    public void BlockedCargoStopsSoftlyAndReturns(float rate)
    {
        float pace = 1f / Period(rate);
        foreach (float from in new[] { 0, .2f, .29f, .5f, .93f, 1 })
        {
            var stop = CargoMotion.Settle(from, pace, .3f, pace);
            Assert.Equal(from, stop.At(0), .0001f);
            Assert.Equal(pace, stop.SpeedAt(0), .2f * pace);
            Assert.Equal(.3f, stop.At(500), .0001f);
            float peak = from, last = pace;
            for (float tick = .5f; tick < 200; tick += .5f)
            {
                peak = Math.Max(peak, stop.At(tick));
                float speed = stop.SpeedAt(tick);
                Assert.InRange(speed, -.7f * pace, 1.2f * pace);
                Assert.InRange(speed - last, -.8f * pace, .3f * pace);
                last = speed;
            }
            Assert.InRange(peak, from, Math.Max(from, .3f) + .1f);
            // The next cell becomes free while the stack is still on its way back.
            float at = stop.At(12), back = stop.SpeedAt(12);
            var leave = CargoMotion.Arrive(at, back, 25, pace);
            Assert.Equal(at, leave.At(0), .0001f);
            Assert.Equal(back, leave.SpeedAt(0), .15f * pace);
            Assert.Equal(1, leave.At(25), .0001f);
        }
    }

    [Fact]
    public void LateHandoffSlowsCargoWithoutStoppingAtTheBorder()
    {
        var move = CargoMotion.Arrive(0, .03f, 33, .03f);
        Assert.True(move.At(34) > move.At(33) + .01f);
        Assert.True(move.At(36) > move.At(35));
        Assert.InRange(move.At(1000), 1, 1.1001f);
        // A stack that was refused at the border and accepted a moment later goes on from where it rolled.
        var refused = CargoMotion.Settle(1, .03f, .3f, .03f);
        var accepted = CargoMotion.Arrive(refused.At(3), refused.SpeedAt(3), 3, .03f);
        for (float tick = 0; tick <= 3; tick += .5f) Assert.InRange(accepted.At(tick), refused.At(3) - .02f, 1.1f);
    }

    [Fact]
    public void CargoTurnsOnATableWithoutAStop()
    {
        Assert.Equal((-.2f, 0f), CargoMotion.Table(-.2f));
        var last = CargoMotion.Table(0);
        for (int i = 1; i <= 120; i++)
        {
            var now = CargoMotion.Table(i * .01f);
            float step = MathF.Abs(now.Incoming - last.Incoming) + now.Outgoing - last.Outgoing;
            Assert.InRange(step, .0005f, .016f);
            last = now;
        }
        Assert.Equal((0f, 1f), CargoMotion.Table(1));
    }

    [Fact]
    public void StacksTakenByAMachineNeedTimeInProportionToTheirWay()
    {
        Assert.Equal(14, TransitMotion.IntakeTicks(0));
        Assert.Equal(40, TransitMotion.IntakeTicks(1));
        Assert.Equal(66, TransitMotion.IntakeTicks(5));
    }

    [Fact]
    public void NativeStraightAndAngledArmsNeedNoExtraSaveFields()
    {
        Assert.Equal(0, TransitMotion.DefaultOutput(false, true));
        Assert.Equal(0, TransitMotion.DefaultOutput(false, false));
        Assert.Equal(1, TransitMotion.DefaultOutput(true, true));
        Assert.Equal(3, TransitMotion.DefaultOutput(true, false));
        Assert.True(TransitMotion.ValidOutput(-1));
        foreach (int offset in new[] { 0, 1, 3 }) Assert.True(TransitMotion.ValidOutput(offset));
        foreach (int offset in new[] { -2, 2, 4 }) Assert.False(TransitMotion.ValidOutput(offset));
    }

    [Fact]
    public void TransferArmsReachAllTwelvePairsOfDistinctNeighbors()
    {
        for (int from = 0; from < 4; ++from)
        for (int to = 0; to < 4; ++to)
        {
            if (from == to) continue;
            var start = TransitMotion.Reach(from, to, 0);
            var end = TransitMotion.Reach(from, to, 1);
            Assert.Equal(from * 90f, start.Angle);
            Assert.Equal(to * 90f, (end.Angle + 360f) % 360f);
            Assert.Equal(1f, start.Radius);
            Assert.Equal(1f, end.Radius, .00001f);
            Assert.InRange(TransitMotion.Reach(from, to, .5f).Radius, .6f, .9f);
            Assert.InRange(Math.Abs(end.Angle - start.Angle), 90f, 180f);
        }
    }

    [Fact]
    public void ArmPoseFollowsTheStackAndWaitsWithdrawn()
    {
        for (int from = 0; from < 4; ++from)
        for (int to = 0; to < 4; ++to)
        {
            if (from == to) continue;
            // From the end of the first stroke the claw is exactly where the shader puts the stack.
            for (int n = 8; n <= 100; ++n)
            {
                var stack = TransitMotion.Reach(from, to, n * .01f);
                var arm = TransitMotion.Arm(from, to, n * .01f, true);
                Assert.Equal(stack.Angle, arm.Angle, .001f);
                Assert.Equal(stack.Radius, arm.Radius, .0001f);
            }
            var taking = TransitMotion.Arm(from, to, 0, true);
            var waiting = TransitMotion.Arm(from, to, 0, false);
            Assert.Equal((taking.Angle, taking.Radius, taking.Grip), (waiting.Angle, waiting.Radius, waiting.Grip));
            Assert.Equal(.79f, waiting.Radius, .0001f);
            Assert.Equal(1f, TransitMotion.Arm(from, to, .5f, true).Grip);
            // The empty arm starts its way back where the stack was put down.
            var placed = TransitMotion.Arm(from, to, 1, true);
            var leaving = TransitMotion.Arm(from, to, 1, false);
            Assert.Equal(placed.Angle, leaving.Angle, .001f);
            Assert.Equal(placed.Radius, leaving.Radius, .0001f);
            Assert.Equal(0f, placed.Grip, .0001f);
        }
    }

    [Fact]
    public void ConstructionFacingAndBendPreserveAllArmRoutes()
    {
        for (int facing = 0; facing < 4; facing++)
        {
            int input = (facing + 2) % 4;
            Assert.Equal(new ArmRoute(input, facing), ArmRoute.FromFacing(facing, -1, false));
            Assert.Equal(new ArmRoute(input, (facing + 3) % 4), ArmRoute.FromFacing(facing, -1, true));
            for (int output = 0; output < 4; output++)
            {
                if (input == output) continue;
                var route = new ArmRoute(input, output);
                Assert.Equal(facing, route.Facing);
                Assert.True(TransitMotion.ValidOutput(route.Bend));
                Assert.Equal(route, ArmRoute.FromFacing(route.Facing, route.Bend, false));
                Assert.Equal(route, ArmRoute.FromFacing(route.Facing, route.Bend, true));
            }
        }
    }

    [Fact]
    public void ArmPicksSwapConflictingSidesAndKeepOtherRoutesIndependent()
    {
        for (int from = 0; from < 4; from++)
        for (int to = 0; to < 4; to++)
        {
            if (from == to) continue;
            var route = new ArmRoute(from, to);
            Assert.Equal(route, route.Swap().Swap());
            for (int side = 0; side < 4; side++)
            {
                var input = route.At(true, side);
                var output = route.At(false, side);
                Assert.Equal(new ArmRoute(side, side == to ? from : to), input);
                Assert.Equal(new ArmRoute(side == from ? to : from, side), output);
                Assert.Equal(input, input.At(true, side));
                Assert.Equal(output, output.At(false, side));
            }
        }
    }

    [Fact]
    public void ArmsHoldCargoStillWhileClosingAndOpening()
    {
        foreach (int to in new[] { 1, 2, 3 })
        {
            Assert.Equal(TransitMotion.Reach(0, to, 0), TransitMotion.Reach(0, to, .16f));
            Assert.Equal(TransitMotion.Reach(0, to, 1), TransitMotion.Reach(0, to, .92f));
            var middle = TransitMotion.Reach(0, to, .54f);
            Assert.Equal(to == 2 ? .755f : .885f, middle.Radius, .0001f);
            Assert.Equal(45f * TransitMotion.Turn(0, to), middle.Angle, .0001f);
        }
    }

    [Fact]
    public void ConstructionAndGhostTexturesResolveForAllLegacyVariants()
    {
        var defs = XDocument.Load(Path.Combine(Root, "Defs/ThingDefs_Buildings/Buildings_Logistics.xml")).Root;
        string[] groups = ["PRF_BeltsGroup", "PRF_UgBeltsGroup", "PRF_WallBeltsGroup", "PRF_PullersGroup"];
        foreach (var id in groups)
            Assert.Equal("Placed", defs.Elements("DesignatorDropdownGroupDef")
                .Single(g => g.Element("defName")?.Value == id).Element("iconSource")?.Value);
        var devices = defs.Elements("ThingDef").Where(t => t.Element("defName")?.Value is { } id &&
            (id.StartsWith("PRF_Conveyor_") || id.StartsWith("PRF_SimplePuller_"))).ToArray();
        Assert.Equal(14, devices.Length);
        foreach (var def in devices)
        {
            string path = def.Element("uiIconPath")?.Value;
            Assert.StartsWith("Transit/", path);
            Assert.Equal(path, def.Element("graphicData")?.Element("texPath")?.Value);
            Assert.True(File.Exists(Path.Combine(Root, "Textures", path + ".png")));
            foreach (var bp in def.Descendants("blueprintGraphicData"))
                Assert.Equal(path, bp.Element("texPath")?.Value);
        }
    }

    [Fact]
    public void TransitMaterialsResolveWithoutAnAnimationAtlas()
    {
        var defs = XDocument.Load(Path.Combine(Root, "Defs/ShaderDefs/Transit.xml")).Root;
        Assert.Equal(2, defs.Elements("ShaderDef").Count());
        foreach (var def in defs.Elements("ShaderDef"))
        {
            var program = def.Element("shaderProgram");
            foreach (string stage in new[] { "vertex", "fragment" })
            {
                var file = program.Element(stage + "ShaderFileName").Value;
                Assert.True(File.Exists(Path.Combine(Root, "Shaders/Map", file)));
            }
        }
        Assert.False(File.Exists(Path.Combine(Root, "Textures/Transit/BeltFrames.png")));
    }
}
