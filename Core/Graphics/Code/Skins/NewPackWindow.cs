using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Skins;

// Creates the folder of a new pack and copies the original pictures of the chosen machines as samples.
internal sealed class NewPackWindow : Window
{
    private const int Columns = 9;
    private const float Gap = 6;
    private readonly HashSet<MachineLookDef> chosen = new();
    private readonly List<MachineLookDef> machines = SkinCatalog.Machines.OrderBy(m => m.group).ThenBy(m => m.shared).ToList();
    private string name = "", author = "", problem, pack, samples;
    private Vector2 scroll;

    public override Vector2 InitialSize => new(Mathf.Min(UI.screenWidth - 16, 880), Mathf.Min(UI.screenHeight - 16, 700));

    public NewPackWindow(MachineLookDef first)
    {
        doCloseX = true;
        absorbInputAroundWindow = true;
        closeOnAccept = false;
        if (first != null) chosen.Add(first);
    }

    public override void DoWindowContents(Rect inRect)
    {
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(0, 0, inRect.width - 40, 36), "RFE.Looks.CreateTitle".Translate());
        Text.Font = GameFont.Small;
        var body = new Rect(0, 48, inRect.width, inRect.height - 48);
        if (pack == null) Form(body);
        else Ready(body);
    }

    private void Form(Rect rect)
    {
        float half = (rect.width - 14) / 2;
        name = Field(new Rect(0, rect.y, half, 58), "RFE.Looks.PackName", name);
        author = Field(new Rect(half + 14, rect.y, half, 58), "RFE.Looks.Author", author);
        var line = new Rect(0, rect.y + 70, rect.width, 32);
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(line, "RFE.Looks.Redraw".Translate(chosen.Count));
        Text.Anchor = TextAnchor.UpperLeft;
        bool every = chosen.Count == machines.Count;
        if (Widgets.ButtonText(line.RightPartPixels(180), (every ? "RFE.Looks.SelectNone" : "RFE.Looks.SelectAll").Translate()))
        {
            if (every) chosen.Clear();
            else chosen.AddRange(machines);
        }
        Grid(new Rect(0, line.yMax + 10, rect.width, rect.yMax - line.yMax - 10 - 58));
        bool ready = name.Trim() != "" && author.Trim() != "" && chosen.Count > 0;
        GUI.color = problem != null ? ColorLibrary.RedReadable : SkinWindow.Note;
        Widgets.Label(new Rect(0, rect.yMax - 46, rect.width - 220, 48),
            problem ?? (ready ? "RFE.Looks.CreateNote" : "RFE.Looks.CreateNeeds").Translate());
        GUI.color = Color.white;
        if (Widgets.ButtonText(new Rect(rect.width - 200, rect.yMax - 44, 200, 44), "RFE.Looks.Create".Translate(), active: ready) && ready)
            Create();
    }

    private string Field(Rect rect, string label, string value)
    {
        Widgets.Label(rect.TopPartPixels(24), label.Translate());
        string text = Widgets.TextField(rect.BottomPartPixels(32), value, 60);
        if (text != value) problem = null;
        return text;
    }

    private void Grid(Rect rect)
    {
        float width = rect.width - 20, size = (width - Gap * (Columns - 1)) / Columns;
        int rows = (machines.Count + Columns - 1) / Columns;
        Widgets.BeginScrollView(rect, ref scroll, new Rect(0, 0, width, rows * (size + Gap)));
        for (int i = 0; i < machines.Count; i++)
        {
            var place = new Rect(i % Columns * (size + Gap), i / Columns * (size + Gap), size, size);
            if (place.y > scroll.y + rect.height || place.yMax < scroll.y) continue;
            var machine = machines[i];
            if (SkinWindow.Card(place, chosen.Contains(machine)) && !chosen.Remove(machine)) chosen.Add(machine);
            SkinWindow.Draw(place.ContractedBy(8), machine, SkinWindow.Current);
            TooltipHandler.TipRegion(place, () => machine.Title, machine.shortHash + 1);
        }
        Widgets.EndScrollView();
    }

    private void Create()
    {
        string folder = PackMaker.Slug(name);
        string target = Path.Combine(GenFilePaths.ModsFolderPath, folder);
        string source = Path.Combine(GenFilePaths.SaveDataFolderPath, "RimFactory Evolved", "Retexture samples", folder);
        if (Directory.Exists(target))
        {
            problem = "RFE.Looks.Exists".Translate(Path.Combine("Mods", folder));
            return;
        }
        try
        {
            PackMaker.Create(target, source, name, author, VersionControl.CurrentVersionStringWithoutBuild,
                chosen.Select(m => new PackMaker.Machine(m.defName, Files(m))).ToList());
            (pack, samples) = (target, source);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Warning($"[RimFactory] The pack was not created. {e}");
            problem = "RFE.Looks.CreateFailed".Translate(e.Message);
        }
    }

    // The original files, also when another pack is in use.
    private static Dictionary<string, string> Files(MachineLookDef machine)
    {
        var files = new Dictionary<string, string>();
        foreach (string path in machine.textures)
            if (SkinTextures.SourceOf(ContentFinder<Texture2D>.Get(path)) is { } file) files[Path.GetFileName(path) + ".png"] = file;
        foreach (string shader in machine.shaders)
            if (SkinShaders.SourceOf(DefDatabase<ShaderDef>.GetNamed(shader)) is { } file) files[shader + ".frag.glsl"] = file;
        return files;
    }

    private void Ready(Rect rect)
    {
        float y = rect.y;
        Text.Font = GameFont.Medium;
        SkinWindow.Paragraph(ref y, rect.width, "RFE.Looks.Done".Translate(name.Trim()), Color.white);
        Text.Font = GameFont.Small;
        y += 10;
        for (int i = 1; i <= 3; i++)
        {
            SkinWindow.Paragraph(ref y, rect.width, $"{i}. " + $"RFE.Looks.Step{i}".Translate(), Color.white);
            y += 8;
        }
        float half = (rect.width - 14) / 2;
        if (Widgets.ButtonText(new Rect(0, y + 6, half, 44), "RFE.Looks.OpenPack".Translate()))
            Application.OpenURL(Path.Combine(pack, "Skin", "Machines"));
        if (Widgets.ButtonText(new Rect(half + 14, y + 6, half, 44), "RFE.Looks.OpenSamples".Translate())) Application.OpenURL(samples);
        y += 66;
        SkinWindow.Paragraph(ref y, rect.width, "RFE.Looks.SamplesNote".Translate(), SkinWindow.Note);
    }
}
