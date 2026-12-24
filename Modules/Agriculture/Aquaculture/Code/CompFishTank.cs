using System;
using System.Collections.Generic;
using ProjectRimFactory.Common;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using UnityEngine;
using Verse;
using Waylith.Rendering.Compute;
using BitOperations = System.Numerics.BitOperations;

namespace ProjectRimFactory.Industry.Aquaculture;

public sealed class CompProperties_FishTank : CompProperties
{
    public bool saltwater;

    public CompProperties_FishTank() => compClass = typeof(CompFishTank);
}

// State is cosmetic and local to the map. No fish, particles or animation
// clocks are ticked, saved, or copied back from the device.
public sealed class CompFishTank : ThingComp
{
    private TankBatch batch;
    private int row;
    internal Building_ProgrammableAssembler Machine => (Building_ProgrammableAssembler)parent;
    internal bool Saltwater => ((CompProperties_FishTank)props).saltwater;
    internal Building_ProgrammableAssembler.BillReport LastOrder;

    public override void ReceiveCompSignal(string signal)
    {
        if (signal is CompPowerTrader.PowerTurnedOnSignal or CompPowerTrader.PowerTurnedOffSignal)
            batch?.Invalidate();
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        batch = parent.Map.GetComponent<FishTankRenderer>().Acquire();
        row = batch.Add(this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        batch?.Remove(row);
        batch = null;
        LastOrder = null;
        base.PostDeSpawn(map, mode);
    }

    public override void DrawAt(Vector3 drawLoc, bool flip = false)
    {
        if (batch == null || !parent.Spawned) return;
        batch.Draw(row, drawLoc);
    }
}

public sealed class FishTankRenderer(Map map) : MapComponent(map), IDisposable
{
    private readonly List<TankBatch> batches = [];

    internal TankBatch Acquire()
    {
        foreach (var batch in batches)
            if (!batch.Full) return batch;
        var created = new TankBatch();
        batches.Add(created);
        return created;
    }

    public void Dispose()
    {
        foreach (var batch in batches) batch.Release();
        batches.Clear();
    }
}

// A draw submits a single work list for up to 32 visible tanks. Each work
// group owns a row of the same image, including the previous frame's state.
[StaticConstructorOnStartup]
internal sealed class TankBatch
{
    private const int Capacity = 32;
    private struct Inputs
    {
        public int Tick;
        public uint Visible, Reset, Saltwater, Powered, Working, Begin;
    }

    private static readonly int State = Shader.PropertyToID("_TankData");
    private static readonly int Index = Shader.PropertyToID("_TankRow");
    private static readonly Material[] Materials = new Material[2];
    private static readonly AnimationKernel<Inputs> Kernel = new("RFE_Aquaculture.comp.glsl");

    static TankBatch()
    {
        // Fish farms exist only when a compatible fishing mod or expansion is active.
        if (DefDatabase<ThingDef>.GetNamedSilentFail("PRF_T1_Aquaculture") != null ||
            DefDatabase<ThingDef>.GetNamedSilentFail("PRF_T2_Aquaculture") != null)
            Kernel.Preload();
    }

    private static bool unavailable;
    private readonly CompFishTank[] tanks = new CompFishTank[Capacity];
    private readonly MaterialPropertyBlock data = new();
    private RenderTexture image;
    private uint occupied, reset, saltwater, submitted;
    private int lastTick = -1;
    internal bool Full => occupied == uint.MaxValue;

    // Power switches can change on the same game tick, including on pause.
    internal void Invalidate() => lastTick = -1;

    internal int Add(CompFishTank tank)
    {
        int slot = BitOperations.TrailingZeroCount(~occupied);
        uint bit = 1u << slot;
        tanks[slot] = tank;
        occupied |= bit;
        reset |= bit;
        if (tank.Saltwater) saltwater |= bit;
        lastTick = -1;
        return slot;
    }

    internal void Remove(int row)
    {
        tanks[row] = null;
        occupied &= ~(1u << row);
        saltwater &= occupied;
        if (occupied == 0) Release();
    }

    private static Material Surface(CompFishTank tank)
    {
        int type = tank.Saltwater ? 1 : 0;
        if (Materials[type] != null) return Materials[type];
        var material = new Material(DefDatabase<ShaderTypeDef>.GetNamed("RFE_Aquaculture").Shader)
        {
            mainTexture = ContentFinder<Texture2D>.Get(tank.parent.def.graphicData.texPath)
        };
        material.SetTexture("_Fish", ContentFinder<Texture2D>.Get("Industry/AquaFish"));
        return Materials[type] = material;
    }

    private void Submit(int row)
    {
        int now = Find.TickManager.TicksGame;
        if (now == lastTick && (submitted & (1u << row)) != 0) return;
        if (image == null)
        {
            image = new RenderTexture(32, Capacity, 0, RenderTextureFormat.ARGBFloat)
            {
                enableRandomWrite = true, filterMode = FilterMode.Point
            };
            if (!image.Create() || image.GpuTexture == null)
                throw new InvalidOperationException("Could not allocate the fish tank state image.");
            data.SetTexture(State, image);
            reset = occupied;
        }

        var view = Find.CameraDriver.CurrentViewRect.ExpandedBy(3);
        Inputs input = new() { Tick = now, Reset = reset, Saltwater = saltwater };
        for (uint bits = occupied; bits != 0; bits &= bits - 1)
        {
            int i = BitOperations.TrailingZeroCount(bits);
            var tank = tanks[i];
            var machine = tank.Machine;
            if (i != row && (!view.Contains(machine.Position) || machine.Position.Fogged(machine.Map))) continue;
            uint bit = 1u << i;
            input.Visible |= bit;
            if (machine.DisplayPowered && !machine.IsBrokenDown()) input.Powered |= bit;
            var order = machine.DisplayOrder;
            if (order != null)
            {
                input.Working |= bit;
                if (order != tank.LastOrder) input.Begin |= bit;
            }
            tank.LastOrder = order;
        }
        // The calling row is always visible. Keep row indices stable across holes
        // and skip the entire unused tail of the 32-row image.
        int groups = BitOperations.Log2(input.Visible) + 1;
        var dispatch = ComputeDispatch.Rent(Kernel.Value, groups, 1);
        dispatch.SetStorageImage(0, image.GpuTexture);
        dispatch.SetPushConstants(in input);
        ComputeDispatchQueue.Enqueue(dispatch, this);
        reset &= ~input.Visible;
        submitted = input.Visible;
        lastTick = now;
    }

    internal void Draw(int row, Vector3 position)
    {
        if (unavailable) return;
        try
        {
            Submit(row);
            var tank = tanks[row];
            data.SetVector(Index, new Vector4(row, tank.Saltwater ? 1 : 0, 0, 0));
            position.y += .025f;
            var size = tank.parent.def.graphicData.drawSize;
            var matrix = Matrix4x4.TRS(position, Quaternion.identity, new Vector3(size.x, 1f, size.y));
            Graphics.DrawMesh(MeshPool.plane10, matrix, Surface(tank), 0, null, 0, data);
        }
        catch (Exception ex)
        {
            unavailable = true;
            Release();
            Log.Warning($"[RimFactory Evolved] Fish tank animation unavailable. Using static artwork. {ex}");
        }
    }

    internal void Release()
    {
        if (image == null) return;
        ComputeDispatchQueue.CancelPending(this);
        data.Clear();
        image.Release();
        image = null;
        lastTick = -1;
    }
}
