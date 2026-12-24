using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RimFactory.MachineTests;

internal record FilmPhase(string Name,string Speed,int Frames);
internal record FilmPlan(string Id,string Scene,string Focus,int X,int Z,float Zoom,int Fps,int Lead,int Tail,int Limit,
    string Poster,string[] Defs,FilmPhase[] Timeline = null)
{
    internal const int Width = 1440, Height = 810, Seed = 172031;
    internal void Validate()
    {
        if (Id is not ("overview" or "transfer" or "belts" or "terminal" or "drone") ||
            Scene != (Id is "overview" or "transfer" ? "S02a" : Id) || Fps is not (30 or 60) ||
            Zoom is < 2 or > 12 || Math.Abs(X) > 6 || Math.Abs(Z) > 6 || Limit is < 10 or > 1200 ||
            Lead < 0 || Tail < 0 || Lead + Tail >= Limit || Defs == null || Defs.Length == 0 ||
            string.IsNullOrEmpty(Poster) || string.IsNullOrEmpty(Focus))
            throw new InvalidDataException("Invalid film plan: " + Id);
        if (Scene == "belts" && (Timeline == null || Timeline.Any(p => p.Frames < 5) ||
            !Timeline.Select(p => p.Speed).SequenceEqual(new[] { "Normal","Fast","Superfast","Paused","Normal" }) ||
            !Timeline.Select(p => p.Name).SequenceEqual(new[] { "normal","fast","superfast","pause","resume" }) ||
            Timeline.Sum(p => p.Frames) != Limit))
            throw new InvalidDataException("Invalid belt timeline.");
    }
}

internal record FilmFrame(int Number,int Render,double Seconds,int Before,int After,string Speed,string Phase,
    int EventCount,float Cycle,string Cargo,string File);
internal record FilmEvent(string Name,int Tick,int Render,int NextFrame,string Detail);
internal sealed class FilmResult
{
    public LoadedBuild Build { get; set; }
    public FilmPlan Plan { get; set; }
    public string Harmony { get; set; }
    public string Error { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public float Scale { get; set; }
    public bool Hidden { get; set; }
    public bool Complete { get; set; }
    public string Camera { get; set; }
    public List<FilmFrame> Calibration { get; init; } = [];
    public List<FilmFrame> Frames { get; init; } = [];
    public List<FilmEvent> Events { get; init; } = [];
    public MachineCase Test { get; set; }
    public static string FileName(int n) => $"frame{n:D6}.png";
    internal void VerifySequence()
    {
        Plan.Validate();
        if (!Complete || Error != null || Width != FilmPlan.Width || Height != FilmPlan.Height ||
            Math.Abs(Scale - 1) > .001 || !Hidden || Frames.Count < 10 || Frames.Count > Plan.Limit ||
            !Events.Any(e => e.Name == Plan.Focus) || !Events.Any(e => e.Name == Plan.Poster))
            throw new InvalidDataException(Error ?? "Capture incomplete or missing event, camera or display settings.");
        if (Calibration.Count != 9 || Calibration.Where((f,i) => f.Number != i || f.File != $"sync{i:D2}.png" ||
            f.Speed != (i < 3 ? "Normal" : i < 6 ? "Superfast" : "Paused") ||
            i > 0 && f.Render <= Calibration[i-1].Render || i > 6 && f.After != Calibration[6].After).Any())
            throw new InvalidDataException("Missing or invalid calibration sequence.");
        foreach (var name in new[] { "start", Plan.Focus, Plan.Poster })
        {
            var e = Events.Single(x => x.Name == name);
            if (e.NextFrame < 0 || e.NextFrame >= Frames.Count ||
                e.Render > Frames[e.NextFrame].Render || e.Tick > Frames[e.NextFrame].After ||
                e.NextFrame > 0 && e.Tick < Frames[e.NextFrame-1].After)
                throw new InvalidDataException("Unrecorded event " + name);
        }
        for (int i = 0; i < Frames.Count; i++)
        {
            var f = Frames[i];
            if (f.Number != i || f.File != FileName(i) || f.Before > f.After ||
                f.EventCount > Events.Count || i > 0 && (f.Render <= Frames[i-1].Render ||
                f.Before != Frames[i-1].After || f.Seconds <= Frames[i-1].Seconds || f.EventCount < Frames[i-1].EventCount))
                throw new InvalidDataException("Broken timing or frame sequence at " + i);
        }
        if (Plan.Scene == "belts")
        {
            var pause = Frames.Where(f => f.Phase == "pause").ToList();
            if (Frames.Count != Plan.Limit || !Frames.Select(f => f.Phase)
                .SequenceEqual(Plan.Timeline.SelectMany(p => Enumerable.Repeat(p.Name,p.Frames))) ||
                !Frames.Select(f => f.Speed).SequenceEqual(Plan.Timeline.SelectMany(p => Enumerable.Repeat(p.Speed,p.Frames))) ||
                pause.Any(f => f.Speed != "Paused" || f.After != pause[0].After || f.Cycle != pause[0].Cycle || f.Cargo != pause[0].Cargo) ||
                Frames.Last().After <= pause.Last().After || Frames.Last().Cycle == pause.Last().Cycle)
                throw new InvalidDataException("Belt timeline, pause or resume mismatch.");
        }
    }
}
