using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using Verse;
using Waylith.Rendering;
using Centre = System.Numerics.Vector3;
using Matrix = System.Numerics.Matrix4x4;
using Material = UnityEngine.Material;
using Shader = UnityEngine.Shader;

namespace ProjectRimFactory.AutoMachineTool;

// Mirrors TransitInstance in RFE_Transit.glsl. All distances are in cells.
[StructLayout(LayoutKind.Sequential)]
internal struct TransitInstance
{
    public Vector4 Origin, Path, Next, Motion, Glide, Shape, Tint;
    public const int Words = 7;
}

// One immutable draw between changes. Keep the buffers independent so a
// transfer does not upload the belt geometry or unrelated item materials.
internal sealed class TransitBatch(bool cargo)
{
    private static readonly int Data = Shader.PropertyToID("_Transit");
    private readonly InstanceDataBuffer buffer = new();
    private readonly InstanceStorageBinding[][] bindings = new InstanceStorageBinding[InstanceDataBuffer.SlotCount][];
    private readonly InstancedDrawInfo[] draws = new InstancedDrawInfo[InstanceDataBuffer.SlotCount];
    private readonly List<TransitInstance> records = new(cargo ? TransitCapacity.Minimum : 0);
    private readonly List<Slot> owners = new(cargo ? TransitCapacity.Minimum : 0);
    private readonly int[] reserved = cargo ? new int[InstanceDataBuffer.SlotCount] : null;
    private int capacity, ringCapacity;
    private MeshDrawCommand command;
    private bool changed;

    internal sealed class Slot
    {
        private TransitBatch batch;
        private int index;
        private object spriteKey;

        // A part slot stays on the same section and level until detach. A change
        // of sprite (e.g. a splitter output) must still resolve the new batch.
        internal void SetPart(SectionLayer_Transit layer, string name, bool below, in TransitInstance record)
        {
            if (ReferenceEquals(spriteKey, name) && batch != null)
            {
                Update(record);
                return;
            }
            Set(layer.Batch(MeshPool.plane10, TransitDisplay.Part(name), below), record);
            spriteKey = name;
        }

        internal void SetCargo(SectionLayer_Transit layer, UnityEngine.Texture texture, bool below,
            in TransitInstance record)
        {
            if (ReferenceEquals(spriteKey, texture) && batch != null)
            {
                Update(record);
                return;
            }
            Set(layer.Batch(MeshPool.plane10, TransitDisplay.Sprite(texture), below, cargo: true), record);
            spriteKey = texture;
        }

        private void Update(in TransitInstance record)
        {
            ref var old = ref CollectionsMarshal.AsSpan(batch.records)[index];
            // Compare the actual shader bytes. Even a small change of rate matters over a long trip.
            if (!batch.changed && MemoryMarshal.AsBytes(new ReadOnlySpan<TransitInstance>(in old))
                    .SequenceEqual(MemoryMarshal.AsBytes(new ReadOnlySpan<TransitInstance>(in record)))) return;
            old = record;
            batch.changed = true;
        }

        internal void Set(TransitBatch next, in TransitInstance record)
        {
            if (batch == next)
            {
                Update(record);
                return;
            }
            Remove();
            batch = next;
            index = next.records.Count;
            next.owners.Add(this);
            next.records.Add(record);
            next.changed = true;
        }

        internal void Remove()
        {
            if (batch == null) return;
            int last = batch.records.Count - 1;
            if (index != last)
            {
                batch.records[index] = batch.records[last];
                batch.owners[index] = batch.owners[last];
                batch.owners[index].index = index;
            }
            batch.records.RemoveAt(last);
            batch.owners.RemoveAt(last);
            batch.changed = true;
            batch = null;
            spriteKey = null;
        }
    }

    internal bool Empty => records.Count == 0;

    // Account for retained arrays, bindings, draw descriptors and list storage.
    // The fixed allowance includes the full ring even for a partly used batch.
    internal int RetainedBytes => 4096 + (ringCapacity + records.Capacity) * (TransitInstance.Words * 16)
        + owners.Capacity * IntPtr.Size;

    internal void Retire() => command = default;

    private int Write(int count)
    {
        if (reserved != null)
        {
            if (count > capacity)
            {
                capacity = TransitCapacity.ForCount(count);
                records.EnsureCapacity(capacity);
                owners.EnsureCapacity(capacity);
            }
            int next = (buffer.CurrentGeneration + 1) % InstanceDataBuffer.SlotCount;
            int old = reserved[next];
            if (old < capacity)
            {
                // Reserve on this generation's normal turn. Never advance over
                // a buffer the renderer could still be reading. Only a growing
                // generation uploads padding, and the draw uses the live count.
                int size = Math.Max(capacity, old * 2);
                ringCapacity += size - old;
                reserved[next] = size;
                if (capacity > count)
                {
                    CollectionsMarshal.SetCount(records, capacity);
                    CollectionsMarshal.AsSpan(records)[count..].Clear();
                    try { return Upload(); }
                    finally { CollectionsMarshal.SetCount(records, count); }
                }
            }
        }
        return Upload();
    }

    private int Upload() => buffer.Write(MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(records)),
        16, records.Count * TransitInstance.Words);

    internal void Draw(Mesh mesh, Material material, Centre centre)
    {
        if (Empty) return;
        if (changed)
        {
            int count = records.Count;
            int slot = Write(count);
            var binding = bindings[slot] ??= [new InstanceStorageBinding(Data, buffer, slot)];
            var instances = draws[slot];
            if (instances == null)
                instances = draws[slot] = InstancedDrawInfo.Direct(count, binding, centre);
            else
                instances.ReconfigureDirect(count, binding, centre);
            command = new MeshDrawCommand(mesh.EngineMesh, material.engineMaterial, default,
                Matrix.Identity, 0, LayerPassRouter.Resolve(0), instances);
            changed = false;
        }
        MeshDrawSubmission.Enqueue(in command);
    }
}
