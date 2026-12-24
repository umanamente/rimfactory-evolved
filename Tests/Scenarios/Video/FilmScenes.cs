using HarmonyLib;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using ProjectRimFactory.Drones;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private Warehouse duplex;
    private IEnumerator<int> delivery;
    private bool duplexDone;
    private Building_DroneCultivator dock;
    private Pawn_Drone flyer;
    private Plant target;
    private Building_ResearchBench terminal;
    private Pawn scientist;
    private ResearchProjectDef topic;
    private float initialProgress;
    private bool returning, researching, lifted;

    private void PrepareShot()
    {
        currentCase = footage.Test = new MachineCase(Plan.Scene == "S02a" ? Logistics.Duplex : 0);
        journal = new StreamWriter(Path.Combine(FilmDir,Plan.Scene + ".txt")) { AutoFlush = true };
        if (Plan.Scene == "S02a")
        {
            duplex = new Warehouse(this,journal);
            duplex.Setup();
            delivery = duplex.DuplexSteps().GetEnumerator();
            Check(delivery.MoveNext(),"S02a initialized with active orders");
            return;
        }
        PrepareMap(keepPawns:true);
        var parking = new Queue<IntVec3>(CellRect.CenteredOn(At(0,39),29,6)
            .Where(c => c.Standable(map) && c.GetFirstPawn(map) == null));
        foreach (var p in map.mapPawns.AllPawnsSpawned.ToArray())
        {
            p.Position = parking.Dequeue();
            p.Notify_Teleported(false);
            if (p.Faction == Faction.OfPlayer) p.workSettings?.DisableAll();
        }
        if (Plan.Scene == "belts") { PrepareLanes(); return; }
        if (Plan.Scene == "drone")
        {
            dock = Machine<Building_DroneCultivator>(Plan.Defs[0],-4,0);
            if (!map.areaManager.TryMakeNewAllowed(out var work))
                throw new InvalidOperationException("Cannot allocate a work area for the field station.");
            dock.DroneAllowedArea = work;
            for (int x = -4; x <= 4; x++) work[At(x,0)] = true;
            var field = new Zone_Growing(map.zoneManager) { allowSow = false };
            map.zoneManager.RegisterZone(field);
            foreach (var cell in CellRect.CenteredOn(At(3,0),2))
            {
                if (map.terrainGrid.CanRemoveTopLayerAt(cell)) map.terrainGrid.RemoveTopLayer(cell,false);
                map.terrainGrid.SetTerrain(cell,TerrainDefOf.Soil);
                field.AddCell(cell);
                work[cell] = true;
            }
            if (dock.CompRefuelable is { Fuel: < 1 } fuel) fuel.Refuel(1);
            target = (Plant)GenSpawn.Spawn(ThingDef.Named(Plan.Defs[1]),At(4,0),map);
            target.Growth = .9f;
            return;
        }
        terminal = Machine<Building_ResearchBench>(Plan.Defs[0],0,0);
        topic = DefDatabase<ResearchProjectDef>.AllDefs.First(p => !p.IsFinished && p.CanStartNow &&
            p.requiredResearchBuilding == null && p.baseCost >= 300);
        Find.ResearchManager.SetCurrentProject(topic);
        initialProgress = Find.ResearchManager.GetProgress(topic);
        scientist = map.mapPawns.FreeColonists.First(p => !p.WorkTypeIsDisabled(WorkTypeDefOf.Research));
        scientist.Position = terminal.InteractionCell;
        scientist.Notify_Teleported(false);
        scientist.workSettings.SetPriority(WorkTypeDefOf.Research,1);
    }

    private T Machine<T>(string def,int x,int z,bool east = false) where T:Building
    {
        var b = (T)ThingMaker.MakeThing(ThingDef.Named(def));
        b.SetFactionDirect(Faction.OfPlayer);
        GenSpawn.Spawn(b,At(x,z),map,east ? Rot4.East : Rot4.North);
        b.PostMapInit();
        if (b.GetComp<CompPowerTrader>() is { } power) power.PowerOn = true;
        return b;
    }

    private void StartAction()
    {
        if (target != null) map.designationManager.AddDesignation(new Designation(target,DesignationDefOf.CutPlant));
        if (terminal != null)
        {
            var job = JobMaker.MakeJob(JobDefOf.Research,terminal);
            job.playerForced = true;
            scientist.jobs.StartJob(job,JobCondition.InterruptForced);
        }
        Signal("start",Plan.Scene);
        FilmHooks.Tick = () =>
        {
            try { ObserveScene(); }
            catch (Exception ex) { footage.Error = ex.ToString(); FilmHooks.Tick = null; }
        };
    }

    private void ObserveScene()
    {
        if (duplex != null)
        {
            if (duplexDone) return;
            int count = currentCase.Milestones.Count;
            duplex.AfterTick();
            if (!delivery.MoveNext())
            {
                duplex.Finish();
                currentCase.Ticks = currentCase.AuditStartTick + currentCase.AuditedTicks;
                journal.WriteLine($"END {currentCase.AuditedTicks}");
                journal.Dispose();
                duplexDone = true;
                Warehouse.Active = null;
            }
            foreach (string name in currentCase.Milestones.Skip(count))
                Signal(name,$"S02a +{currentCase.AuditedTicks}");
        }
        else if (dock != null)
        {
            flyer ??= map.mapPawns.AllPawnsSpawned.OfType<Pawn_Drone>().FirstOrDefault(p => p.BaseStation == dock);
            if (FilmTick % 60 == 0)
                journal.WriteLine($"{FilmTick} power={dock.GetComp<CompPowerTrader>().PowerOn} area={dock.DroneAllowedArea?.TrueCount} " +
                    $"target={target.Destroyed} drone={flyer?.Position} job={flyer?.CurJobDef?.defName}");
            if (flyer is not { Spawned:true })
            {
                if (returning && focusFrame < 0) Signal("docked","Drone returned to station");
                return;
            }
            if (!lifted && flyer.Position.DistanceTo(dock.Position) >= 3)
            {
                lifted = true;
                Signal("outbound",flyer.ThingID);
            }
            if (target.Destroyed && !returning && flyer.CurJobDef?.defName == "PRFDrone_ReturnToStation")
            {
                returning = true;
                Signal("return",flyer.Position.ToString());
            }
        }
        else if (terminal != null)
        {
            if (!researching && Find.ResearchManager.GetProgress(topic) > initialProgress &&
                scientist.CurJob?.targetA.Thing == terminal &&
                ReadMember<bool>(terminal.GetComp<CompResearchDisplay>(),"Researching"))
            {
                researching = true;
                Signal("research",topic.defName);
            }
        }
        else LaneTick();
    }

    private void FinishAction()
    {
        if (duplex != null) Logistics.Cases[Logistics.Duplex].Verify(currentCase,FilmDir);
        else if (dock != null)
            Check(lifted && returning && target.Destroyed && !flyer.Spawned &&
                !map.mapPawns.AllPawnsSpawned.OfType<Pawn_Drone>().Any(p => p.BaseStation == dock),"Tree cut and drone recovered");
        else if (terminal != null)
            Check(researching && Find.ResearchManager.GetProgress(topic) > initialProgress &&
                ReadMember<bool>(terminal.GetComp<CompResearchDisplay>(),"Researching"),
                $"Active research {topic.defName} {initialProgress} -> {Find.ResearchManager.GetProgress(topic)}");
        else FinishLanes();
    }
}
