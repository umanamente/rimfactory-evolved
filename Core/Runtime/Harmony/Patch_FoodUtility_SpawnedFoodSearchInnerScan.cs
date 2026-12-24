using HarmonyLib;
using ProjectRimFactory.Storage;
using RimWorld;
using System.Collections.Generic;
using System.Reflection.Emit;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches
{
    [HarmonyPatch(typeof(FoodUtility), "SpawnedFoodSearchInnerScan")]
    class Patch_FoodUtility_SpawnedFoodSearchInnerScan
    {
        private static object thingarg;
        private static bool afterflaotMin;
        
        // ReSharper disable once UnusedMember.Local
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            thingarg = null;
            afterflaotMin = false;

            foreach (var instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Ldc_R4 && instruction.operand.ToString() == "-3.402823E+38")
                {
                    yield return instruction;
                    afterflaotMin = true;
                    continue;
                }
                if (afterflaotMin && instruction.opcode == OpCodes.Stloc_S)
                {
                    afterflaotMin = false;
                    yield return instruction;
                    yield return new CodeInstruction(OpCodes.Ldarg_0);
                    yield return new CodeInstruction(OpCodes.Ldarg_1);
                    yield return new CodeInstruction(OpCodes.Ldarg_S, (byte)4);
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(
                        typeof(Patch_FoodUtility_SpawnedFoodSearchInnerScan),
                        nameof(StartScan), new[] { typeof(Pawn), typeof(IntVec3), typeof(TraverseParms) }));

                    continue;
                }

                if (instruction.opcode == OpCodes.Stloc_S && instruction.operand.ToString() == "Verse.Thing (7)" && thingarg == null) thingarg = instruction.operand;


                if (instruction.opcode == OpCodes.Stloc_S && instruction.operand.ToString() == "System.Single (8)")
                {
                    yield return instruction;

                    yield return new CodeInstruction(OpCodes.Ldloca_S, instruction.operand);
                    yield return new CodeInstruction(OpCodes.Ldloc_S, thingarg);
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(
                        typeof(Patch_FoodUtility_SpawnedFoodSearchInnerScan),
                        nameof(IsIOPortBetter), new[] { typeof(float).MakeByRefType(), typeof(Thing) }));
                    continue;
                }


                if (instruction.opcode == OpCodes.Ret && thingarg != null)
                {
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(
                        typeof(Patch_FoodUtility_SpawnedFoodSearchInnerScan),
                        nameof(MoveItemIfNeeded), new[] { typeof(Thing) }));
                    yield return new CodeInstruction(OpCodes.Ldloc_3);
                }



                yield return instruction;

            }

        }

        // Valid during one scan only.
        private static Pawn walker;
        private static IntVec3 root;
        private static TraverseParms traverse;
        // The closest usable port of each storage unit that holds a candidate.
        private static readonly Dictionary<Building_MassStorageUnit,
            KeyValuePair<float, Building_AdvancedStorageUnitIOPort>> Ports = [];

        public static void StartScan(Pawn eater, IntVec3 start, TraverseParms traverseParams)
        {
            Ports.Clear();
            // The pawn that fetches the food has to reach the port, not a patient waiting for it.
            walker = traverseParams.pawn ?? eater;
            root = start;
            traverse = traverseParams;
            if (walker.Faction is not { IsPlayer: true } || walker.Map is not { } map ||
                PatchStorageUtil.GetPRFMapComponent(map)?.GetAdvancedIOLocations.Count is not > 0) walker = null;
        }

        /// <summary>
        /// Returns the port that should issue this food, or null if the pawn should walk to it
        /// </summary>
        private static Building_AdvancedStorageUnitIOPort FindPort(Thing thing, float directDistance, out float distance)
        {
            distance = directDistance;
            if (walker == null || thing is not { Spawned: true, def.category: ThingCategory.Item } || thing.Map != walker.Map ||
                !PatchStorageUtil.GetPRFMapComponent(walker.Map).ShouldHideItemsAtPos(thing.Position) ||
                thing.GetSlotGroup()?.parent is not Building_MassStorageUnit store) return null;

            if (!Ports.TryGetValue(store, out var closest))
                Ports[store] = closest = AdvancedIO_PatchHelper.GetClosestPort(store, walker, root, traverse);
            if (closest.Value == null) return null;

            // If the port is closer than the food, it is a better choice.
            // #691 If the port is the only option, it must be used.
            if (closest.Key >= directDistance && (!ConditionalPatchHelper.PatchReachabilityCanReach.Status ||
                AdvancedIO_PatchHelper.CanWalkTo(walker.Map, thing.Position, root, traverse))) return null;
            if (!AdvancedIO_PatchHelper.CanMoveItem(closest.Value, thing) ||
                StockReservations.Busy(walker.Map, thing)) return null;

            distance = closest.Key;
            return closest.Value;
        }

        /// <summary>
        /// Rates food in a storage unit by the distance to the port that would issue it
        /// </summary>
        public static void IsIOPortBetter(ref float distance, Thing thing)
        {
            if (FindPort(thing, distance, out float portDistance) != null) distance = portDistance;
        }

        /// <summary>
        /// Sends only the food the search has settled on
        /// </summary>
        public static void MoveItemIfNeeded(Thing thing)
        {
            // Replimat might replace the thing, so look at the actual result.
            if (thing != null) FindPort(thing, (root - thing.PositionHeld).LengthManhattan, out _)?.PlaceThingNow(thing);
            walker = null;
            Ports.Clear();
        }
    }
}
