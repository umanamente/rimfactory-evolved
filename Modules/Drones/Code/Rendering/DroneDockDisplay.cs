using System;
using System.Collections.Generic;
using ProjectRimFactory.Common;
using UnityEngine;
using Verse;
using Waylith.Rendering.Compute;

namespace ProjectRimFactory.Drones;

// Miniature dock indices are also used by RFE_MiniDock.frag.glsl.
internal enum DroneDockKind { None = -1, Cultivator, Workshop, Fishing, Atomic, Column }

// A render resource only. The simulation never reads this image or waits for a landing.
[StaticConstructorOnStartup]
internal sealed class DroneDockDisplay(Map map, ThingDef model, DroneDockKind kind)
{
    private const int Capacity = 5;

    internal static DroneDockKind KindFor(string name) => name switch
    {
        "PRF_DroneCultivator_I" or "PRF_DroneCultivator_II" or "PRF_DroneCultivator_II_sun"
            or "PRF_DroneCultivator_III" => DroneDockKind.Cultivator,
        "PRF_MiniHelper" => DroneDockKind.Workshop,
        "PRF_MiniHelperFishing" => DroneDockKind.Fishing,
        "PRF_MiniHelperAtomic" => DroneDockKind.Atomic,
        "PRF_MiniDroneColumn" => DroneDockKind.Column,
        _ => DroneDockKind.None
    };

    private static readonly int Approach = Shader.PropertyToID("_Approach");
    private static readonly int Dock = Shader.PropertyToID("_Dock");
    private static readonly int Module = Shader.PropertyToID("_Module");
    private static readonly int Status = Shader.PropertyToID("_Status");
    private static readonly int Tint = Shader.PropertyToID("_Tint");
    private static readonly AnimationKernel<Vector4> Kernel = new("RFE_Dock.comp.glsl");
    static DroneDockDisplay() => Kernel.Preload();
    private static readonly Dictionary<ThingDef, Material> Materials = [];
    private Material material;
    private bool unavailable;
    private (bool Power, bool Sleeping, int Active, Color Color)? lastStatus;
    private RenderTexture image;
    internal bool Ready => !unavailable && image != null;
    private readonly PRFMapComponent owner = map.GetComponent<PRFMapComponent>();
    private readonly MaterialPropertyBlock properties = new();

    // Suppress redundant uploads. These are the last draw inputs, not a CPU-side queue.
    private (int Docked, int Active, int Newest) uploaded = (-1, 0, 0);
    private readonly Pawn_Drone[] flightSources = new Pawn_Drone[Capacity];

    private static Material MaterialFor(ThingDef def, DroneDockKind style)
    {
        if (Materials.TryGetValue(def, out var cached)) return cached;

        // The lamp adds a strip below the same lid, plus padding on both sides.
        // Work in the original artwork units even for higher resolution replacements.
        bool lamp = def.defName == "PRF_DroneCultivator_II_sun";
        float canvas = lamp ? 350f : 300f;
        var graphic = def.graphicData;
        bool mini = style != DroneDockKind.Cultivator;
        var result = new Material(DefDatabase<ShaderTypeDef>.GetNamed(mini ? "RFE_MiniDock" : "RFE_Dock").Shader)
        {
            mainTexture = ContentFinder<Texture2D>.Get(graphic.texPath)
        };
        result.SetTexture(Module, ContentFinder<Texture2D>.Get("Common/DroneModule"));
        if (mini)
        {
            canvas = style == DroneDockKind.Column ? 256f : 300f;
            result.SetVector("_Panel", new Vector4(canvas / (300f * graphic.drawSize.x), canvas,
                -300f * graphic.drawOffset.z, (int)style));
            if (style == DroneDockKind.Column)
                result.SetTexture("_MaskTex", ContentFinder<Texture2D>.Get(graphic.texPath + "_m"));
        }
        else
            result.SetVector("_Panel", new Vector4(canvas / (300f * graphic.drawSize.x), 1f / canvas,
                lamp ? -25f : 0f, def.GetModExtension<DefModExtension_DroneStation>().maxNumDrones));
        Materials.Add(def, result);
        return result;
    }

    private HatchApproach approach;

    internal void SignalApproach(int tick, float stepCostLeft)
    {
        if (approach.Signal(tick, stepCostLeft))
            properties.SetVector(Approach, new Vector4(approach.FirstTick / 60f, approach.CloseTick / 60f, 0f, 0f));
    }

    private Vector4 Capture(int docked, List<Pawn_Drone> active, int newest)
    {
        // Refuelling also raises the module count. Only confirmed returns
        // should animate, all starting at the same time in this frame.
        int arrivals = 0;
        for (int i = 0; i < Capacity; i++)
        {
            if (flightSources[i] is { Spawned: false, Flight.Returned: true }) arrivals++;
            flightSources[i] = i < active.Count ? active[i] : null;
        }
        return new Vector4(Find.TickManager.TicksGame / 60f, docked,
            uploaded.Docked < 0 ? -1 : arrivals, newest);
    }

    internal bool Draw(Building_DroneStation station, int docked, List<Pawn_Drone> active, bool powered, bool sleeping)
    {
        if (unavailable) return false;
        Vector3 position = station.DrawPos;
        try
        {
            if (image == null)
            {
                material = MaterialFor(model, kind);
                image = new RenderTexture(Capacity + 1, 1, 0, RenderTextureFormat.ARGBFloat)
                {
                    enableRandomWrite = true, filterMode = FilterMode.Point
                };
                if (!image.Create() || image.GpuTexture == null)
                    throw new InvalidOperationException("Could not create the drone dock image.");
                properties.SetTexture(Dock, image);
                owner.Disposing += Release;
            }

            if (kind != DroneDockKind.Cultivator)
            {
                var color = kind == DroneDockKind.Column ? station.DrawColor : Color.white;
                var status = (powered, sleeping, active.Count, color);
                if (status != lastStatus)
                {
                    properties.SetVector(Status, new Vector4(powered ? 1 : 0, sleeping ? 1 : 0, active.Count, 0));
                    properties.SetVector(Tint, new Vector4(color.r, color.g, color.b, 1));
                    lastStatus = status;
                }
            }
            int newest = active.Count == 0 ? 0 : active[^1].thingIDNumber;
            var snapshot = (docked, active.Count, newest);
            if (snapshot != uploaded)
            {
                var data = Capture(docked, active, newest);
                var update = ComputeDispatch.Rent(Kernel.Value, 1, 1);
                update.SetStorageImage(0, image.GpuTexture);
                update.SetPushConstants(in data);
                ComputeDispatchQueue.Enqueue(update, this);
                uploaded = snapshot;
            }

            // The hatch stays behind the top of a building in front. The column's own top is one of those.
            position.y = TallTop.Altitude + (kind == DroneDockKind.Column ? .01f : -.01f);
            var transform = Matrix4x4.TRS(position, Quaternion.identity, new Vector3(4f, 1f, 4f));
            Graphics.DrawMesh(MeshPool.plane10, transform, material, 0, null, 0, properties);
            return true;
        }
        catch (Exception ex)
        {
            unavailable = true;
            Release();
            Log.Warning($"[RimFactory Evolved] Dock display unavailable for {model.defName}. Using the static graphic. {ex}");
            return false;
        }
    }

    internal void Release()
    {
        if (image == null) return;
        owner.Disposing -= Release;
        ComputeDispatchQueue.CancelPending(this);
        properties.Clear();
        lastStatus = null;
        approach = default;
        image.Release();
        image = null;
        Array.Clear(flightSources);
        uploaded = (-1, 0, 0);
    }
}
