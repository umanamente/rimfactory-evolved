using System;
using System.Collections.Generic;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Drones;
using ProjectRimFactory.Storage;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Common;

/// <summary>
/// Lets another mod draw machines its own way, such as with 3D models. The simulation and its timing stay here.
/// Members may be added, but the existing ones must keep their names and meaning. See Docs/maintainers/Rendering.
/// </summary>
public static class MachineView
{
    /// <summary>Goes up when a member is added. Read it before using a newer member.</summary>
    public static int Version => 1;

    /// <summary>The mod that draws machines instead of this one, or null.</summary>
    public static MachineRenderer Renderer { get; set; }

    internal static bool Replaces(Building machine) => Renderer is { } renderer && renderer.Replaces(machine);

    /// <summary>Call this when the answer of <see cref="MachineRenderer.Replaces"/> has changed for a map.</summary>
    public static void Refresh(Map map)
    {
        foreach (var building in map.listerThings.AllThings)
            if (building is Building_BaseMachine<Thing> machine) machine.Transit?.Changed();
    }

    /// <summary>Reads the flight of a drone. False for any other pawn and for a drone that is not on a map.</summary>
    public static bool TryGetDrone(Pawn pawn, out DroneView view)
    {
        view = default;
        if (pawn is not Pawn_Drone { Spawned: true } drone) return false;
        view = DroneFlightWorker.View(drone);
        return true;
    }
}

/// <summary>Draws the moving parts of machines. New machines get a new virtual method that does nothing.</summary>
public abstract class MachineRenderer
{
    /// <summary>True if this renderer draws the machine now. Asked often, so it must be cheap.</summary>
    public abstract bool Replaces(Building machine);
    /// <summary>Called in every frame for a visible transfer arm that this renderer replaces.</summary>
    public virtual void DrawArm(Building arm, in ArmView view) { }
    /// <summary>
    /// The altitude of the moving surface of a belt that this renderer replaces. Asked after a change of the belt.
    /// The strip and the disc of a turntable stay with their own shader and are drawn there.
    /// </summary>
    public virtual float BeltAltitude(Building belt) => AltitudeLayer.Building.AltitudeFor();
    /// <summary>Called in every frame for a visible belt that this renderer replaces. Underground belts stay flat.</summary>
    public virtual void DrawBelt(Building belt, in BeltView view) { }
    /// <summary>Called in every frame for a visible I/O port that this renderer replaces.</summary>
    public virtual void DrawPort(Building port, in PortView view) { }
    /// <summary>The altitude of the chalk marks on the lid of a crate that this renderer replaces.</summary>
    public virtual float ChalkAltitude(Building crate) => AltitudeLayer.Building.AltitudeFor(1);
    /// <summary>Called in every frame for a visible item slide that this renderer replaces.</summary>
    public virtual void DrawChute(Building chute, in ChuteView view) { }
    /// <summary>Called in every frame for a visible smart hopper or growing zone arm that this renderer replaces.</summary>
    public virtual void DrawMagnet(Building magnet, in MagnetView view) { }
    /// <summary>Called in every frame for a visible small drone station that this renderer replaces.</summary>
    public virtual void DrawDock(Building station, in DockView view) { }
}

/// <summary>A transfer arm in the current picture. Angles are clockwise from north, distances in cells.</summary>
public readonly struct ArmView
{
    public Rot4 Intake { get; internal init; }
    public Rot4 Delivery { get; internal init; }
    public bool Powered { get; internal init; }
    /// <summary>The stack in the claw, or null while the arm waits or returns.</summary>
    public Thing Cargo { get; internal init; }
    /// <summary>From 0 over the intake to 1 over the delivery cell. It runs backwards while the empty arm returns.</summary>
    public float Progress { get; internal init; }
    public float Angle { get; internal init; }
    /// <summary>Distance of the claw from the middle of the arm.</summary>
    public float Reach { get; internal init; }
    /// <summary>From 0 for an open claw to 1 for a closed one.</summary>
    public float Grip { get; internal init; }
}

/// <summary>The form of a belt. A bend is named after the side that its stacks come from.</summary>
public enum BeltShape { Straight, FromLeft, FromRight, Table, TunnelEntrance, TunnelExit }

/// <summary>A belt in the current picture.</summary>
public readonly struct BeltView
{
    public BeltShape Shape { get; internal init; }
    /// <summary>Where the belt leads, or the exit that a turntable has chosen.</summary>
    public Rot4 Direction { get; internal init; }
    /// <summary>From 1 for the standard belt to 3 for the express belt.</summary>
    public int Tier { get; internal init; }
    /// <summary>The stack on the belt, or null while there is none in sight.</summary>
    public Thing Cargo { get; internal init; }
    /// <summary>The place of the stack on the map, at the altitude of the surface.</summary>
    public Vector3 CargoPosition { get; internal init; }
    /// <summary>The size of the stack. It gets smaller while the stack falls into a crate.</summary>
    public float CargoScale { get; internal init; }
}

/// <summary>An I/O port in the current picture.</summary>
public readonly struct PortView
{
    /// <summary>The length of a transfer in ticks, and the part of it in which the stack passes the opening.</summary>
    public static int Duration => PortMotion.Duration;
    public static int Travel => PortMotion.Travel;

    internal PortDisplay Display { get; init; }
    internal PortTransfer Transfer { get; init; }

    /// <summary>The stack on the port, or the one that has just gone in. It can be destroyed, so only its looks are valid.</summary>
    public Thing Item { get; internal init; }
    /// <summary>From 0 with the stack inside to <see cref="Duration"/> with the stack at rest on the port.</summary>
    public int Frame { get; internal init; }
    public bool Intake => Transfer.Intake;
    public bool Powered => Transfer.Powered;
    /// <summary>The color of the linked storage, or null for a port without a color band.</summary>
    public Color? Band { get; internal init; }
    /// <summary>How far the piston of a pusher is out, in cells. Always 0 for the other ports.</summary>
    public float Stroke { get; internal init; }

    /// <summary>
    /// Draws the light, the arrow, the glass and the mist of the flat port, one cell wide. A pusher has none of them.
    /// </summary>
    /// <param name="opening">The center for the light in the opening.</param>
    /// <param name="rim">The center for everything above it.</param>
    public void DrawLights(Vector3 opening, Vector3 rim) => Display.DrawLights(opening, rim, Transfer);
}

/// <summary>An item slide in the current picture.</summary>
public readonly struct ChuteView
{
    /// <summary>The stack that leaves next, or null.</summary>
    public Thing Item { get; internal init; }
    /// <summary>From 0 for a level tray to 1 for the end of the stroke. The stack has left the tray by then.</summary>
    public float Tilt { get; internal init; }
}

/// <summary>A machine that pulls stacks through the air with a magnet.</summary>
public readonly struct MagnetView
{
    /// <summary>The stack on its way, or null. After a merge this is the whole stack on the pad.</summary>
    public Thing Item { get; internal init; }
    /// <summary>Where the stack comes from on the map.</summary>
    public Vector3 Source { get; internal init; }
    /// <summary>From 0 for the start of the field to 1 for a stack at its target.</summary>
    public float Progress { get; internal init; }
    /// <summary>The stack that lies on the pad already, or null.</summary>
    public Thing Resting { get; internal init; }
    /// <summary>True while the stack waits on the machine, because its target is blocked or the power is off.</summary>
    public bool Held { get; internal init; }
    public bool Powered { get; internal init; }
}

/// <summary>A small drone station in the current picture. Ticks are those of the game, negative before the first event.</summary>
public readonly struct DockView
{
    public int Docked { get; internal init; }
    public int Capacity { get; internal init; }
    public bool Powered { get; internal init; }
    /// <summary>True while a fishing station waits for the next day.</summary>
    public bool Resting { get; internal init; }
    public int LaunchTick { get; internal init; }
    public int ArrivalTick { get; internal init; }
    /// <summary>The drones on their way. Read them with <see cref="MachineView.TryGetDrone"/>.</summary>
    public IReadOnlyList<Pawn> Flying { get; internal init; }
}

/// <summary>The flight of a drone. A step is the direction to the next cell, zero while the drone hovers.</summary>
public readonly struct DroneView
{
    /// <summary>The station or the wagon, or null.</summary>
    public Thing Home { get; internal init; }
    /// <summary>The tick of the start, or -1 when the start is over.</summary>
    public int LaunchTick { get; internal init; }
    public bool Returning { get; internal init; }
    /// <summary>The way to go in cells, with parts of a cell. 0 while the drone hovers.</summary>
    public float CellsLeft { get; internal init; }
    /// <summary>The exact place on the path. The draw position of the pawn follows it with a delay.</summary>
    public Vector3 Route { get; internal init; }
    public IntVec3 Step { get; internal init; }
    public IntVec3 StepBefore { get; internal init; }
    public IntVec3 StepEarlier { get; internal init; }
    /// <summary>The ticks of the last two changes of the step.</summary>
    public int Changed { get; internal init; }
    public int ChangedBefore { get; internal init; }
    public Thing Cargo { get; internal init; }
}
