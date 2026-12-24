using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Common;

// A machine has no pawn or job with which to share a claim. Even a counted
// reservation protects the stack's identity, position and quantity.
internal static class StockReservations
{
    internal static bool Busy(Map map, Thing item) =>
        map.reservationManager.IsReserved(item) || map.physicalInteractionReservationManager.IsReserved(item);

    // An advanced port can deliver for the requesting job. Moving the whole
    // stack would still strand any other claimant. Never teleport an item
    // during physical interaction, even on behalf of the interacting pawn.
    internal static bool CanDeliver(Map map, Thing item, Pawn pawn, Job job)
    {
        if (map.physicalInteractionReservationManager.IsReserved(item)) return false;
        if (pawn == null || job == null) return !map.reservationManager.IsReserved(item);
        foreach (var claim in map.reservationManager.ReservationsReadOnly)
            if (claim.Target.Thing == item && (claim.Claimant != pawn || claim.Job != job))
                return false;
        return true;
    }

    // Only for a single synchronous candidate search. Recheck the live
    // managers before taking anything, especially after a deferred search.
    internal struct Scan(Map map)
    {
        private HashSet<Thing> claimed;
        private int probes;

        internal bool Available(Thing item)
        {
            if (map.physicalInteractionReservationManager.IsReserved(item)) return false;
            if (claimed == null)
            {
                var reservations = map.reservationManager.ReservationsReadOnly;
                // Small searches (in particular a single belt) need no allocation.
                if (reservations.Count < 8 || ++probes < 8)
                    return !map.reservationManager.IsReserved(item);
                claimed = new HashSet<Thing>();
                foreach (var claim in reservations)
                    if (claim.Target.Thing is { } target) claimed.Add(target);
            }
            return !claimed.Contains(item);
        }
    }
}
