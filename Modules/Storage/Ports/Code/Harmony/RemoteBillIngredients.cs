using System;
using System.Collections.Generic;
using HarmonyLib;
using ProjectRimFactory.Storage;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Common.HarmonyPatches;

// The ingredient search walks through connected regions and never sees a closed
// storage unit. With the optional remote access, repeat a failed choice with the
// items that a port can hand over added to those the search has found.
[HarmonyPatch(typeof(WorkGiver_DoBill), "TryFindBestIngredientsHelper")]
internal static class RemoteBillIngredients
{
    internal sealed class Search
    {
        internal Predicate<List<Thing>> Choose;
        internal readonly List<Building_MassStorageUnit> Stores = [];
        // The game clears its own list before it returns.
        internal readonly List<Thing> Found = [];
        internal bool Asked;
    }

    private static void Prefix(ref Predicate<List<Thing>> foundAllIngredientsAndChoose, Pawn pawn, Thing billGiver,
        out Search __state)
    {
        __state = null;
        if (!ConditionalPatchHelper.PatchReachabilityCanReach.Status || billGiver is not IBillGiver ||
            pawn.Faction?.IsPlayer != true ||
            PatchStorageUtil.GetPRFMapComponent(pawn.Map)?.GetAdvancedIOLocations is not { Count: > 0 } ports) return;

        Search search = null;
        var traverse = TraverseParms.For(pawn);
        foreach (var port in ports.Values)
        {
            if (port.BoundStorageUnit is not Building_MassStorageUnit store || search?.Stores.Contains(store) == true ||
                Patch_Reachability_CanReach.FindPort(store, pawn.Map, pawn.Position, traverse) == null ||
                AdvancedIO_PatchHelper.CanWalkTo(pawn.Map, store.Position, pawn.Position, traverse)) continue;
            (search ??= new Search()).Stores.Add(store);
        }
        if (search == null) return;

        search.Choose = foundAllIngredientsAndChoose;
        foundAllIngredientsAndChoose = things =>
        {
            search.Asked = true;
            search.Found.Clear();
            search.Found.AddRange(things);
            return search.Choose(things);
        };
        __state = search;
    }

    private static void Postfix(Predicate<Thing> thingValidator, Pawn pawn, Thing billGiver, float searchRadius,
        Search __state, ref bool __result)
    {
        if (__result || __state is not { Asked: true } search) return;

        var known = new HashSet<Thing>(search.Found);
        int before = search.Found.Count;
        foreach (var store in search.Stores)
            foreach (var item in store.StoredItems)
                if (known.Add(item) && Allowed(item)) search.Found.Add(item);
        if (search.Found.Count > before) __result = search.Choose(search.Found);

        // The same conditions as in the game's own search.
        bool Allowed(Thing item) => item.Spawned && thingValidator(item) &&
            (item.Position - billGiver.Position).LengthHorizontalSquared < searchRadius * searchRadius &&
            !item.IsForbidden(pawn) && pawn.CanReserve(item) && !(item.def.IsMedicine && billGiver is Pawn);
    }
}

// Further ingredients reach the tray one after another. Wait for the next one
// instead of looking for a path into the closed storage unit.
[HarmonyPatch(typeof(JobDriver_DoBill), nameof(JobDriver_DoBill.CollectIngredientsToils))]
internal static class RemoteBillPickup
{
    private const int RetryInterval = 15;
    private const int MaxWait = 600;

    private static IEnumerable<Toil> Postfix(IEnumerable<Toil> __result, TargetIndex ingredientInd)
    {
        bool wrapped = false;
        foreach (var toil in __result)
        {
            if (!wrapped && toil.debugName == "GotoThing")
            {
                wrapped = true;
                WaitForPort(toil, ingredientInd);
            }
            yield return toil;
        }
    }

    private static void WaitForPort(Toil toil, TargetIndex ingredient)
    {
        var walk = toil.initAction;
        int waited = 0;
        toil.initAction = () =>
        {
            waited = 0;
            if (Ready(toil.actor, ingredient, true)) walk();
        };
        toil.AddPreTickAction(() =>
        {
            var pawn = toil.actor;
            if (pawn.pather.Moving || !ConditionalPatchHelper.PatchReachabilityCanReach.Status) return;
            if (Ready(pawn, ingredient, ++waited % RetryInterval == 0)) walk();
            else if (waited >= MaxWait) pawn.jobs.curDriver.EndJobWith(JobCondition.Incompletable);
        });
    }

    private static bool Ready(Pawn pawn, TargetIndex ingredient, bool request)
    {
        var item = pawn.CurJob.GetTarget(ingredient).Thing;
        if (!ConditionalPatchHelper.PatchReachabilityCanReach.Status ||
            !Patch_Reachability_CanReach.NeedsPort(item, pawn)) return true;
        if (!request) return false;
        Patch_Reachability_CanReach.FindPort(item, pawn.Map, pawn.Position, TraverseParms.For(pawn))
            ?.PlaceThingNow(item, pawn, pawn.CurJob);
        return !Patch_Reachability_CanReach.NeedsPort(item, pawn);
    }
}
