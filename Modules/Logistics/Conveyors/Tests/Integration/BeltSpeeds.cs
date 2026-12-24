using HarmonyLib;
using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    // Turntables and wall belts take the speed of the fastest ordinary belt that touches their chain.
    private void BeltSpeeds()
    {
        PrepareMap();
        const string slow = "PRF_Conveyor_Simple_I", fast = "PRF_Conveyor_Simple_II", express = "PRF_Conveyor_Simple_III";
        const string table = "PRF_Conveyor_Splitter_I", wall = "PRF_Conveyor_Wall_I", wallTable = "PRF_Conveyor_Splitter_Wall";
        var speed = AccessTools.PropertyGetter(typeof(Building_BeltConveyor), "Speed");

        var alone = Belt(table, 12, -12);
        Belt(express, -12, -12);
        var junction = (Building_BeltSplitter)Belt(table, -11, -12);
        Belt(slow, -10, -12);
        Belt(slow, -12, -6);
        var chain = new[] { Belt(wall, -11, -6), Belt(wall, -10, -6), Belt(wallTable, -9, -6), Belt(wall, -8, -6) };
        var end = Belt(fast, -7, -6);
        Advance(1);
        Speeds("A turntable without neighbors keeps its own speed", 3, alone);
        Speeds("A turntable follows the faster of two belts", 9, junction);
        Speeds("A chain inside a wall shares the speed of one fast belt", 6, chain);
        end.Destroy();
        Advance(1);
        Speeds("Removing the fast belt slows the whole chain", 3, chain);

        // The stack is on its way when the line becomes faster.
        var cargo = Stack();
        Check(chain[0].AcceptsThing(cargo), "The wall belt takes a stack");
        Advance(16);
        end = Belt(express, -7, -6);
        Advance(1);
        Speeds("A new belt speeds up the chain at once", 9, chain);
        Check(chain[0].Carrying() == cargo && cargo.stackCount == 75, "The moving stack stays in place while the speed changes");
        Advance(8);
        Check(chain[1].Carrying() == cargo, "The stack keeps the progress it made at the old speed");

        // An exit that is closed no longer connects the fast belt.
        Belt(slow, -12, 0);
        var router = (Building_BeltSplitter)Belt(table, -11, 0);
        Belt(express, -10, 0);
        Advance(1);
        Speeds("An open exit counts as a connection", 9, router);
        router.OutputLinks[Rot4.East].Active = false;
        Advance(1);
        Speeds("A closed exit does not count", 3, router);
        router.OutputLinks[Rot4.East].Active = true;
        Advance(1);
        Speeds("Opening the exit restores the speed", 9, router);

        // Constant supply on an express line. Before this rule the turntable held it up.
        var line = Enumerable.Range(0, 9).Select(i => Belt(i == 4 ? table : i == 6 ? wall : express, -12 + i, 6)).ToArray();
        Advance(1);
        int delivered = 0, stuck = 0;
        for (int i = 0; i < 1200; i++)
        {
            if (line[0].Carrying() == null) line[0].AcceptsThing(Stack());
            if (line[^1].Carrying() is { } arrived) { arrived.Destroy(); delivered++; }
            Advance(1);
            if (i > 200) stuck += line.Count(b => b.IsStuck);
        }
        Check(delivered >= 60 && stuck == 0, $"An express line passes a turntable and a wall without a jam: delivered={delivered} stuck={stuck}");

        void Speeds(string what, int hundredths, params Building_BeltConveyor[] belts) =>
            Check(belts.All(b => Math.Abs((float)speed.Invoke(b, null) - hundredths / 100f) < .0001f),
                what + ": " + string.Join(" ", belts.Select(b => speed.Invoke(b, null))));

        Thing Stack()
        {
            var steel = ThingMaker.MakeThing(ThingDefOf.Steel);
            steel.stackCount = steel.def.stackLimit;
            return steel;
        }

        Building_BeltConveyor Belt(string name, int x, int z)
        {
            Place("PowerConduit", At(x, z));
            var belt = (Building_BeltConveyor)ThingMaker.MakeThing(ThingDef.Named(name));
            belt.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(belt, At(x, z), map, Rot4.East);
            belt.GetComp<CompPowerTrader>().PowerOn = true;
            return belt;
        }
    }
}
