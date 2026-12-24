using System;
using System.Linq;
using System.Numerics;
using ProjectRimFactory.AnimalStation;
using Xunit;

namespace ProjectRimFactory.Tests;

public class ShearMotionTests
{
    [Fact]
    public void ShaderInputsPreservePathsAndCullOnlyFullyHiddenTools()
    {
        for (int id = 0; id < 256; ++id)
        {
            uint seed = ShearMotion.Seed(9, id, 1350);
            uint packed = (uint)(float)ShearMotion.PathBits(seed);
            Assert.Equal(seed >> 16, (uint)(float)ShearMotion.ParticleBits(seed));
            Assert.Equal(ShearMotion.Path(seed), ShearMotion.Path(packed));
            Assert.False(ShearMotion.Visible(100, 32, seed));
            Assert.True(ShearMotion.Visible(100, 31, seed));
            for (int age = 0; age < ShearMotion.Duration; age++)
            {
                var shear = ShearMotion.Evaluate(Vector2.One, age, seed);
                var milk = ShearMotion.Suction(Vector2.One, age, seed);
                Assert.Equal(shear, ShearMotion.Evaluate(Vector2.One, age, packed));
                Assert.Equal(milk, ShearMotion.Suction(Vector2.One, age, packed));
                if (shear.Extension >= .001f || milk.Extension >= .001f)
                    Assert.True(ShearMotion.Visible(age, -1, seed));
            }
        }
    }

    [Fact]
    public void EachAnimalAndEachHarvestCanChooseFromAllFourRoutes()
    {
        var samples = Enumerable.Range(1, 128);
        var atOnce = samples.Select(id => ShearMotion.Path(ShearMotion.Seed(73, id, 3500)));
        var repeated = samples.Select(i => ShearMotion.Path(ShearMotion.Seed(73, 102, 250 * i)));
        Assert.Equal(4, atOnce.Distinct().Count());
        Assert.Equal(4, repeated.Distinct().Count());
        Assert.Equal(ShearMotion.Seed(73, 102, 3500), ShearMotion.Seed(73, 102, 3500));
        Assert.NotEqual(ShearMotion.Seed(73, 102, 3500), ShearMotion.Seed(74, 102, 3500));
    }

    [Fact]
    public void PathsBendInDifferentDirectionsAndReachTheSameFleece()
    {
        var target = new Vector2(4, 0);
        var waveStart = ShearMotion.Evaluate(target, 30, 0);
        var waveEnd = ShearMotion.Evaluate(target, 62, 0);
        Assert.True(waveStart.Wrist.Y > 0 && waveEnd.Wrist.Y < 0);
        Assert.True(ShearMotion.Evaluate(target, 44, 1).Wrist.Y > .9f);
        Assert.True(ShearMotion.Evaluate(target, 44, 2).Wrist.Y < -.9f);
        Assert.Equal(0f, ShearMotion.Evaluate(target, 44, 3).Wrist.Y);
        for (uint seed = 0; seed < 4; seed++)
        {
            var pose = ShearMotion.Evaluate(target, 124, seed);
            Assert.Equal(.5f, pose.Phase);
            Assert.InRange(Vector2.Distance(pose.Wrist + .23f * pose.Aim, target), 0f, .0001f);
        }
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(.07f, -.12f)]
    [InlineData(-1.5f, 1.5f)]
    [InlineData(4.5f, -4.5f)]
    [InlineData(4, 9)]
    public void CuffStaysTangentAndRetractsBeforeTheNextScan(float x, float z)
    {
        var target = new Vector2(x, z);
        Assert.True(ShearMotion.Duration < 250);
        for (uint route = 0; route < 4; route++)
        {
            uint seed = 0xfffffffcu + route;
            Assert.Equal(Vector2.Zero, ShearMotion.Evaluate(target, 0, seed).Wrist);
            Assert.Equal(Vector2.Zero, ShearMotion.Evaluate(target, ShearMotion.Duration - 1, seed).Wrist);
            for (int tick = 0; tick < ShearMotion.Duration; tick++)
            {
                var pose = ShearMotion.Evaluate(target, tick, seed);
                Assert.InRange(pose.Aim.Length(), .9999f, 1.0001f);
                Assert.InRange(pose.Extension, 0f, 1f);
                var tangent = pose.Wrist - pose.Guide2;
                Assert.InRange(Vector2.Dot(tangent, pose.Aim), tangent.Length() - .00001f, tangent.Length() + .00001f);
                if (pose.Phase >= 0 && pose.Phase <= 1) Assert.Equal(1f, pose.Extension);
            }
        }
    }
}
