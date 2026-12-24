using System.Diagnostics;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    // Run in a fresh process for each build. Never mix this workload with the regression map.
    private void TimeBelts()
    {
        var beltDef = ThingDef.Named("PRF_Conveyor_Simple_I");
        var cargo = new List<Thing>();
        for (int z = -19; z <= 19; z += 4)
        for (int x = -19; x <= 19; x++)
        for (int row = 0; row < 2; row++)
        {
            var cell = At(x, z + row);
            var direction = row == 0
                ? (x == 19 ? Rot4.North : Rot4.East)
                : (x == -19 ? Rot4.South : Rot4.West);
            Place("PowerConduit", cell);
            var belt = ThingMaker.MakeThing(beltDef);
            belt.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(belt, cell, map, direction);
            belt.TryGetComp<CompPowerTrader>().PowerOn = true;
            if (x % 3 == 0) cargo.Add(Place("Steel", cell));
        }

        Advance(12000);
        var ticks = Find.TickManager;
        var elapsed = new long[16000];
        var positions = cargo.Select(item => item.PositionHeld).ToArray();
        long allocated = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < elapsed.Length; i++)
        {
            long start = Stopwatch.GetTimestamp();
            ticks.DoSingleTick();
            elapsed[i] = Stopwatch.GetTimestamp() - start;
        }
        allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
        int moved = cargo.Where((item, i) => !item.Destroyed && item.PositionHeld != positions[i]).Count();
        Check(moved > 0 && cargo.All(item => !item.Destroyed), $"Conveyor cargo moved={moved}/{cargo.Count}");
        Array.Sort(elapsed);
        double us = 1_000_000d / Stopwatch.Frequency;
        Report(FormattableString.Invariant(
            $"Ticks={elapsed.Length} mean_us={elapsed.Average() * us:F2} median_us={elapsed[elapsed.Length / 2] * us:F2} p95_us={elapsed[elapsed.Length * 95 / 100] * us:F2} bytes_per_tick={(double)allocated / elapsed.Length:F2}"));
    }
}
