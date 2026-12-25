using System.Diagnostics;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Storage;

/// <summary>
/// Shows where the contents would lie. The search goes on for a short time in each frame while the card is open.
/// It starts again every second, because the map changes. The old result stays until the new one is complete.
/// </summary>
internal sealed class ClearingPreview
{
    private const double FrameMs = 1;
    private const float Pause = 1f;
    internal static readonly Color Roofed = new(.38f, .85f, .42f), Outdoors = new(1f, .82f, .3f);

    private readonly Map map;
    private readonly StorageClearing storage;
    private readonly CellBoolDrawer drawer;
    private readonly bool[] covered;
    private ClearingCells search, result;
    private int stacks;
    private float nextAt;

    internal ClearingPreview(StorageClearing storage)
    {
        this.storage = storage;
        map = storage.Building.Map;
        covered = new bool[map.cellIndices.NumGridCells];
        drawer = new CellBoolDrawer(i => covered[i], () => Color.white,
            i => map.roofGrid.Roofed(i) ? Roofed : Outdoors, map.Size.x, map.Size.z, .33f);
    }

    internal bool Ready => result != null;
    internal (int Cells, int Radius, int Roofed, int Outdoors, int NoRoom) Summary { get; private set; }

    internal void Update()
    {
        if (search == null)
        {
            if (Time.realtimeSinceStartup < nextAt) return;
            search = new ClearingCells(map, storage.Building.OccupiedRect());
            return;
        }
        int left = storage.Left;
        var watch = Stopwatch.StartNew();
        while (!search.Enough(left) && watch.Elapsed.TotalMilliseconds < FrameMs) search.Advance(20);
        if (!search.Enough(left)) return;
        Show(search, left);
        search = null;
        nextAt = Time.realtimeSinceStartup + Pause;
    }

    private void Show(ClearingCells found, int left)
    {
        var old = result?.Found;
        int count = Mathf.Min(left, found.Found.Count);
        bool same = old != null && count == stacks;
        for (int i = 0; same && i < count; i++) same = old[i] == found.Found[i];
        result = found;
        Summary = found.Summary(left);
        // The mesh is expensive. Build it again only for another area.
        if (same) return;
        System.Array.Clear(covered);
        for (int i = 0; i < count; i++) covered[map.cellIndices.CellToIndex(found.Found[i])] = true;
        stacks = count;
        drawer.SetDirty();
    }

    internal void Draw()
    {
        if (!Ready) return;
        drawer.MarkForDraw();
        drawer.CellBoolDrawerUpdate();
        // Every second piece of the circle.
        var center = result.Center.ToVector3Shifted();
        center.y = AltitudeLayer.MetaOverlays.AltitudeFor();
        float radius = Summary.Radius + .5f;
        int pieces = Mathf.Max(24, Mathf.RoundToInt(radius * 2)) * 2;
        for (int i = 0; i < pieces; i += 2)
            GenDraw.DrawLineBetween(center + Point(i), center + Point(i + 1), SimpleColor.White, .2f);

        Vector3 Point(int i)
        {
            float angle = i * 2 * Mathf.PI / pieces;
            return new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius);
        }
    }
}
