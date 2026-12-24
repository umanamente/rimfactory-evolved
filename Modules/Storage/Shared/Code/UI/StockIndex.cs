using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using ProjectRimFactory.Common;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Storage.UI;

internal readonly struct StockEntry
{
    internal readonly Thing Stack;
    internal readonly Thing Item;
    internal readonly int Amount;
    internal readonly bool Locked;
    internal readonly ThingDef Material;
    internal readonly int Grade;
    private readonly CompForbiddable access;
    private readonly CompQuality quality;

    internal StockEntry(Thing stack)
    {
        Stack = stack;
        Item = stack.GetInnerIfMinified();
        Amount = stack.stackCount;
        access = stack.TryGetComp<CompForbiddable>();
        quality = Item.TryGetComp<CompQuality>();
        Locked = access?.Forbidden == true;
        Grade = quality == null ? -1 : (int)quality.Quality;
        Material = Item.Stuff;
    }

    internal bool Changed(Thing stack) =>
        stack != Stack || stack.Destroyed || stack.stackCount != Amount ||
        (access?.Forbidden == true) != Locked || (quality != null && (int)quality.Quality != Grade) ||
        Item.Stuff != Material || (stack is MinifiedThing boxed && boxed.InnerThing != Item);

    internal bool CanLock => access != null;
}

internal sealed class StockKind
{
    internal readonly ThingDef Def;
    internal readonly StockSection Section;
    internal readonly ThingCategoryDef Family;
    internal readonly string Name;
    private readonly string searchName;
    internal readonly List<StockEntry> Entries = [];
    internal long Total, Locked;
    internal string Units, Stacks, Tip;
    internal int Pin;
    private (long total, long locked, int count) lastLabel;
    private string lastQuery;
    private bool fuzzy, matches;

    internal StockKind(ThingDef def)
    {
        Def = def;
        Name = def.LabelCap.ToString();
        searchName = Normalize(Name);
        Section = StockSection.Other;
        if (def.thingCategories == null) return;
        foreach (var leaf in def.thingCategories)
        {
            var candidate = StockSection.Other;
            for (var node = leaf; node != null; node = node.parent)
            {
                var branch = StockSections.Branch(node.defName);
                if (StockSections.Priority(branch) < StockSections.Priority(candidate)) candidate = branch;
            }
            if (Family != null && (StockSections.Priority(candidate) > StockSections.Priority(Section) ||
                candidate == Section && string.CompareOrdinal(leaf.defName, Family.defName) >= 0)) continue;
            Section = candidate;
            Family = leaf;
        }
    }

    internal static string Normalize(string value) => value.Trim().ToLowerInvariant().Replace('ё', 'е');
    internal static string Number(long n) => n.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '\u00a0');
    internal bool Contains(string query) => searchName.Contains(query);

    internal bool Matches(string query, bool allowFuzzy)
    {
        if (query.Length == 0) return true;
        if (query == lastQuery && fuzzy == allowFuzzy) return matches;
        lastQuery = query;
        fuzzy = allowFuzzy;
        return matches = allowFuzzy ? FuzzySearch.StrongMatch(searchName, query) : searchName.Contains(query);
    }

    internal void Clear()
    {
        Entries.Clear();
        Total = Locked = 0;
    }

    internal void Add(StockEntry entry)
    {
        Entries.Add(entry);
        Total += entry.Amount;
        if (entry.Locked) Locked += entry.Amount;
    }

    internal void Finish()
    {
        if (lastLabel == (Total, Locked, Entries.Count)) return;
        lastLabel = (Total, Locked, Entries.Count);
        Units = Number(Total);
        Stacks = Number(Entries.Count);
        Tip = Name + "\n" + "RFE_Stock_Units".Translate(Units) + " · " + "RFE_Stock_Stacks".Translate() + " " + Stacks;
        if (Locked != 0) Tip += "\n" + "RFE_Stock_Locked".Translate(Number(Locked));
    }
}

// Only the open tab owns a snapshot. The storage list can change in place even while paused.
internal sealed class StockIndex
{
    private readonly Dictionary<ThingDef, StockKind> kinds = [];
    private readonly List<StockEntry> snapshot = [];
    internal readonly List<StockKind> All = [];
    internal readonly List<StockKind> Visible = [];
    internal readonly Dictionary<ThingCategoryDef, int> Families = [];
    internal readonly int[] Counts = new int[7];
    internal int Stacks => snapshot.Count;
    private long nextCheck;
    private int sourceCount = -1;
    private StockOrder sort;

    internal bool Refresh(List<Thing> source, bool force)
    {
        if (!force && sourceCount == source.Count)
        {
            if (Stopwatch.GetTimestamp() < nextCheck) return false;
            nextCheck = Stopwatch.GetTimestamp() + Stopwatch.Frequency / 8;
            if (snapshot.Count == source.Count)
            {
                int i = 0;
                while (i < source.Count && !snapshot[i].Changed(source[i])) i++;
                if (i == source.Count) return false;
            }
        }

        foreach (var kind in All) kind.Clear();
        sourceCount = source.Count;
        int cursor = 0;
        All.Clear();
        foreach (var stack in source)
        {
            if (stack == null || stack.Destroyed || stack.stackCount <= 0) continue;
            // Reuse component lookups for stacks that stayed in the same slot.
            StockEntry entry;
            if (cursor == snapshot.Count)
            {
                entry = new StockEntry(stack);
                snapshot.Add(entry);
            }
            else
            {
                entry = snapshot[cursor];
                if (entry.Changed(stack)) snapshot[cursor] = entry = new StockEntry(stack);
            }
            cursor++;
            var def = entry.Item.def;
            if (!kinds.TryGetValue(def, out var kind)) kinds.Add(def, kind = new StockKind(def));
            if (kind.Entries.Count == 0) All.Add(kind);
            kind.Add(entry);
        }
        if (cursor < snapshot.Count) snapshot.RemoveRange(cursor, snapshot.Count - cursor);
        foreach (var kind in All) kind.Finish();
        nextCheck = Stopwatch.GetTimestamp() + Stopwatch.Frequency / 8;
        return true;
    }

    internal void Filter(StockSection section, ThingCategoryDef family, string text, bool pinned, List<string> pins, StockOrder order)
    {
        sort = order;
        Array.Clear(Counts);
        Visible.Clear();
        Families.Clear();
        var query = StockKind.Normalize(text);
        bool approximate = query.Length > 0 && ProjectRimFactory_ModSettings.PRF_UseFuzzySearch;
        if (approximate)
        {
            foreach (var kind in All)
            {
                if (!kind.Contains(query) || pinned && !pins.Contains(kind.Def.defName)) continue;
                approximate = false;
                break;
            }
        }
        foreach (var kind in All)
        {
            kind.Pin = pins.IndexOf(kind.Def.defName);
            if (pinned && kind.Pin < 0 || !kind.Matches(query, approximate)) continue;
            Counts[0]++;
            Counts[(int)kind.Section]++;
            if (section != StockSection.All && section != kind.Section) continue;
            if (kind.Family != null) Families[kind.Family] = Families.GetValueOrDefault(kind.Family) + 1;
            if (family == null || family == kind.Family) Visible.Add(kind);
        }
        Visible.Sort(Compare);
    }

    private int Compare(StockKind a, StockKind b)
    {
        if (a.Pin != b.Pin) return a.Pin < 0 ? 1 : b.Pin < 0 ? -1 : a.Pin.CompareTo(b.Pin);
        var diff = sort switch
        {
            StockOrder.Most => b.Total.CompareTo(a.Total),
            StockOrder.Least => a.Total.CompareTo(b.Total),
            StockOrder.Stacks => b.Entries.Count.CompareTo(a.Entries.Count),
            _ => 0
        };
        if (diff != 0) return diff;
        diff = string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
        return diff != 0 ? diff : string.CompareOrdinal(a.Def.defName, b.Def.defName);
    }
}
