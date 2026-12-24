using HarmonyLib;
using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private static Vector3 beltPointer;

    private static bool BeltPointer(ref Vector3 __result)
    {
        __result = beltPointer;
        return false;
    }

    private static bool NothingUnderPointer(ref bool __result)
    {
        __result = false;
        return false;
    }

    // One stroke of the mouse crosses a wall, batteries and another belt.
    private void BeltObstacles()
    {
        const string slow = "PRF_Conveyor_Simple_I", fast = "PRF_Conveyor_Simple_II", wallBelt = "PRF_Conveyor_Wall_I";
        PrepareMap();
        foreach (var project in new[] { "PRF_BeltsI", "PRF_BeltsII" })
            Find.ResearchManager.FinishProject(DefDatabase<ResearchProjectDef>.GetNamed(project), false);
        DebugSettings.godMode = false;
        var harmony = new Harmony("umanamente.rfe.tests.belts");
        var mouse = AccessTools.Method(typeof(UI), nameof(UI.MouseMapPosition));
        var covered = AccessTools.PropertyGetter(typeof(WindowStack), nameof(WindowStack.MouseObscuredNow));
        harmony.Patch(mouse, prefix: new HarmonyMethod(typeof(MachineTests), nameof(BeltPointer)));
        harmony.Patch(covered, prefix: new HarmonyMethod(typeof(MachineTests), nameof(NothingUnderPointer)));
        var before = Event.current;
        try
        {
            foreach (int z in new[] { 0, 5, 10 })
            {
                Place("Wall", At(-9, z));
                // The game does not allow underground belts in natural rock.
                Place(z == 5 ? "Granite" : "Battery", At(-5, z));
                Place(z == 5 ? "Granite" : "Battery", At(-4, z));
            }
            Place("Battery", At(4, 0));
            var crossing = Place(slow, At(0, 0));

            var tool = BuildCopyCommandUtility.FindAllowedDesignator(ThingDef.Named(slow));
            Find.DesignatorManager.Select(tool);
            Drag(0, 9);
            string plan = Plan(0);
            Check(plan == "SSSWSSETTXSETXSETXSSSS", "One stroke plans wall belts and tunnels: " + plan);
            Check(crossing.Spawned && crossing.Rotation == Rot4.North, "The belt that is crossed stays as it was");
            Send(new Event { type = EventType.KeyDown, keyCode = KeyCode.Z, modifiers = EventModifiers.Control });
            Check(Plan(0) == "", "Ctrl+Z removes every part of the stroke");

            Drag(10, -4);
            plan = Plan(10);
            Check(plan == "SSSWSSS", "Stopping under a battery leaves the line up to it: " + plan);
            Drag(5, 0);
            plan = Plan(5);
            Check(plan == "SSSWSSS", "Natural rock ends the line: " + plan);
            var tip = At(-6, 5).GetThingList(map).OfType<Blueprint_Build>().Single();
            Check(tip.Rotation == Rot4.East && tip.def.entityDefToBuild.defName == slow, "The last section is an ordinary belt");

            Drag(0, 9);
            foreach (var blueprint in Enumerable.Range(-12, 22).SelectMany(x => At(x, 0).GetThingList(map)).OfType<Blueprint_Build>().ToArray())
            {
                var (def, cell, facing) = ((ThingDef)blueprint.def.entityDefToBuild, blueprint.Position, blueprint.Rotation);
                blueprint.Destroy();
                Lay(def.defName, cell, facing);
            }
            var cargo = ThingMaker.MakeThing(ThingDefOf.Steel);
            cargo.stackCount = 75;
            var first = At(-12, 0).GetThingList(map).OfType<Building_BeltConveyor>().Single();
            Check(first.AcceptsThing(cargo), "The first belt takes a stack");
            Advance(1500);
            var arrived = At(10, 0).GetThingList(map).Where(t => t.def == ThingDefOf.Steel).Sum(t => t.stackCount);
            Check(arrived == 75, $"The stack passes the whole line: {arrived}");
            Check(((Building_BeltConveyor)crossing).Carrying() == null, "Nothing gets onto the belt that is crossed");

            Place("Wall", At(-11, -5));
            Lay(fast, At(-12, -5), Rot4.East);
            var inWall = Lay(wallBelt, At(-11, -5), Rot4.East);
            var extension = AccessTools.Method(AccessTools.TypeByName("ProjectRimFactory.AutoMachineTool.BeltConstruction"), "Extension");
            var next = (Designator_Build)extension.Invoke(null, [inWall, inWall.def]);
            Check(next?.PlacingDef.defName == fast, "Behind the wall the line continues with the belt that leads into it");
        }
        finally
        {
            Event.current = before;
            Find.DesignatorManager.Deselect();
            harmony.Unpatch(mouse, HarmonyPatchType.Prefix, harmony.Id);
            harmony.Unpatch(covered, HarmonyPatchType.Prefix, harmony.Id);
        }

        void Drag(int z, int to)
        {
            beltPointer = At(-12, z).ToVector3Shifted();
            Send(new Event { type = EventType.MouseDown, button = 0 });
            beltPointer = At(to, z).ToVector3Shifted();
            Send(new Event { type = EventType.MouseDrag, button = 0 });
            Send(new Event { type = EventType.MouseUp, button = 0 });
        }

        void Send(Event ev)
        {
            Event.current = ev;
            AccessTools.Method(typeof(BeltControls), "InputEvent").Invoke(map.GetComponent<BeltControls>(), [ev]);
        }

        string Plan(int z) => string.Concat(Enumerable.Range(-12, 22).SelectMany(x => At(x, z).GetThingList(map))
            .OfType<Blueprint_Build>().Select(b => b.def.entityDefToBuild.defName switch
            {
                slow => 'S', wallBelt => 'W', "PRF_Conveyor_Connector_To_UG" => 'E',
                "PRF_Conveyor_UG_I" => 'T', "PRF_Conveyor_Connector_To_Floor" => 'X', _ => '?'
            }));

        Building_BeltConveyor Lay(string name, IntVec3 cell, Rot4 facing)
        {
            Place("PowerConduit", cell);
            var made = (Building_BeltConveyor)ThingMaker.MakeThing(ThingDef.Named(name));
            made.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(made, cell, map, facing);
            made.GetComp<CompPowerTrader>().PowerOn = true;
            return made;
        }
    }
}
