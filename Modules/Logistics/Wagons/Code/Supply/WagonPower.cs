using System;

namespace ProjectRimFactory.Wagons;

// The battery of a courier or caravan. Its charge and the fuel in the tank use the same unit.
internal static class WagonPower
{
    internal const float Capacity = 20, Watts = 2000, WattDaysPerUnit = 50;
    private const float TicksPerDay = 60000;
    // Below this share of the batteries in the colony, a wagon takes only what the colony has to spare.
    internal const float ColonyShare = .2f;

    internal static float Draw(float surplus, float stored, float storage) =>
        stored > storage * ColonyShare ? Watts : Math.Clamp(surplus, 0, Watts);
    internal static float Gain(float watts, int ticks) => watts * ticks / TicksPerDay / WattDaysPerUnit;

    // The battery pays first. What comes back goes to the tank first, because the trip would have used it last.
    internal static float Spent(float amount, float charge) => Math.Min(amount, charge);
    internal static float Returned(float amount, float paid, float paidCharge) => amount - Math.Clamp(paid - paidCharge, 0, amount);
}
