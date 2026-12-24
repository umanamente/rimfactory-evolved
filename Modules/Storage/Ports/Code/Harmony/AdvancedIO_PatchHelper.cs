using ProjectRimFactory.Storage;
using System.Collections.Generic;
using System.Linq;
using Verse;
using Verse.AI;
using RimWorld;

namespace ProjectRimFactory.Common.HarmonyPatches
{
    public static class AdvancedIO_PatchHelper
    {

        /// <summary>
        /// Gets all Ports that could be used
        /// They are Powered, connected and the connected DSU is also powered and on the same map
        /// </summary>
        /// <param name="map"></param>
        /// <returns></returns>
        private static IEnumerable<KeyValuePair<IntVec3, Building_AdvancedStorageUnitIOPort>> GetAdvancedIOPorts(Map map)
        {
            var ports = PatchStorageUtil.GetPRFMapComponent(map).
                GetAdvancedIOLocations.Where(l =>
                    (l.Value.ReachableStorage?.Powered ?? false) && l.Value.CanGetNewItem);
            return ports;
        }

        public static List<KeyValuePair<float, Building_AdvancedStorageUnitIOPort>> GetOrderedAdvancedIOPorts(Map map,
            IntVec3 pawnPos, IntVec3 targetPos)
        {
            var dictIOPorts = GetAdvancedIOPorts(map);

            var ports = new List<KeyValuePair<float, Building_AdvancedStorageUnitIOPort>>();
            foreach (var pair in dictIOPorts)
            {
                var distance = CalculatePath(pawnPos, pair.Key, targetPos);
                ports.Add(new KeyValuePair<float, Building_AdvancedStorageUnitIOPort>(distance, pair.Value));
            }

            return ports.OrderBy(i => i.Key).ToList();
        }

        /// <summary>
        /// Whether the pawn may take items from the port and can walk to it
        /// </summary>
        internal static bool CanUse(Building_AdvancedStorageUnitIOPort port, Pawn pawn, IntVec3 start,
            TraverseParms traverse)
        {
            return port.Spawned && port.Map == pawn.Map && port.Faction == pawn.Faction && !port.IsBurning() &&
                   !port.IsForbidden(pawn) && !port.Position.IsForbidden(pawn) &&
                   CanWalkTo(pawn.Map, port.Position, start, traverse);
        }

        /// <summary>
        /// Whether there is a physical path. The optional remote access applies to items, never to cells.
        /// </summary>
        internal static bool CanWalkTo(Map map, IntVec3 cell, IntVec3 start, TraverseParms traverse)
        {
            return map.reachability.CanReach(start, cell, PathEndMode.Touch, traverse);
        }

        /// <summary>
        /// Returns the port of a storage unit closest to start among those the pawn can use
        /// </summary>
        internal static KeyValuePair<float, Building_AdvancedStorageUnitIOPort> GetClosestPort(
            Building_MassStorageUnit store, Pawn pawn, IntVec3 start, TraverseParms traverse)
        {
            return ClosestCandidate.Find(GetAdvancedIOPorts(pawn.Map), port => port.Key.DistanceTo(start),
                port => port.Value.BoundStorageUnit == store && CanUse(port.Value, pawn, start, traverse),
                port => port.Value, float.PositiveInfinity);
        }

        /// <summary>
        /// Returns the Closest Port that can transport a specific thing and that the pawn can use
        /// While being closer than a defined maxDistance
        /// </summary>
        /// <param name="pawn"></param>
        /// <param name="targetPos"></param>
        /// <param name="thing"></param>
        /// <param name="maxDistance"></param>
        /// <returns></returns>
        public static KeyValuePair<float, Building_AdvancedStorageUnitIOPort> GetClosestPort(Pawn pawn,
            IntVec3 targetPos, Thing thing, float maxDistance)
        {
            return ClosestCandidate.Find(GetAdvancedIOPorts(pawn.Map),
                port => CalculatePath(pawn.Position, port.Key, targetPos),
                port => CanMoveItem(port.Value, thing) &&
                        CanUse(port.Value, pawn, pawn.Position, TraverseParms.For(pawn)), port => port.Value, maxDistance);
        }


        /// <summary>
        /// Checks if a Port can Move a specific Item
        /// </summary>
        /// <param name="port"></param>
        /// <param name="thing"></param>
        /// <returns></returns>
        public static bool CanMoveItem(Building_AdvancedStorageUnitIOPort port, Thing thing)
        {
            return port.ReachableStorage?.StoredItems?.Contains(thing) ?? false;
        }

        /// <summary>
        /// Checks if a Port can Move a specific Item
        /// </summary>
        /// <param name="port"></param>
        /// <param name="thingPos"></param>
        /// <returns></returns>
        public static bool CanMoveItem(Building_AdvancedStorageUnitIOPort port, IntVec3 thingPos)
        {
            return port.ReachableStorage?.HoldsPos(thingPos) ?? false;
        }


        /// <summary>
        /// Calculates the Full Path Cost
        /// But it can't see walls / Terrain
        /// This is cheap
        /// 1 Call ~ 0.2us
        /// </summary>
        /// <param name="pawnPos"></param>
        /// <param name="thingPos"></param>
        /// <param name="targetPos"></param>
        /// <returns></returns>
        public static float CalculatePath(IntVec3 pawnPos, IntVec3 thingPos, IntVec3 targetPos)
        {
            return pawnPos.DistanceTo(thingPos) + thingPos.DistanceTo(targetPos);
        }
    }
}
