using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    // A turntable sends a stack only to an exit that keeps a place for it.
    private void TurntablePlaces()
    {
        const string belt = "PRF_Conveyor_Simple_II", table = "PRF_Conveyor_Splitter_I";

        // The upper exit joins a line with its own traffic. The lower one is free.
        PrepareMap();
        var main = Line(-12, 0, 0);
        var feed = Line(-12, -7, -1);
        var router = (Building_BeltSplitter)Lay(table, -6, -1);
        var lower = Line(-5, 0, -1);
        // Its stacks come at an uneven pace, so the gaps meet the turntable at every phase.
        var shared = Watch(3000, router, [main, feed], [main, lower], () => true, 47);
        Check(shared.Changed == 0, $"A stack on its way keeps its exit: changed={shared.Changed}");
        Check(shared.Up > 10 && shared.Down > 10, $"Both exits are used: up={shared.Up} down={shared.Down}");
        Check(shared.Lost == 0, $"Every stack arrives or is still on a belt: lost={shared.Lost}");

        // Without the lower exit both lines have to share one belt.
        router.OutputLinks[Rot4.East].Active = false;
        var merge = Watch(3000, router, [main, feed], [main, lower], () => true);
        Check(merge.Changed == 0 && merge.Down == 0, $"A single exit is kept: changed={merge.Changed} down={merge.Down}");
        Check(merge.Up > 20 && merge.Delivered - merge.Up > 20,
            $"Two lines take turns at the junction: turntable={merge.Up} line={merge.Delivered - merge.Up}");

        // Nothing leaves the upper line. Stacks must not set out for it and come back.
        router.OutputLinks[Rot4.East].Active = true;
        Watch(1200, router, [main, feed], [main, lower], () => false);
        var jam = Watch(2000, router, [main, feed], [main, lower], () => false);
        Check(jam.Changed == 0 && jam.Up == 0 && jam.Failed == 0 && jam.Down > 20,
            $"A jammed exit is left alone: up={jam.Up} down={jam.Down} failed={jam.Failed}");

        (int Up, int Down, int Changed, int Failed, int Lost, int Delivered) Watch(int ticks, Building_BeltSplitter unit,
            Building_BeltConveyor[][] sources, Building_BeltConveyor[][] ends, Func<bool> upperOpen, int mainPeriod = 1)
        {
            int up = 0, down = 0, changed = 0, failed = 0, delivered = 0, lost = 0;
            Thing before = null;
            var exit = Rot4.Invalid;
            bool moving = false;
            var alive = new HashSet<Thing>();
            for (int i = 0; i < ticks; i++)
            {
                foreach (var source in sources)
                    if (source[0].Carrying() == null && (source != sources[0] || i % mainPeriod == 0))
                    {
                        var stack = ThingMaker.MakeThing(ThingDefOf.Steel);
                        stack.stackCount = stack.def.stackLimit;
                        if (source[0].AcceptsThing(stack)) alive.Add(stack);
                    }
                for (int e = 0; e < ends.Length; e++)
                    if ((e > 0 || upperOpen()) && ends[e][^1].Carrying() is { } arrived)
                    {
                        alive.Remove(arrived);
                        arrived.Destroy();
                        delivered++;
                    }
                Advance(1);
                var held = unit.Carrying();
                if (before != null && held != before)
                {
                    if (before.Position == unit.Position + IntVec3.North) up++;
                    else if (before.Position == unit.Position + IntVec3.East) down++;
                    if (moving && before.Position != unit.Position + exit.FacingCell) changed++;
                }
                else if (held != null && moving)
                {
                    if (unit.IsStuck) failed++;
                    else if (unit.OutputCell() != unit.Position + exit.FacingCell) changed++;
                }
                before = held;
                moving = held != null && !unit.IsStuck;
                exit = moving ? Rot4.FromIntVec3(unit.OutputCell() - unit.Position) : Rot4.Invalid;
            }
            foreach (var stack in alive)
                if (stack.Destroyed || stack.stackCount != stack.def.stackLimit || stack.ParentHolder is not Building_BeltConveyor) lost++;
            return (up, down, changed, failed, lost, delivered);
        }

        Building_BeltConveyor[] Line(int from, int to, int z) =>
            Enumerable.Range(from, to - from + 1).Select(x => Lay(belt, x, z)).ToArray();

        Building_BeltConveyor Lay(string name, int x, int z)
        {
            Place("PowerConduit", At(x, z));
            var made = (Building_BeltConveyor)ThingMaker.MakeThing(ThingDef.Named(name));
            made.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(made, At(x, z), map, Rot4.East);
            made.GetComp<CompPowerTrader>().PowerOn = true;
            return made;
        }
    }
}
