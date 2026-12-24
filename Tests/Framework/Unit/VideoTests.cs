using System;
using System.IO;
using System.Linq;
using RimFactory.MachineTests;
using Xunit;

namespace ProjectRimFactory.Tests;

public sealed class VideoTests
{
    [Theory]
    [InlineData("UI-INSPECT","Inspect pane overlaps back: bounds")]
    [InlineData("L10N-FALLBACK","English fallback: RFE_Ports_Port")]
    [InlineData("L10N-FORGET","Russian missing PRF_RecipeTab_Button_Forget")]
    [InlineData("UI-INSPECT","Inspect pane overlaps unlink: bounds")]
    [InlineData("UI-PORT-RU","Truncated: Порт ввода-вывода хранилища (206/96)")]
    [InlineData("UI-PORT-ZH-S","Truncated: 仓储平台I/O接口 (103/96)")]
    [InlineData("UI-PORT-ZH-T","Truncated: 存儲單元I/O介面 (103/96)")]
    [InlineData("L10N-ORDO","Main/ChineseTraditional/Keyed/test.xml:1 PaperclipFactory_OrdoText malformed formatting")]
    [InlineData("L10N-ORDO","Compatibility/Insanity/ChineseTraditional/Keyed/test.xml:1 PaperclipFactory_OrdoText malformed formatting")]
    [InlineData("L10N-SPEED","Main/ChineseSimplified/AtomicReconstructionTab_Speed arguments: [0 1] vs [0 0 1]")]
    [InlineData("L10N-INSANITY","Compatibility/Insanity/ChineseTraditional/DefInjected/test.xml:1 ResearchProjectDef/PRFRiemannHypothesis.description malformed formatting")]
    public void DistinguishesUiSymptoms(string id,string evidence)
    {
        Assert.True(UiRegressions.Matches(id,evidence));
        Assert.False(UiRegressions.Matches(id,"Different " + evidence));
    }

    private static FilmResult Belts()
    {
        FilmPhase[] phases = [new("normal","Normal",5),new("fast","Fast",5),new("superfast","Superfast",5),
            new("pause","Paused",5),new("resume","Normal",5)];
        var r = new FilmResult
        {
            Plan = new("belts","belts","resume",0,0,5,30,0,0,25,"fast",["A","B","C"],phases),
            Complete = true, Width = 1440, Height = 810, Scale = 1, Hidden = true
        };
        for (int i = 0; i < 9; i++)
            r.Calibration.Add(new(i,1+i,0,0,0,i < 3 ? "Normal" : i < 6 ? "Superfast" : "Paused","",0,0,"",$"sync{i:D2}.png"));
        int t = 0;
        r.Events.Add(new("start",0,10,0,""));
        for (int i = 0; i < 25; i++)
        {
            var p = phases[i/5];
            if (i%5 == 0) r.Events.Add(new(p.Name,t,10+i,i,""));
            int before = t;
            if (p.Speed != "Paused") t++;
            r.Frames.Add(new(i,10+i,i/30d,before,t,p.Speed,p.Name,r.Events.Count,t,"cargo",FilmResult.FileName(i)));
        }
        return r;
    }

    [Theory]
    [InlineData("pause")]
    [InlineData("cargo")]
    [InlineData("speed")]
    [InlineData("repeat")]
    [InlineData("time")]
    [InlineData("tick")]
    [InlineData("sync")]
    [InlineData("poster")]
    [InlineData("lost")]
    public void RejectsDamagedTimeline(string problem)
    {
        var r = Belts();
        r.VerifySequence();
        var f = r.Frames[17];
        switch (problem)
        {
            case "pause": r.Frames[17] = f with { Cycle = 15.1f }; break;
            case "cargo": r.Frames[17] = f with { Cargo = "" }; break;
            case "speed": r.Frames[17] = f with { Speed = "Normal" }; break;
            case "repeat": r.Frames[17] = f with { Render = f.Render-1 }; break;
            case "time": r.Frames[17] = f with { Seconds = 0 }; break;
            case "tick": r.Frames[17] = f with { Before = f.Before-1 }; break;
            case "sync": r.Calibration.RemoveAt(2); break;
            case "poster": r.Events[2] = r.Events[2] with { NextFrame = 25 }; break;
            case "lost": r.Frames.RemoveAt(23); break;
        }
        Assert.Throws<InvalidDataException>(r.VerifySequence);
    }

    [Fact]
    public void DetectsOneMissingPngEvenIfTheManifestIsComplete()
    {
        var r = Belts();
        var temp = Directory.CreateTempSubdirectory();
        try
        {
            foreach (var f in r.Frames.Concat(r.Calibration)) File.WriteAllBytes(Path.Combine(temp.FullName,f.File),[]);
            VideoFrames.Inventory(temp.FullName,r);
            File.Delete(Path.Combine(temp.FullName,r.Frames[8].File));
            Assert.Throws<InvalidDataException>(() => VideoFrames.Inventory(temp.FullName,r));
        }
        finally { temp.Delete(true); }
    }

    [Fact]
    public void IdentifiesTheFrameFollowingAStall()
    {
        var r = Belts();
        Assert.Contains("largest gap",VideoFrames.Timing(r));
        for (int i = 20; i < r.Frames.Count; i++)
            r.Frames[i] = r.Frames[i] with { Seconds = r.Frames[i].Seconds + .385 };
        r.VerifySequence();
        Assert.Contains("frame000020.png",Assert.Throws<InvalidDataException>(() => VideoFrames.Timing(r)).Message);
    }

    [Fact]
    public void RenderAndTickMarkersWrapButMustMatchBothCounters()
    {
        var frame = Belts().Calibration[0] with { Render = 65537, After = 32768 };
        byte[] strip = new byte[34];
        strip[0] = strip[2] = strip[33] = 255;
        VideoFrames.VerifyMarker(strip,frame);
        Assert.Throws<InvalidDataException>(() => VideoFrames.VerifyMarker(strip,frame with { After = 0 }));
        Assert.Throws<InvalidDataException>(() => VideoFrames.VerifyMarker(strip,frame with { Render = 2 }));
    }

    [Fact]
    public void RequiresOneSilentStreamAndEveryPresentationTime()
    {
        const string probe = """
            {"streams":[{"codec_name":"h264","codec_type":"video","pix_fmt":"yuv420p","width":1440,"height":810,
             "nb_read_frames":"2","avg_frame_rate":"30/1"}],"format":{"duration":"0.066667"},
             "frames":[{"best_effort_timestamp_time":"0"},{"best_effort_timestamp_time":"0.033333"}]}
            """;
        Assert.Equal(.066667,MediaCheck.Verify(probe,2,30));
        foreach (string bad in new[] {probe.Replace("0.033333","0"),probe.Replace("0.066667","1.0"),
            probe.Replace("h264","hevc"),probe.Replace("\"streams\":[","\"streams\":[{},")})
            Assert.Throws<InvalidDataException>(() => MediaCheck.Verify(bad,2,30));
        Assert.Throws<InvalidDataException>(() => MediaCheck.MinimumSimilarity(["n:1 All:0.89 (x)"],1));
        Assert.Throws<InvalidDataException>(() => MediaCheck.MinimumSimilarity(["n:1 All:0.99 (x)"],2));
    }
}
