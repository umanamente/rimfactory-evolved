using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;

namespace RimFactory.MachineTests;

internal static class VideoFrames
{
    internal static void VerifyMarker(byte[] strip, FilmFrame frame)
    {
        int Bits(int offset) => Enumerable.Range(0,16).Sum(i => strip[i + offset] > 128 ? 1 << i : 0);
        if (strip.Length != 34 || strip[0] <= 240 || strip[1] >= 15 || strip.Any(v => v is > 15 and < 240) ||
            Bits(2) != (frame.Render & 65535) || Bits(18) != (frame.After & 65535))
            throw new InvalidDataException($"Render/tick mismatch at {frame.File}.");
    }

    internal static void Inventory(string dir,FilmResult result)
    {
        foreach (var pair in new[] { ("frame",result.Frames), ("sync",result.Calibration) })
        {
            var files = Directory.EnumerateFiles(dir,pair.Item1 + "*.png").Select(Path.GetFileName).Order(StringComparer.Ordinal);
            if (!files.SequenceEqual(pair.Item2.Select(f => f.File)))
                throw new InvalidDataException($"Missing, extra or misnumbered {pair.Item1} PNG.");
        }
    }

    private static double Difference(byte[] a,byte[] b)
    {
        long sum = 0;
        for (int i = 0; i < a.Length; i++) sum += Math.Abs(a[i] - b[i]);
        return (double)sum/a.Length;
    }

    internal static string Timing(FilmResult result)
    {
        var frames = result.Frames;
        var fps = result.Plan.Fps;
        double Gap(FilmFrame f) => f.Seconds - frames[f.Number - 1].Seconds;
        double Drift(FilmFrame f) => Math.Abs((f.Seconds - frames[0].Seconds) * fps - f.Number);
        var gap = frames.Skip(1).MaxBy(Gap);
        var drift = frames.MaxBy(Drift);
        string detail = $"largest gap {Gap(gap)*1000:F2} ms at {gap.File}, maximum drift {Drift(drift):F2} frames at {drift.File}";
        if (Gap(gap) * fps > 3 || Drift(drift) > 2)
            throw new InvalidDataException("Late frame, " + detail);
        return detail;
    }

    internal static string[] Check(string dir, FilmResult result, System.Collections.Generic.Dictionary<string,string> checks)
    {
        Inventory(dir,result);
        var all = result.Calibration.Concat(result.Frames).ToList();
        int offset = result.Calibration.Count;
        string[] hashes = new string[all.Count];
        var samples = new byte[result.Frames.Count][];
        var region = result.Plan.Scene switch
        {
            "belts" => new Shot("lanes",0,0,80,208,1280,392),
            "terminal" => new Shot("display",0,0,450,100,540,500),
            _ => new Shot("action",0,0,120,104,1200,600)
        };
        Parallel.For(0,all.Count,new ParallelOptions { MaxDegreeOfParallelism = 4 },i =>
        {
            var f = all[i];
            byte[] bytes = File.ReadAllBytes(Path.Combine(dir,f.File));
            hashes[i] = Convert.ToHexString(SHA256.HashData(bytes));
            byte[] strip = new byte[34];
            byte[] pixels = new byte[region.Width * region.Height / 16];
            int k = 0;
            FrameCheck.Inspect(bytes,result.Width,result.Height,region,(y,row,channels) =>
            {
                if (y == 20)
                    for (int j = 0; j < strip.Length; j++) strip[j] = row[(18+12*j)*channels];
                if (i < offset || y < region.Y || y >= region.Y + region.Height || y % 4 != 0) return;
                for (int x = region.X; x < region.X + region.Width; x += 4)
                {
                    int p = x * channels;
                    pixels[k++] = (byte)((54 * row[p] + 183 * row[p+1] + 19 * row[p+2]) >> 8);
                }
            });
            if (i < offset) VerifyMarker(strip,f);
            else
            {
                if (strip[0] > 240 && strip[1] < 15 && strip.All(v => v < 15 || v > 240))
                    throw new InvalidDataException($"Marker in release frame {f.File}");
                samples[i-offset] = pixels;
            }
        });
        checks["Sync"] = "9/9 rendered frame and tick markers matched, no marker in footage";
        var frames = result.Frames;
        double peak = samples.Max(s => Difference(s,samples[0]));
        checks["Timing"] = Timing(result);
        checks["Motion"] = $"{region.Name} peak mean luma change {peak:F3}";
        if (peak < .1) throw new InvalidDataException("No visible action in " + region.Name);
        if (result.Plan.Scene == "belts")
        {
            var pause = frames.Where(f => f.Phase == "pause").Select(f => samples[f.Number]).ToList();
            double still = pause.Max(s => Difference(s,pause[0]));
            double resume = frames.Where(f => f.Phase == "resume").Max(f => Difference(samples[f.Number],pause[0]));
            checks["Pause"] = $"{pause.Count} frames, peak change {still:F3}, after resume {resume:F3}";
            if (still > .25 || resume < .5) throw new InvalidDataException("Unexpected visual motion on pause or no motion after resume.");
        }
        return hashes;
    }
}
