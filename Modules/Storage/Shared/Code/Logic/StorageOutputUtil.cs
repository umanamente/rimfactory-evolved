using ProjectRimFactory.Common;
using Verse;

namespace ProjectRimFactory.Storage
{
    /// <summary>
    /// Helper Class for Storage Buildings to handle manually dropping Things
    /// </summary>
    public class StorageOutputUtil(Building building)
    {
        //Select outputCell via CompOutputAdjustable or set it to 2 below current pos
        //Note: While 2 below the current post could be outside them map we probably don't need to handle this as that would be outside the build zone
        
        private readonly CompOutputAdjustable compOutputAdjustable = building.GetComp<CompOutputAdjustable>();
        private IntVec3 OutputCell => compOutputAdjustable?.CurrentCell ?? building.Position + new IntVec3(0, 0, -2);
        private readonly Map map = building.Map;

        /// <summary>
        /// Used to Prevent TryPlaceThing(..., Near) form selecting a cells belonging to ILinkableStorageParent
        /// 
        /// Note: There might be other cases to consider such as belts
        /// </summary>
        /// <param name="position"></param>
        /// <returns></returns>
        private bool ValidatePos(IntVec3 position)
        {
            return !position.GetThingList(map).Any(e => e is ILinkableStorageParent);
        }

        public bool OutputItem(Thing item)
        {
            return TryEject(item, OutputCell, map, ValidatePos);
        }

        internal static bool TryEject(Thing item, IntVec3 destination, Map map, System.Predicate<IntVec3> valid)
        {
            if (item.Destroyed || item.MapHeld != map || item.ParentHolder is Pawn_CarryTracker ||
                StockReservations.Busy(map, item)) return false;
            var owner = item.holdingOwner;
            var cell = item.Position;
            var cargo = item.SplitOff(item.stackCount);
            try
            {
                return PlaceThingUtility.TryPlaceNear(cargo, destination, map, valid);
            }
            finally
            {
                // Restore only the unplaced remainder. A full transfer can
                // destroy the donor, spawn it or give it to another holder.
                if (!cargo.Destroyed && !cargo.Spawned && cargo.holdingOwner == null && owner?.TryAdd(cargo, false) != true)
                    GenSpawn.Spawn(cargo, cell, map);
            }
        }

    }
}
