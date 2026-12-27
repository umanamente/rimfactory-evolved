using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Wagons;

// Charges moving wagons, wagons with a far conduit, and wagons that take power from the grid of a linked storage.
// The route already names the wire beside every leg, so a trip only checks that one cell.
internal sealed class WagonDriveCharging(Map map)
{
    private sealed class Supply(float surplus, float stored, float storage)
    {
        internal float Surplus = surplus, Stored = stored;
        internal readonly float Storage = storage;
    }
    // Wagons on the same net share what it can spare.
    private readonly Dictionary<PowerNet, Supply> supplies = [];

    internal void Run(List<WagonTransit> moving, List<Wagon> parked)
    {
        bool outage = map.gameConditionManager.ElectricityDisabled(map);
        foreach (var transit in moving)
        {
            transit.Charging = false;
            if (transit.Vehicle is not { Network: true } wagon || wagon.Faction != Faction.OfPlayer) continue;
            wagon.PowerSource = null;
            wagon.FarWire = IntVec3.Invalid;
            if (outage || wagon.Charge >= wagon.BatteryCapacity) continue;
            var wire = transit.Wire;
            float left = WagonPower.Watts;
            if (wire.IsValid && map.powerNetGrid.TransmittedPowerNetAt(wire) is { } net)
            {
                left -= Charge(wagon, net, left);
                transit.Charging = left < WagonPower.Watts;
            }
            ChargeFromLinks(wagon, left);
        }
        foreach (var wagon in parked)
        {
            wagon.PowerSource = null;
            wagon.FarWire = IntVec3.Invalid;
            if (outage || !wagon.Network || !wagon.Ready || wagon.Charge >= wagon.BatteryCapacity) continue;
            bool empty = !wagon.HasEnergy;
            float left = WagonPower.Watts + Math.Min(0, wagon.Socket.PowerOutput);
            if (wagon.NeedsFarWire && wagon.NearestWire() is { IsValid: true } wire && Charge(wagon, map.powerNetGrid.TransmittedPowerNetAt(wire), left) is > 0 and var taken)
            {
                wagon.FarWire = wire;
                left -= taken;
            }
            ChargeFromLinks(wagon, left);
            if (empty && (wagon.FarWire.IsValid || wagon.PowerSource != null)) wagon.Fleet.Request();
        }
        supplies.Clear();
    }

    // The conduit comes first. The links give what is missing to full power, from top to bottom.
    private void ChargeFromLinks(Wagon wagon, float left)
    {
        if (wagon.Level(Module.PowerLink) == 0) return;
        foreach (var link in wagon.Links)
        {
            if (left <= 0) return;
            if (!link.Power || !wagon.Reachable(link) || link.Store.GetComp<CompPowerTrader>()?.PowerNet is not { } net) continue;
            float watts = Charge(wagon, net, left);
            if (watts <= 0) continue;
            wagon.PowerSource ??= link.Store;
            left -= watts;
        }
    }

    // What a net can give this wagon, without what the wagon takes from it now.
    internal static float Offer(PowerNet net, Wagon wagon)
    {
        float surplus = net.CurrentEnergyGainRate() / CompPower.WattsToWattDaysPerTick;
        if (wagon.Spawned && wagon.Socket is { PowerOn: true } socket && socket.PowerNet == net) surplus -= socket.PowerOutput;
        return WagonPower.Draw(surplus, net.CurrentStoredEnergy(), Storage(net));
    }

    private static float Storage(PowerNet net)
    {
        float storage = 0;
        foreach (var battery in net.batteryComps) storage += battery.Props.storedEnergyMax;
        return storage;
    }

    private float Charge(Wagon wagon, PowerNet net, float limit)
    {
        float taken = Take(net, limit);
        wagon.Charge = Math.Min(wagon.BatteryCapacity, wagon.Charge + taken / WagonPower.WattDaysPerUnit);
        return taken / (CompPower.WattsToWattDaysPerTick * Wagon.ChargeInterval);
    }

    private float Take(PowerNet net, float limit)
    {
        if (!supplies.TryGetValue(net, out var supply))
        {
            supplies[net] = supply = new(net.CurrentEnergyGainRate() / CompPower.WattsToWattDaysPerTick, net.CurrentStoredEnergy(), Storage(net));
        }
        float watts = Math.Min(limit, WagonPower.Draw(supply.Surplus, supply.Stored, supply.Storage));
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
