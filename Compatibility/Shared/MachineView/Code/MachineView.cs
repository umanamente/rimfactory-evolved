using System;
using ProjectRimFactory.AutoMachineTool;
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
    /// <summary>Called in every frame for a visible belt that this renderer replaces. Tunnels and wall belts stay flat.</summary>
    public virtual void DrawBelt(Building belt, in BeltView view) { }
    /// <summary>Called in every frame for a visible I/O port that this renderer replaces.</summary>
    public virtual void DrawPort(Building port, in PortView view) { }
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

    /// <summary>Draws the light, the arrow, the glass and the mist of the flat port, one cell wide.</summary>
    /// <param name="opening">The center for the light in the opening.</param>
    /// <param name="rim">The center for everything above it.</param>
    public void DrawLights(Vector3 opening, Vector3 rim) => Display.DrawLights(opening, rim, Transfer);
}
