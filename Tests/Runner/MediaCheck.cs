using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace RimFactory.MachineTests;

internal static class MediaCheck
{
    internal static double Verify(string json,int count,int fps)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var streams = root.GetProperty("streams");
        var frames = root.GetProperty("frames");
        double Seconds(JsonElement e,string name) => double.Parse(e.GetProperty(name).GetString(), CultureInfo.InvariantCulture);
        var duration = Seconds(root.GetProperty("format"),"duration");
        if (streams.GetArrayLength() != 1 || frames.GetArrayLength() != count ||
            !double.IsFinite(duration) || Math.Abs(duration * fps - count) > 1)
            throw new InvalidDataException("Wrong stream count, duration or decoded frame count.");
        var v = streams[0];
        if (v.GetProperty("codec_type").GetString() != "video" || v.GetProperty("codec_name").GetString() != "h264" ||
            v.GetProperty("pix_fmt").GetString() != "yuv420p" || v.GetProperty("width").GetInt32() != FilmPlan.Width ||
            v.GetProperty("height").GetInt32() != FilmPlan.Height || v.GetProperty("avg_frame_rate").GetString() != $"{fps}/1" ||
            v.GetProperty("nb_read_frames").GetString() != count.ToString(CultureInfo.InvariantCulture))
            throw new InvalidDataException("Unexpected MP4 format.");
        int i = 0;
        foreach (var f in frames.EnumerateArray())
        {
            double pts = Seconds(f,"best_effort_timestamp_time");
            if (!double.IsFinite(pts) || Math.Abs(pts * fps - i++) > .001)
                throw new InvalidDataException("Broken frame timestamps.");
        }
        return duration;
    }

    internal static double MinimumSimilarity(string[] lines,int count)
    {
        double[] scores = lines.Select(l => double.Parse(l.Split("All:")[1].Split(' ')[0],CultureInfo.InvariantCulture)).ToArray();
        if (scores.Length != count || scores.Any(n => !double.IsFinite(n) || n < .90 || n > 1))
            throw new InvalidDataException("Missing or degraded decoded frame.");
        return scores.Min();
    }
}
