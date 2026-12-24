using System;
using ProjectRimFactory.Storage;
using Xunit;

namespace ProjectRimFactory.Tests;

public sealed class PortMotionTests
{
    [Theory]
    [InlineData(false, 1.6f, .75f)]
    [InlineData(true, .5f, 2.2f)]
    [InlineData(true, 1.8f, .8f)]
    public void SharedStripMatchesNativeClippingAndUvBounds(bool chest, float width, float height)
    {
        var silhouette = new PortSilhouette(-.47f, .22f, -.44f, .35f);
        for (int frame = 0; frame <= PortMotion.Duration; frame++)
        {
            var pose = new PortMotion(frame, silhouette, width, height, .12f, -.08f, chest);
            var (radius, depth, low, high, clearance) = pose.Geometry;
            Assert.Equal(pose.Visible, high > low);
            if (!pose.Visible) continue;
            Assert.InRange(clearance, 0, 1);
            for (int i = 0; i <= 32; i++)
            {
                float t = i / 32f;
                float z = low * (1 - t) + high * t;
                float d = Math.Clamp(chest ? (-.099f - z) / .055f : (.06f - z) / .338f, 0, 1);
                float arc = MathF.Sqrt(1 - d * d);
                float opening = chest ? .383f - .055f * (1 - arc) : .348f * arc;
                var row = pose.Row(t);
                Assert.Equal(row.Z, z, .00001f);
                Assert.Equal(row.V, .5f + (z - pose.Z) / depth, .00001f);
                foreach (int side in new[] { -1, 1 })
                {
                    float edge = Math.Clamp(side * opening, pose.X - radius, pose.X + radius);
                    float x = edge * (1 - clearance) + (pose.X + side * radius) * clearance;
                    Assert.Equal(side < 0 ? row.Left : row.Right, x, .00001f);
                    Assert.Equal(side < 0 ? row.U0 : row.U1, .5f + (x - pose.X) / (2 * radius), .00001f);
                }
            }
        }
    }

    [Fact]
    public void DeliveryOnlyCoversNativeCargoWhenThereIsAReplacementSprite()
    {
        var delivery = new PortTransfer(0, Intake: false, Powered: true, Occupied: true, Received: false);
        for (int age = 0; age < PortMotion.Duration; ++age)
        {
            var frame = delivery with { Age = age };
            Assert.True(frame.Moving);
            Assert.False(frame.CoversItem(hasSprite: false));
            Assert.True(frame.CoversItem(hasSprite: true));
        }
        Assert.False((delivery with { Age = PortMotion.Duration }).CoversItem(true));
        Assert.False((delivery with { Powered = false }).CoversItem(true));
        Assert.False((delivery with { Occupied = false }).Moving);
    }

    [Fact]
    public void IntakeWithoutASpriteStillDrivesEffectsAndCannotBecomeADelivery()
    {
        var intake = new PortTransfer(12, Intake: true, Powered: true, Occupied: false, Received: true);
        Assert.True(intake.Moving);
        Assert.False(intake.CoversItem(hasSprite: false));
        Assert.False((intake with { Occupied = true }).Moving);
        var switched = intake with { Intake = false, Occupied = true };
        Assert.False(switched.MatchesMode);
        Assert.False(switched.Moving);
        Assert.False(switched.CoversItem(hasSprite: true));
    }

    [Fact]
    public void FitsVisiblePixelsIncludingOffCenterModArtAndIgnoresFaintNoise()
    {
        var pixels = new byte[16 * 8 * 4];
        pixels[3] = 12;
        for (int y = 1; y <= 6; ++y)
        for (int x = 4; x < 14; ++x)
            pixels[(y * 16 + x) * 4 + 3] = 255;

        var bounds = PortSilhouette.Measure(pixels, 16, 8);
        Assert.Equal(.625f, bounds.Width);
        Assert.Equal(.0625f, bounds.CenterX);
        Assert.Equal(.375f, bounds.Top);
        var start = new PortMotion(0, bounds, 1.6f, .8f);
        Assert.Equal(PortMotion.Aperture, start.Scale * bounds.Width * 1.6f, 5);
        Assert.Equal(0f, start.X + bounds.CenterX * start.Scale * 1.6f, 5);
        Assert.True(start.Z + bounds.Top * start.Scale * .8f < -.278f);
    }

    [Fact]
    public void MeasuresOnlySelectedAtlasRegionAndRespectsRotationAndFlips()
    {
        var pixels = new byte[8 * 4 * 4];
        pixels[3] = 255;
        pixels[(2 * 8 + 6) * 4 + 3] = 255;
        pixels[(3 * 8 + 6) * 4 + 3] = 255;
        var bounds = PortSilhouette.Measure(pixels, 8, 4, .5f, 0, .5f, 1);
        Assert.Equal(new PortSilhouette(0f, .25f, 0f, .5f), bounds);
        Assert.Equal(bounds.Orient(0, true), PortSilhouette.Measure(pixels, 8, 4, 1, 0, -.5f, 1));
        Assert.Equal(new PortSilhouette(0f, .5f, -.25f, 0f), bounds.Orient(1, false));
        Assert.Equal(new PortSilhouette(0f, .25f, -.5f, 0f),
            PortSilhouette.Measure(pixels, 8, 4, .5f, 1, .5f, -1));
    }

    [Fact]
    public void MissingOrEmptyPixelsUseDrawSizeAndSmallItemsNeverInflate()
    {
        Assert.Equal(PortSilhouette.Full, PortSilhouette.Measure([], 4, 4));
        Assert.Equal(PortSilhouette.Full, PortSilhouette.Measure(new byte[64], 4, 4));
        Assert.Equal(1f, new PortMotion(0, PortSilhouette.Full, .5f, 1f).Scale);
        Assert.Equal(PortMotion.Aperture / 2f, new PortMotion(0, PortSilhouette.Full, 2f, 1f).Scale);
    }

    [Theory]
    [InlineData(1f, 1f)]
    [InlineData(1.5f, .45f)]
    [InlineData(.55f, 2.2f)]
    public void RetracesRiseAndSettleAndReleasesTheWholeSprite(float width, float depth)
    {
        PortMotion Pose(int age, bool intake = false) =>
            new(PortMotion.Frame(age, intake), PortSilhouette.Full, width, depth, .08f, -.06f);

        var end = Pose(PortMotion.Duration);
        Assert.Equal(1f, end.Scale);
        Assert.Equal(.08f, end.X, 5);
        Assert.Equal(-.06f, end.Z, 5);
        Assert.Equal(.096f, Pose(PortMotion.Travel).Z - end.Z, 5);
        Assert.Equal(0f, end.Row(0).V, 5);
        Assert.Equal(1f, end.Row(1).V, 5);
        Assert.Equal(width, end.Row(.5f).Right - end.Row(.5f).Left, 5);
        for (int i = 0; i <= PortMotion.Duration; ++i)
        {
            var pose = Pose(i);
            Assert.Equal(pose, Pose(PortMotion.Duration - i, true));
            if (i > 0) Assert.True(pose.Scale >= Pose(i - 1).Scale);
            if (!pose.Visible) continue;
            for (int j = 0; j <= 32; ++j)
            {
                var row = pose.Row(j / 32f);
                Assert.InRange(row.V, -.00001f, 1.00001f);
                Assert.InRange(row.U0, -.00001f, row.U1);
                Assert.InRange(row.U1, row.U0, 1.00001f);
                Assert.Equal(row.Right - row.Left, (row.U1 - row.U0) * width * pose.Scale, .000001f);
                if (i <= 16) Assert.InRange(row.Right - row.Left, 0f, PortMotion.Aperture);
            }
        }
    }
}
