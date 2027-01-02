using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using ProjectRimFactory.Industry.Machines;
using Xunit;

namespace ProjectRimFactory.Tests;

public class BreakerDisplayTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DrawBoundariesAgreeWithTheAtlas(bool on)
    {
        for (int i = 0; i < 80; i++)
        {
            float time = (i + .5f) / 30;
            int frame = BreakerMotion.Frame(on, true, true, time);
            Assert.Equal(frame == BreakerMotion.Closed, BreakerMotion.ClosedAt(on, BreakerMotion.Step(time)));
            Assert.Equal(frame is BreakerMotion.Warning or BreakerMotion.Dark,
                BreakerMotion.OpenAt(on, BreakerMotion.Step(time)));
        }
    }

    [Fact]
    public void ATripOpensOnceAndKeepsFlashingUntilTheSwitchIsActuallyReset()
    {
        for (int frame = 0; frame < 15; frame++)
            Assert.Equal(frame, BreakerMotion.Frame(false, true, true, (frame + .5f) / 30));

        // Waiting can span many days or be restored directly from a save.
        foreach (bool justTripped in new[] { true, false })
        foreach (int start in new[] { 1, 60, 3600 })
        {
            var frames = Enumerable.Range(0, 30).Select(i =>
                BreakerMotion.Frame(false, justTripped, true, start + (i + .5f) / 30)).ToArray();
            Assert.Equal(6, frames.Zip(frames.Skip(1)).Count(pair =>
                pair.First == BreakerMotion.Warning && pair.Second == BreakerMotion.Dark));
            Assert.Equal(18, frames.Count(frame => frame == BreakerMotion.Warning));
        }
    }

    [Fact]
    public void ResetFinishesOnTheNormalSpriteAndManualShutdownSkipsTheTripFlash()
    {
        for (int step = 0; step < 23; step++)
        {
            float time = (step + .5f) / 30;
            Assert.Equal(17 + step, BreakerMotion.Frame(true, false, false, time));
            if (step < 15) Assert.InRange(BreakerMotion.Frame(false, false, false, time), 17, 37);
            else Assert.Equal(BreakerMotion.Warning, BreakerMotion.Frame(false, false, false, time));
        }
        Assert.Equal(BreakerMotion.Closed, BreakerMotion.Frame(true, false, false, 1));
    }

    [Fact]
    public void ContactSparksNeverOverlapTheTripOrResetAnimation()
    {
        for (int pose = BreakerMotion.Closed; pose < 40; pose++)
        {
            if (pose is BreakerMotion.Warning or BreakerMotion.Dark) continue;
            for (int blade = 0; blade < 2; blade++)
                Assert.Equal(-1, BreakerMotion.SparkFrame(pose, .6f, 0, blade));
        }
    }

    [Fact]
    public void OpenContactsSparkIndependentlyOfEachOtherAndTheLamp()
    {
        for (int id = 0; id < BreakerMotion.SparkVariants; id++)
        {
            var phases = new bool[4];
            var variants = new bool[2, BreakerMotion.SparkVariants];
            for (int tick = 0; tick < 300; tick++)
            {
                float elapsed = .5f + (tick + .5f) / 30;
                int active = 0;
                for (int blade = 0; blade < 2; blade++)
                {
                    int spark = BreakerMotion.SparkFrame(BreakerMotion.Warning, elapsed, id, blade);
                    Assert.Equal(spark, BreakerMotion.SparkFrame(BreakerMotion.Dark, elapsed, id, blade));
                    Assert.InRange(spark, -1, BreakerMotion.SparkVariants * BreakerMotion.SparkFrames - 1);
                    if (spark < 0) continue;
                    active |= 1 << blade;
                    variants[blade, spark / BreakerMotion.SparkFrames] = true;
                }
                phases[active] = true;
            }
            // Quiet, upper only, lower only and overlapping sparks must all be possible.
            Assert.All(phases, Assert.True);
            Assert.All(variants.Cast<bool>(), Assert.True);
        }
    }

    [Fact]
    public void SparkOverlayUsesTheAtlasShaderWithoutWritingDepthOverTheShadow()
    {
        var overlay = XDocument.Load(Path.Combine(Root, "Compatibility/RTFuse/Defs/ShaderDefs/ContactSparks.xml"));
        var shader = overlay.Root.Element("ShaderDef");
        Assert.Equal("RFE_ContactSparks", shader.Element("defName").Value);
        Assert.Equal("Map/RFE_ContactSparks", overlay.Root.Element("ShaderTypeDef").Element("shaderPath").Value);
        var program = shader.Element("shaderProgram");
        Assert.False((bool)program.Element("depthWrite"));
        Assert.True((bool)program.Element("transparent"));
        var body = XDocument.Load(Path.Combine(Root, "Defs/ShaderDefs/Industry.xml")).Root.Element("ShaderDef").Element("shaderProgram");
        Assert.Equal(body.Element("fragmentShaderFileName").Value, program.Element("fragmentShaderFileName").Value);
        Assert.True((int)program.Element("renderQueue") > (int)body.Element("renderQueue"));
    }

    private static string Root => Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(x => x.Key == "ModRoot").Value;

    [Theory]
    [InlineData("30k", 30000)]
    [InlineData("300k", 300000)]
    public void OnlyTheOptionalBreakersGetTheMatchingModelAndPowerMenuIcon(string size, int capacity)
    {
        var patch = XDocument.Load(Path.Combine(Root, "Patches/RT_Fuse.xml"));
        Assert.Contains(patch.Descendants("mods").Elements("li"), x => x.Value == "ratys.rtfuse");
        var def = patch.Descendants("ThingDef").Single(x => (string)x.Element("defName") == "Building_RTCircuitBreaker_" + size);
        Assert.Equal("Power", def.Element("designationCategory").Value);
        Assert.Equal("(1, 2)", def.Element("size").Value);
        Assert.Equal("(1.25, 2.25)", def.Element("graphicData").Element("drawSize").Value);
        Assert.Equal("RealtimeOnly", def.Element("drawerType").Value);
        // Without the bias, adjacent breakers cover each other in the order of their construction.
        Assert.True((bool)def.Element("graphicData").Element("addTopAltitudeBias"));
        var comps = def.Element("comps").Elements("li");
        var display = Assert.Single(comps, c => (string)c.Attribute("Class") == "ProjectRimFactory.Industry.Machines.CompProperties_BreakerDisplay");
        Assert.Equal(size == "300k", (bool?)display.Element("doubleBlade") ?? false);
        Assert.Single(comps, c => (string)c.Attribute("Class") == "CompProperties_Flickable");
        var fuse = comps.Single(c => (string)c.Element("compClass") == "RT_Fuse.CompRTFuse");
        Assert.Equal(capacity, (int)fuse.Element("surgeMitigation"));
        Assert.False((bool)fuse.Element("breakdownOnTrip"));

        string model = "Industry/Breakers/Breaker" + size;
        Assert.Equal(model, def.Element("graphicData").Element("texPath").Value);
        Assert.Equal(model + "Icon", def.Element("uiIconPath").Value);
        CheckPng(model + "Icon", 216, 216);
        CheckPng(model + "_north", 130, 234);
        CheckPng(model + "_east", 234, 130);
        CheckPng(model + "Motion", 8 * 256, 5 * 152);
        CheckPng(model + "MotionVertical", 8 * 152, 5 * 256);
        CheckPng("Industry/Breakers/ContactSparks", BreakerMotion.SparkFrames * 128, BreakerMotion.SparkVariants * 112);

        void CheckPng(string path, int width, int height)
        {
            using var image = File.OpenRead(Path.Combine(Root, "Compatibility/RTFuse/Textures", path + ".png"));
            Span<byte> header = stackalloc byte[24];
            image.ReadExactly(header);
            Assert.Equal(width, BinaryPrimitives.ReadInt32BigEndian(header[16..]));
            Assert.Equal(height, BinaryPrimitives.ReadInt32BigEndian(header[20..]));
        }
    }
}
