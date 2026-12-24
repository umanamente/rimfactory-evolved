using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.SAL3.Things.Assemblers;

public sealed class CompProperties_FurnaceDisplay : CompProperties
{
    public CompProperties_FurnaceDisplay() => compClass = typeof(CompFurnaceDisplay);
}

public sealed class CompFurnaceDisplay : ThingComp
{
    private readonly FurnaceCycle cycle = new();
    private CompRefuelable fuel;
    private CompPowerTrader power;
    private FurnaceKind kind;
    private int feedTick = -1;
    internal bool Running => cycle.Running;

    internal void Begin(RecipeDef recipe)
    {
        int now = Find.TickManager.TicksGame;
        cycle.Begin(now);
        feedTick = recipe.defName is "ExtractMetalFromSlag" or "PRF_MetalFromSlagBulk" ? now : -1;
    }
    internal void Resume() => cycle.Begin(Find.TickManager.TicksGame);
    internal void Idle() => cycle.Idle(Find.TickManager.TicksGame);
    internal void PowerOff()
    {
        // Motorized fans coast to a stop while residual heat fades.
        if (power != null) Idle();
        else cycle.Reset();
        feedTick = -1;
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        fuel = parent.GetComp<CompRefuelable>();
        power = parent.GetComp<CompPowerTrader>();
        kind = power == null ? FurnaceKind.Blast : fuel == null ? FurnaceKind.Induction : FurnaceKind.Industrial;
    }

    public override void PostExposeData()
    {
        // A save can land between completion and the next ingredient search.
        Scribe_Values.Look(ref cycle.Started, "rfeFurnaceStart", -1);
        Scribe_Values.Look(ref cycle.Stopped, "rfeFurnaceStop", -1);
        Scribe_Values.Look(ref feedTick, "rfeFurnaceFeed", -1);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        cycle.Reset();
        feedTick = -1;
        base.PostDeSpawn(map, mode);
    }

    public override void DrawAt(Vector3 drawLoc, bool flip = false)
    {
        if (!parent.Spawned) return;
        var machine = (Building_ProgrammableAssembler)parent;
        int now = Find.TickManager.TicksGame;
        bool enabled = machine.DisplayPowered;
        int logs = fuel == null ? 0 : FurnaceCycle.Logs(fuel.FuelPercentOfMax);
        var frame = enabled || power != null ? cycle.Clock(now) : default;
        if (kind == FurnaceKind.Induction && !enabled && frame.Firing == 0) return;
        float feed = feedTick >= 0 && enabled && machine.DisplayOrder != null ? (now - feedTick) / 60f : -1f;
        FurnaceGraphics.Draw(drawLoc, parent.def.graphicData.drawSize, frame, logs, feed, parent.thingIDNumber,
            kind, kind == FurnaceKind.Induction ? enabled : power?.PowerOn == true);
    }
}

[StaticConstructorOnStartup]
internal static class FurnaceGraphics
{
    private static readonly Material Parts = new(DefDatabase<ShaderTypeDef>.GetNamed("RFE_Furnace").Shader)
    {
        mainTexture = ContentFinder<Texture2D>.Get("Industry/Furnace/Parts")
    };
    private static readonly MaterialPropertyBlock Block = new();
    private static readonly int Motion = Shader.PropertyToID("_Motion");
    private static readonly int Stock = Shader.PropertyToID("_Stock");

    internal static void Draw(Vector3 position, Vector2 size, FurnaceCycle.Frame frame, int logs, float feed,
        int id, FurnaceKind kind, bool powered)
    {
        Block.SetVector(Motion, new Vector4(frame.Seconds, frame.Firing, frame.Cooling, 0));
        // The sign encodes mains power for the two motorized models.
        Block.SetVector(Stock, new Vector4(logs, feed, powered ? (int)kind : -(int)kind, frame.Duration));
        var matrix = Matrix4x4.TRS(position + Vector3.up * .065f, Quaternion.identity, new Vector3(size.x, 1, size.y));
        Graphics.DrawMesh(MeshPool.plane10, matrix, Parts, 0, null, 0, Block);

        if (kind != FurnaceKind.Induction && frame.Seconds > 0 && frame.Seconds < frame.Duration + 2.64f)
        {
            bool industrial = kind == FurnaceKind.Industrial;
            // Steam uses a square mesh. The blast furnace has a 400-square floor
            // inside a tall texture, the industrial one has 7 units of padding.
            float unit = 1254f / (industrial ? 414f : 400f);
            float x = industrial ? 225 : 239;
            float y = industrial ? 66 : 59;
            CookerGraphics.DrawPlume(position, new Vector3(size.x, 1, size.x),
                new Vector4(x - 14, y, x + 14, y) * unit,
                industrial ? new Vector4(175 * unit, 53 * unit, 40 * unit, .73f)
                           : new Vector4(198 * unit, 60 * unit, 48 * unit, .82f),
                new Vector4(2.64f, 1f / (industrial ? 1.57f : 2.6f), -.3f, id % 997),
                frame.Seconds, frame.Duration, true);
        }
    }
}
