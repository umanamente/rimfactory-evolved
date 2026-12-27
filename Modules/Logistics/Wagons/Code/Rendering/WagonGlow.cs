using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Wagons;

// Light that runs along a conduit to the wagon it charges. The shader moves everything by game time.
// The values change only when the wagon takes another wire, or starts or stops charging.
// A parked wagon shows it only when it begins to charge and while it is selected, so that a row of wagons stays calm.
// If the nearest conduit is a little too far, the light still ends where the reach ends, and red dashes show what is missing.
internal sealed class WagonGlow
{
    // Ticks to fade in or out, and to slide from one wire to the next.
    private const int Fade = 30, Slide = 27;
    // How far the light reaches along the conduit, and the room that the glow needs around it.
    private const float Branch = 1.7f, Margin = 2.2f;
    // A wire further away than this lights up at once instead of sliding there.
    private const float LongestSlide = 3;

    // How many cells can be missing, and how often a visible wagon looks for such a conduit, in ticks.
    private const int LongestGap = 6, Search = 15;

    // How long a parked wagon shows that it begins to charge, in ticks. A battery that is almost full begins too often for that.
    private const int Greeting = 180;
    private const float AlmostFull = .9f;

    private int began = -Greeting;
    private bool charged;
    /// <summary>Whether there is any light now.</summary>
    internal bool Shown => on;

    private int searched = -Search;
    private IntVec3 distant = IntVec3.Invalid, searchedFrom;
    /// <summary>Whether the wire is shown as too short.</summary>
    internal bool TooShort { get; private set; }

    private IntVec3 wire = IntVec3.Invalid;
    private Vector2 from;
    private int moved = -Slide, switched = -Fade, drawn = -Fade;
    private bool on;
    private Vector4 branches;
    // Made on the first draw, because a save is loaded on another thread.
    private MaterialPropertyBlock properties;

    /// <summary>The light between a wagon and the conduit that charges it, or the nearest one that is just out of reach.</summary>
    internal void Draw(Wagon owner, Map map, IntVec3 position, Vector3 wagon, IntVec3 source)
    {
        int now = Find.TickManager.TicksGame;
        bool charges = source.IsValid;
        // Nothing slides or fades while the wagon was out of sight.
        bool seen = now >= drawn && now - drawn < Fade;
        drawn = now;
        if (charges && !charged) began = seen && owner.Charge < owner.BatteryCapacity * AlmostFull ? now : now - Greeting;
        charged = charges;
        if (charges && owner.Spawned && now - Mathf.Max(began, owner.LastPark) >= Greeting && !Find.Selector.IsSelected(owner)) source = IntVec3.Invalid;
        if (!charges && owner.LacksWire) source = Distant(owner, map, position, wagon, now);
        // While the light fades out, it stays as it was.
        if (source.IsValid) TooShort = !charges;
        else if (!on) TooShort = false;
        if (source.IsValid != on)
        {
            on = source.IsValid;
            // The player can also select a wagon while the game is paused.
            switched = seen && !Find.TickManager.Paused ? now : now - Fade;
            if (on) wire = IntVec3.Invalid;
        }
        if (on && source != wire) Connect(map, source, now, seen);
        if (!wire.IsValid || !on && now - switched >= Fade) return;
        Vector2 goal = new(wagon.x, wagon.z), contact = Centre(wire), middle = (goal + contact) / 2, line = goal - contact;
        float length = line.magnitude, side = Margin + (now - moved < Slide ? (contact - from).magnitude : 0);
        properties ??= new MaterialPropertyBlock();
        properties.SetVector(Effect.Contact, new Vector4(from.x, from.y, contact.x, contact.y));
        properties.SetVector(Effect.Goal, new Vector4(goal.x, goal.y, on ? 1 : 0, TooShort ? owner.WireReach : 0));
        properties.SetVector(Effect.Times, new Vector4(moved % TransitMotion.Period, moved / TransitMotion.Period,
            switched % TransitMotion.Period, switched / TransitMotion.Period));
        properties.SetVector(Effect.Branches, branches);
        TransitDisplay.PublishClock();
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(new Vector3(middle.x, AltitudeLayer.Conduits.AltitudeFor(2), middle.y),
                Quaternion.AngleAxis(Mathf.Atan2(line.x, line.y) * Mathf.Rad2Deg, Vector3.up), new Vector3(2 * side, 1, length + 2 * side)),
            Effect.Light, 0, null, 0, properties);
    }

    // Null results are remembered too. A conduit in reach that gives no power is not too far away.
    private IntVec3 Distant(Wagon owner, Map map, IntVec3 position, Vector3 wagon, int now)
    {
        if (now >= searched && now - searched < Search && position == searchedFrom) return distant;
        searched = now;
        searchedFrom = position;
        distant = Wagon.NearestWire(map, position, wagon, owner.WireReach + LongestGap);
        if (distant.IsValid && Mathf.Max(Mathf.Abs(distant.x - position.x), Mathf.Abs(distant.z - position.z)) <= owner.WireReach)
            distant = IntVec3.Invalid;
        return distant;
    }

    private void Connect(Map map, IntVec3 source, int now, bool seen)
    {
        var next = Centre(source);
        bool slides = seen && wire.IsValid && (next - Centre(wire)).magnitude <= LongestSlide;
        // A slide that has not ended goes on from where the light is.
        from = slides ? Vector2.Lerp(from, Centre(wire), Mathf.SmoothStep(0, 1, (now - moved) / (float)Slide)) : next;
        moved = slides ? now : now - Slide;
        wire = source;
        branches = new Vector4(Reach(map, IntVec3.East), Reach(map, IntVec3.West), Reach(map, IntVec3.North), Reach(map, IntVec3.South));
    }

    // The light stays on the conduit, so it ends where the conduit turns.
    private float Reach(Map map, IntVec3 direction)
    {
        for (int i = 1; i <= 2; i++)
        {
            var cell = wire + direction * i;
            if (!cell.InBounds(map) || map.powerNetGrid.TransmittedPowerNetAt(cell) == null) return i - 1;
        }
        return Branch;
    }

    private static Vector2 Centre(IntVec3 cell) => new(cell.x + .5f, cell.z + .5f);

    [StaticConstructorOnStartup]
    private static class Effect
    {
        internal static readonly Material Light = new(DefDatabase<ShaderTypeDef>.GetNamed("RFE_WagonCharge").Shader);
        internal static readonly int Contact = Shader.PropertyToID("_ChargeContact"), Goal = Shader.PropertyToID("_ChargeGoal"),
            Times = Shader.PropertyToID("_ChargeTimes"), Branches = Shader.PropertyToID("_ChargeBranches");
    }
}
