using System;
using System.Linq;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Wagons;

public sealed partial class Wagon
{
    // Kept apart from the tank. The game drops the contents of a tank as chemfuel when the wagon is taken apart.
    internal float Charge;
    internal float BatteryCapacity => Gain.Battery(Level(Module.Battery));
    internal float Energy => Charge + Tank.Fuel;
    internal bool HasEnergy => Charge > 0 || Tank.HasFuel;
    // The linked storage whose grid gave power at the last check.
    internal Building PowerSource;
    internal readonly WagonGlow Glow = new();
    private IntVec3 wireNearby, wireSeenFrom;
    /// <summary>The nearest conduit of the net that charges the parked wagon. The game itself connects to any conduit in reach.</summary>
    internal IntVec3 WireNearby
    {
        get
        {
            if (!OnWire) return IntVec3.Invalid;
            var net = Socket.PowerNet;
            var grid = Map.powerNetGrid;
            if (wireSeenFrom == Position && wireNearby.InBounds(Map) && grid.TransmittedPowerNetAt(wireNearby) == net) return wireNearby;
            var centre = DrawPos;
            float least = float.MaxValue;
            wireSeenFrom = Position;
            wireNearby = Socket.connectParent?.parent.Position ?? IntVec3.Invalid;
            foreach (var cell in CellRect.CenteredOn(Position, WagonWires.Reach).ClipInsideMap(Map))
            {
                if (grid.TransmittedPowerNetAt(cell) != net) continue;
                float distance = (cell.ToVector3Shifted() - centre).MagnitudeHorizontalSquared();
                if (distance >= least) continue;
                least = distance;
                wireNearby = cell;
            }
            return wireNearby;
        }
    }
    internal CompPowerTrader Socket => GetComp<CompPowerTrader>();
    internal bool OnWire => Spawned && Socket is { PowerOn: true, PowerNet: not null, PowerOutput: < 0 };
    internal bool Charging => OnWire || PowerSource != null;

    internal string BatteryLine(bool charging) =>
        (charging ? "RFE_WagonBatteryCharging" : "RFE_WagonBattery").Translate((Charge / BatteryCapacity).ToStringPercent("F0"));

    // The first level has no battery that would fill again, so it may use all its fuel.
    private bool Affords(float work) => Energy - work >= (Network ? BatteryCapacity * WagonPower.RoadShare : 0);
    /// <summary>Whether deliveries and drones wait because the rest of the energy is for driving.</summary>
    internal bool SavesEnergy => Network && !Affords(WagonPower.Delivery) &&
        (Wireless && (Enabled || CanSend) && Links.Any(Valid) || DroneCapacity > 0 && DronesEnabled);

    // What the ordered trip costs, once its route is known.
    internal float TripCost;
    internal bool TooFar => TripCost > (Network ? BatteryCapacity : 0) + Tank.Props.fuelCapacity;
    /// <summary>Whether the player has sent the wagon somewhere and it leaves as soon as it has enough energy.</summary>
    internal bool WaitsForEnergy => Spawned && Destination.IsValid && !Drive && TripCost > Energy && !TooFar;
    // The charge the trip needs in addition to the fuel. It can be more than the battery holds.
    private float TripCharge => (TripCost - Tank.Fuel) / BatteryCapacity;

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
        Charge = Math.Min(BatteryCapacity, Charge + charge);
        if (fuel > 0) Tank.Refuel(fuel / Tank.Props.FuelMultiplierCurrentDifficulty);
    }

    // Runs once in this many ticks and pays for the ticks that have passed.
    internal const int ChargeInterval = 60;
    internal void ChargeFromGrid()
    {
        if (!Network) return;
        var socket = Socket;
        if (OnWire && Charge < BatteryCapacity)
        {
            bool empty = !HasEnergy;
            Charge = Math.Min(BatteryCapacity, Charge + WagonPower.Gain(-socket.PowerOutput, ChargeInterval));
            if (empty) Fleet.Request();
        }
        float draw = 0;
        if (Ready && Charge < BatteryCapacity && socket is { PowerOn: true, PowerNet: { } net } && !Map.gameConditionManager.ElectricityDisabled(Map))
        {
            float storage = 0;
            foreach (var battery in net.batteryComps) storage += battery.Props.storedEnergyMax;
            float surplus = net.CurrentEnergyGainRate() / CompPower.WattsToWattDaysPerTick - socket.PowerOutput;
            draw = WagonPower.Draw(surplus, net.CurrentStoredEnergy(), storage);
        }
        if (socket.PowerOutput != -draw) socket.PowerOutput = -draw;
    }
}
