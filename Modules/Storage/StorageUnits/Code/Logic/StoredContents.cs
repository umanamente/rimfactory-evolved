using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Storage;

/// <summary>
/// Knows which stored items the game has to visit now and where the stacks of each kind are.
/// The container stays the only owner of the items. It reports every change through
/// <see cref="IThingHolderEvents{T}"/>, also when other code adds or removes something directly.
/// </summary>
internal sealed class StoredContents(IThingHolder archive)
{
    private readonly StorageStackIndex<Thing, ThingDef> index = new();
    // An item that holds other things gets a visit every tick, because the game reaches them through it.
    private readonly List<Thing> everyTick = [];
    private readonly Dictionary<int, List<Thing>> rare = [];
    private readonly Dictionary<int, List<Thing>> seldom = [];
    private readonly List<Thing> due = [];
    private int listed = -1;
    private int revision;

    private ThingOwner Owner => archive.GetDirectlyHeldThings();

    internal StorageStackIndex<Thing, ThingDef> Index
    {
        get
        {
            Refresh();
            return index;
        }
    }

    /// <summary>The next use builds the lists again.</summary>
    internal void Forget() => listed = -1;

    internal void Added(Thing item)
    {
        if (listed < 0) return;
        listed++;
        index.Append(item, item.def);
        ListOf(item, create: true)?.Add(item);
    }

    internal void Removed(Thing item)
    {
        if (listed < 0) return;
        listed--;
        index.Remove(item);
        if (!Visited(item)) return;
        if (ListOf(item, create: false)?.Remove(item) != true) Forget();
    }

    /// <summary>Does the work of <see cref="ThingOwner.DoTick"/>, but skips the items that would do nothing.</summary>
    internal void Tick()
    {
        var owner = Owner;
        if (owner == null || owner.Count == 0 || owner.dontTickContents || ThingOwnerUtility.ContentsSuspended(archive)) return;
        Refresh();
        int now = Find.TickManager.TicksGame;
        due.AddRange(everyTick);
        if (rare.TryGetValue(now % GenTicks.TickRareInterval, out var items)) due.AddRange(items);
        if (seldom.TryGetValue(now % GenTicks.TickLongInterval, out items)) due.AddRange(items);
        try
        {
            // A visit can destroy, split or add items. The copy keeps each of the others at one visit.
            for (int i = due.Count - 1; i >= 0; i--)
            {
                var item = due[i];
                if (item.holdingOwner != owner) continue;
                if (item is not IThingHolder && Interval(item) is var interval and > 1 && !item.IsHashIntervalTick(interval))
                {
                    // The sum of the game time and the hash has passed the largest integer.
                    Forget();
                    continue;
                }
                item.DoTick();
                if (item.Destroyed && owner.removeContentsIfDestroyed) owner.Remove(item);
            }
        }
        finally
        {
            due.Clear();
        }
    }

    private void Refresh()
    {
        var owner = Owner;
        // The count also reveals a change of the inner list that the container did not report.
        if (owner == null || listed == owner.Count) return;
        everyTick.Clear();
        rare.Clear();
        seldom.Clear();
        index.Refresh(owner, item => item.def, ++revision, Find.TickManager.TicksGame);
        foreach (var item in owner) ListOf(item, create: true)?.Add(item);
        listed = owner.Count;
    }

    private static int Interval(Thing item) => item.def.tickerType switch
    {
        TickerType.Normal => 1,
        TickerType.Rare => GenTicks.TickRareInterval,
        TickerType.Long => GenTicks.TickLongInterval,
        _ => 0
    };

    private static bool Visited(Thing item) => item is IThingHolder || Interval(item) > 0;

    private List<Thing> ListOf(Thing item, bool create)
    {
        if (!Visited(item)) return null;
        int interval = Interval(item);
        if (item is IThingHolder || interval == 1) return everyTick;
        // The game spreads the items by their hash. Use the same moment.
        int moment = (Find.TickManager.TicksGame - item.HashOffsetTicks() % interval) % interval;
        if (moment < 0) moment += interval;
        var moments = interval == GenTicks.TickRareInterval ? rare : seldom;
        if (!moments.TryGetValue(moment, out var items) && create) moments.Add(moment, items = []);
        return items;
    }
}
