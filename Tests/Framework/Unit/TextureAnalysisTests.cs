using System;
using System.Linq;
using System.Numerics;
using ProjectRimFactory.Common;
using ProjectRimFactory.Industry.Machines;
using ProjectRimFactory.Storage;
using Xunit;

namespace ProjectRimFactory.Tests;

public class TextureAnalysisTests
{
    [Fact]
    public void RowEdgesMatchAFullAlphaScanIncludingSinglePixelsAndHoles()
    {
        var rng = new Random(482);
        foreach (int width in new[] { 1, 7, 16, 31, 64, 125, 512, 2048 })
        {
            byte[] row = new byte[4 * width];
            rng.NextBytes(row);
            for (int step = 0; step < 60; ++step)
            {
                for (int x = 0; x < width; ++x)
                    row[4 * x + 3] = (byte)(step == 0 || rng.Next(17) > 0 ? 31 : 32);
                var visible = Enumerable.Range(0, width).Where(x => row[4 * x + 3] >= 32).ToArray();
                Assert.Equal(visible.Length != 0, SpriteRows.Edges(row, out int first, out int last));
                if (visible.Length != 0) Assert.Equal((visible.First(), visible.Last()), (first, last));
            }
        }
    }

    [Fact]
    public void StoredRowsMatchUnityCoordinatesForAtlasCropsAndReversals()
    {
        const int w = 42, h = 25;
        byte[] original = new byte[4 * w * h], reversed = new byte[original.Length];
        for (int y = 7; y < 16; ++y)
        for (int x = 8; x < 30; ++x)
            original[(y * w + x) * 4 + 3] = reversed[((h - y - 1) * w + x) * 4 + 3] = 32;
        foreach (int sx in new[] { -1, 1 })
        foreach (int sy in new[] { -1, 1 })
        {
            float u = sx > 0 ? .5f : 1, v = sy > 0 ? .2f : 1;
            Assert.Equal(PortSilhouette.Measure(original, w, h, u, v, sx * .5f, sy * .8f),
                PortSilhouette.Measure(reversed, w, h, u, v, sx * .5f, sy * .8f, true));
        }
    }

    [Fact]
    public void StoneBandsKeepTheOriginalRankIntervalsAndCutoffs()
    {
        var pixels = Enumerable.Range(0, 256).Reverse()
            .SelectMany(i => new byte[] { (byte)i, (byte)i, (byte)i, 192 }).ToList();
        pixels.AddRange(new byte[] { 255, 255, 255, 191 });
        Assert.True(StonePalette.TryMeasure(pixels.ToArray(), out var body, out var light));
        var valid = Enumerable.Range(27, 229).ToArray();
        Assert.Equal(new Vector3((float)valid.Skip(229 / 5).Take(229 * 3 / 5).Average() / 255), body);
        Assert.Equal(new Vector3((float)valid.Skip(229 * 3 / 4).Take(229 / 6).Average() / 255), light);
    }

    [Fact]
    public void TiedStoneColorsAreWeightedAndTinySamplesFallBack()
    {
        byte[] pair = [120, 0, 0, 255, 0, 0, 240, 255];
        var pixels = Enumerable.Repeat(pair, 5).SelectMany(p => p).ToArray();
        Assert.False(StonePalette.TryMeasure(pixels.AsSpan(4), out _, out _));
        Assert.True(StonePalette.TryMeasure(pixels, out var body, out var light));
        Assert.Equal(new Vector3(60, 0, 120) / 255, body);
        Assert.Equal(body, light);
    }
}
