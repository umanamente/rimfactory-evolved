using System;
using System.Linq;
using ProjectRimFactory.Storage;
using Xunit;

namespace ProjectRimFactory.Tests;

public sealed class PortCoolingTests
{
    [Fact]
    public void BillowDrawsAreCulledOnlyWhenFullyTransparent()
    {
        foreach (var cooling in new[] { PortCooling.Chest, new PortCooling(100, 100, restingMistAmount: 0) })
        for (int age = -1; age <= 90; age++)
        for (int flags = 0; flags < 16; flags++)
        {
            var t = new PortTransfer(age, (flags & 1) != 0, (flags & 2) != 0, (flags & 4) != 0, (flags & 8) != 0);
            Assert.Equal(cooling.RestingMistOpacity(t.Occupied, t.Moving, t.Intake, t.Age) > 0, cooling.ShowBillows(t));
        }
    }

    [Fact]
    public void FrostKernelAcceptsOnlyWholeSpritesThatFitOneGroup()
    {
        Assert.True(IcePattern.CanCompute(1, 1, 0, 0, 1, 1));
        Assert.True(IcePattern.CanCompute(37, 19, 0, 0, 1, 1));
        Assert.True(IcePattern.CanCompute(128, 128, 0, 0, 1, 1));
        foreach (int side in new[] { -1, 0, 129, 256 })
        {
            Assert.False(IcePattern.CanCompute(side, 64, 0, 0, 1, 1));
            Assert.False(IcePattern.CanCompute(64, side, 0, 0, 1, 1));
        }
        Assert.False(IcePattern.CanCompute(64, 64, .25f, 0, 1, 1));
        Assert.False(IcePattern.CanCompute(64, 64, 0, .25f, 1, 1));
        Assert.False(IcePattern.CanCompute(64, 64, 0, 0, -1, 1));
        Assert.False(IcePattern.CanCompute(64, 64, 0, 0, 1, .5f));
        Assert.False(IcePattern.CanCompute(64, 64, 0, float.NaN, 1, 1));
    }

    [Fact]
    public void ChestDefaultsAndInternalOverridesAreIndependent()
    {
        Assert.Equal(.55f, PortCooling.Chest.FrostOpacity(40), .00001f);
        Assert.Equal(.53f, PortCooling.Chest.MistOpacity(20, false, 0, 0, out _), .00001f);
        var vapor = new PortCooling(14, 92, frost: false);
        Assert.Equal(0, vapor.FrostOpacity(40));
        Assert.Equal(.92f, vapor.MistOpacity(20, false, 0, 0, out _), .00001f);
        var ice = new PortCooling(14, 92, mist: false);
        Assert.Equal(.14f, ice.FrostOpacity(40), .00001f);
        Assert.Equal(0, ice.MistOpacity(20, false, 0, 0, out _));
    }

    [Fact]
    public void ArtTuningUsesPercentages()
    {
        var settings = new PortCooling(-1, 400);
        Assert.Equal(0, settings.FrostAmount);
        Assert.Equal(100, settings.MistAmount);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MistStripReconstructsAllFourWispPhases(bool intake)
    {
        var cooling = PortCooling.Chest;
        foreach (float seed in new[] { 0f, .46f, 1f })
        for (int age = 0; age <= 64; ++age)
        {
            cooling.MistOpacity(age, intake, 0, seed, out float first);
            cooling.MistOpacity(age, intake, 1, seed, out float second);
            for (int index = 0; index < 4; index++)
            {
                float alpha = cooling.MistOpacity(age, intake, index, seed, out float phase);
                Assert.Equal(phase, first + index * (second - first), .000001f);
                if (phase <= 0 || phase >= 1) Assert.Equal(0f, alpha);
            }
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MistIsTransientAndFreezesWithGameTicks(bool intake)
    {
        var settings = PortCooling.Chest;
        for (int index = 0; index < 4; index++)
        {
            float Frame(int age) => settings.MistOpacity(age, intake, index, .46f, out _);
            Assert.Equal(0, Frame(-1));
            Assert.Equal(0, Frame(0));
            Assert.True(Frame(32) > 0);
            Assert.Equal(Frame(32), Frame(32));
            Assert.Equal(0, Frame(64));
            Assert.Equal(0, Frame(1000));
        }
        Assert.Equal(0, settings.FrostOpacity(0));
        Assert.True(settings.FrostOpacity(5) < settings.FrostOpacity(10));
    }

    [Fact]
    public void BillowsSettleAfterDeliveryAndFadeAsTheItemGoesDown()
    {
        var chest = PortCooling.Chest;
        Assert.Equal(0, chest.RestingMistOpacity(false, false, false, 1000));
        Assert.Equal(0, chest.RestingMistOpacity(false, false, true, 1000));
        Assert.Equal(0, chest.RestingMistOpacity(true, true, false, 28));
        Assert.Equal(0, chest.RestingMistOpacity(true, false, false, PortMotion.Duration));
        Assert.Equal(.4f, chest.RestingMistOpacity(true, false, false, PortMotion.Duration + 18), .00001f);
        Assert.Equal(.8f, chest.RestingMistOpacity(true, false, false, 1000), .00001f);
        Assert.Equal(.8f, chest.RestingMistOpacity(true, false, true, 1000), .00001f);
        Assert.Equal(.8f, chest.RestingMistOpacity(false, true, true, 0), .00001f);
        Assert.Equal(.4f, chest.RestingMistOpacity(false, true, true, 6), .00001f);
        Assert.Equal(0, chest.RestingMistOpacity(false, true, true, 12));
    }

    [Fact]
    public void RestingMistHasAnInternalLevelAndRespectsTheMistSwitch()
    {
        var clear = new PortCooling(55, 53, restingMistAmount: 0);
        Assert.Equal(0, clear.RestingMistOpacity(true, false, true, 100));
        Assert.Equal(.53f, clear.MistOpacity(20, false, 0, 0, out _), .00001f);
        var off = new PortCooling(55, 53, mist: false);
        Assert.Equal(0, off.RestingMistOpacity(true, false, false, 100));
        Assert.Equal(0, off.RestingMistOpacity(false, true, true, 2));
        var dense = new PortCooling(55, 0, frost: false, restingMistAmount: 140);
        Assert.Equal(1f, dense.RestingMistOpacity(true, false, false, 100));
    }

    [Fact]
    public void BillowsLoopInGameTimeWithDifferentPhasesForNeighbors()
    {
        static int Frame(int ticks) => PortCooling.RestingMistFrame(ticks, 20, 70);
        Assert.Equal(160, Enumerable.Range(0, 480).Select(Frame).Distinct().Count());
        Assert.Equal(Frame(0), Frame(2));
        Assert.NotEqual(Frame(0), PortCooling.RestingMistFrame(0, 21, 70));
        Assert.NotEqual(Frame(0), PortCooling.RestingMistFrame(0, 20, 71));
        for (int ticks = 0; ticks < 480; ++ticks)
        {
            Assert.Equal(Frame(ticks), Frame(ticks + 480));
            Assert.Equal((Frame(ticks) + 1) % 160, Frame(ticks + 3));
        }
    }

    [Fact]
    public void FrostFollowsOpaqueRimAndLeavesTransparentGapsClear()
    {
        const int size = 64;
        var alpha = new byte[size * size];
        for (int y = 8; y < 56; ++y)
        for (int x = 6; x < 58; ++x)
            if (x < 22 || x > 37 || y < 25) alpha[y * size + x] = 255;
        var pixels = new byte[4 * alpha.Length];
        Assert.True(IcePattern.Frost(alpha, size, size, pixels));
        int Amount(int y) => Enumerable.Range(0, size).Sum(x => (int)pixels[4 * (y * size + x) + 3]);
        Assert.True(Amount(54) > Amount(12));
        for (int i = 0; i < alpha.Length; ++i)
            if (alpha[i] == 0) Assert.Equal(0, pixels[i * 4 + 3]);
        var repeat = new byte[pixels.Length];
        Assert.True(IcePattern.Frost(alpha, size, size, repeat));
        Assert.Equal(pixels, repeat);
        Assert.False(IcePattern.Frost(new byte[64], 8, 8, repeat));
        Assert.False(IcePattern.Frost([], size, size, repeat));
    }

    [Theory]
    [InlineData(.55f, .4f)]
    [InlineData(1.4f, 1.8f)]
    public void ChestClipsAtTheFrontLipAndReturnsToNativeSize(float width, float depth)
    {
        PortMotion Pose(int age, bool intake = false) =>
            new(PortMotion.Frame(age, intake), PortSilhouette.Full, width, depth, chest: true);

        Assert.Equal(Math.Min(PortMotion.ChestWidth, width), Pose(0).Scale * width, .00001f);
        Assert.Equal(.110f, Pose(PortMotion.Travel).Z, .00001f);
        var last = Pose(PortMotion.Duration);
        Assert.Equal(1f, last.Scale);
        Assert.Equal(0, last.Z, .00001f);
        Assert.Equal(width, last.Row(.5f).Right - last.Row(.5f).Left, .00001f);
        Assert.Equal(0f, last.Row(0).V, .00001f);
        Assert.Equal(1f, last.Row(1).V, .00001f);
        for (int age = 0; age <= PortMotion.Duration; ++age)
        {
            var pose = Pose(age);
            Assert.Equal(pose, Pose(PortMotion.Duration - age, true));
            if (!pose.Visible) continue;
            if (age <= 20) Assert.True(pose.Row(0).Z >= -.15401f);
            if (age <= 16) Assert.True(pose.Row(.5f).Right <= .38301f);
        }
    }
}
