using System;

namespace ProjectRimFactory.Common;

internal enum PickupMessage { Unknown, InUse, Single, Whole, Count, Some }

internal readonly record struct PickupDescription(PickupMessage Message, int Count = 0)
{
    // A reservation protects a target. It is not a request to haul that quantity.
    internal static PickupDescription Describe(bool named, bool inUse, int stack, int requested, int space)
    {
        if (!named) return new(PickupMessage.Unknown);
        if (inUse) return new(PickupMessage.InUse);
        if (stack == 1) return new(PickupMessage.Single);
        if (requested <= 0 || space <= 0) return new(PickupMessage.Some);
        int count = Math.Min(requested, space);
        return count >= stack ? new(PickupMessage.Whole) : new(PickupMessage.Count, count);
    }
}
