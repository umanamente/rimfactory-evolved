using System;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using UnityEngine;
using Verse;
using Position = System.Numerics.Vector4;

namespace ProjectRimFactory.Industry.Drills;

public sealed class CompProperties_DrillDisplay : CompProperties
{
    public DrillModel model;
    public ColorInt glowColor;
    public float glowRadius = 6f;

    public CompProperties_DrillDisplay() => compClass = typeof(CompDrillDisplay);
}

public sealed class CompDrillDisplay : ThingComp
{
    private DrillSignal signal;
    private float phase;
    private uint settings;
    private int lightHandle;
    internal int LightHandle => lightHandle;
    internal int LightEnd => signal.Edge + DrillSignal.LampTicks(Model);
    internal int LightEdge => signal.Edge;
    internal uint LightCommand => signal.LampCommand(Model);
    internal Color32[] LastLight;
    internal int Radius => Mathf.CeilToInt(Props.glowRadius);
    internal int FadeIndex = -1;

    private CompProperties_DrillDisplay Props => (CompProperties_DrillDisplay)props;
    internal DrillModel Model => Props.model;

    private static float Sample(uint n)
    {
        unchecked
        {
            n ^= n >> 16;
            n *= 0x7feb352d;
            n ^= n >> 15;
            n *= 0x846ca68b;
            n ^= n >> 16;
            return (n >> 8) * (1f / 16777216f);
        }
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        // Stable across saves without consuming the simulation's RNG.
        uint id = unchecked((uint)parent.thingIDNumber);
        float jitter = Sample(id ^ 0xf6bc19a3);
        float rate = Sample(id ^ 0xce947381);
        float delay;
        if (Model == DrillModel.AugerMkI)
        {
            phase = Sample(id ^ 0x2d8b5e6f);
            rate = .96f + .08f * rate;
            delay = .24f * jitter;
        }
        else
        {
            var pos = parent.Position;
            float pitch = Model == DrillModel.PulseMkI ? 2f : 3f;
            float lane = Mathf.Repeat((pos.x / 3f + pos.z * .382f) / pitch + .035f * jitter, 1f);
            phase = 1f - lane;
            rate = .972f + .056f * rate;
            delay = .05f + (pitch == 2f ? .285f : .205f) * lane;
        }
        settings = BitConverter.HalfToUInt16Bits((Half)rate)
            | ((uint)BitConverter.HalfToUInt16Bits((Half)delay) << 16);
        signal = default;
        Refresh(respawningAfterLoad);
    }

    public override void ReceiveCompSignal(string message)
    {
        if (message is "FlickedOn" or "FlickedOff" or "PowerTurnedOn" or "PowerTurnedOff"
            or "RanOutOfFuel" or "Refueled" or "Breakdown" or "Repaired")
            Refresh();
    }

    internal void Refresh(bool restoring = false)
    {
        if (!parent.Spawned) return;
        bool on = parent.GetComp<CompFlickable>()?.SwitchIsOn != false
            && parent.GetComp<CompPowerTrader>()?.PowerOn != false
            && parent.GetComp<CompRefuelable>()?.HasFuel != false
            && parent.GetComp<CompBreakdownable>()?.BrokenDown != true
            && (parent is not Building_Miner miner || miner.DisplayOrder?.Bill != null);
        int tick = Find.TickManager.TicksGame;
        // A running drill in a loaded, paused game already lights its surroundings.
        int edge = restoring && on ? Math.Max(0, tick - 180) : tick;
        if (!signal.Set(on, edge)) return;
        Map map = parent.Map;
        map.mapDrawer.MapMeshDirty(parent.Position, MapMeshFlagDefOf.Things);
        if (on || lightHandle != 0 || FadeIndex >= 0) DrillLights.Schedule(map.glowGrid, this);
    }

    // Commit the final gameplay value once. Only a disappearing light needs
    // a copy of its footprint, before the game recycles the pool entry.
    internal bool UpdateLight(GlowGrid grid, int tick)
    {
        bool animate = tick < LightEnd;
        if (signal.On)
        {
            if (lightHandle == 0)
                lightHandle = grid.RegisterCustomGlower(parent.Position, Props.glowRadius, Props.glowColor);
        }
        else
        {
            if (lightHandle == 0) return false;
            if (animate) animate = DrillLightMesh.Capture(grid, lightHandle, ref LastLight);
            ClearLight(grid);
        }
        return animate;
    }

    private void ClearLight(GlowGrid grid)
    {
        if (lightHandle != 0) grid.DeregisterCustomGlower(lightHandle);
        lightHandle = 0;
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        DrillLights.Cancel(map, this);
        ClearLight(map.glowGrid);
        LastLight = null;
        base.PostDeSpawn(map, mode);
    }

    internal DrillInstance Instance()
    {
        Vector3 pos = parent.TrueCenter();
        return new DrillInstance(new Position(pos.x, pos.y, pos.z, phase), settings, in signal);
    }

    public override bool DontDrawParent() => true;

    public override void PostPrintOnto(SectionLayer layer)
    {
        var art = DrillArt.For(Model);
        // The raised north edge covers the base of the next building, even
        // across map sections. All shader passes use the same extent.
        Printer_Plane.PrintPlane(layer, parent.TrueCenter() + new Vector3(0, 0, art.Offset),
            art.Size, art.Housing, topVerticesAltitudeBias: .01f);
    }
}
