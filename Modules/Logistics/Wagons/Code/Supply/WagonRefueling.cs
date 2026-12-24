using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Wagons;

public sealed partial class Wagon
{
    internal void RefuelFromNetwork(int now)
    {
        if (!Network || !Wireless || !Ready || Level(Module.NetworkRefuel) == 0 ||
            now < LastPark + Setup * 2 / 3) return;

        var tank = Tank;
        if (!tank.allowAutoRefuel || !tank.ShouldAutoRefuelNowIgnoringFuelPct || tank.IsFull) return;

        // Fuel is delivered directly to the tank. Whole units respect the vanilla
        // difficulty multiplier without wasting a unit on a fractional deficit.
        int needed = Mathf.FloorToInt((tank.TargetFuelLevel - tank.Fuel) / tank.Props.FuelMultiplierCurrentDifficulty);
        if (needed <= 0) return;

        bool hadFuel = tank.HasFuel;
        int delivered = 0;
        foreach (var link in Links)
        {
            if (!link.Receives || !Valid(link)) continue;
            List<Thing> stacks = null;
            long available = -Math.Max(0, link.Reserve);
            foreach (var item in SourceItems(link, ThingDefOf.Chemfuel))
            {
                if (item.IsForbidden(Faction) || !tank.Props.fuelFilter.Allows(item))
                    continue;
                (stacks ??= []).Add(item);
                available += item.stackCount;
                if (available >= needed) break;
            }
            if (stacks == null || available <= 0) continue;
            foreach (var stack in stacks)
            {
                if (available <= 0 || needed == 0) break;
                int count = (int)Math.Min(available, Math.Min(needed, stack.stackCount));
                var part = stack.SplitOff(count);
                if (part == stack) link.Depot.HandleMoveItem(part);
                part.Destroy();
                delivered += count;
                needed -= count;
                available -= count;
            }
            if (needed == 0) break;
        }
        if (delivered == 0) return;
        tank.Refuel(delivered);
        if (!hadFuel && tank.HasFuel) Fleet.Request();
    }
}
