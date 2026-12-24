using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Drones;

// An ordinary load and the airframe share a single draw. The carried node
// still handles equipment, pawns and things that need their own renderer.
public sealed class DroneCargoWorker : PawnRenderNodeWorker_Carried
{
    public override void PostDraw(PawnRenderNode node, PawnDrawParms parms, Mesh mesh, Matrix4x4 matrix)
    {
        if (parms.pawn is Pawn_Drone { Cargo: { Drawn: true } cargo } drone)
        {
            cargo.Drawn = false;
            if (cargo.Item == drone.carryTracker?.CarriedThing) return;
        }
        base.PostDraw(node, parms, mesh, matrix);
    }
}

internal sealed class DroneCargo
{
    private static readonly int ItemTex = Shader.PropertyToID("_ItemTex");
    private static readonly int ItemMask = Shader.PropertyToID("_ItemMask");
    private static readonly int CrateTex = Shader.PropertyToID("_CrateTex");
    private static readonly int CrateSize = Shader.PropertyToID("_CrateSize");
    private static readonly int ItemColor = Shader.PropertyToID("_ItemColor");
    private static readonly int ItemColorTwo = Shader.PropertyToID("_ItemColorTwo");
    private static readonly int Load = Shader.PropertyToID("_Load");
    private static readonly int Handoff = Shader.PropertyToID("_Handoff");
    private static readonly int[] Segments = BuildIds();

    private static int[] BuildIds()
    {
        var ids = new int[SlingHistory.Capacity];
        for (int i = 0; i < ids.Length; i++)
            ids[i] = Shader.PropertyToID("_Leg" + i);
        return ids;
    }

    internal Thing Item { get; private set; }
    internal bool Drawn;
    internal float Height => Mathf.Max(load.y, crateSize.y);
    internal float Rotation { get; private set; }

    internal static bool KeepRotation(ThingDef def) =>
        def.category == ThingCategory.Item && def.randomizeRotationOnSpawn && def.size.x == 1 && def.size.z == 1 &&
        def.stackLimit == 1 && def.thingCategories?.Contains(ThingCategoryDefOf.StoneChunks) == true;

    private readonly SlingHistory history = new();
    private int count;
    private Texture texture, mask;
    private Color tint, secondary;
    private Vector4 load, crateSize;
    private Texture crateFrame;
    private IntVec3 source;
    private int lastTick;

    private void Bind(Thing item, IntVec3 carrier)
    {
        if (item != Item)
        {
            history.Clear();
            lastTick = -1;
            // Adjacent pickups can be over two cells from the smoothed
            // sprite. Validate once against the physical cell instead.
            source = item.Position.IsValid && item.Position.DistanceToSquared(carrier) <= 2
                ? item.Position : IntVec3.Invalid;
        }
        Item = item;
        Drawn = false;
        count = item.stackCount;
        texture = mask = crateFrame = null;
        crateSize = default;
        if (item.def.category != ThingCategory.Item || item is Corpse ||
            item.TryGetComp<CompPushable>() != null) return;

        var graphic = item.Graphic;
        if (graphic == null) return;
        var size = graphic.drawSize;
        if (size.x <= 0 || size.y <= 0) return;
        var rot = item.Rotation;
        Rotation = KeepRotation(item.def) ? rot.AsAngle : 0f;
        if (item is MinifiedThing crate)
        {
            if (crate.InnerThing.def.minifiedManualDraw) return;
            // Keep the packaging at the same scale as the minified map graphic.
            var footprint = crate.InnerThing.def.size.ToVector2();
            footprint *= Mathf.Min(1f, MinifiedThing.MaxMinifiedGraphicSize / Mathf.Max(footprint.x, footprint.y));
            footprint *= MinifiedThing.CrateToGraphicScale;
            crateFrame = ContentFinder<Texture2D>.Get("Things/Item/Minified/CrateFront");
            crateSize = new Vector4(footprint.x, footprint.y, 0f, 0f);
            rot = crate.InnerThing.def.overrideMinifiedRot;
            if (!rot.IsValid) rot = graphic is Graphic_Single ? Rot4.North : Rot4.South;
        }
        var material = graphic.MatAt(rot, item);
        if (material == null || material.mainTexture == null || material.mainTexture == BaseContent.BadTex) return;
        texture = material.mainTexture;
        tint = material.color;
        mask = material.GetMaskTexture();
        if (mask != null) secondary = material.GetColor(ShaderPropertyIDs.ColorTwo);
        float mass = item.GetStatValue(StatDefOf.Mass) * count;
        load = new Vector4(size.x, size.y, mass, mask == null ? 0f : 1f);
    }

    internal void Apply(Pawn_Drone drone, Thing item, int tick, MaterialPropertyBlock block)
    {
        if (item != Item || item.stackCount != count) Bind(item, drone.Position);
        if (texture == null) return;

        if (lastTick != tick)
        {
            history.Observe(tick, drone.Flight.Current, drone.pather?.nextCellCostTotal ?? 0f);
            lastTick = tick;
        }
        // The path can finish a tick before the job releases its item. Keep
        // the storage cell available for that last stationary draw as well.
        var destination = drone.CurJobDef == JobDefOf.HaulToCell ? drone.CurJob.targetB.Cell : IntVec3.Invalid;
        block.SetVector(Handoff, new Vector4(source.x, source.z, destination.x, destination.z));
        for (int i = 0; i < history.Count; i++)
        {
            var segment = history[i];
            block.SetVector(Segments[i], new Vector4(segment.Step.X, segment.Step.Z, segment.Cost, segment.Tick));
        }
        block.SetTexture(ItemTex, texture);
        block.SetColor(ItemColor, tint);
        if (mask != null)
        {
            block.SetTexture(ItemMask, mask);
            block.SetColor(ItemColorTwo, secondary);
        }
        if (crateFrame != null)
        {
            block.SetVector(CrateSize, crateSize);
            block.SetTexture(CrateTex, crateFrame);
        }
        block.SetVector(Load, load);
        Drawn = true;
    }
}
