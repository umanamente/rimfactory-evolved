using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using ProjectRimFactory.Storage;
using Verse;
// for dynamic method

namespace ProjectRimFactory.Common
{
    public static class PlaceThingUtility
    {
        // GenPlace.Direct ignores extraValidator and can merge into any compatible
        // stack on the cell. Near checks the predicate again for each remainder.
        internal static bool CanStackAt(IntVec3 cell, Map map, Thing incoming)
        {
            if (incoming.def.stackLimit <= 1) return true;
            foreach (var other in cell.GetThingList(map))
                if (other != incoming && other.def == incoming.def && other.stackCount < other.def.stackLimit
                    && StockReservations.Busy(map, other) && other.CanStackWith(incoming))
                    return false;
            return true;
        }

        internal static bool TryPlaceNear(Thing item, IntVec3 cell, Map map, Predicate<IntVec3> valid = null,
            Action<Thing, int> placed = null)
        {
            if (StockReservations.Busy(map, item)) return false;
            return GenPlace.TryPlaceThing(item, cell, map, ThingPlaceMode.Near, placed,
                c => (valid == null || valid(c)) && CanStackAt(c, map, item));
        }

        // A shelf can have a free receiver next to an occupied one. In that
        // case choose explicitly, as GenPlace would sort by size alone.
        private static Thing FreeReceiver(IntVec3 cell, Map map, Thing incoming)
        {
            foreach (var other in cell.GetThingList(map))
                if (other != incoming && other.def == incoming.def && other.stackCount < other.def.stackLimit
                    && other.CanStackWith(incoming) && !StockReservations.Busy(map, other))
                    return other;
            return null;
        }

        internal static bool CanPlaceAt(IntVec3 cell, Map map, Thing item) =>
            CallNoStorageBlockersIn(cell, map, item) && (CanStackAt(cell, map, item) || FreeReceiver(cell, map, item) != null);

        private static bool TryPlaceDirect(Thing item, IntVec3 cell, Map map)
        {
            if (CanStackAt(cell, map, item))
                return GenPlace.TryPlaceThing(item, cell, map, ThingPlaceMode.Direct);
            return FreeReceiver(cell, map, item)?.TryAbsorbStack(item, true) == true;
        }

        // Always use this if you are placing an item.
        /// <summary>
        /// Place a Thing (onto the ground or into a proper receptacle)
        /// Any time ANY PRF building tries to place an item, this is THE way to do it:
        ///   It checks if the space is clear, it checks for conveyor belts, in checks
        ///   for other storage mods (well, Deep Storage, anyway).  It does all the 
        ///   things!
        /// </summary>
        /// <returns><c>true</c>, if item was placed, <c>false</c> if it could not.</returns>
        /// <param name="placer">The PRF_Building doing the placing</param>
        /// <param name="t">Thing to place.</param>
        /// <param name="cell">Where to place.</param>
        /// <param name="map">Map.</param>
        /// <param name="forcePlace">If set to <c>true</c>, forces placing. For when
        ///   you absolutely positively have to put it down.</param>
        public static bool PRFTryPlaceThing(this IPRF_Building placer, Thing t, IntVec3 cell, Map map,
            bool forcePlace = false)
        {
            if (!cell.InBounds(map))
            {
                Log.Error("PRF Error Attempting to place Thing out of bounds.");
                return false;
            }

            if (StockReservations.Busy(map, t)) return false;

            // A belt holds its load off the map, so its floor can look empty.
            // Leave any rejected remainder in the puller for its next attempt.
            if (!forcePlace && placer is Building_ItemPuller)
            {
                foreach (var thing in cell.GetThingList(map))
                    if (thing is IBeltConveyorLinkable belt && belt.CanReceiveFromLevel(ConveyorLevel.Ground))
                        return placer.PlaceThingNextBuilding(belt, t, cell, map);
            }

            // Storage:
            var slotGroup = cell.GetSlotGroup(map);
            if (slotGroup != null)
            {
                Debug.Warning(Debug.Flag.PlaceThing, "Placing " + t + " in slotGroup: " + slotGroup.parent + " at " + cell);
                if (slotGroup.parent is IPRF_Building)
                {
                    if (placer.PlaceThingNextBuilding((slotGroup.parent as IPRF_Building),
                        t, cell, map))
                    {
                        Debug.Message(Debug.Flag.PlaceThing, "  which is owned by PRF " + slotGroup.parent);
                        return true;
                    }
                    if (forcePlace) goto ForcePlace;
                    return false;
                }
                if (placer.PlaceThingInSlotGroup(t, slotGroup, cell, map))
                {
                    return true;
                }
                if (forcePlace) goto ForcePlace;
                return false;
            }
            Debug.Warning(Debug.Flag.PlaceThing, "Place request: " + placer == null ? "NoPlacer" : placer.ToString() + " is trying to place " + t + " at " + cell);
            // Search through all items in cell: see if any will absorb
            //   our thing.  If we find a PRF_Building, stop looking and
            //   try to pass it on.
            var cellIsImpassible = false;
            foreach (var otherThing in map.thingGrid.ThingsListAt(cell))
            {
                if (otherThing != t && otherThing.def == t.def && !StockReservations.Busy(map, otherThing)
                    && otherThing.TryAbsorbStack(t, true))
                {
                    Debug.Message(Debug.Flag.PlaceThing, "  absorbed by " + otherThing);
                    placer.EffectOnPlaceThing(otherThing); // I think?
                    return true;
                }
                if (otherThing.def.passability == Traversability.Impassable)
                    cellIsImpassible = true;
                if (otherThing is IPRF_Building otherBuilding && placer.PlaceThingNextBuilding(otherBuilding, t, cell, map))
                {
                    Debug.Message(Debug.Flag.PlaceThing, placer +
                                                         " gave " + t + " to " + otherThing);
                    placer.EffectOnPlaceThing(t);
                    return true;
                    // Continue loop - may be more than 1 PRF_Building here
                }
            }
            // There is no IPRF Building to take this from us
            if (cellIsImpassible)
            {
                Debug.Message(Debug.Flag.PlaceThing, "  cell is impassable.");
                if (forcePlace) goto ForcePlace;
                return false;
            }
            // The cell is not impassible! Try to place:
            if (CanPlaceAt(cell, map, t))
            {
                Debug.Message(Debug.Flag.PlaceThing, "  placing directly.");
                var wasSpawned = t.Spawned;
                if (wasSpawned) t.DeSpawn();
                if (!TryPlaceDirect(t, cell, map))
                {
                    // some of the stack
                    Debug.Message(Debug.Flag.PlaceThing, "  some absorbed, still have " + t.stackCount + " left");
                    // I think this is safe, as it shoudl still have its position?
                    if (wasSpawned && !TryPlaceNear(t, t.Position, map)) GenSpawn.Spawn(t, t.Position, map);
                    placer.EffectOnPlaceThing(t);
                    if (forcePlace) goto ForcePlace;
                    return false;
                }
                placer.EffectOnPlaceThing(t);
                if (placer.ForbidOnPlacing(t)) t.SetForbidden(true, false);
                return true;
            }
            if (!forcePlace) return false;
            ForcePlace:
            Debug.Warning(Debug.Flag.PlaceThing, "  Placement is forced!");
            if (t.Spawned) t.DeSpawn();
            if (!TryPlaceNear(t, cell, map)) return false;
            placer.EffectOnPlaceThing(t);
            if (placer.ForbidOnPlacing(t))
                t.SetForbidden(true, false);
            return true;
        }
        private static bool PlaceThingNextBuilding(this IPRF_Building placer,
            IPRF_Building nextBuilding, Thing t,
            IntVec3 cell, Map map)
        {
            if (nextBuilding.AcceptsThing(t, placer))
            {
                placer.EffectOnPlaceThing(t);
                return true;
            }
            return false;
        }
        private static bool PlaceThingInSlotGroup(this IPRF_Building placer, Thing t,
            SlotGroup slotGroup, IntVec3 cell, Map map)
        {
            // Mass storage consolidates items at its center. Its outer cells are
            // intake slots of the same building, even in single-cell output mode.
            if (placer?.OutputToEntireStockpile == true || slotGroup.parent is Building_MassStorageUnit)
                return PlaceThingAnywhereInSlotGroup(placer, t, slotGroup, cell);
            // Head off a lot of potential calculation:
            // TODO: Deal properly with underground conveyors (need options to allow
            //       player to decide how that works.
            if (placer!.ObeysStorageFilters && !slotGroup.parent.Accepts(t)) return false;
            if (CanPlaceAt(cell, map, t))
            {
                Debug.Message(Debug.Flag.PlaceThing, "Found NoStorageBlockersIn(" + cell + ", map, " + t + ") - Placing");
                var wasSpawned = t.Spawned;
                if (wasSpawned) t.DeSpawn();
                if (!TryPlaceDirect(t, cell, map))
                {
                    // This happens if some was absorbed, but not the whole stack
                    Debug.Message(Debug.Flag.PlaceThing, "  some was absorbed, but still have " + t.stackCount);
                    // as above, should be safe
                    if (wasSpawned && !TryPlaceNear(t, t.Position, map)) GenSpawn.Spawn(t, t.Position, map);
                    placer.EffectOnPlaceThing(t);
                    return false;
                }
                placer.EffectOnPlaceThing(t);
                if (placer.ForbidOnPlacing(t)) t.SetForbidden(true, false);
                return true;
            }
            Debug.Message(Debug.Flag.PlaceThing, "There were StorageBlockersIn(" + cell + ", map, " + t + ") - cannot place");
            return false;
        }
        /// <summary>
        /// Some PRF Buildings are Magic, and can move stuff anywhere into a slotGroup
        ///   (or, you know, they pile stuff up until it falls, or use a machine
        ///    arm to move things, etc)
        /// </summary>
        /// <returns><c>true</c>, if thing was placed somewhere; <c>false</c> otherwise.</returns>
        /// <param name="placer">IPRF Buidling placing.</param>
        /// <param name="t">thing to place.</param>
        /// <param name="slotGroup">SlotGroup.</param>
        /// <param name="cell">optional first cell</param>
        private static bool PlaceThingAnywhereInSlotGroup(this IPRF_Building placer, Thing t,
            SlotGroup slotGroup, IntVec3? cell = null)
        {
            // Should we even be putting anything here?
            if (placer.ObeysStorageFilters && !slotGroup.parent.Accepts(t)) return false;
            var map = placer.Map;
            var sourceMap = t.Spawned ? t.Map : null;
            var sourceCell = t.Position;
            // Go through slotGroup, starting with cell if given
            // TODO: go thru slotgroup in order of increasing distance from cell?
            foreach (var c in (cell != null ? ((new[] { (IntVec3)cell }).Concat(slotGroup.CellsList.Where(x => x != cell)))
                                          : slotGroup.CellsList))
            {
                if (!CanPlaceAt(c, map, t)) continue;
                Debug.Message(Debug.Flag.PlaceThing, "Found NoStorageBlockersIn(" + cell + ", map, " + t + ") - Placing");
                if (t.Spawned) t.DeSpawn();
                if (!TryPlaceDirect(t, c, map))
                {
                    // This happens if some was absorbed, but not the whole stack
                    //  We should continue on, to see if we can place everything
                    Debug.Message(Debug.Flag.PlaceThing, "  some was absorbed, still have " + t.stackCount);
                    continue;
                }
                placer.EffectOnPlaceThing(t);
                if (placer.ForbidOnPlacing(t)) t.SetForbidden(true, false);
                return true;
            }
            // A partial transfer can leave the remainder despawned after all
            // candidate cells have been exhausted. Restore its original source.
            if (sourceMap != null && !t.Spawned && !t.Destroyed &&
                !TryPlaceNear(t, sourceCell, sourceMap))
                GenSpawn.Spawn(t, sourceCell, sourceMap);
            Debug.Message(Debug.Flag.PlaceThing, "There were StorageBlockersIn every cell of "
                       + slotGroup.parent + " - cannot place" + t);
            return false;
        }

        public static bool CanPlaceThingInSlotGroup(Thing t, SlotGroup slotGroup, Map map)
        {
            foreach (var c in slotGroup.CellsList)
            {
                if (CanPlaceAt(c, map, t))
                {
                    return true;
                }
            }
            Debug.Message(Debug.Flag.PlaceThing, "There were StorageBlockersIn every cell of "
                       + slotGroup.parent + " - can not place" + t);
            return false;
        }


        // static constructor to prep dynamic method
        static PlaceThingUtility()
        {
            // Set up CallNoStorageBlockersIn, to allow fast calling:
            // #DeepMagic
            var dm = new DynamicMethod("directly call RimWorld.StoreUtility's NoStorageBlockersIn",
                typeof(bool), new Type[] { typeof(IntVec3), typeof(Map), typeof(Thing) },
                true // skin JIT visibility checks - calling a private method is the entire point!
                );
            var il = dm.GetILGenerator();
            // build our function from IL Because why not?
            //   still faster than reflection!
            il.Emit(OpCodes.Ldarg_0); // put IntVec3 cell on the stack
            il.Emit(OpCodes.Ldarg_1); // Map
            il.Emit(OpCodes.Ldarg_2); // Thing
            //il.Emit(OpCodes.Ldarg_0); // put IntVec3 cell on the stack//uncomment for debug
            //il.Emit(OpCodes.Ldarg_1); // Map for debug
            //il.Emit(OpCodes.Ldarg_2); // Thing for debug
            il.Emit(OpCodes.Call, typeof(StoreUtility).GetMethod("NoStorageBlockersIn",
                BindingFlags.Static | BindingFlags.NonPublic));
            //il.Emit(OpCodes.Call, typeof(PlaceThingUtility).GetMethod("PostCallDebug", BindingFlags.Static | BindingFlags.Public));
            il.Emit(OpCodes.Ret);
            // Now do the magic to make it an actually callable Func<>:
            CallNoStorageBlockersIn = (Func<IntVec3, Map, Thing, bool>)dm.CreateDelegate(
                typeof(Func<,,,>).MakeGenericType(typeof(IntVec3), typeof(Map), typeof(Thing), typeof(bool)));
            // Mayb there's a way to make that faster? But this works ^.^
        }
        /*public static bool PostCallDebug(IntVec3 c, Map map, Thing t, bool res) {
            Log.Message("NSBI: " + t + " at " + c + "; result: " + res);
            return res;
        }*/
        // Call via "    bool result=CallNoStorageBlockersIn(c, map, thing);"
        public static Func<IntVec3, Map, Thing, bool> CallNoStorageBlockersIn;
    }
}
