using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Common;

public sealed class ITab_MemorialCollection : ITab
{
    private MemorialPanel panel;
    private MemorialTabs tabs;
    private int lastCount;

    public ITab_MemorialCollection() => labelKey = "RFE.Collection.Tab";

    public override bool IsVisible => SelThing is { Spawned: true } printer && printer.Faction == Faction.OfPlayer;

    protected override void UpdateSize() =>
        size = new Vector2(Mathf.Min(746f, UI.screenWidth), Mathf.Min(496f, PaneTopY - 38f));

    public override void OnOpen() => Clear();

    public override void Notify_ClearingAllMapsMemory() => Clear();

    private void Clear()
    {
        tabs = null;
        panel = null;
    }

    protected override void FillTab()
    {
        // Unlike a letter the inspect tab can stay open while another printer finishes a job.
        var game = Current.Game.GetComponent<PRFGameComponent>();
        if (tabs == null || lastCount != game.EditionCount)
        {
            tabs = new MemorialTabs(game.Collections, tabs?.Current?.CollectionId);
            panel = null;
            lastCount = game.EditionCount;
        }

        if (tabs.Current == null) return;
        var area = new Rect(Vector2.zero, size).ContractedBy(14f);
        Widgets.BeginGroup(area);
        try
        {
            if (tabs.Multiple && tabs.Draw(area.width - 24f)) panel = null;
            panel ??= new MemorialPanel(tabs.Current, CloseTab);
            panel.Draw(area.AtZero(), tabs.Status);
        }
        finally { Widgets.EndGroup(); }
    }
}

// Keep the selector in the space normally occupied by the single collection heading.
internal sealed class MemorialTabs
{
    private readonly List<MemorialProgress> groups;
    private readonly string[] names, counts, tips;
    private readonly Texture2D[] icons;
    private readonly string total;
    private readonly int pageCount;
    private int index;
    internal bool Multiple => groups.Count > 1;
    internal MemorialProgress Current => groups.Count == 0 ? null : groups[index];
    internal string Status { get; private set; }

    internal MemorialTabs(List<MemorialProgress> groups, string previous)
    {
        this.groups = groups;
        if (!Multiple) return;
        names = groups.Select(g => Name(g.CollectionId)).ToArray();
        counts = groups.Select(g => $"{g.Count} / {g.Total}").ToArray();
        tips = groups.Select((_, i) => names[i] + " · " + counts[i]).ToArray();
        icons = new Texture2D[groups.Count];
        total = "RFE.Collection.Total".Translate(groups.Sum(g => g.Count), groups.Sum(g => g.Total));
        pageCount = MemorialPages.Count(groups.Count);
        Select(Math.Max(0, groups.FindIndex(g => g.CollectionId == previous)));
    }

    internal static string Name(string id)
    {
        string key = $"RFE.Collection.{id}.Name";
        return key.CanTranslate() ? key.Translate().ToString() : id;
    }

    internal static string Title(string id) => id == MemorialProgress.Original
        ? "RFE.Collection.Title".Translate() : "RFE.Collection.Series".Translate(Name(id));

    internal static Texture2D Icon(MemorialProgress group)
    {
        var first = ProjectRimFactory_ModComponent.availableSpecialSculptures.Find(s => s.id == group.Catalog[0]);
        return ContentFinder<Texture2D>.Get(first.collectionIcon ?? first.graphicData.texPath);
    }

    private void Select(int next)
    {
        index = next;
        Status = total;
        if (pageCount > 1)
            Status += "   ·   " + "RFE.Collection.Page".Translate(index / MemorialPages.Size + 1, pageCount);
    }

    internal bool Draw(float width)
    {
        int next = index;
        int first = MemorialPages.First(index);
        float side = pageCount > 1 ? 36f : 0f;
        if (pageCount > 1)
        {
            if (Widgets.ButtonText(new Rect(0, 0, 30f, 34f), "‹"))
                next = MemorialPages.Move(index, groups.Count, -1);
            if (Widgets.ButtonText(new Rect(width - 30f, 0, 30f, 34f), "›"))
                next = MemorialPages.Move(index, groups.Count, 1);
        }
        float step = (width - side * 2 + 6f) / Math.Min(groups.Count, MemorialPages.Size);
        for (int i = first; i < groups.Count && i < first + MemorialPages.Size; i++)
        {
            var rect = new Rect(side + (i - first) * step, 0, step - 6f, 34f);
            if (DrawTab(rect, i)) next = i;
        }
        if (next == index) return false;
        Select(next);
        return true;
    }

    private bool DrawTab(Rect rect, int i)
    {
        bool active = i == index;
        var gold = new Color(.94f, .81f, .54f);
        Widgets.DrawBoxSolid(rect, active ? new Color(.19f, .174f, .136f) : new Color(.054f, .067f, .08f));
        var color = GUI.color;
        var anchor = Text.Anchor;
        var font = Text.Font;
        try
        {
            Text.Font = GameFont.Small;
            GUI.color = active ? gold : Color.white;
            if (active)
            {
                Widgets.DrawBox(rect, 1);
                Widgets.DrawBoxSolid(new Rect(rect.x + 2f, rect.yMax - 3f, rect.width - 4f, 2f), gold);
            }
            Widgets.DrawTextureFitted(new Rect(rect.x + 6f, 4f, 26f, 26f), icons[i] ??= Icon(groups[i]), 1f);
            float countWidth = Text.CalcSize(counts[i]).x + 5f;
            var name = new Rect(rect.x + 37f, 0, rect.width - 51f - countWidth, rect.height);
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(name, names[i].Truncate(name.width));
            GUI.color = groups[i].Complete ? gold : new Color(.74f, .79f, .82f);
            Text.Anchor = TextAnchor.MiddleRight;
            Widgets.Label(new Rect(rect.xMax - countWidth - 8f, 0, countWidth, rect.height), counts[i]);
        }
        finally
        {
            GUI.color = color;
            Text.Font = font;
            Text.Anchor = anchor;
        }
        TooltipHandler.TipRegion(rect, tips[i]);
        Widgets.DrawHighlightIfMouseover(rect);
        return Widgets.ButtonInvisible(rect);
    }
}
