using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Drones
{
    
    [StaticConstructorOnStartup]
    public abstract class Building_DroneStation : Building, IPowerSupplyMachineHolder, IDroneSeetingsITab, IPRF_SettingsContentLink
    {
        //Sleep Time List (Loaded on Spawn)
        protected int[] CachedSleepTimeList;

        protected CompRefuelable RefuelableComp;

        public List<SkillRecord> GetDroneSkillsRecord { get; set; } = [];

        //Return the Range depending on the Active Definition
        private int DroneRange
        {
            get
            {
                if (compPowerWorkSetting != null)
                {
                    return (int)Math.Ceiling(compPowerWorkSetting.GetRange());
                }
                DefModExtensionDroneStation ??= def.GetModExtension<DefModExtension_DroneStation>();
                return DefModExtensionDroneStation.SquareJobRadius;
            }
        }
        
        private CompPowerWorkSetting compPowerWorkSetting;
        internal ModExtension_Skills ModExtensionDroneSkills;

        private IEnumerable<IntVec3> StationRangeCells
        {
            get
            {
                if (compPowerWorkSetting is { RangeSetting: true })
                {
                    return compPowerWorkSetting.GetRangeCells();
                }
                return this.OccupiedRect().ExpandedBy(DroneRange).Cells;
            }
        }
        private readonly record struct CoverageKey(CellRect Footprint, int FixedRange, float Range, Rot4 Direction, IRangeCells Shape);
        private readonly GeometryCache<CoverageKey, IntVec3> coverage = new();

        protected List<IntVec3> CashedGetCoverageCells;
        internal int CoverageVersion { get; private set; }

        // Null represents an unrestricted drone.
        public Area DroneAllowedArea;

        protected void RefreshCoverage()
        {
            float range = compPowerWorkSetting?.GetRange() ?? 0;
            var shape = compPowerWorkSetting is { RangeSetting: true } ? compPowerWorkSetting.RangeShape : null;
            var key = new CoverageKey(this.OccupiedRect(), DroneRange, range, compPowerWorkSetting?.RangeTypeRot ?? Rotation, shape);
            bool builtInShape = shape == null || shape.GetType() == typeof(RectRange)
                || shape.GetType() == typeof(CircleRange) || shape.GetType() == typeof(FacingRectRange);
            if (builtInShape && coverage.Matches(key)) return;

            bool firstRefresh = coverage.Cells == null;
            bool changed = coverage.Set(key, StationRangeCells.Where(cell => cell.InBounds(Map)));
            CashedGetCoverageCells = coverage.Cells;
            if (!changed && (DroneAllowedArea is DroneArea) == (DroneRange > 0)) return;
            CoverageVersion++;

            if (DroneRange <= 0)
            {
                if (DroneAllowedArea is DroneArea) SetDroneArea(null);
                return;
            }
            if (DroneAllowedArea != null && DroneAllowedArea is not DroneArea) return;

            // Keep a saved area and its pawn references if the saved geometry is current.
            if (firstRefresh && DroneAllowedArea is DroneArea saved && saved.Map == Map
                && saved[Position]
                && saved.TrueCount == coverage.Cells.Count + (coverage.Cells.Contains(Position) ? 0 : 1)
                && coverage.Cells.All(cell => saved[cell]))
            {
                return;
            }
            var area = new DroneArea(Map.areaManager);
            foreach (var cell in coverage.Cells) area[cell] = true;
            area[Position] = true;
            Map.areaManager.AllAreas.Add(area);
            SetDroneArea(area);
        }

        private void SetDroneArea(Area area)
        {
            if (DroneAllowedArea == area) return;
            var previous = DroneAllowedArea as DroneArea;
            DroneAllowedArea = area;
            CoverageVersion++;
            foreach (var drone in SpawnedDrones)
            {
                drone.playerSettings.AreaRestrictionInPawnCurrentMap = area;
            }
            if (previous != null)
            {
                previous.SetMutable(true);
                previous.Delete();
            }
        }

        private bool lockdown;
        internal string DroneGroup;
        internal bool RecallBlocked => lockdown;
        private string droneAreaSelectorLabel = "PRFDroneStationSelectArea".Translate("PRFDroneStationUnrestricted".Translate());
        protected DefModExtension_DroneStation DefModExtensionDroneStation;
        protected List<Pawn_Drone> SpawnedDrones = [];

        protected abstract int DronesLeft { get; }

        internal DroneDockKind DockKind { get; private set; }
        private DroneDockDisplay dock;
        internal bool DockReady => dock?.Ready == true;
        // Only for a renderer that draws the dock itself.
        private int lastLaunch = -1, lastArrival = -1;

        internal void NotifyApproach(int tick, float stepCostLeft) => dock?.SignalApproach(tick, stepCostLeft);

        public IPowerSupplyMachine RangePowerSupplyMachine => compPowerWorkSetting;

        protected Dictionary<WorkTypeDef, bool> WorkSettings = new();

        public Dictionary<WorkTypeDef, bool> GetWorkSettings
        {
            get => WorkSettings;
            set => WorkSettings = value;
        }

        public List<SkillRecord> DroneSettingsSkillDefs => GetDroneSkillsRecord;
        public string[] GetSleepTimeList { get; private set; }

        public CompRefuelable CompRefuelable => RefuelableComp;

        // Used for destroyed pawns
        protected abstract void Notify_DroneLost();
        // Used to negate imaginary pawns despawned in WorkGiverDroneStations and JobDriver_ReturnToStation
        public abstract void Notify_DroneGained();

        public override void PostMake()
        {
            base.PostMake();
            DefModExtensionDroneStation = def.GetModExtension<DefModExtension_DroneStation>();
            RefuelableComp = GetComp<CompRefuelable>();
            compPowerTrader = GetComp<CompPowerTrader>();
            compPowerWorkSetting = GetComp<CompPowerWorkSetting>();
        }

        private MapTickManager MapManager { get; set; }

        IPRF_SettingsContent IPRF_SettingsContentLink.PRF_SettingsContentOb => new ITab_DroneStation_Def(this);

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            bool firstPlacement = !respawningAfterLoad && TickDeSpawned < 0;
            base.SpawnSetup(map, respawningAfterLoad);
            DockKind = DroneDockDisplay.KindFor(def.defName);
            MapManager = map.GetComponent<MapTickManager>();
            RefuelableComp = GetComp<CompRefuelable>();
            compPowerTrader = GetComp<CompPowerTrader>();
            DefModExtensionDroneStation = def.GetModExtension<DefModExtension_DroneStation>();
            ModExtensionDroneSkills = def.GetModExtension<ModExtension_Skills>();
            compPowerWorkSetting = GetComp<CompPowerWorkSetting>();
            RefreshCoverage();
            //Load the SleepTimes from XML
            CachedSleepTimeList = DefModExtensionDroneStation.GetSleepTimesInt();
            GetSleepTimeList = DefModExtensionDroneStation.GetSleepTimesString();


            //Check for missing WorkTypeDef
            foreach (var workTypeDef in DefModExtensionDroneStation.workTypes.Except(WorkSettings.Keys).ToList())
            {
                WorkSettings.Add(workTypeDef, true);
            }
            //Remove stuff that's no longer valid (can only happen after updates)
            foreach (var workTypeDef in WorkSettings.Keys.Except(DefModExtensionDroneStation.workTypes).ToList())
            {
                WorkSettings.Remove(workTypeDef);
            }
            // Keep the starter module for new stations. Reloading a packed, empty
            // station must not create a free module.
            if (firstPlacement && RefuelableComp is { Fuel: 0f }) RefuelableComp.Refuel(1);
            //Init the Designator default Label
            update_droneAreaSelectorLabel(DroneAllowedArea);

            //Need this type of call to set the Power consumption on load
            //A normal call will not work
            var rangePowerSupplyMachine = RangePowerSupplyMachine;
            if (rangePowerSupplyMachine == null) return;
            MapManager.NextAction(rangePowerSupplyMachine.RefreshPowerStatus);
            MapManager.AfterAction(5, rangePowerSupplyMachine.RefreshPowerStatus);
        }

        private void update_droneAreaSelectorLabel(Area area)
        {
            if (area is null)
            {
                droneAreaSelectorLabel = "PRFDroneStationSelectArea".Translate("PRFDroneStationUnrestricted".Translate());
                return;
            }

            droneAreaSelectorLabel = "PRFDroneStationSelectArea".Translate(area.Label);
        }

        public override void DynamicDrawPhaseAt(DrawPhase phase, Vector3 drawLoc, bool flip = false)
        {
            base.DynamicDrawPhaseAt(phase, drawLoc, flip);
            if (phase != DrawPhase.Draw) return; //Crashes when drawing 2 things at the same time in some of the other phases
            if (DockKind != DroneDockKind.None)
            {
                bool resting = DockKind == DroneDockKind.Fishing && this is Building_WorkGiverDroneStation { IsSleeping: true };
                if (MachineView.Replaces(this))
                {
                    MachineView.Renderer.DrawDock(this, new()
                    {
                        Docked = DronesLeft, Capacity = DefModExtensionDroneStation.maxNumDrones, Flying = SpawnedDrones,
                        Powered = compPowerTrader?.PowerOn != false, Resting = resting,
                        LaunchTick = lastLaunch, ArrivalTick = lastArrival
                    });
                    return;
                }
                dock ??= new DroneDockDisplay(Map, def, DockKind);
                if (dock.Draw(this, DronesLeft, SpawnedDrones, compPowerTrader?.PowerOn != false, resting)) return;
            }
            if (DefModExtensionDroneStation.displayDormantDrones)
            {
                DrawDormantDrones();
            }
        }

        internal void RecallDronesForPacking()
        {
            while (SpawnedDrones.Count > 0)
            {
                var drone = SpawnedDrones[^1];
                if (drone.Spawned)
                {
                    drone.jobs.StopAll();
                    // Job cleanup can leave cargo in hand. Inventory is a separate holder.
                    DropCargo(drone, drone.carryTracker?.innerContainer);
                    DropCargo(drone, drone.inventory?.innerContainer);
                }

                RemoveDroneWithoutLoss(drone);
            }
        }

        private void RemoveDroneWithoutLoss(Pawn_Drone drone)
        {
            // The station already counts deployed modules. Unregister this pawn before
            // DeSpawn reports a loss so no fuel is consumed or created.
            SpawnedDrones.Remove(drone);
            drone.Destroy();
        }

        private static void DropCargo(Pawn_Drone drone, ThingOwner cargo)
        {
            if (cargo == null || cargo.Count == 0) return;
            for (int i = cargo.Count - 1; i >= 0; i--)
            {
                var item = cargo[i];
                if (!StockReservations.Busy(drone.Map, item))
                    cargo.TryDrop(item, drone.Position, drone.Map, ThingPlaceMode.Near, out _,
                        nearPlaceValidator: cell => PlaceThingUtility.CanStackAt(cell, drone.Map, item));
            }
            if (cargo.Count > 0)
                drone.Map.GetComponent<PRFMapComponent>().KeepUnplacedDroneCargo(cargo, drone.Position);
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            dock?.Release();
            dock = null;
            launchSlot = -1;
            launchPending = false;
            base.DeSpawn(mode);
            var drones = SpawnedDrones.ToList();
            for (var i = 0; i < drones.Count; i++)
            {
                drones[i].Destroy();
            }
            if (DroneAllowedArea is DroneArea droneArea)
            {
                //Delete the old Zone
                droneArea.SetMutable(true);
                droneArea.Delete();
            }
            DroneAllowedArea = null;
            coverage.Clear();
            CashedGetCoverageCells = null;
        }

        protected virtual void DrawDormantDrones()
        {
            foreach (var cell in GenAdj.CellsOccupiedBy(this).Take(DronesLeft))
            {
                PRFDefOf.PRFDrone.graphic.DrawFromDef(cell.ToVector3ShiftedWithAltitude(AltitudeLayer.LayingPawn),
                    default, PRFDefOf.PRFDrone);
            }
        }

        public override void DrawGUIOverlay()
        {
            base.DrawGUIOverlay();
            if (lockdown)
            {
                Map.overlayDrawer.DrawOverlay(this, OverlayTypes.ForbiddenBig);
            }
        }

        public abstract Job TryGiveJob(Pawn pawn);

        private CompPowerTrader compPowerTrader;

        internal virtual void ProbeFinished(bool empty) { }
        private bool launchPending;
        private int launchSlot = -1;

        internal bool CanSearchForJobs => Spawned && !lockdown && compPowerTrader?.PowerOn != false;

        internal void SetDroneLockdown(bool blocked)
        {
            lockdown = blocked;
            if (blocked) RecallDrones();
        }

        private void RecallDrones()
        {
            // Repeated commands and an unpowered dock must not restart an
            // approach or docking job already returning to this station.
            for (int i = SpawnedDrones.Count - 1; i >= 0; i--)
            {
                var drone = SpawnedDrones[i];
                if (drone == null || !drone.Spawned || drone.Map != Map ||
                    drone.CurJobDef == PRFDefOf.PRFDrone_ReturnToStation)
                    continue;
                drone.jobs.StartJob(new Job(PRFDefOf.PRFDrone_ReturnToStation, this), JobCondition.InterruptForced);
            }
        }
        internal virtual SearchProgress BeforeDroneLaunch() => SearchProgress.Found;
        internal virtual bool TryAdmitLaunch() => true;

        internal virtual Job FindDroneJob(Pawn pawn, bool launching, out SearchProgress progress)
        {
            var job = TryGiveJob(pawn);
            progress = job == null ? SearchProgress.Exhausted : SearchProgress.Found;
            return job;
        }

        protected override void Tick()
        {
            //Base Tick
            base.Tick();
            //Return if not Spawned
            if (!Spawned) return;

            
            if (SpawnedDrones.Count > 0 && compPowerTrader?.PowerOn == false)
            {
                RecallDrones();
                //return as there is nothing to do if it's off....
                return;
            }
            
            bool pulse = this.IsHashIntervalTick(60);
            if (pulse) RefreshCoverage();

            if (!CanSearchForJobs || DronesLeft <= 0) return;
            int tick = Find.TickManager.TicksGame;
            if (launchSlot > tick) return;
            bool scheduled = launchSlot >= 0;
            if (!scheduled && !(launchPending ? this.IsHashIntervalTick(8) : pulse)) return;

            // Recheck the live work settings and target on a reserved tick.
            bool hasSlot = launchSlot == tick;
            launchSlot = -1;
            var readiness = BeforeDroneLaunch();
            launchPending = readiness == SearchProgress.Pending;
            if (launchPending) return;
            if (readiness == SearchProgress.Exhausted) return;

            if (!hasSlot)
            {
                int slot = Current.Game.GetComponent<PRFGameComponent>().DroneLaunches.Reserve(tick);
                if (slot > tick)
                {
                    launchSlot = slot;
                    return;
                }
            }

            // Only pay for grower validation when this station can actually spawn.
            if (!TryAdmitLaunch())
            {
                launchPending = true;
                return;
            }
            var drone = MakeDrone();
            GenSpawn.Spawn(drone, Position, Map);
            var job = FindDroneJob(drone, true, out var progress);
            if (job != null)
            {
                ProbeFinished(false);
                if (DockKind != DroneDockKind.None)
                    drone.Flight.LaunchTick = lastLaunch = tick;
                job.playerForced = true;
                drone.jobs.StartJob(job);
                return;
            }

            RemoveDroneWithoutLoss(drone);
            launchPending = progress == SearchProgress.Pending;
            if (!launchPending) ProbeFinished(true);
        }

        public void Notify_DroneMayBeLost(Pawn_Drone drone)
        {
            if (!SpawnedDrones.Contains(drone)) return;
            SpawnedDrones.Remove(drone);
            if (drone.Flight.Returned) lastArrival = Find.TickManager.TicksGame;
            Notify_DroneLost();
        }

        //Handel the Range UI
        public override void DrawExtraSelectionOverlays()
        {
            base.DrawExtraSelectionOverlays();
            //Dont Draw if infinite
            if (DefModExtensionDroneStation.SquareJobRadius > 0)
            {
                GenDraw.DrawFieldEdges(CashedGetCoverageCells);
            }

        }

        public override string GetInspectString()
        {
            var builder = new StringBuilder();
            var str = base.GetInspectString();
            if (!string.IsNullOrEmpty(str))
            {
                builder.AppendLine(str);
            }
            builder.Append("PRFDroneStation_NumberOfDrones".Translate(DronesLeft));
            return builder.ToString();
        }


        private static List<Hediff> droneDiffs;

        private Pawn_Drone MakeDrone()
        {
            var drone = (Pawn_Drone)ThingMaker.MakeThing(PRFDefOf.PRFDroneKind.race);
            drone.kindDef = PRFDefOf.PRFDroneKind;
            drone.SetFactionDirect(Faction);
            PawnComponentsUtility.CreateInitialComponents(drone);
            drone.gender = Gender.None;
            drone.ageTracker.AgeBiologicalTicks = 0;
            drone.ageTracker.AgeChronologicalTicks = 0;

            if (droneDiffs == null)
            {
                PawnTechHediffsGenerator.GenerateTechHediffsFor(drone);
                droneDiffs = [..drone.health.hediffSet.hediffs];
            }
            else
            {
                drone.health.hediffSet.hediffs = droneDiffs.ToList();
            }


            drone.Faction.Notify_PawnJoined(drone);
            drone.relations = new Pawn_RelationsTracker(drone);

            //Set Ido for Style Support
            if (ModsConfig.IdeologyActive && Faction.ideos?.PrimaryIdeo is { } ideology)
            {
                drone.ideo = new Pawn_IdeoTracker(drone);
                drone.ideo.SetIdeo(ideology);
            }

            drone.BaseStation = this;
            SpawnedDrones.Add(drone);
            return drone;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref SpawnedDrones, "spawnedDrones", LookMode.Reference);
            Scribe_Values.Look(ref lockdown, "lockdown");
            Scribe_Values.Look(ref DroneGroup, "rfeDroneGroup");
            Scribe_References.Look(ref DroneAllowedArea, "droneAllowedArea");
            //WorkSettings
            Scribe_Collections.Look(ref WorkSettings, "WorkSettings");
            WorkSettings ??= new Dictionary<WorkTypeDef, bool>();
            //init RefuelableComp after a Load
            RefuelableComp ??= GetComp<CompRefuelable>();
        }


        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo g in base.GetGizmos())
                yield return g;
            if (Faction == Faction.OfPlayer)
                yield return new DroneControlCommand(this);
            if (DroneRange == 0)
            {
                yield return new DroneAreaSelector()
                {
                    icon = ContentFinder<Texture2D>.Get("UI/Designators/AreaAllowedExpand"),
                    defaultLabel = droneAreaSelectorLabel,
                    SelectAction = (a) =>
                    {
                        SetDroneArea(a);
                        update_droneAreaSelectorLabel(a);

                    }
                };


            }
            if (Prefs.DevMode)
            {
                yield return new Command_Action()
                {
                    defaultLabel = "DEV: Respawn drones",
                    defaultDesc = "Respawns all Drones",
                    action = () =>
                    {
                        for (var i = SpawnedDrones.Count - 1; i >= 0; i--)
                        {
                            SpawnedDrones[i].Destroy();
                            Notify_DroneGained();
                        }
                    },
                };
            }
        }
    }
}
