using RimWorld;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.Common;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Drones
{
    public abstract class Building_WorkGiverDroneStation : Building_DroneStation
    {
        public Dictionary<WorkTypeDef, bool> WorkSettingsDict => WorkSettings;

        private DroneGrowerSearch field;
        private DroneGrowerRequest launchSearch;
        private bool? launchCandidate;
        private DroneLaunchRetry retry;
        private PauseGrid<Zone_Growing> farms;

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            if (!WorkSettings.ContainsKey(WorkTypeDefOf.Growing)) return;
            farms = map.GetComponent<PRFMapComponent>().DroneFarms;
            farms.Subscribe(Current.Game.GetComponent<PRFGameComponent>().PauseCaches, map.cellIndices.NumGridCells);
        }

        internal virtual DroneFieldIndex CreateFieldIndex() => new DroneFieldMasks();

        private void ClearField()
        {
            launchSearch?.Cancel();
            launchSearch = null;
            field?.Cancel();
            field = null;
            foreach (var drone in SpawnedDrones)
            {
                drone.GrowerSearch?.Cancel();
                drone.GrowerSearch = null;
            }
        }

        internal override void ProbeFinished(bool empty)
        {
            if (empty)
            {
                var hints = WorkSignature();
                retry.Empty(Find.TickManager.TicksGame, hints.Work, hints.Quiet, field?.LargeArea == true, hints.Haul);
            }
            else retry = default;
        }

        private SearchProgress ProbeReadiness()
        {
            int tick = Find.TickManager.TicksGame;
            if (!retry.Waiting(tick) || HasLocalFire()) return SearchProgress.Found;
            var hints = WorkSignature();
            if (retry.Due(tick, hints.Work, hints.Haul)) return SearchProgress.Found;
            launchSearch?.FinishAttempt(null);
            return SearchProgress.Exhausted;
        }

        private bool HasLocalFire()
        {
            if (!WorkSettings.TryGetValue(WorkTypeDefOf.Firefighter, out bool enabled) || !enabled) return false;
            foreach (var fire in Map.listerThings.ThingsInGroup(ThingRequestGroup.Fire))
                if (fire.Spawned && (DroneAllowedArea == null || DroneAllowedArea[fire.Position])) return true;
            return false;
        }

        // Cheap wake-up hints only. A timeout also covers changes in storage
        // priority, reservations, weather or work supplied by other mods.
        private (int Work, int Haul, bool Quiet) WorkSignature()
        {
            var area = DroneAllowedArea;
            bool potential = false;
            int haul = 0;
            int readyFilth = 0;
            int value = CoverageVersion * 397 ^ (area?.ID ?? -1);
            value = value * 397 ^ DroneGrowerSearch.AreaRevision(area);
            foreach (var (type, enabled) in WorkSettings)
            {
                if (!enabled) continue;
                value = value * 397 ^ type.shortHash;
                if (type == WorkTypeDefOf.Cleaning) Include(Map.listerFilthInHomeArea.FilthInHomeArea);
                if (type == WorkTypeDefOf.Hauling)
                {
                    int before = value;
                    Include(Map.listerHaulables.ThingsPotentiallyNeedingHauling());
                    haul = value ^ before;
                    value = before;
                    Include(Map.listerThings.ThingsInGroup(ThingRequestGroup.Blueprint));
                }
                if (type == WorkTypeDefOf.PlantCutting)
                {
                    IncludeOrders(DesignationDefOf.CutPlant);
                    IncludeOrders(DesignationDefOf.HarvestPlant);
                    IncludeOrders(DesignationDefOf.ExtractTree);
                }
                if (type.defName == "BasicWorker") IncludeOrders(DesignationDefOf.Flick);
            }
            return (value * 397 ^ readyFilth, haul, !potential);

            void IncludeOrders(DesignationDef def)
            {
                if (def == null) return;
                var orders = Map.designationManager.designationsByDef[def];
                if (orders.Count > 64) potential = true;
                int end = System.Math.Max(0, orders.Count - 64);
                for (int i = orders.Count - 1; i >= end; i--)
                    if (orders[i].target.Thing is { } thing) IncludeLocal(thing);
            }

            void Include(ICollection<Thing> items)
            {
                // Map-wide counts change whenever any worker finishes a job.
                // Use only local identities and positions, independent of order.
                const int limit = 512;
                if (items.Count > limit) potential = true;
                if (items is List<Thing> list)
                {
                    int end = System.Math.Max(0, list.Count - limit);
                    for (int i = list.Count - 1; i >= end; i--) IncludeLocal(list[i]);
                    return;
                }
                // A large moving sample of the haulables set is a poor hint.
                if (items.Count > limit) return;
                if (items is HashSet<Thing> set)
                {
                    foreach (var item in set) IncludeLocal(item);
                    return;
                }
                foreach (var item in items) IncludeLocal(item);
            }

            void IncludeLocal(Thing item)
            {
                if (!item.Spawned || area != null && !area[item.Position]) return;
                potential = true;
                value ^= item.thingIDNumber * 397 ^ item.Position.GetHashCode();
                // WorkGiver_CleanFilth starts accepting dirt after 600 ticks.
                // Use this transition as a hint, never a veto for modded jobs.
                if (item is Filth { TicksSinceThickened: >= 600 }) readyFilth++;
            }
        }

        internal bool GrowingEnabled => WorkSettings.TryGetValue(WorkTypeDefOf.Growing, out bool enabled) && enabled;
        internal bool IsSleeping => CachedSleepTimeList.Length != 0
            && System.Array.IndexOf(CachedSleepTimeList, GenLocalDate.HourOfDay(this)) >= 0;
        internal IReadOnlyList<IntVec3> GrowingCoverage => CashedGetCoverageCells;

        internal override SearchProgress BeforeDroneLaunch()
        {
            launchCandidate = null;
            if (IsSleeping) return SearchProgress.Exhausted;
            if (!GrowingEnabled)
            {
                if (field != null) ClearField();
                foreach (var setting in WorkSettings)
                    if (setting.Value) return ProbeReadiness();
                return SearchProgress.Exhausted;
            }

            launchSearch ??= new DroneGrowerRequest(field ??= new DroneGrowerSearch(this));
            // All enabled work types have the same pawn priority. Only defer
            // the leading grower scans; ties and emergencies need the pawn.
            var growing = WorkTypeDefOf.Growing;
            bool otherWork = false;
            bool cutting = false;
            foreach (var (type, enabled) in WorkSettings)
            {
                if (!enabled) continue;
                if (StaticEmergencyWorkTypes.EmergencyWorkTypes.Contains(type)) return SearchProgress.Found;
                if (type == growing) continue;
                if (type.naturalPriority >= growing.naturalPriority) return SearchProgress.Found;
                if (type == WorkTypeDefOf.PlantCutting) cutting = true;
                else otherWork = true;
            }

            foreach (var def in growing.workGiversByPriority)
            {
                var worker = def.Worker;
                if (!DroneGrowerAttempt.IsSupported(worker))
                {
                    // These two vanilla scanners can sit between harvest and
                    // sow. Never infer emptiness for a subclass or mod giver.
                    if (worker.GetType() == typeof(WorkGiver_PlantSeed) && NoLocalTargets(ThingRequestGroup.Seed)
                        || worker.GetType() == typeof(WorkGiver_Replant) && NoLocalTargets(ThingRequestGroup.Blueprint))
                        continue;
                    return SearchProgress.Found;
                }
                bool sowing = worker is WorkGiver_GrowerSow;
                var status = launchSearch.Request(sowing);
                if (status == SearchProgress.Found) launchCandidate = sowing;
                if (status != SearchProgress.Exhausted) return status;
            }
            if (otherWork || cutting && HasCuttingWork(WorkTypeDefOf.PlantCutting)) return ProbeReadiness();
            launchSearch.FinishAttempt(null);
            return SearchProgress.Exhausted;
        }

        internal override bool TryAdmitLaunch() =>
            launchCandidate is not bool sowing || launchSearch.PrepayValidation(sowing);

        private bool HasCuttingWork(WorkTypeDef type)
        {
            // Only the two stock workers are fully covered by these orders.
            foreach (var def in type.workGiversByPriority)
            {
                var worker = def.Worker.GetType();
                if (worker != typeof(WorkGiver_PlantsCut) && worker != typeof(WorkGiver_ExtractTree)) return true;
            }
            var orders = Map.designationManager.designationsByDef;
            return orders[DesignationDefOf.CutPlant].Count != 0 || orders[DesignationDefOf.HarvestPlant].Count != 0
                || DesignationDefOf.ExtractTree != null && orders[DesignationDefOf.ExtractTree].Count != 0;
        }

        private bool NoLocalTargets(ThingRequestGroup group)
        {
            var area = DroneAllowedArea;
            var targets = Map.listerThings.ThingsInGroup(group);
            // For a large list let the normal work giver decide immediately.
            if (targets.Count > 32) return false;
            foreach (var target in targets)
            {
                if (area == null || area.TrueCount == 0 || !target.Spawned || area[target.Position]) return false;
            }
            return true;
        }

        public override Job TryGiveJob(Pawn pawn) => FindDroneJob(pawn, false, out _);

        internal override Job FindDroneJob(Pawn pawn, bool launching, out SearchProgress progress)
        {
            progress = SearchProgress.Exhausted;
            if (!CanSearchForJobs || IsSleeping) return null;
            if (pawn.workSettings == null || pawn is Pawn_Drone { WorkSettingsInitialized: false })
            {
                pawn.workSettings = new Pawn_WorkSettings(pawn);
                pawn.workSettings.EnableAndInitialize();
                pawn.workSettings.DisableAll();
                if (pawn is Pawn_Drone initializedDrone) initializedDrone.WorkSettingsInitialized = true;
            }

            bool allowsEmergency = false;
            foreach (var (def, enabled) in WorkSettings)
            {
                int priority = enabled ? 3 : 0;
                if (pawn.workSettings.GetPriority(def) != priority) pawn.workSettings.SetPriority(def, priority);
                if (enabled && StaticEmergencyWorkTypes.EmergencyWorkTypes.Contains(def)) allowsEmergency = true;
            }

            var giver = new JobGiver_Work { emergency = true };
            var job = allowsEmergency ? giver.TryIssueJobPackage(pawn, default).Job : null;
            if (job != null)
            {
                progress = SearchProgress.Found;
                return job;
            }

            giver.emergency = false;
            if (!GrowingEnabled || pawn is not Pawn_Drone drone || drone.BaseStation != this)
            {
                job = giver.TryIssueJobPackage(pawn, default).Job;
                progress = job == null ? SearchProgress.Exhausted : SearchProgress.Found;
                return job;
            }

            field ??= new DroneGrowerSearch(this);
            var search = launching ? launchSearch ??= new DroneGrowerRequest(field)
                : drone.GrowerSearch ??= new DroneGrowerRequest(field);
            using var attempt = new DroneGrowerAttempt(pawn, search);
            job = giver.TryIssueJobPackage(pawn, default).Job;
            if (job != null && attempt.Offered.IsValid) field.Assigned(drone, job, attempt.Offered);
            search.FinishAttempt(job == null ? attempt.PausedAt : null);
            progress = job != null ? SearchProgress.Found
                : attempt.PausedAt.HasValue ? SearchProgress.Pending : SearchProgress.Exhausted;
            return job;
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            farms?.Unsubscribe();
            farms = null;
            retry = default;
            ClearField();
            base.DeSpawn(mode);
        }
    }
}
