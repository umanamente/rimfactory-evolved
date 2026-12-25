using System;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Wagons;

public sealed partial class Wagon
{
    // Kept apart from the tank. The game drops the contents of a tank as chemfuel when the wagon is taken apart.
    internal float Charge;
    internal float Energy => Charge + Tank.Fuel;
    internal bool HasEnergy => Charge > 0 || Tank.HasFuel;
    // The linked storage whose grid gave power at the last check.
    internal Building PowerSource;
    internal CompPowerTrader Socket => GetComp<CompPowerTrader>();
    internal bool OnWire => Spawned && Socket is { PowerOn: true, PowerNet: not null, PowerOutput: < 0 };
    internal bool Charging => OnWire || PowerSource != null;

    internal string BatteryLine(bool charging) =>
        (charging ? "RFE_WagonBatteryCharging" : "RFE_WagonBattery").Translate((Charge / WagonPower.Capacity).ToStringPercent("F0"));

    // Returns the part that came from the battery.
    internal float Spend(float amount)
    {
        float charge = WagonPower.Spent(amount, Charge);
        Charge -= charge;
        if (amount > charge) Tank.ConsumeFuel(amount - charge);
        return charge;
    }

    internal void GiveBack(float charge, float fuel)
    {
        Charge = Math.Min(WagonPower.Capacity, Charge + charge);
        if (fuel > 0) Tank.Refuel(fuel / Tank.Props.FuelMultiplierCurrentDifficulty);
    }

    // Runs once in this many ticks and pays for the ticks that have passed.
    internal const int ChargeInterval = 60;
    internal void ChargeFromGrid()
    {
        if (!Network) return;
        var socket = Socket;
        if (OnWire && Charge < WagonPower.Capacity)
        {
            bool empty = !HasEnergy;
            Charge = Math.Min(WagonPower.Capacity, Charge + WagonPower.Gain(-socket.PowerOutput, ChargeInterval));
            if (empty) Fleet.Request();
        }
        float draw = 0;
        if (Ready && Charge < WagonPower.Capacity && socket is { PowerOn: true, PowerNet: { } net } && !Map.gameConditionManager.ElectricityDisabled(Map))
        {
            float storage = 0;
            foreach (var battery in net.batteryComps) storage += battery.Props.storedEnergyMax;
            float surplus = net.CurrentEnergyGainRate() / CompPower.WattsToWattDaysPerTick - socket.PowerOutput;
            draw = WagonPower.Draw(surplus, net.CurrentStoredEnergy(), storage);
        }
        if (socket.PowerOutput != -draw) socket.PowerOutput = -draw;
    }
}
