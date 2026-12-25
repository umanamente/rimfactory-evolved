using System;
using System.Collections.Generic;
using ProjectRimFactory.Common;
using ProjectRimFactory.Storage;
using RimWorld;
using UnityEngine;
using Verse;
using static ProjectRimFactory.AutoMachineTool.TransitDisplay;

namespace ProjectRimFactory.AutoMachineTool;

/// <summary>The stack on a belt as the player sees it.</summary>
internal struct CargoView
{
    internal Thing Item;
    // The arrival tick tells a stack that comes round again from one that stayed.
    internal int Arrival, Start, Goal;
    internal CargoMotion Motion;
    // Where the stack comes from, and the angle at which the disc of a turntable starts.
    internal int Heading, Disc;
}

internal sealed class TransitEntry
{
    // Mode values are shared with RFE_TransitSprite.vert.glsl.
    private enum Mode { Fixed, Ride, Table, Disc, Held, Slide, Crosshead, Entrance, Exit, Shoulder, Forearm, Elbow, Wrist, Finger, ArmPlatform, Intake }
    private readonly SectionLayer_Transit layer;
    private readonly Building_BaseMachine<Thing> machine;
    private readonly bool below, wall, mounted;
    private readonly int turn;
    private int tier;
    private readonly Vector3 center;
    private readonly float flatFloor, flatLoad;
    private float floor, load;
    // Another mod draws the body and the stack. The strip stays here, at the altitude of that mod.
    private bool replaced;
    private readonly TransitBatch.Slot cargo = new();
    private readonly TransitBatch.Slot body = new();
    private List<TransitBatch.Slot> parts;
    private int partIndex, lastStatus = -1;
    private bool queued;
    private Thing item;
    private int count;
    private PortSprite sprite;
    private TransitInstance fallback;
    private bool native, nativeLoad;
    private bool intoCrate;
    // The load as last shown, and the one that a machine has just taken from the belt.
    private TransitInstance shown, taken;
    private PortSprite takenSprite;
    private readonly TransitBatch.Slot intake = new();
    private int takenUntil;
    private bool takenNative;
    private Vector4 route, next;
    private int direction = -1;
    private Vector4 motion, glide;
    private int chuteItemId, chuteTick;
    private Rot4 chuteDirection;
    private static readonly Vector4 Off = new(.49f, .51f, .53f, 1);
    private static readonly Vector4 Jam = new(1, .73f, .48f, 1);
    private static readonly Vector4 Tunnel = new(.64f, .92f, 1, .84f);

    // Goals of a stack that does not travel to the next cell. Any other goal is the tick of the handoff.
    private const int StayAtCenter = -1, Wait = -2, PowerOff = -3;
    // A blocked stack waits here, as in the simulation.
    private const float WaitAt = .3f;

    /// <summary>Offset of the visible stack from the center of its belt, and its size.</summary>
    internal Vector4 CargoForPickup(Thing held)
    {
        if (held != item || item == null) return default;
        OnBelt(shown, CargoTravel(shown, Find.TickManager.TicksGame), out var p, out _);
        return new(p.x - center.x, p.z - center.z, 0, .75f);
    }

    internal bool TryGetCargo(out Vector3 at)
    {
        at = default;
        return item is { Destroyed: false } && !queued && machine is Building_BeltConveyor belt && belt.Carrying() == item &&
            OnBelt(shown, CargoTravel(shown, Elapsed(shown.Motion)), out at, out _);
    }

    private static float CargoTravel(in TransitInstance data, int tick) =>
        CargoTravel(data, (tick / TransitMotion.Period - data.Motion.w) * TransitMotion.Period + tick % TransitMotion.Period - data.Motion.x);

    private static float CargoTravel(in TransitInstance data, float elapsed) =>
        new CargoMotion(data.Motion.y, data.Glide.x, data.Glide.y, data.Motion.z, data.Glide.z).At(elapsed);

    internal void FromChute(Thing stack, Rot4 facing, int tick)
    {
        chuteItemId = stack.thingIDNumber;
        chuteDirection = facing;
        chuteTick = tick;
        Changed();
    }

    /// <summary>Shows a stack on its way into the machine that takes it. The stack itself has already left the belt.</summary>
    internal void IntoMachine(Thing stack, Building into)
    {
        if (stack != item || below || mounted || sprite.Material == null) return;
        int tick = Find.TickManager.TicksGame;
        if (!OnBelt(shown, CargoTravel(shown, tick), out var from, out float slot) || slot != 0) return;
        var target = Vector3.Lerp(into.OccupiedRect().ClosestCellTo(machine.Position).ToVector3Shifted(), into.TrueCenter(), .35f);
        var path = new Vector2(target.x - from.x, target.z - from.z);
        int ticks = TransitMotion.IntakeTicks(path.magnitude);
        taken = shown;
        taken.Origin = new(from.x, from.z, shown.Origin.z, (int)Mode.Intake);
        taken.Path = new(path.x, path.y, 0, 0);
        taken.Motion = Start(tick, 0, 1f / ticks);
        taken.Glide = default;
        taken.Shape.w = 1;
        takenSprite = sprite;
        takenUntil = tick + ticks;
        Changed();
    }

    internal TransitEntry(SectionLayer_Transit layer, Building_BaseMachine<Thing> machine)
    {
        this.layer = layer;
        this.machine = machine;
        center = machine.Position.ToVector3Shifted();
        if (machine is Building_BeltConveyor belt)
        {
            below = belt.IsUnderground;
            wall = Wall(belt);
            turn = Turn(belt);
            tier = below ? 3 : belt.def.uiIconPath switch { "Transit/Belt3" => 3, "Transit/Belt2" => 2, _ => 1 };
        }
        else wall = machine.def.uiIconPath == "Transit/ArmWall";
        mounted = wall && Mounted(machine);
        floor = flatFloor = (below ? AltitudeLayer.Gas : wall ? AltitudeLayer.BuildingOnTop : AltitudeLayer.Building).AltitudeFor(1);
        load = flatLoad = (below ? AltitudeLayer.Gas : AltitudeLayer.ItemImportant).AltitudeFor(5);
    }

    internal void Changed()
    {
        if (queued) return;
        queued = true;
        layer.Queue(this);
    }

    internal void CheckStack()
    {
        // A stack can merge without changing the work state.
        if (!queued && item != null && (item.Destroyed || item.stackCount != count)) Changed();
    }

    internal void Detach()
    {
        if (machine.Transit == this) machine.Transit = null;
        cargo.Remove();
        intake.Remove();
        body.Remove();
        if (parts != null) foreach (var slot in parts) slot.Remove();
    }

    internal void Refresh()
    {
        queued = false;
        if (!machine.Spawned || machine.Transit != this || mounted) return;
        int tick = Find.TickManager.TicksGame;
        partIndex = 0;
        ShowIntake(tick);
        if (machine is Building_ItemPuller arm) Arm(arm, tick);
        else Belt((Building_BeltConveyor)machine, tick);
    }

    private static Vector4 Directions(Rot4 from, Rot4 to) =>
        new(from.FacingCell.x, from.FacingCell.z, to.FacingCell.x, to.FacingCell.z);

    private static int Window(Building_BeltConveyor b) =>
        b == null || b is Building_BeltSplitter || !Wall(b) ? 0 :
        Mounted(b) ? 3 : b.Rotation.IsHorizontal ? 1 : 2;

    private void Route(Building_BeltConveyor belt, Rot4 heading)
    {
        if (direction == heading.AsInt) return;
        direction = heading.AsInt;
        route = Directions(new Rot4((direction + turn + 4) & 3), heading);
        var other = Neighbor(belt, heading, true);
        var exit = other != null && Turn(other) != 0 ? other.Rotation : heading;
        next = new(exit.FacingCell.x, exit.FacingCell.z, Window(belt), Window(other));
    }

    private TransitInstance At(float height, Mode mode, Vector4 tint) => new()
    {
        Origin = new(center.x, center.z, height, (int)mode), Tint = tint,
        Path = route, Next = next, Motion = motion, Glide = glide
    };

    private void Part(string name, float height, float rotation, Vector4 tint,
        float size = 1, Mode mode = Mode.Fixed)
    {
        parts ??= new();
        if (parts.Count <= partIndex) parts.Add(new());
        // Fixed plates and arrows have no dependency on the passing stack or its clock.
        var data = mode == Mode.Fixed
            ? new TransitInstance { Origin = new(center.x, center.z, height, (int)mode), Tint = tint }
            : At(height, mode, tint);
        data.Shape = new(size, size, rotation, mode == Mode.Fixed || item == null ? 0 : 1);
        parts[partIndex++].SetPart(layer, name, below, data);
    }

    private void Belt(Building_BeltConveyor belt, int tick)
    {
        var table = belt as Building_BeltSplitter;
        var cover = belt as Building_BeltConveyorUGConnector;
        var heading = table != null && table.Destination.IsValid ? table.Destination : belt.Rotation;
        var held = belt.Carrying();
        if (held?.Destroyed == true) held = null;
        // The stack waits in the middle of a table until it has a place behind an exit.
        bool undecided = table != null && held != null && (table.IsStuck || !table.LeavesThrough(heading, held));
        int previous = table != null && held == belt.Shown.Item && direction != heading.AsInt ? direction : -1;
        Route(belt, heading);
        CheckRenderer(belt);
        bool running = belt.MotorPowered;
        // A belt that collects a batch stands still like a blocked one, but in its usual color.
        int status = !running ? 1 : !belt.IsStuck ? 0 : belt.Collecting ? 3 : 2;
        var tint = !running ? Off : status == 2 ? Jam : below ? Tunnel : Vector4.one;
        bool leftEarly = held == null && belt.Shown.Item != null && tick < belt.Shown.Goal;
        Follow(belt, held, previous, !running ? PowerOff : belt.IsEndOfLine || undecided ? StayAtCenter : Wait, tick);
        // The belts behind this one plan their stop by its state.
        if (leftEarly || lastStatus >= 0 && status >= 2 != lastStatus >= 2)
            for (int i = 0; i < 4; i++)
                if (Neighbor(belt, new Rot4(i), false) is { } behind) behind.Transit?.Changed();

        Mode mode = Mode.Ride;
        if (table != null)
        {
            mode = Mode.Table;
            int from = held != null ? belt.Shown.Disc : direction;
            route = new(from, TransitMotion.Turn(from, direction), route.z, route.w);
            float size = wall && !replaced ? .68f : 1;
            Part("TableBase", floor, 0, tint, size);
            for (int i = 0; i < 4; i++)
            {
                var dir = new Rot4(i);
                if (table.OutputLinks.TryGetValue(dir, out var output) && output.Active)
                    Part("Output", floor + Altitudes.AltInc, i, tint, size);
                else if (Neighbor(table, dir, false) != null)
                    Part("Input", floor + Altitudes.AltInc, i, tint, size);
            }
            Part("Rotor", floor + 2 * Altitudes.AltInc, -1, tint, size, Mode.Disc);
        }
        else if (cover != null)
        {
            mode = cover.ToUnderground ? Mode.Entrance : Mode.Exit;
            if (status != lastStatus)
            {
                Part(cover.ToUnderground ? "EntranceBase" : "ExitBase", floor, direction, tint);
                if (!replaced) Part(cover.ToUnderground ? "EntranceLid" : "ExitLid", load + 2 * Altitudes.AltInc, direction, tint);
            }
        }
        else if (status != lastStatus | Repaced(belt))
        {
            if (wall && !replaced) Part("Slit", floor, direction - 1, tint);
            if (below && turn == 0) Part("Overlay", floor + Altitudes.AltInc, direction - 1, new(1,1,1,.43f));
            var strip = At(wall && !replaced ? floor + Altitudes.AltInc : floor, Mode.Fixed, tint);
            strip.Shape = new(tier, status, BeltPhase(tier), wall && !replaced ? 1 : 0);
            body.Set(layer.Batch(turn == 0 ? Straight : Curve, Rubber, below), strip);
        }
        lastStatus = status;
        intoCrate = held != null && !below && DropsIntoCrate(belt, heading);
        SetLoad(held, load, mode, below ? .62f : .75f);
    }

    private void CheckRenderer(Building_BeltConveyor belt)
    {
        bool now = !below && MachineView.Replaces(belt);
        if (now != replaced)
        {
            replaced = now;
            if (parts != null) foreach (var slot in parts) slot.Remove();
            lastStatus = -1;
        }
        floor = now ? MachineView.Renderer.BeltAltitude(belt) : flatFloor;
        load = now ? floor : flatLoad;
    }

    internal void DrawReplaced(Building_BeltConveyor belt)
    {
        if (!replaced || direction < 0 || !MachineView.Replaces(belt)) return;
        PublishClock();
        Vector3 at = default;
        float travel = item == null ? 0 : CargoTravel(shown, Elapsed(shown.Motion));
        bool visible = item is { Destroyed: false } && OnBelt(shown, travel, out at, out _);
        MachineView.Renderer.DrawBelt(belt, new()
        {
            Shape = belt switch
            {
                Building_BeltSplitter => BeltShape.Table,
                Building_BeltConveyorUGConnector cover => cover.ToUnderground ? BeltShape.TunnelEntrance : BeltShape.TunnelExit,
                _ => turn == 0 ? BeltShape.Straight : turn > 0 ? BeltShape.FromLeft : BeltShape.FromRight
            },
            Direction = new Rot4(direction), Tier = tier,
            Cargo = visible ? item : null, CargoPosition = at, CargoScale = .75f * (intoCrate ? CrateScale(travel) : 1)
        });
    }

    // Matches RFE_TransitSprite.vert.glsl.
    private static float CrateScale(float t) => 1 - .45f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.35f, 1, t));

    // A record changes only when the goal does. The end of a job in the simulation is not visible.
    private void Follow(Building_BeltConveyor belt, Thing held, int previous, int stop, int tick)
    {
        ref var view = ref belt.Shown;
        if (held == null)
        {
            view = default;
            motion = Fixed(0);
            glide = default;
            return;
        }
        int goal = stop != Wait || belt.IsStuck || belt.WillBeBlocked(held) ? stop : belt.HandoffTick;
        float pace = belt.Pace;
        if (view.Item != held || view.Arrival != belt.ArrivalTick)
        {
            int heading = belt.ArrivedFrom.IsValid ? belt.ArrivedFrom.AsInt : direction;
            view = new() { Item = held, Arrival = belt.ArrivalTick, Heading = heading, Disc =
                belt is Building_BeltSplitter { ArrivalHeading.IsValid: true } table ? table.ArrivalHeading.AsInt : heading };
            // A stack that was blocked out of sight or comes from a saved game appears at its present place.
            bool followed = belt.ArrivalTick >= 0 && goal != PowerOff && !belt.IsStuck &&
                (goal < 0 || goal - belt.ArrivalTick <= Mathf.RoundToInt(1 / pace));
            view.Start = followed ? belt.ArrivalTick : tick;
            float at = followed ? belt.ArrivalAt : goal == StayAtCenter ? 0 : goal == Wait ? WaitAt : belt.TransportProgress;
            Plan(ref view, at, followed ? belt.ArrivalSpeed : goal >= 0 ? pace : 0);
        }
        else if (view.Goal != goal || previous >= 0)
        {
            float elapsed = tick - view.Start;
            float at = view.Motion.At(elapsed), speed = view.Motion.SpeedAt(elapsed);
            if (previous >= 0)
            {
                // Another exit was chosen. Come back through the center from where the stack is now.
                if (at >= .16f) view.Disc = previous;
                float outgoing = CargoMotion.Table(at).Outgoing;
                // A stack that has not left the middle yet simply goes on.
                if (outgoing > .01f)
                {
                    view.Heading = (previous + 2) & 3;
                    at = -outgoing;
                    speed = 0;
                }
            }
            view.Start = tick;
            Plan(ref view, at, speed);
        }
        var m = view.Motion;
        motion = Start(view.Start, m.From, m.Rate);
        glide = new(m.Speed, m.Span, m.Rest, view.Heading);

        void Plan(ref CargoView view, float at, float speed)
        {
            view.Goal = goal;
            view.Motion = goal switch
            {
                PowerOff => CargoMotion.Brake(at, speed),
                StayAtCenter => CargoMotion.Settle(at, speed, 0, pace),
                Wait => CargoMotion.Settle(at, speed, WaitAt, pace),
                _ => CargoMotion.Arrive(at, speed, goal - view.Start, pace)
            };
        }
    }

    private static bool DropsIntoCrate(Building_BeltConveyor belt, Rot4 heading)
    {
        var cell = belt.Position + heading.FacingCell;
        return cell.InBounds(belt.Map) && cell.GetEdifice(belt.Map) is Storage.Building_Crate and not Building_ItemSlide;
    }

    // A wall belt shows the tier of the line it belongs to.
    private bool Repaced(Building_BeltConveyor belt)
    {
        if (!belt.FollowsNeighbors) return false;
        int pace = Mathf.Clamp(Mathf.RoundToInt(belt.Speed / .03f), 1, 3);
        if (pace == tier) return false;
        tier = pace;
        return true;
    }

    // Another mod draws this arm. The next change after that builds every part again.
    private void HideArm()
    {
        cargo.Remove();
        item = null;
        SetNative(false);
        if (parts != null) foreach (var slot in parts) slot.Remove();
        lastStatus = -1;
    }

    private void Arm(Building_ItemPuller arm, int tick)
    {
        if (MachineView.Replaces(arm))
        {
            HideArm();
            return;
        }
        int from = arm.IntakeSide.AsInt, to = arm.DeliverySide.AsInt;
        bool first = arm.def.uiIconPath == "Transit/Arm1";
        int turn = TransitMotion.Turn(from, to);
        var previousRoute = route;
        var previousMotion = motion;
        route = new(from, turn, first ? 0 : 1, arm.PortPickup ? 1 : 0);
        motion = arm.ArmMotion(tick);
        bool powered = arm.ArmPowered;
        float top = AltitudeLayer.ItemImportant.AltitudeFor(5);
        float step = Altitudes.AltInc;
        SetLoad(arm.ArmCargo, top + 2 * step, Mode.Held, .56f);
        // The cargo may have changed color or count independently of the arm pose.
        int status = (powered ? 1 : 0) | (item != null ? 2 : 0);
        if (lastStatus == status && route.Equals(previousRoute) && motion.Equals(previousMotion)) return;
        lastStatus = status;
        var tint = powered ? Vector4.one : Off;
        float platformSize = wall ? .78f : 1;
        Part("ArmPlatform", AltitudeLayer.BuildingOnTop.AltitudeFor(2), 0, tint, platformSize, Mode.ArmPlatform);
        if (first)
        {
            Part("Slide", top, 0, tint, 1, Mode.Slide);
            Part("Crosshead", top + step, 0, tint, 1, Mode.Crosshead);
        }
        else
        {
            Part("Shoulder", top, 0, tint, 1, Mode.Shoulder);
            Part("Forearm", top + step, 0, tint, 1, Mode.Forearm);
            Part("Elbow", top + 2 * step, 0, tint, 1, Mode.Elbow);
        }
        float size = first ? 144f / 112f : 1;
        Part(first ? "ClawL" : "SnipL", top + 3 * step, -1, tint, size, Mode.Finger);
        Part(first ? "ClawR" : "SnipR", top + 3 * step, 1, tint, size, Mode.Finger);
        if (!first) Part("Wrist", top + 4 * step, 0, tint, 1, Mode.Wrist);
        Part("ArmHub", top + 5 * step, 0, tint, platformSize, Mode.ArmPlatform);
        Part(turn == 2 ? "ArmThrough" : turn == 1 ? "ArmClockwise" : "ArmCounter",
            top + 6 * step, from, tint, platformSize);
    }

    private void ShowIntake(int tick)
    {
        bool moving = tick < takenUntil;
        takenNative = moving && !Simple(takenSprite.Material);
        if (moving && !takenNative) intake.SetCargo(layer, takenSprite.Material.mainTexture, false, taken);
        else intake.Remove();
    }

    // Everything else keeps its own material and is drawn by DrawNative.
    private static bool Simple(Material mat) => mat != null &&
        (mat.shader == ShaderDatabase.Cutout || mat.shader == ShaderDatabase.Transparent) &&
        mat.mainTextureScale == Vector2.one && mat.mainTextureOffset == Vector2.zero;

    private void SetNative(bool cargoNative)
    {
        nativeLoad = cargoNative;
        bool enabled = cargoNative || takenNative;
        if (enabled == native) return;
        native = enabled;
        layer.Native(this, enabled);
    }

    private void SetLoad(Thing held, float height, Mode mode, float size)
    {
        if (held == null || held.Destroyed)
        {
            cargo.Remove();
            item = null;
            SetNative(false);
            return;
        }
        if (held != item || count != held.stackCount)
        {
            item = held;
            count = item.stackCount;
            sprite = PortSprite.Capture(item);
        }
        var mat = sprite.Material;
        var data = At(height, mode, Vector4.one);
        if (!Simple(mat))
        {
            cargo.Remove();
            fallback = data;
            fallback.Shape = new(size, size, 0, intoCrate ? 2 : 1);
            shown = fallback;
            SetNative(!replaced);
            return;
        }
        SetNative(false);
        var dims = sprite.Size * (size / Math.Max(.01f, Math.Max(sprite.Size.x, sprite.Size.y)));
        data.Shape = new(sprite.Flip ? -dims.x : dims.x, dims.y, sprite.Turns, intoCrate ? 2 : 1);
        if (chuteItemId != 0)
        {
            int tick = Find.TickManager.TicksGame;
            int age = tick - chuteTick;
            if (item.thingIDNumber != chuteItemId || (uint)age >= 10) chuteItemId = 0;
            else
            {
                // The fourth component is unused on belt cargo. A negative value
                // packs the source facing and age at this instance refresh.
                int start = ((Building_BeltConveyor)machine).Shown.Start;
                data.Shape.w = -1 - chuteDirection.AsInt - Math.Max(0, start - chuteTick) * 4;
            }
        }
        data.Tint = mat.color;
        shown = data;
        if (replaced) cargo.Remove();
        else cargo.SetCargo(layer, mat.mainTexture, below, data);
    }

    // Preserve corpses, multi-mask shaders and third-party graphics which need
    // their original material. No GPU readback or changes to item ownership.
    internal void DrawNative(bool show)
    {
        if (takenNative) DrawTaken();
        if (!nativeLoad || item == null || item.Destroyed || (below && !show)) return;
        var data = fallback;
        Mesh mesh = MeshPool.plane10;
        var mode = (Mode)data.Origin.w;
        float t = mode == Mode.Held ? Progress(Find.TickManager.TicksGame, data.Motion) : CargoTravel(data, Elapsed(data.Motion));
        Vector3 p = center;
        p.y = data.Origin.z;
        if (mode == Mode.Held)
        {
            var (angle, distance) = TransitMotion.Reach((int)data.Path.x, (int)(data.Path.x + data.Path.y + 4) & 3, t);
            p += Quaternion.AngleAxis(angle, Vector3.up) * Vector3.forward * distance;
        }
        else
        {
            if (!OnBelt(data, t, out p, out float slot) || slot != 0 && sprite.Material == null) return;
            if (slot != 0)
                mesh = (slot == 1) != ((sprite.Turns & 1) != 0) ? Horizontal : Vertical;
        }
        if (sprite.Material == null) item.DrawNowAt(p);
        else
        {
            float scale = data.Shape.x / Math.Max(.01f, Math.Max(sprite.Size.x, sprite.Size.y));
            if (mode != Mode.Held && data.Shape.w > 1.5f) scale *= CrateScale(t);
            if (mode == Mode.Held)
                scale *= Mathf.Lerp(1.7f, 1, TransitMotion.Ease(t / .15f) * TransitMotion.Ease((1 - t) / .15f));
            DrawSprite(mesh, sprite, p, scale);
        }
    }

    private static void DrawSprite(Mesh mesh, in PortSprite sprite, Vector3 at, float scale) =>
        Graphics.DrawMesh(mesh, Matrix4x4.TRS(at, Quaternion.AngleAxis(sprite.Turns * 90, Vector3.up),
            new(sprite.Size.x * (sprite.Flip ? -scale : scale), 1, sprite.Size.y * scale)), sprite.Material, 0);

    private void DrawTaken()
    {
        int tick = Find.TickManager.TicksGame;
        if (tick >= takenUntil)
        {
            Changed();
            return;
        }
        // Matches RFE_TransitSprite.vert.glsl.
        float t = Progress(tick, taken.Motion);
        float scale = taken.Shape.x / Math.Max(.01f, Math.Max(takenSprite.Size.x, takenSprite.Size.y));
        DrawSprite(MeshPool.plane10, takenSprite, new(taken.Origin.x + taken.Path.x * t, taken.Origin.z,
            taken.Origin.y + taken.Path.y * t), scale * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.2f, 1, t))));
    }

    // The place of a load on its belt, as in cargoPosition of RFE_TransitPath.glsl. False if the load is out of sight.
    private bool OnBelt(in TransitInstance data, float t, out Vector3 p, out float slot)
    {
        var mode = (Mode)data.Origin.w;
        p = center;
        p.y = data.Origin.z;
        slot = 0;
        if (mode == Mode.Entrance && t > .24f) return false;
        var from = new Rot4((int)data.Glide.w).FacingCell.ToVector3();
        if (mode == Mode.Table && data.Path.y != 0 && t > 0)
        {
            var (incoming, outgoing) = CargoMotion.Table(t);
            p += from * incoming;
            t = outgoing;
        }
        slot = t < .5f ? data.Next.z : data.Next.w;
        if (slot == 3) return false;
        var dir = new Vector3(data.Path.z, 0, data.Path.w);
        var before = mode == Mode.Table ? dir : new Vector3(data.Path.x, 0, data.Path.y);
        var after = new Vector3(data.Next.x, 0, data.Next.y);
        if (t < .5f && before != dir || t >= .5f && after != dir)
        {
            var (a, b) = TransitMotion.Corner(t < .5f ? t + .5f : t - .5f);
            p += t < .5f ? before * a + dir * b : dir * (1 + a) + after * b;
        }
        else p += (t < 0 ? from : dir) * t;
        return true;
    }
}
