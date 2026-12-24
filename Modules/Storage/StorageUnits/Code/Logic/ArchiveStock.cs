using System.Collections.Generic;
using ProjectRimFactory.Common.HarmonyPatches;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Storage;

/// <summary>
/// What the archives of a map add to the colony stock. The rules are those of <see cref="ResourceCounter"/>:
/// rotten items and items in the fog do not count. Power does not matter, because the items are still there.
/// </summary>
internal static class ArchiveStock
{
    internal static IEnumerable<Building_ColdStorage> On(Map map)
    {
        var component = PatchStorageUtil.GetPRFMapComponent(map);
        if (component == null) yield break;
        foreach (var archive in component.ColdStorageBuildings)
            if (archive.Spawned && archive.Map == map && archive.Faction == Faction.OfPlayer && !archive.Position.Fogged(map))
                yield return archive;
    }

    /// <summary>Items of this kind, also inside a package.</summary>
    internal static IEnumerable<Thing> Items(Map map, ThingDef def)
    {
        foreach (var archive in On(map))
        {
            var index = archive.OutputIndex();
            foreach (var item in index.OfDef(def)) yield return item;
            if (!def.Minifiable) continue;
            foreach (var kind in index.Definitions)
                if (IsPackage(kind))
                    foreach (var item in index.OfDef(kind))
                        if (item.GetInnerIfMinified().def == def) yield return item;
        }
    }

    internal static int Count(Map map, ThingDef def)
    {
        int count = 0;
        foreach (var item in Items(map, def))
            if (item.GetInnerIfMinified() is var inner && !inner.IsNotFresh()) count += inner.stackCount;
        return count;
    }

    internal static int Stacks(Map map, ThingDef def)
    {
        int stacks = 0;
        foreach (var archive in On(map)) stacks += archive.OutputIndex().OfDef(def).Count;
        return stacks;
    }

    /// <summary>Adds the archives to the counter and notes how much of each number comes from them.</summary>
    internal static void AddTo(Dictionary<ThingDef, int> counted, Dictionary<ThingDef, int> archived, Map map)
    {
        foreach (var archive in On(map))
        {
            var index = archive.OutputIndex();
            foreach (var kind in index.Definitions)
            {
                var items = index.OfDef(kind);
                if (IsPackage(kind))
                {
                    foreach (var item in items)
                        if (item.GetInnerIfMinified() is var inner && !inner.IsNotFresh()) Add(inner.def, inner.stackCount);
                    continue;
                }
                if (!counted.ContainsKey(kind)) continue;
                int amount = 0;
                if (kind.comps.Any(c => typeof(CompRottable).IsAssignableFrom(c.compClass)))
                {
                    foreach (var item in items)
                        if (!item.IsNotFresh()) amount += item.stackCount;
                }
                else
                    for (int i = 0; i < items.Count; i++) amount += items[i].stackCount;
                Add(kind, amount);
            }
        }

        void Add(ThingDef def, int amount)
        {
            if (amount <= 0 || !counted.TryGetValue(def, out int before)) return;
            counted[def] = before + amount;
            archived[def] = archived.GetValueOrDefault(def) + amount;
        }
    }

    private static bool IsPackage(ThingDef def) => typeof(MinifiedThing).IsAssignableFrom(def.thingClass);
}
