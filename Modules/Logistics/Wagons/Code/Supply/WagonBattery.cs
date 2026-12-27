using System;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Wagons;

public sealed partial class Wagon
{
    // Kept apart from the tank. The game drops the contents of a tank as chemfuel when the wagon is taken apart.
    internal float Charge;
    internal float BatteryCapacity => Gain.Battery(Level(Module.Battery));
    internal int WireReach => Gain.WireReach(Level(Module.Battery));
    internal float Energy => Charge + Tank.Fuel;
    internal bool HasEnergy => Charge > 0 || Tank.HasFuel;
    // The linked storage whose grid gave power at the last check.
    internal Building PowerSource;
    internal readonly WagonGlow Glow = new();
    // A conduit that charges the parked wagon from further away than the game connects devices.
    internal IntVec3 FarWire = IntVec3.Invalid;
    private IntVec3 wireNearby = IntVec3.Invalid, wireSeenFrom;
    /// <summary>The nearest conduit of the net that charges the parked wagon. The game itself connects to any conduit in reach.</summary>
    internal IntVec3 WireNearby
    {
        get
        {
            if (!OnWire) return Spawned ? FarWire : IntVec3.Invalid;
            var net = Socket.PowerNet;
            var grid = Map.powerNetGrid;
            if (wireSeenFrom == Position && wireNearby.InBounds(Map) && grid.TransmittedPowerNetAt(wireNearby) == net) return wireNearby;
            wireSeenFrom = Position;
            wireNearby = NearestWire(net);
            if (!wireNearby.IsValid) wireNearby = Socket.connectParent?.parent.Position ?? IntVec3.Invalid;
            return wireNearby;
        }
    }

    /// <summary>The nearest conduit in reach of the battery, of one net or of any.</summary>
    internal IntVec3 NearestWire(PowerNet net = null) => NearestWire(Map, Position, DrawPos, WireReach, net);

    internal static IntVec3 NearestWire(Map map, IntVec3 position, Vector3 centre, int reach, PowerNet net = null)
    {
        var grid = map.powerNetGrid;
        var best = IntVec3.Invalid;
        float least = float.MaxValue;
        foreach (var cell in CellRect.CenteredOn(position, reach).ClipInsideMap(map))
        {
            if (grid.TransmittedPowerNetAt(cell) is not { } found || net != null && found != net) continue;
            float distance = (cell.ToVector3Shifted() - centre).MagnitudeHorizontalSquared();
            if (distance >= least || cell.GetTransmitter(map)?.def.building is { allowWireConnection: false }) continue;
            least = distance;
            best = cell;
        }
        return best;
    }

    // The player sees a wire that is too short only while the wagon could use it.
    internal bool LacksWire => Network && Faction == Faction.OfPlayer && PowerSource == null && Charge < BatteryCapacity - .01f;

    // The game connects the wagon by itself within the reach of the first battery.
    internal bool NeedsFarWire => Socket.connectParent == null && Level(Module.Battery) > 0;
    internal CompPowerTrader Socket => GetComp<CompPowerTrader>();
    internal bool OnWire => Spawned && Socket is { PowerOn: true, PowerNet: not null, PowerOutput: < 0 };
    internal bool ByWire => OnWire || Spawned && FarWire.IsValid;
    internal bool Charging => ByWire || PowerSource != null;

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
