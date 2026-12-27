using System;
using System.Collections.Generic;
using ProjectRimFactory.Common;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Wagons;

internal static class WagonCommands
{
    internal static IEnumerable<Gizmo> Commands(Wagon w)
    {
        if (w.Faction != Faction.OfPlayer) yield break;
        yield return OpenCommand(w);
        var drive = new Command_Action
        {
            defaultLabel = "RFE_WagonMove".Translate(),
            defaultDesc = "RFE_WagonMoveDesc".Translate(),
            icon = w.def.uiIcon,
            action = () => ChooseDestination(w)
        };
        if (w.Queue.Count > 0) drive.Disable("RFE_WagonFitting".Translate());
        yield return drive;
        if (w.Destination.IsValid) yield return new Command_Action
        {
            defaultLabel = "RFE_WagonStop".Translate(),
            defaultDesc = "RFE_WagonStop".Translate(),
            icon = TexCommand.ClearPrioritizedWork,
            action = () => w.Fleet.Order(w, IntVec3.Invalid)
        };
        if (w.Network) yield return new Command_Toggle
        {
            defaultLabel = "RFE_WagonDrive".Translate(),
            defaultDesc = "RFE_WagonDriveDesc".Translate(),
            icon = ContentFinder<Texture2D>.Get("Wagons/CaravanIcon"),
            isActive = () => w.Drive,
            toggleAction = () => w.SetAutomatic(!w.Drive)
        };
        if (w.Level(Module.Clearing) > 0) yield return ClearCommand(w);
        if (w.DroneCapacity > 0) yield return new Command_Toggle
        {
            defaultLabel = "RFE_WagonDronesEnabled".Translate(),
            defaultDesc = "RFE_WagonDronesHelp".Translate(),
            icon = PRFDefOf.PRF_DroneModule.uiIcon,
            isActive = () => w.DronesEnabled,
            toggleAction = () => { w.DronesEnabled = !w.DronesEnabled; w.Changed(); }
        };
    }
    internal static Command_Action OpenCommand(Wagon w) => new()
    {
        defaultLabel = "RFE_WagonOpen".Translate(),
        defaultDesc = "RFE_WagonOpenDesc".Translate(),
        icon = WagonTextures.Of(Module.Engine),
        action = () => WagonWindow.Open(w)
    };
    internal static Command_Toggle ClearCommand(Wagon w) => new()
    {
        defaultLabel = "RFE_WagonClearRoad".Translate(),
        defaultDesc = "RFE_WagonClearRoadHelp".Translate(),
        icon = ThingDefOf.WoodLog.uiIcon,
        isActive = () => w.ClearRoad,
        toggleAction = () => w.SetClearing(!w.ClearRoad)
    };
    internal static void ChooseDestination(Wagon w) => Find.Targeter.BeginTargeting(
        new TargetingParameters { canTargetLocations = true, canTargetPawns = false, canTargetBuildings = false, canTargetItems = false },
        t =>
        {
            if (w.MapHeld != Find.CurrentMap) return;
            // The wagon may have left or parked while the player was choosing.
            if (w.Trip is { } trip) trip.ChangeDestination(t.Cell);
            else if (w.Spawned) w.Fleet.Order(w, t.Cell);
        });
}

internal sealed class WagonFilterWindow : Window
{
    private readonly Wagon wagon;
    private readonly SupplyLink link;
    private readonly ThingFilterUI.UIState state = new();
    internal WagonFilterWindow(Wagon w, SupplyLink l)
    {
        wagon = w; link = l;
        doCloseX = closeOnClickedOutside = forcePause = true;
        absorbInputAroundWindow = true;
    }
    public override Vector2 InitialSize => new(420, 530);
    public override void DoWindowContents(Rect inRect)
    {
        Widgets.Label(new Rect(0, 0, inRect.width - 30, 30), "RFE_WagonSendFilter".Translate());
        var filter = link?.SendFilter ?? wagon.SendFilter;
        ThingFilterUI.DoThingFilterConfigWindow(new Rect(0, 34, inRect.width, inRect.height - 34),
            state, filter, wagon.def.building.fixedStorageSettings?.filter, 8);
    }
    public override void PostClose() { base.PostClose(); wagon.Changed(); }
}
