using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Centre = System.Numerics.Vector3;
using CacheKey = (Verse.Section Section, UnityEngine.Material Material, bool Underground);

namespace ProjectRimFactory.AutoMachineTool;

// Building changes also invalidate the neighbouring section at a map mesh seam.
// Transport events only touch the affected instance buffers, never the map mesh.
public sealed class SectionLayer_Transit : SectionLayer_Things
{
    private readonly record struct Key(Mesh Mesh, Material Material, bool Underground, bool Cargo);
    private Dictionary<Key, TransitBatch> batches;
    private List<TransitEntry> entries;
    private List<TransitEntry> pending;
    private HashSet<TransitEntry> native;
    private TransitPool<CacheKey, TransitBatch> pool;
    private readonly Centre centre;

    public SectionLayer_Transit(Section section) : base(section)
    {
        var cell = section.CellRect.CenterCell;
        centre = new(cell.x, 0, cell.z);
        relevantChangeTypes = MapMeshFlagDefOf.Buildings | MapMeshFlagDefOf.FogOfWar;
        requireAddToMapMesh = false;
    }

    public override CellRect GetBoundaryRect() => section.CellRect.ExpandedBy(2);

    public override void Regenerate()
    {
        if (entries != null)
        {
            foreach (var entry in entries) entry.Detach();
            entries.Clear();
            pending.Clear();
            native?.Clear();
        }
        base.Regenerate();
    }

    protected override void TakePrintFrom(Thing thing)
    {
        if (thing is not Building_BaseMachine<Thing> machine ||
            !(machine is Building_BeltConveyor belt && TransitDisplay.Handles(belt) ||
              machine is Building_ItemPuller { IsArm: true })) return;
        entries ??= new();
        pending ??= new();
        batches ??= new();
        pool ??= machine.Map.GetComponent<MapTickManager>().TransitBuffers;
        var entry = new TransitEntry(this, machine);
        machine.Transit = entry;
        entries.Add(entry);
        entry.Changed();
    }

    internal void Queue(TransitEntry entry) => pending.Add(entry);

    internal void Native(TransitEntry entry, bool enabled)
    {
        if (enabled) (native ??= new()).Add(entry);
        else native?.Remove(entry);
    }

    internal TransitBatch Batch(Mesh mesh, Material material, bool underground, bool cargo = false)
    {
        var key = new Key(mesh, material, underground, cargo);
        if (!batches.TryGetValue(key, out var batch))
        {
            if (cargo) batch = pool.Rent((section, material, underground), Time.frameCount);
            batches[key] = batch ??= new TransitBatch(cargo);
        }
        return batch;
    }

    public override void DrawLayer()
    {
        if (entries == null || !DebugViewSettings.drawThingsPrinted) return;
        if (entries.Count == 0)
        {
            batches.Clear();
            return;
        }
        TransitDisplay.PublishClock();
        for (int i = 0; i < pending.Count; i++) pending[i].Refresh();
        pending.Clear();
        bool show = OverlayDrawHandler_UGConveyor.ShouldDraw;
        int frame = Time.frameCount;
        foreach (var (key, batch) in batches)
        {
            if (batch.Empty)
            {
                batches.Remove(key);
                if (!key.Cargo) continue;
                batch.Retire();
                pool.Return((section, key.Material, key.Underground), batch, batch.RetainedBytes, frame);
            }
            else if (!key.Underground || show) batch.Draw(key.Mesh, key.Material, centre);
        }
        if (native != null)
            foreach (var entry in native) entry.DrawNative(show);
    }
}
