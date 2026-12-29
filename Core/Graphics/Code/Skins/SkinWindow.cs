using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.Common;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Skins;

// The player chooses a retexture pack for all machines or for one. The map changes at once.
internal sealed class SkinWindow : Window
{
    private const float Row = 36, Header = 44;
    private const string Mod = "RimFactory Evolved";
    // A machine without a picture in any active pack has nothing to choose.
    private readonly List<MachineLookDef> rows =
        SkinCatalog.Machines.Where(m => SkinManager.Packs.Any(p => p.Has(m)) || SkinManager.Choice(m.defName) != null).ToList();
    private Vector2 scroll;

    public override Vector2 InitialSize => new(Mathf.Min(UI.screenWidth - 16, 720),
        Mathf.Min(UI.screenHeight - 16, SkinManager.Packs.Count == 0 && rows.Count == 0 ? 200 : 122 + Row * (rows.Count + 1)));

    public SkinWindow()
    {
        doCloseX = true;
        draggable = true;
        // The settings are open below. The map stays visible around this window.
        preventCameraMotion = false;
    }

    public override void PreClose()
    {
        base.PreClose();
        SkinManager.Save();
    }

    public override void DoWindowContents(Rect inRect)
    {
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(0, 0, inRect.width - 40, 36), "RFE.Looks.Title".Translate());
        Text.Font = GameFont.Small;
        if (SkinManager.Packs.Count == 0 && rows.Count == 0)
        {
            Widgets.Label(new Rect(0, Header, inRect.width, inRect.height - Header), "RFE.Looks.None".Translate());
            return;
        }
        Line(new Rect(0, Header, inRect.width - 18, Row), null, SkinManager.Default);
        Widgets.DrawLineHorizontal(0, Header + Row + 2, inRect.width);
        var body = new Rect(0, Header + Row + 6, inRect.width, inRect.height - Header - Row - 6);
        Widgets.BeginScrollView(body, ref scroll, new Rect(0, 0, inRect.width - 18, rows.Count * Row));
        for (int i = 0; i < rows.Count; i++)
        {
            var row = new Rect(0, i * Row, inRect.width - 18, Row);
            if (i % 2 == 1) Widgets.DrawLightHighlight(row);
            Line(row, rows[i], rows[i].defName);
        }
        Widgets.EndScrollView();
    }

    private static void Line(Rect row, MachineLookDef machine, string key)
    {
        var name = new Rect(row.x + 40, row.y, row.width * .5f - 46, row.height);
        if (machine != null)
        {
            GUI.DrawTexture(new Rect(row.x + 2, row.y + 2, 32, 32), machine.Icon, ScaleMode.ScaleToFit);
            string tip = string.Join("\n", machine.Present.Select(d => d.LabelCap.ToString()));
            if (SkinManager.Faulty.Contains(key))
            {
                GUI.color = ColorLibrary.RedReadable;
                tip += "\n\n" + "RFE.Looks.Faulty".Translate();
            }
            TooltipHandler.TipRegion(name, tip);
        }
        var anchor = Text.Anchor;
        Text.Anchor = TextAnchor.MiddleLeft;
        string title = machine?.Title ?? "RFE.Looks.All".Translate();
        Widgets.Label(name, title.Truncate(name.width));
        Text.Anchor = anchor;
        GUI.color = Color.white;
        var button = new Rect(row.x + row.width * .5f, row.y + 2, row.width * .5f - 2, row.height - 4);
        if (Widgets.ButtonText(button, Describe(machine, key).Truncate(button.width - 12)))
            Find.WindowStack.Add(new FloatMenu(Options(machine, key)));
    }

    private static string Describe(MachineLookDef machine, string key)
    {
        string id = SkinManager.Choice(key);
        if (id == SkinManager.Original || id == null && machine == null) return Mod;
        if (id == null) return Common(machine);
        return SkinManager.Packs.FirstOrDefault(p => p.Id == id)?.Name ?? "RFE.Looks.Missing".Translate(id);
    }

    private static string Common(MachineLookDef machine) =>
        "RFE.Looks.Default".Translate(SkinManager.CommonPackFor(machine)?.Name ?? Mod);

    private static List<FloatMenuOption> Options(MachineLookDef machine, string key)
    {
        var list = new List<FloatMenuOption>();
        if (machine != null) list.Add(new(Common(machine), () => SkinManager.Choose(key, null)));
        list.Add(new(Mod, () => SkinManager.Choose(key, machine == null ? null : SkinManager.Original)));
        foreach (var pack in SkinManager.Packs.Where(p => machine == null || p.Has(machine)))
            list.Add(new(pack.Name, () => SkinManager.Choose(key, pack.Id)));
        return list;
    }
}
