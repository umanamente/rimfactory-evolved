using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using static RimFactory.MachineTests.RunRequest;

namespace RimFactory.MachineTests;

internal sealed partial class VideoRunner
{
    private async Task Produce(string dir, FilmResult result, TakeResult row)
    {
        string output = Path.Combine(folder,row.Id);
        if (options.Reencode != null) Directory.CreateDirectory(output);
        var hashes = VideoFrames.Check(dir,result,row.Checks);
        var receipt = Path.Combine(dir,"frames.json");
        if (options.Reencode != null)
        {
            using var original = JsonDocument.Parse(File.ReadAllBytes(receipt));
            var e = original.RootElement;
            if (e.GetProperty("SourceHash").GetString() != row.SourceHash ||
                !e.GetProperty("Hashes").Deserialize<string[]>().SequenceEqual(hashes))
                throw new InvalidDataException("The source recording has changed.");
        }
        Write(Path.Combine(output,"frames.json"),new { Source = request.RunId, row.SourceHash, Hashes = hashes, row.Checks });
        await Encode(dir,output,result,row);
    }

    private static string Filters(FilmResult result)
    {
        if (result.Plan.Scene != "belts") return "format=yuv420p";
        string font = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts),"segoeuib.ttf");
        if (!File.Exists(font)) throw new FileNotFoundException("Belt captions require Segoe UI Bold.",font);
        font = font.Replace('\\','/').Replace(":",@"\:");
        var layers = new List<string>();
        string[] labels = ["NORMAL   1x","FAST   3x","SUPERFAST   6x","PAUSED","RESUME   1x"];
        int first = 0;
        for (int i = 0; i < labels.Length; i++)
        {
            var part = result.Plan.Timeline[i];
            var signal = result.Events.Single(e => e.Name == part.Name);
            int[] rates = [1,3,6,0,1];
            if (signal.NextFrame != first || signal.Detail != $"{part.Speed} x{rates[i]}")
                throw new InvalidDataException("Speed caption differs from event.");
            int next = first + part.Frames;
            layers.Add($"drawtext=fontfile='{font}':text='{labels[i]}':x=54:y=43:fontsize=26:" +
                $"fontcolor=white:box=1:boxcolor=0x122331@0.90:boxborderw=14:enable='between(n,{first},{next-1})'");
            first = next;
        }
        return string.Join(",",layers) + ",format=yuv420p";
    }

    private async Task Encode(string dir,string output,FilmResult result,TakeResult row)
    {
        var plan = result.Plan;
        string fps = plan.Fps.ToString(CultureInfo.InvariantCulture);
        string[] input = ["-framerate",fps,"-start_number","0","-i",Path.Combine(dir,"frame%06d.png")];
        string filter = Filters(result);
        async Task Run(string name,params string[] args)
        {
            bool probe = name == "probe";
            var psi = new ProcessStartInfo(probe ? "ffprobe" : "ffmpeg") { WorkingDirectory = output };
            if (!probe) { psi.ArgumentList.Add("-nostdin"); psi.ArgumentList.Add("-n"); }
            psi.ArgumentList.Add("-v");
            psi.ArgumentList.Add("error");
            foreach (string arg in args) psi.ArgumentList.Add(arg);
            File.AppendAllText(Path.Combine(output,"commands.jsonl"),
                JsonSerializer.Serialize(new { name, psi.FileName, Args = psi.ArgumentList }) + Environment.NewLine);
            var proc = await Program.Execute(psi,output,name,options.Timeout);
            if (proc.Code != 0)
                throw new InvalidOperationException($"{name} exit {proc.Code}: " +
                    File.ReadLines(Path.Combine(output,name + ".stderr.txt")).FirstOrDefault());
        }
        await Run("version","-version");
        row.Encoder = File.ReadLines(Path.Combine(output,"version.stdout.txt")).First();
        await Run("encode",[..input,"-vf",filter,"-an","-c:v","libx264","-threads","4","-preset","fast",
            "-crf","16","-pix_fmt","yuv420p","-movflags","+faststart","clip.mp4"]);
        await Run("probe","-count_frames","-show_entries",
            "stream=codec_type,codec_name,width,height,pix_fmt,avg_frame_rate,nb_read_frames:format=duration:frame=best_effort_timestamp_time",
            "-of","json","clip.mp4");
        row.Duration = MediaCheck.Verify(File.ReadAllText(Path.Combine(output,"probe.stdout.txt")),row.Count,plan.Fps);
        string clip = Path.Combine(output,"clip.mp4");
        byte[] bytes = File.ReadAllBytes(clip);
        int moov = bytes.AsSpan().IndexOf("moov"u8);
        if (moov < 0 || moov >= bytes.AsSpan().IndexOf("mdat"u8)) throw new InvalidDataException("Missing faststart.");
        await Run("decode",["-xerror",..input,"-i","clip.mp4","-filter_complex",
            $"[0:v]{filter}[ref];[ref][1:v]ssim=stats_file=ssim.txt","-f","null","-"]);
        double similarity = MediaCheck.MinimumSimilarity(File.ReadAllLines(Path.Combine(output,"ssim.txt")),row.Count);
        row.Checks["Decode"] = $"H.264 yuv420p, silent, {result.Width}x{result.Height} @ {fps} fps, faststart, minimum SSIM {similarity:F4}";
        row.Poster = result.Events.Single(e => e.Name == plan.Poster).NextFrame;
        await Run("poster","-i","clip.mp4","-vf",$"select=eq(n\\,{row.Poster})","-frames:v","1",
            "-c:v","libwebp","-quality","94","poster.webp");
        var points = Enumerable.Range(0,6).Select(i => $"eq(n\\,{(row.Count-1)*i/5})");
        await Run("sheet","-i","clip.mp4","-vf",$"select={string.Join("+",points)},scale=384:-2,tile=3x2",
            "-frames:v","1","sheet.png");
        await Run("preview","-xerror","-i","poster.webp","-i","sheet.png","-map","0:v","-map","1:v","-f","null","-");
        row.ClipHash = Hash(clip);
        row.PosterHash = Hash(Path.Combine(output,"poster.webp"));
        row.VideoStatus = "PASS";
    }
}
