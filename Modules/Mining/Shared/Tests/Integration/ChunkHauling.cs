using System.Collections;
using System.Reflection;
using ProjectRimFactory.Common;
using ProjectRimFactory.Industry;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private void ChunkHauling()
    {
        var auger = (Building_DeepQuarry)Place("PRF_DeepQuarry_mkI", At(-14, 10));
        var pulse = (Building_DeepQuarry)Place("PRF_DeepQuarry_mkII", At(-4, 10));
        var plasma = (Building_Miner)Place("PRF_BillTypeMiner_I", At(6, 10));
        var generate = typeof(Building_DeepQuarry).GetMethod("GenerateChunk", BindingFlags.NonPublic | BindingFlags.Instance);
        var area = CellRect.CenteredOn(map.Center, 22);
        List<Thing> Items() => area.SelectMany(c => c.GetThingList(map))
            .Where(t => t.def.category == ThingCategory.Item).Distinct().ToList();
        bool Marked(Thing t) => map.designationManager.DesignationOn(t, DesignationDefOf.Haul) != null;
        void Clear() { foreach (var item in Items()) item.Destroy(); }
        Thing Chunk() => ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("ChunkGranite"));
        // Use the button itself, so that a missing component or text fails here.
        Command_Toggle Button(Building drill) => drill.GetGizmos().OfType<Command_Toggle>()
            .Single(c => c.defaultLabel == "RFE_DrillHaulChunks".Translate());
        // Products are random. Count only chunks, and check that ore is never marked.
        (int Chunks, int Marks, int OreMarks) Drill(Building_DeepQuarry drill)
        {
            int chunks = 0, marks = 0, ore = 0;
            for (int i = 0; i < 400 && chunks < 5; i++)
            {
                generate.Invoke(drill, null);
                foreach (var item in Items())
                {
                    if (item.def.designateHaulable) { chunks++; if (Marked(item)) marks++; }
                    else if (Marked(item)) ore++;
                }
                Clear();
            }
            return (chunks, marks, ore);
        }

        Clear();
        var off = Drill(auger);
        Check(off is { Chunks: >= 5, Marks: 0, OreMarks: 0 }, $"Auger off {off}");
        Button(auger).toggleAction();
        var on = Drill(auger);
        Check(on.Chunks >= 5 && on.Marks == on.Chunks && on.OreMarks == 0, $"Auger on {on}");

        // Copy the setting between different drills.
        const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var snapshotType = typeof(Building_Miner).Assembly.GetType("ProjectRimFactory.Common.MachineSettings.MachineSettingsSnapshot", true);
        var snapshot = snapshotType.GetConstructors(any).Single().Invoke([auger]);
        foreach (var part in (IEnumerable)snapshotType.GetField("Parts", any).GetValue(snapshot))
        {
            var supports = (Func<Building, bool>)part.GetType().GetProperty("Supports", any).GetValue(part);
            var apply = (Func<Building, bool>)part.GetType().GetProperty("Apply", any).GetValue(part);
            foreach (var target in new Building[] { pulse, plasma })
                if (supports(target)) apply(target);
        }
        Check(Button(pulse).isActive(), "Copied to the pulse drill");
        Check(Button(plasma).isActive(), "Copied to the plasma drill");
        var pulsed = Drill(pulse);
        Check(pulsed.Chunks >= 5 && pulsed.Marks == pulsed.Chunks && pulsed.OreMarks == 0, $"Pulse on {pulsed}");

        var cell = plasma.OutputCell();
        var chunk = Chunk();
        plasma.PRFTryPlaceThing(chunk, cell, map);
        Check(chunk.Spawned && Marked(chunk), "Plasma drill chunk marked");
        Check(map.listerHaulables.ThingsPotentiallyNeedingHauling().Contains(chunk), "Colonists can haul the chunk");
        Clear();

        plasma.ForbidOnPlacingDefault = true;
        chunk = Chunk();
        plasma.PRFTryPlaceThing(chunk, cell, map);
        Check(!chunk.IsForbidden(Faction.OfPlayer) && Marked(chunk), "Chunk marked although other output is forbidden");
        plasma.ForbidOnPlacingDefault = false;
        Clear();

        var zone = new Zone_Stockpile(StorageSettingsPreset.DumpingStockpile, map.zoneManager);
        map.zoneManager.RegisterZone(zone);
        zone.AddCell(cell);
        chunk = Chunk();
        plasma.PRFTryPlaceThing(chunk, cell, map);
        Check(chunk.IsInValidStorage() && !Marked(chunk), "Stored chunk left alone");
        zone.Delete(false);
        Clear();

        // A product that found no room is placed later by the map.
        chunk = Chunk();
        typeof(PRFMapComponent).GetMethod("KeepProduct", any)
            .Invoke(map.GetComponent<PRFMapComponent>(), [auger, chunk, At(-14, 4)]);
        Check(!chunk.Spawned, "Delayed chunk waits");
        auger.GetComp<CompFlickable>().SwitchIsOn = false;
        pulse.GetComp<CompFlickable>().SwitchIsOn = false;
        Advance(120);
        Check(chunk.Spawned && Marked(chunk), "Delayed chunk marked");

        var packed = auger.MakeMinified();
        GenSpawn.Spawn(packed.InnerThing, At(-14, 10), map, Rot4.North);
        Check(Button(auger).isActive(), "Kept after reinstalling");
        Clear();
        auger.Destroy();
        pulse.Destroy();
        plasma.Destroy();
    }
}
