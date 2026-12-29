using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Skins;

// Trial window. Its texts are not translated, and only the developer menu opens it.
internal sealed class SkinWindow : Window
{
    private const float Row = 34;
    public override Vector2 InitialSize => new(620, 110 + Row * (SkinCatalog.Machines.Length + 2));

    public SkinWindow()
    {
        doCloseX = true;
        draggable = true;
        preventCameraMotion = false;
    }

    [DebugAction("RimFactory Evolved", "Machine looks", allowedGameStates = AllowedGameStates.Playing)]
    private static void Open() => Find.WindowStack.Add(new SkinWindow());

    public override void PreClose()
    {
        base.PreClose();
        SkinManager.Save();
    }

    public override void DoWindowContents(Rect inRect)
    {
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(0, 0, inRect.width, 34), "Machine looks");
        Text.Font = GameFont.Small;
        float y = 44;
        Line(ref y, inRect.width, "All machines", null, SkinManager.Default);
        Widgets.DrawLineHorizontal(0, y, inRect.width);
        y += 6;
        foreach (var machine in SkinCatalog.Machines) Line(ref y, inRect.width, machine.Label, machine, machine.Key);
    }

    private static void Line(ref float y, float width, string label, SkinMachine machine, string key)
    {
        if (machine != null)
        {
            var icon = ContentFinder<Texture2D>.Get(machine.Body.FirstOrDefault() ?? machine.Parts[0]);
            GUI.DrawTexture(new Rect(0, y + 2, 28, 28), icon, ScaleMode.ScaleToFit);
        }
        var anchor = Text.Anchor;
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(new Rect(38, y, width * .5f - 38, Row - 4), label);
        Text.Anchor = anchor;
        if (Widgets.ButtonText(new Rect(width * .5f, y, width * .5f, Row - 4), Describe(machine, key)))
            Find.WindowStack.Add(new FloatMenu(Options(machine, key)));
        y += Row;
    }

    private static string Describe(SkinMachine machine, string key)
    {
        string id = SkinManager.Choice(key);
        if (id == SkinManager.Original || id == null && machine == null) return "RimFactory Evolved";
        if (id == null) return $"Default ({SkinManager.PackFor(machine)?.Name ?? "RimFactory Evolved"})";
        return SkinManager.Packs.FirstOrDefault(p => p.Id == id)?.Name ?? $"{id} (not installed)";
    }

    private static List<FloatMenuOption> Options(SkinMachine machine, string key)
    {
        var list = new List<FloatMenuOption>();
        if (machine != null) list.Add(new("Default", () => SkinManager.Choose(key, null)));
        list.Add(new("RimFactory Evolved", () => SkinManager.Choose(key, machine == null ? null : SkinManager.Original)));
        foreach (var pack in SkinManager.Packs.Where(p => machine == null || p.Has(machine)))
            list.Add(new(pack.Name, () => SkinManager.Choose(key, pack.Id)));
        return list;
    }
}
