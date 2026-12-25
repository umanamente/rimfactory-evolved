using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Wagons;

// Charges moving wagons. The route already names the wire beside every leg, so this only checks that one cell.
internal sealed class WagonDriveCharging(Map map)
{
    private sealed class Supply(float surplus, float stored, float storage)
    {
        internal float Surplus = surplus, Stored = stored;
        internal readonly float Storage = storage;
    }
    // Wagons on the same net share what it can spare.
    private readonly Dictionary<PowerNet, Supply> supplies = [];

    internal void Run(List<WagonTransit> moving)
    {
        bool outage = map.gameConditionManager.ElectricityDisabled(map);
        foreach (var transit in moving)
        {
            transit.Charging = false;
            if (outage || transit.Vehicle is not { Network: true } wagon || wagon.Faction != Faction.OfPlayer || wagon.Charge >= WagonPower.Capacity) continue;
            var wire = transit.Wire;
            if (!wire.IsValid || map.powerNetGrid.TransmittedPowerNetAt(wire) is not { } net) continue;
            float taken = Take(net);
            if (taken <= 0) continue;
            wagon.Charge = Math.Min(WagonPower.Capacity, wagon.Charge + taken / WagonPower.WattDaysPerUnit);
            transit.Charging = true;
        }
        supplies.Clear();
    }

    private float Take(PowerNet net)
    {
        if (!supplies.TryGetValue(net, out var supply))
        {
            float storage = 0;
            foreach (var battery in net.batteryComps) storage += battery.Props.storedEnergyMax;
            supplies[net] = supply = new(net.CurrentEnergyGainRate() / CompPower.WattsToWattDaysPerTick, net.CurrentStoredEnergy(), storage);
        }
        float watts = WagonPower.Draw(supply.Surplus, supply.Stored, supply.Storage);
        float energy = watts * CompPower.WattsToWattDaysPerTick * Wagon.ChargeInterval;
        supply.Surplus -= watts;
        if (supply.Storage <= 0) return energy;
        // The batteries have already received the surplus of these ticks.
        energy = Math.Min(energy, supply.Stored);
        if (energy <= 0) return 0;
        float share = energy / supply.Stored;
        foreach (var battery in net.batteryComps)
            if (!battery.StunnedByEMP) battery.DrawPower(battery.StoredEnergy * share);
        supply.Stored -= energy;
        return energy;
    }
}
