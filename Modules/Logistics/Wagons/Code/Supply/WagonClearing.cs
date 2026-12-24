using System;
using System.Linq;
using ProjectRimFactory.Common;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Wagons;

internal static class WagonClearing
{
    internal static bool Eligible(Wagon wagon, Map map, Plant plant)
    {
        if (!wagon.CanClear || plant is not { Spawned: true } || plant.Map != map || !plant.def.plant.IsTree ||
            plant.def.plant.harvestedThingDef?.IsStuff != true || plant.IsForbidden(wagon.Faction) ||
            plant.IsBurning() || plant.questTags?.Count > 0 || StockReservations.Busy(map, plant) ||
            PlantUtility.TreeMarkedForExtraction(plant) || plant.Position.GetZone(map) is Zone_Growing)
            return false;
        return !plant.sown;
    }

    internal static Plant At(Wagon wagon, Map map, IntVec3 cell)
    {
        if (!cell.InBounds(map)) return null;
        return cell.GetThingList(map).OfType<Plant>().FirstOrDefault(p => Eligible(wagon, map, p));
    }

    internal static int WorkTicks(Plant tree) => Mathf.Clamp(Mathf.CeilToInt(
        tree.def.plant.harvestWork * Mathf.Lerp(.35f, .75f, tree.Growth) +
        (tree.def.plant.choppedThingDef?.plant?.harvestWork ?? 0) * .4f), 75, 900);

    internal static float Cost(Wagon wagon, Plant plant) => WorkTicks(plant) * wagon.Speed / 60f + .6f;

    internal static bool Cut(Wagon wagon, Map map, Plant tree, Predicate<IntVec3> output)
    {
        // Recheck on the map thread at the moment of completion, including
        // reservations, player prohibitions and new obstacles.
        if (!Eligible(wagon, map, tree) || WagonRoad.Tile(map, tree.Position, wagon) != RouteGrid.Tree) return false;
        var cell = tree.Position;
        var product = tree.def.plant.harvestedThingDef;
        var stumpDef = tree.def.plant.choppedThingDef;
        int amount = tree.YieldNow();
        ThingDef stumpProduct = null;
        int stumpAmount = 0;

        if (PRFGameComponent.PRF_StaticPawn == null) PRFGameComponent.GenStaticPawn();
        tree.PlantCollected(PRFGameComponent.PRF_StaticPawn, PlantDestructionMode.Chop);
        if (!tree.Destroyed && tree.Spawned) tree.Destroy();

        // Vanilla chopping can create a second, collidable stump in the same
        // cell. Finish clearing it in this operation, with its own vanilla
        // yield, rather than stopping again on the same spot.
        if (stumpDef != null && cell.GetPlant(map) is { } stump && stump != tree &&
            stump.def == stumpDef && stump.def.plant.isStump && Eligible(wagon, map, stump))
        {
            stumpProduct = stump.def.plant.harvestedThingDef;
            stumpAmount = stump.YieldNow();
            stump.PlantCollected(PRFGameComponent.PRF_StaticPawn, PlantDestructionMode.Chop);
            if (!stump.Destroyed && stump.Spawned) stump.Destroy();
        }

        Place(product, amount);
        Place(stumpProduct, stumpAmount);
        return true;

        void Place(ThingDef material, int quantity)
        {
            while (quantity > 0 && material != null)
            {
                var stack = ThingMaker.MakeThing(material);
                stack.stackCount = Math.Min(quantity, Math.Max(1, material.stackLimit));
                quantity -= stack.stackCount;
                if (!PlaceThingUtility.TryPlaceNear(stack, cell, map, output))
                    map.GetComponent<PRFMapComponent>().KeepProduct(wagon, stack, cell);
            }
        }
    }
}
