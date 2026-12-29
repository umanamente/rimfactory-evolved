using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using UnityEngine;
using Verse;
using Waylith.Rendering;
using Centre = System.Numerics.Vector3;
using Matrix = System.Numerics.Matrix4x4;
using Material = UnityEngine.Material;
using Shader = UnityEngine.Shader;

namespace ProjectRimFactory.Industry.Drills;

// Printed housings remain in the vanilla map mesh. The extra layer only
// submits instanced tool, debris and light passes for occupied sections.
public sealed class SectionLayer_Drills : SectionLayer_Things
{
    private Batch[] batches;
    internal DrillLightMesh Lighting;

    public SectionLayer_Drills(Section section) : base(section)
    {
        relevantChangeTypes = MapMeshFlagDefOf.Things;
        requireAddToMapMesh = true;
    }

    public override CellRect GetBoundaryRect() => section.CellRect;

    protected override void TakePrintFrom(Thing thing)
    {
        if (thing is not (Building_DeepQuarry or Building_Miner)) return;
        var display = thing.TryGetComp<CompDrillDisplay>();
        // A pack can leave the drill as a still picture.
        if (display == null || Skins.SkinLayers.Of(thing.def)?.Hides("animation") == true) return;
        batches ??= new Batch[(int)DrillModel.Plasma + 1];
        var batch = batches[(int)display.Model] ??= new Batch(DrillArt.For(display.Model));
        batch.Instances.Add(display.Instance());
    }

    public override void Regenerate()
    {
        if (batches != null)
            foreach (var batch in batches) batch?.Instances.Clear();
        base.Regenerate();
        if (batches == null) return;
        bool occupied = false;
        for (int i = 0; i < batches.Length; i++)
        {
            if (batches[i] is not { Instances.Count: > 0 } batch)
            {
                batches[i] = null;
                continue;
            }
            occupied = true;
            batch.Update(section.CellRect.CenterCell);
        }
        if (!occupied) batches = null;
    }

    public override void DrawLayer()
    {
        Lighting?.Draw();
        if (batches == null || !DebugViewSettings.drawThingsPrinted) return;
        foreach (var batch in batches) batch?.Draw();
    }

    private sealed class Batch(DrillArt art)
    {
        private static readonly int DataId = Shader.PropertyToID("_DrillData");
        internal readonly List<DrillInstance> Instances = new();
        private InstanceDataBuffer buffer;
        private (InstancedDrawInfo tool, InstancedDrawInfo particles, InstancedDrawInfo glow)[] slots;
        private MeshDrawCommand tool, particles, glow;

        internal void Update(IntVec3 cell)
        {
            int count = Instances.Count;
            var bytes = MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(Instances));
            // A record consists of three vec4s. The engine counts vec4 elements.
            if (buffer != null && bytes.SequenceEqual(buffer.GetBytes(buffer.CurrentGeneration))) return;
            if (buffer == null || buffer.Count != 3 * count)
            {
                buffer = new InstanceDataBuffer();
                var centre = new Centre(cell.x, Instances[0].Position.Y, cell.z);
                slots = new (InstancedDrawInfo, InstancedDrawInfo, InstancedDrawInfo)[InstanceDataBuffer.SlotCount];
                // Prime the in-flight slots once. Switches reuse their bindings.
                for (int i = 0; i < slots.Length; i++)
                {
                    int slot = buffer.Write(bytes, 16, 3 * count);
                    var binding = new[] { new InstanceStorageBinding(DataId, buffer, slot) };
                    slots[slot] = (InstancedDrawInfo.Direct(count, binding, centre),
                        InstancedDrawInfo.Direct(count * art.ChipCount, binding, centre),
                        InstancedDrawInfo.Direct(count * art.LightCount, binding, centre));
                }
            }
            else
            {
                buffer.Write(bytes, 16, 3 * count);
            }
            var current = slots[buffer.CurrentGeneration];
            tool = Command(art.Geometry, art.Tool, current.tool);
            particles = Command(DrillArt.Particle, art.Chips, current.particles);
            glow = Command(DrillArt.Particle, art.Lights, current.glow);
        }

        private static MeshDrawCommand Command(Mesh mesh, Material material, InstancedDrawInfo instances) =>
            new(mesh.EngineMesh, material.engineMaterial, default, Matrix.Identity, 0, LayerPassRouter.Resolve(0), instances);

        internal void Draw()
        {
            MeshDrawSubmission.Enqueue(in tool);
            MeshDrawSubmission.Enqueue(in particles);
            MeshDrawSubmission.Enqueue(in glow);
        }
    }
}
