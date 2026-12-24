using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Common;

internal sealed class MemorialWindow : Window
{
    private readonly MemorialPanel panel;

    internal MemorialWindow(MemorialProgress progress, MemorialLetter letter)
    {
        forcePause = true;
        absorbInputAroundWindow = true;
        draggable = true;
        panel = new MemorialPanel(progress, Dismiss, letter);
    }

    public override Vector2 InitialSize => new(
        Mathf.Min(UI.screenWidth - 12f, 694f), Mathf.Min(UI.screenHeight - 12f, 519f));

    public override void DoWindowContents(Rect area) => panel.Draw(area);

    private void Dismiss() => Close();
}

internal sealed class MemorialPanel
{
    private readonly Action close;
    private const int VisibleIcons = 5;
    private const float RowHeight = 68f;
    private static readonly Color Gold = new(.94f, .81f, .54f);
    private static readonly Color Quiet = new(.74f, .79f, .82f);
    private static readonly Color Dim = new(.54f, .59f, .64f);
    private static readonly Color Background = new(.054f, .067f, .08f);
    private static readonly Color Rule = new(.25f, .285f, .31f);
    private static readonly Color Highlight = new(.19f, .174f, .136f);

    private readonly MemorialLetter letter;
    private readonly List<Entry> entries;
    private readonly string summary;
    private readonly bool complete;
    private readonly Entry latest;
    private readonly string credit;
    private Entry selected;
    private Vector2 listScroll, bodyScroll;
    private int firstIcon;
    private bool Gallery => letter == null;

    private readonly string collectionTitle;
    private readonly string emptyKey;
    private readonly Texture2D collectionIcon;

    internal MemorialPanel(MemorialProgress progress, Action close, MemorialLetter letter = null)
    {
        this.close = close;
        this.letter = letter;
        collectionTitle = MemorialTabs.Title(progress.CollectionId);
        emptyKey = progress.CollectionId == MemorialProgress.Original ? "RFE.Collection.Empty" : "RFE.Collection.EmptySeries";
        if (Gallery) collectionIcon = MemorialTabs.Icon(progress);
        summary = MemorialLetter.ProgressText(progress);
        complete = progress.Complete;
        var designs = ProjectRimFactory_ModComponent.availableSpecialSculptures.ToDictionary(d => d.id);
        var game = Current.Game.GetComponent<PRFGameComponent>();
        var opened = progress.Created.ToHashSet();
        entries = progress.Catalog.Select(id => new Entry(designs.GetValueOrDefault(id),
            opened.Contains(id) ? game.Edition(id) : null, !Gallery)).ToList();
        int index = progress.Catalog.IndexOf(progress.Latest);
        if (index < 0) return;
        latest = selected = entries[index];
        if (!Gallery) credit = "RFE.Collection.Credit".Translate(MemorialLetter.PrinterName);
        firstIcon = index / VisibleIcons * VisibleIcons;
        listScroll.y = Math.Max(0, index - VisibleIcons + 1) * RowHeight;
    }

    // A letter shows the material at issue. The gallery can also reflect later recolouring.
    private sealed class Entry
    {
        internal readonly MemorialEdition Edition;
        internal readonly Graphic_Memorial Graphic;
        internal readonly string Title, Material, Label, Description, Dedication;
        internal bool Known => Edition != null && Graphic != null;

        internal Entry(SpecialSculpture design, MemorialEdition edition, bool atCreation)
        {
            Edition = edition;
            if (design == null) return;
            var basis = design.graphicData.Graphic;
            Graphic = (edition?.Preview(basis, atCreation) ?? basis) as Graphic_Memorial;
            if (edition == null) return;
            var stuff = edition.Stuff;
            Title = design.titleKey.Translate();
            var stone = stuff?.defName.StartsWith("Blocks", StringComparison.Ordinal) == true
                ? DefDatabase<ThingDef>.GetNamedSilentFail(stuff.defName[6..]) : null;
            Material = (stone ?? stuff)?.LabelCap.ToString() ?? "—";
            Label = GenLabel.ThingLabel(ThingDef.Named("SculptureLarge"), stuff, 1).CapitalizeFirst();
            string full = design.descKey.Translate();
            int split = design.CollectionId == MemorialProgress.Original
                ? full.LastIndexOf("\n\n", StringComparison.Ordinal) : -1;
            Description = split < 0 ? full : full[..split];
            Dedication = split < 0 ? "" : full[(split + 2)..];
        }
    }

    internal void Draw(Rect area, string status = null)
    {
        var oldColor = GUI.color;
        var oldFont = Text.Font;
        var oldAnchor = Text.Anchor;
        try
        {
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
            if (status == null) Header(area.width);
            else Widgets.DrawBoxSolid(new Rect(0f, 42f, area.width - 24f, 1f), Rule);
            if (Gallery) DrawGallery(area);
            else DrawLetter(area);
            Footer(area, status);
        }
        finally
        {
            GUI.color = oldColor;
            Text.Font = oldFont;
            Text.Anchor = oldAnchor;
        }
    }

    private static void Line(Rect rect, string value, Color color, bool large = false,
        TextAnchor anchor = TextAnchor.MiddleLeft)
    {
        Text.Font = large ? GameFont.Medium : GameFont.Small;
        Text.Anchor = anchor;
        GUI.color = color;
        Widgets.Label(rect, value.Truncate(rect.width));
        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.UpperLeft;
        GUI.color = Color.white;
    }

    private void Header(float width)
    {
        GUI.color = Gallery ? Gold : letter.def.color;
        if (Gallery) Widgets.DrawTextureFitted(new Rect(0f, -3f, 34f, 34f), collectionIcon, 1f);
        else GUI.DrawTexture(new Rect(0f, 3f, 29f, 23f), letter.def.Icon);
        GUI.color = Color.white;
        string title = Gallery ? collectionTitle : "RFE.Collection.Legendary".Translate().ToString();
        string detail = Gallery ? summary : selected.Label;
        if (Gallery) width -= 24f;
        float right = Text.CalcSize(detail).x + 4f;
        Text.Font = GameFont.Medium;
        if (Text.CalcSize(title).x + right + 60f > width) right = 0;
        Line(new Rect(40f, -1f, width - right - 50f, 32f), title, Color.white, true);
        if (right > 0) Line(new Rect(width - right, 1f, right, 27f), detail, Gallery && complete ? Gold : Quiet, false, TextAnchor.MiddleRight);
        Widgets.DrawBoxSolid(new Rect(0f, 42f, width, 1f), Rule);
    }

    private void DrawLetter(Rect area)
    {
        var note = new Rect(0f, 54f, area.width, Text.CalcHeight(credit, area.width - 28f) + 16f);
        Widgets.DrawBoxSolid(note, new Color(.09f, .15f, .19f));
        Widgets.DrawBoxSolid(new Rect(0f, note.y, 3f, note.height), letter.def.color);
        GUI.color = new Color(.73f, .87f, .97f);
        Widgets.Label(new Rect(14f, note.y + 8f, note.width - 28f, note.height - 12f), credit);
        GUI.color = Color.white;

        float top = note.yMax + 12f;
        float bottom = area.height - 113f;
        float size = Mathf.Min(224f, area.width * .34f);
        DrawArtwork(new Rect(0f, top, size, bottom - top - 16f));
        DrawDescription(new Rect(size + 20f, top - 3f, area.width - size - 20f, bottom - top - 10f));
        Widgets.DrawBoxSolid(new Rect(0, bottom, area.width, 1f), Rule);
        int count = Math.Min(entries.Count, VisibleIcons);
        bool paged = count < entries.Count;
        float side = paged ? 34f : 0f;
        float step = Mathf.Min(57f, (area.width - 225f - side * 2f) / count);
        float x = area.width - side - step * count + 7f;
        float space = x - side - 12f;
        var title = new Rect(0f, bottom + 14f, space, 22f);
        Line(title, collectionTitle, Color.white);
        TooltipHandler.TipRegion(title, collectionTitle);
        Line(new Rect(0f, bottom + 37f, space, 22f), summary, complete ? Gold : Quiet);
        if (paged)
        {
            if (Widgets.ButtonText(new Rect(x - side, bottom + 20f, 25f, 32f), "‹", active: firstIcon > 0))
                firstIcon = Math.Max(0, firstIcon - count);
            if (Widgets.ButtonText(new Rect(area.width - 25f, bottom + 20f, 25f, 32f), "›",
                active: firstIcon + count < entries.Count) && firstIcon + count < entries.Count)
                firstIcon += count;
        }
        for (int i = 0; i < count && firstIcon + i < entries.Count; i++)
            DrawSlot(new Rect(x + i * step, bottom + 11f, step - 7f, 50f), entries[i + firstIcon]);
    }

    private void DrawGallery(Rect area)
    {
        float left = Mathf.Min(229f, area.width * .34f);
        float height = area.height - 109f;
        Widgets.DrawBoxSolid(new Rect(left + 17f, 58f, 1f, height), Rule);
        var list = new Rect(0, 58f, left, height);
        float rows = Math.Max(0f, entries.Count * RowHeight - 6f);
        float width = rows > list.height ? left - 18f : left;
        Widgets.BeginScrollView(list, ref listScroll, new Rect(0, 0, width, rows));
        try
        {
            for (int i = Math.Max(0, (int)(listScroll.y / RowHeight));
                 i < entries.Count && i * RowHeight < listScroll.y + list.height; i++)
                DrawSlot(new Rect(0f, i * RowHeight, width, RowHeight - 6f), entries[i]);
        }
        finally { Widgets.EndScrollView(); }

        var detail = new Rect(left + 36f, 58f, area.width - left - 36f, height);
        if (selected == null)
        {
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = Quiet;
            Widgets.Label(detail.ContractedBy(16f), emptyKey.Translate());
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
            return;
        }
        float imageHeight = Mathf.Min(147f, height * .39f);
        DrawArtwork(new Rect(detail.x, detail.y, detail.width, imageHeight));
        detail.yMin += imageHeight + 9f;
        DrawDescription(detail);
    }

    private void DrawSlot(Rect rect, Entry entry)
    {
        bool active = entry == selected;
        Widgets.DrawBoxSolid(rect, active ? Highlight : Background);
        if (active)
        {
            GUI.color = Gold;
            Widgets.DrawBox(rect, 1);
            GUI.color = Color.white;
        }
        float icon = Mathf.Min(rect.height, rect.width);
        var box = new Rect(rect.x + 4f, rect.center.y - icon / 2 + 4f, icon - 8f, icon - 8f);
        if (entry.Known || Gallery && entry.Graphic != null)
            entry.Graphic.DrawPreview(box, !entry.Known);
        else Line(box, "?", Dim, true, TextAnchor.MiddleCenter);

        if (Gallery)
        {
            var label = new Rect(rect.x + icon + 7f, rect.y + 8f, rect.width - icon - 10f, 22f);
            if (entry.Known)
            {
                Line(label, entry.Title, active ? Gold : Color.white);
                label.y += 22f;
                Line(label, entry.Material, Quiet);
            }
            else
            {
                label.y += 11f;
                Line(label, "RFE.Collection.Locked".Translate(), Dim);
            }
        }
        if (!entry.Known) return;
        if (entry == latest)
            Widgets.DrawBoxSolid(new Rect(rect.x + 2f, rect.yMax - 4f, rect.width - 4f, 2f), Gold);
        TooltipHandler.TipRegion(rect, entry.Title + " · " + entry.Material);
        Widgets.DrawHighlightIfMouseover(rect);
        if (Widgets.ButtonInvisible(rect))
        {
            selected = entry;
            bodyScroll = Vector2.zero;
        }
    }

    private void DrawArtwork(Rect area)
    {
        Widgets.DrawBoxSolid(area, Background);
        selected.Graphic.DrawPreview(area.ContractedBy(5f));
    }

    private void DrawDescription(Rect area)
    {
        Line(new Rect(area.x, area.y, area.width, 32f), selected.Title, Gold, true);
        if (Gallery) Line(new Rect(area.x, area.y + 32f, area.width, 21f), selected.Label, Quiet);
        area.yMin += Gallery ? 61f : 38f;
        float w = area.width - 18f;
        float body = Text.CalcHeight(selected.Description, w);
        float note = Text.CalcHeight(selected.Dedication, w);
        float height = Mathf.Max(area.height, body + 16f + note);
        if (height <= area.height) w = area.width;
        Widgets.BeginScrollView(area, ref bodyScroll, new Rect(0, 0, w, height));
        try
        {
            Widgets.Label(new Rect(0, 0, w, body + 4f), selected.Description);
            GUI.color = Gold;
            Widgets.Label(new Rect(0, height - note, w, note + 4f), selected.Dedication);
            GUI.color = Color.white;
        }
        finally { Widgets.EndScrollView(); }
    }

    private void Footer(Rect area, string status)
    {
        float y = area.height - 36f;
        float free = area.width - 128f;
        var target = selected?.Edition?.Original?.SpawnedParentOrMe;
        if (target != null && CameraJumper.CanJump(target))
        {
            string jump = "RFE.Collection.Jump".Translate();
            float width = Mathf.Min(free, Mathf.Max(176f, Text.CalcSize(jump).x + 24f));
            free -= width;
            if (Widgets.ButtonText(new Rect(free, y, width, 36f), jump))
            {
                Dismiss();
                CameraJumper.TryJumpAndSelect(target);
                return;
            }
        }
        if (status != null)
        {
            Line(new Rect(0f, y - 4f, free - 8f, 21f), summary, complete ? Gold : Color.white);
            Line(new Rect(0f, y + 15f, free - 8f, 21f), status, Quiet);
        }
        if (Widgets.ButtonText(new Rect(area.width - 116f, y, 116f, 36f), "Close".Translate()))
            Dismiss();
    }

    private void Dismiss()
    {
        if (letter != null && !letter.ArchivedOnly) Find.LetterStack.RemoveLetter(letter);
        close();
    }
}
