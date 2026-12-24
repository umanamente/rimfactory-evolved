using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using HarmonyLib;
using Unity.Collections;
using UnityEngine;
using Verse;
using Verse.Glow;
using Waylith.Rendering;
using Material = UnityEngine.Material;
using Shader = UnityEngine.Shader;

namespace ProjectRimFactory.Industry.Drills;

// A section reuses its vanilla lighting triangles. Each cell stores a linked
// list of independent transitions, including sources outside the section.
// The one-cell border provides the same samples on both sides of a seam.
internal sealed class DrillLightMesh
{
    private const int Stride = Section.Size + 2;
    private const int FirstRecord = Stride * Stride + 1;
    [StructLayout(LayoutKind.Sequential)]
    private struct Record
    {
        internal uint Next, Color, Edge, Command;
    }

    private static readonly AccessTools.FieldRef<GlowGrid, NativeList<GlowLight>> Lights =
        AccessTools.FieldRefAccess<GlowGrid, NativeList<GlowLight>>("lights");
    private static readonly AccessTools.FieldRef<GlowGrid, object> Pool =
        AccessTools.FieldRefAccess<GlowGrid, object>("glowPool");
    private static readonly AccessTools.FieldRef<object, NativeList<LocalGlowArea>> Areas =
        AccessTools.FieldRefAccess<NativeList<LocalGlowArea>>(AccessTools.Inner(typeof(GlowGrid), "GlowPool"), "pool");
    private static readonly int DataId = Shader.PropertyToID("_DrillLightData");
    internal static Material Material;

    private readonly Dictionary<int, CompDrillDisplay> starting = new();
    private Record[] data = new Record[512];
    private int used;
    private LayerSubMesh original;
    private InstanceDataBuffer buffer;
    private InstancedDrawInfo[] slots;
    private MeshDrawCommand draw;

    internal static bool Capture(GlowGrid grid, int handle, ref Color32[] snapshot)
    {
        var lights = Lights(grid);
        for (int i = 0; i < lights.Length; i++)
        {
            var light = lights[i];
            if (!light.isCustom || light.id != handle) continue;
            var colors = Areas(Pool(grid))[light.localGlowPoolIndex].colors;
            int count = light.diameter * light.diameter;
            if (snapshot == null || snapshot.Length != count) snapshot = new Color32[count];
            for (int j = 0; j < count; j++) snapshot[j] = colors[j];
            return true;
        }
        return false;
    }

    private static uint Pack(Color32 c) => (uint)(c.r | (c.g << 8) | (c.b << 16));

    private void Add(int cell, Color32 color, CompDrillDisplay source)
    {
        uint packed = Pack(color);
        if (packed == 0 || data[cell].Next == uint.MaxValue) return;
        if (source == null)
        {
            // Preserve the native color projection for steady lamps.
            uint old = data[cell].Color;
            int r = (byte)old + color.r, g = (byte)(old >> 8) + color.g, b = (byte)(old >> 16) + color.b;
            int max = Math.Max(255, Math.Max(r, Math.Max(g, b)));
            data[cell].Color = (uint)(r * 255 / max | (g * 255 / max << 8) | (b * 255 / max << 16));
            return;
        }
        if (used == data.Length) Array.Resize(ref data, data.Length * 2);
        data[used] = new Record
        {
            Next = data[cell].Next, Color = packed,
            Edge = (uint)source.LightEdge, Command = source.LightCommand
        };
        data[cell].Next = (uint)used++;
    }

    internal bool Rebuild(Section section, LayerSubMesh sub, HashSet<CompDrillDisplay> active)
    {
        var map = section.map;
        var rect = section.CellRect.ExpandedBy(1);
        var grid = map.glowGrid;
        int x0 = rect.minX, z0 = rect.minZ;
        int Index(int x, int z) => 1 + (z - z0) * Stride + (x - x0);
        used = FirstRecord;
        Array.Clear(data, 0, used);
        data[0].Next = unchecked((uint)x0);
        data[0].Color = unchecked((uint)z0);
        for (int z = rect.minZ; z <= rect.maxZ; z++)
        for (int x = rect.minX; x <= rect.maxX; x++)
        {
            int i = Index(x, z);
            var cell = new IntVec3(x, 0, z);
            if (!cell.InBounds(map) || map.edificeGrid[cell]?.def.blockLight == true)
                data[i].Next = uint.MaxValue;
            else if (map.terrainGrid.TerrainAt(cell).exposesToVacuum)
                data[i].Command = 1;
            else data[i].Edge = Pack(grid.VisualGlowAt(cell));
        }
        starting.Clear();
        foreach (var source in active)
        {
            var pos = source.parent.Position;
            int r = source.Radius;
            if (!rect.ExpandedBy(r).Contains(pos)) continue;
            if (source.LightHandle != 0)
            {
                starting[source.LightHandle] = source;
                continue;
            }
            int width = r * 2 + 1;
            for (int z = Math.Max(rect.minZ, pos.z - r); z <= Math.Min(rect.maxZ, pos.z + r); z++)
            for (int x = Math.Max(rect.minX, pos.x - r); x <= Math.Min(rect.maxX, pos.x + r); x++)
                Add(Index(x, z), source.LastLight[(z - pos.z + r) * width + x - pos.x + r], source);
        }

        // Read the game's flood results only after the lighting job completed.
        // Never retain a native pool pointer across updates.
        var lights = Lights(grid);
        var areas = Areas(Pool(grid));
        for (int i = 0; i < lights.Length; i++)
        {
            var light = lights[i];
            var bounds = light.AffectedRect;
            if (!rect.Overlaps(bounds)) continue;
            var colors = areas[light.localGlowPoolIndex].colors;
            starting.TryGetValue(light.id, out var source);
            for (int z = Math.Max(rect.minZ, bounds.minZ); z <= Math.Min(rect.maxZ, bounds.maxZ); z++)
            for (int x = Math.Max(rect.minX, bounds.minX); x <= Math.Min(rect.maxX, bounds.maxX); x++)
                Add(Index(x, z), colors[(z - bounds.minZ) * light.diameter + x - bounds.minX], light.isCustom ? source : null);
        }
        starting.Clear();
        if (used == FirstRecord) return false;
        Upload(sub, section.CellRect.CenterCell);
        return true;
    }

    private void Upload(LayerSubMesh sub, IntVec3 centre)
    {
        Material ??= new Material(DefDatabase<ShaderTypeDef>.GetNamed("RFE_DrillGroundLight").Shader) { enableInstancing = true };
        Material.color = MatBases.LightOverlay.color;
        buffer ??= new InstanceDataBuffer();
        slots ??= new InstancedDrawInfo[InstanceDataBuffer.SlotCount];
        int slot = buffer.Write(MemoryMarshal.AsBytes(data.AsSpan(0, used)), 16, used);
        if (slots[slot] == null)
        {
            var position = new System.Numerics.Vector3(centre.x, 0, centre.z);
            var binding = new[] { new InstanceStorageBinding(DataId, buffer, slot) };
            slots[slot] = InstancedDrawInfo.Direct(1, binding, position);
        }
        draw = new MeshDrawCommand(sub.mesh.EngineMesh, Material.engineMaterial, default,
            System.Numerics.Matrix4x4.Identity, 0, LayerPassRouter.Resolve(sub.renderLayer),
            slots[slot], layer: sub.renderLayer);
        original = sub;
        sub.disabled = true;
    }

    internal void Draw()
    {
        if (original != null && DebugViewSettings.drawLightingOverlay)
            MeshDrawSubmission.Enqueue(in draw);
    }

    internal void Release()
    {
        if (original == null) return;
        original.disabled = false;
        original = null;
        draw = default;
    }
}

[HarmonyPatch(typeof(SkyManager), nameof(SkyManager.SkyManagerUpdate))]
internal static class DrillLightSkyPatch
{
    private static void Postfix()
    {
        if (DrillLightMesh.Material != null)
            DrillLightMesh.Material.color = MatBases.LightOverlay.color;
    }
}
