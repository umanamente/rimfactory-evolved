using ProjectRimFactory.Common;
using ProjectRimFactory.AnimalStation;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using Verse.AI;
using static ProjectRimFactory.AutoMachineTool.Ops;

namespace ProjectRimFactory.AutoMachineTool
{
    public class Building_Slaughterhouse : Building_BaseRange<Pawn>, ISlaughterhouse
    {

        public Dictionary<ThingDef, SlaughterSettings> Settings => slaughterSettings;

        private Dictionary<ThingDef, SlaughterSettings> slaughterSettings = new();

        // Saves made before this option existed keep the machine's own limits.
        private bool useColonyRules;
        public bool UseColonyRules { get => useColonyRules; set => useColonyRules = value; }

        public override bool ProductLimitationDisable => true;

        // Old saves may have an animal in the original 400-work cycle.
        // New cycles store their duration in ticks in the existing machine save data.
        private bool LegacyCycle => TotalWorkAmount == FarmCycle.LegacyWork;
        protected override float WorkAmountPerTick => LegacyCycle ? base.WorkAmountPerTick : 1f;

        private IntVec3[] drops = [];
        private ThingDef blood;
        private bool scorched;
        private readonly HashSet<ThingDef> warnedSpecies = new();

        internal void WarnUnknown(ThingDef species)
        {
            if (warnedSpecies.Add(species))
                Messages.Message("RFE.Slaughter.UnknownAlert".Translate(species.LabelCap),
                    this, MessageTypeDefOf.CautionInput, historical: false);
        }

        internal bool Scorched => scorched && this.IsBrokenDown();

        protected override bool IsActive()
        {
            // The damaged machine may eject its final carcass but cannot start a new job.
            if (State == WorkingState.Placing && Scorched) return Spawned && OutputCell().InBounds(Map);
            return base.IsActive() && !this.IsBrokenDown();
        }

        protected override void ReceiveCompSignal(string signal)
        {
            base.ReceiveCompSignal(signal);
            // A later, unrelated breakdown must not bring back the scorch marks.
            if (signal == CompBreakdownable.BreakdownSignal) scorched = false;
        }

        protected override void CreateWorkingEffect()
        {
            // The hatch replaces the progress bar over the animal's original cell.
            if (Working == null) return;
            SlaughterVisuals.Track(Working, this);
            blood = Working.IsMutant ? Working.mutant.Def.bloodDef ?? Working.RaceProps.BloodDef : Working.RaceProps.BloodDef;
            drops = blood != null && this is not Building_ArmoredSlaughterhouse ? PlanDrops(Working) : [];
        }

        protected override void StartWork()
        {
            base.StartWork();
            if (State != WorkingState.Working || LegacyCycle || drops.Length == 0) return;
            // StartWork also runs on the first tick after loading. Never replay
            // a past impact, even if a cleaner has already removed the stains.
            for (int burst = 0; burst < 2; burst++)
            {
                int delay = FarmCycle.ImpactTick((int)TotalWorkAmount, burst) - ElapsedWorkTicks;
                if (delay > 0) MapManager.AfterAction(delay, ScatterBlood);
                else if (delay == 0) ScatterBlood();
            }
        }

        public override void PostMapInit()
        {
            base.PostMapInit();
            // StartWork runs on the next tick. Restore the pose even if loaded paused.
            if (State == WorkingState.Working) CreateWorkingEffect();
        }

        protected override void CleanupWorkingEffect()
        {
            sample = default;
            MapManager?.RemoveAfterAction(ScatterBlood);
            drops = [];
            blood = null;
            if (Working != null) SlaughterVisuals.Release(Working, this);
            base.CleanupWorkingEffect();
        }

        internal bool Moving(Pawn pawn, out FarmCycle.Pose pose)
        {
            pose = default;
            if (State != WorkingState.Working || pawn != Working || !Spawned || !pawn.Spawned ||
                pawn.Dead || pawn.Map != Map || !IsActive()) return false;
            float handling = LegacyCycle ? TotalWorkAmount / base.WorkAmountPerTick
                : TotalWorkAmount - FarmCycle.ProcessingTicks;
            pose = FarmCycle.At(ElapsedWorkTicks, handling);
            return true;
        }

        private FarmCycle.DrawSample sample;

        internal bool DrawingPose(Pawn pawn, out FarmCycle.Pose pose)
        {
            if (pawn != Working || !sample.Matches(Time.frameCount, pawn.thingIDNumber))
                return Moving(pawn, out pose);
            pose = sample.Pose;
            return true;
        }

        public override void DynamicDrawPhaseAt(DrawPhase phase, Vector3 drawLoc, bool flip = false)
        {
            base.DynamicDrawPhaseAt(phase, drawLoc, flip);
            if (phase == DrawPhase.EnsureInitialized)
            {
                // All visible things finish this phase on the main thread before
                // workers read the frame's count and individual positions.
                sample = default;
                var pawn = Working;
                if (pawn == null || MapManager == null || !Moving(pawn, out var pose) ||
                    !SlaughterVisuals.Owns(this, pawn)) return;
                int frame = Time.frameCount;
                sample = new(frame, pawn.thingIDNumber, pose);
                if (!pose.CarryingFullSize || !MapManager.VisibleCarries.CanReachThreshold) return;
                // The animal's cell can be off screen while the station is visible.
                pawn.Drawer.renderer.EnsureGraphicsInitialized();
                MapManager.VisibleCarries.Include(frame);
            }
            else if (phase == DrawPhase.ParallelPreDraw && sample.Pose.CarryingFullSize &&
                     MapManager.VisibleCarries.PrepareInParallel)
            {
                var pawn = Working;
                var held = SlaughterVisuals.CarryPosition(pawn.DrawPos, drawLoc, sample.Pose.Pull);
                pawn.Drawer.renderer.DynamicDrawPhaseAt(phase, held);
            }
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            base.DrawAt(drawLoc, flip);
            if (Scorched) SlaughterVisuals.DrawScorch(drawLoc);
            if (Working == null || !DrawingPose(Working, out var pose)) return;
            SlaughterVisuals.Draw(this, drawLoc, Working, pose);
            if (pose.Closed > 0 && drops.Length > 0)
                SlaughterVisuals.Spray(drawLoc, drops, blood, ElapsedWorkTicks, (int)TotalWorkAmount);
        }

        public override string GetInspectString()
        {
            string text = base.GetInspectString();
            if (!Spawned) return text;
            string rules = (useColonyRules ? "RFE.Slaughter.ColonyState" : "RFE.Slaughter.OwnState").Translate();
            return text.NullOrEmpty() ? rules : text.TrimEnd() + "\n" + rules;
        }

        public override IntVec3 OutputCell()
        {
            return CompOutputAdjustable.CurrentCell;
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            MapManager.VisibleCarries.Register(thingIDNumber);

            if (!PowerWorkSetting.Props.allowManualRangeTypeChange)
            {
                PowerWorkSetting.RangeTypeRot = Rotation;
            }

        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            MapManager.VisibleCarries.Unregister(thingIDNumber);
            base.DeSpawn(mode);
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (var g in base.GetGizmos())
            {
                yield return g;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref scorched, "rfeScorched");
            Scribe_Values.Look(ref useColonyRules, "rfeColonyRules");
            Scribe_Collections.Look(ref slaughterSettings, "slaughterSettings", LookMode.Def, LookMode.Deep);
        }

        protected override void Reset()
        {
            if (Working?.jobs?.curJob?.def == JobDefOf.Wait_MaintainPosture)
            {
                Working.jobs.EndCurrentJob(JobCondition.InterruptForced, true);
            }
            base.Reset();
        }
        
        private HashSet<Pawn> ShouldSlaughterPawns()
        {
            var groups = new Dictionary<(ThingDef Def, Gender Gender, bool Adult), List<Pawn>>();
            foreach (var pawn in Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer))
            {
                if (!slaughterSettings.TryGetValue(pawn.def, out var settings) || !settings.doSlaughter) continue;
                var key = (pawn.def, pawn.gender, pawn.IsAdult());
                if (!groups.TryGetValue(key, out var animals)) groups.Add(key, animals = new());
                animals.Add(pawn);
            }

            var result = new HashSet<Pawn>();
            foreach (var (group, animals) in groups)
            {
                var settings = slaughterSettings[group.Def];
                result.UnionWith(PopulationQuota.Select(animals, settings.KeepCount(group.Gender, group.Adult),
                    group.Adult, pawn =>
                        (settings.hasBonds || !HerdCount.IsBonded(pawn))
                        && (settings.pregnancy || !HerdCount.IsPregnant(pawn))
                        && (settings.trained || !HerdCount.IsTrained(pawn)),
                    pawn => pawn.ageTracker.AgeChronologicalTicks));
            }
            return result;
        }

        // The game rebuilds its list when an animal arrives, leaves or gets a new limit, but not when
        // one grows up, becomes pregnant or bonds. Neither do the two check boxes of its window.
        private const int ColonyRefreshTicks = 250;
        private int nextColonyRefresh;

        private Pawn ColonyTarget(List<Pawn> animals)
        {
            if (animals.Count == 0) return null;
            var rules = Map.autoSlaughterManager;
            int now = GenTicks.TicksGame;
            bool fresh = now >= nextColonyRefresh;
            if (fresh) Refresh();
            var target = Find();
            if (target == null || fresh) return target;
            // Never take an animal that has been protected since the last update.
            Refresh();
            return Find();

            void Refresh()
            {
                rules.Notify_ConfigChanged();
                nextColonyRefresh = now + ColonyRefreshTicks;
            }

            // The second check respects an order to release the animal to the wild.
            Pawn Find()
            {
                var surplus = rules.AnimalsToSlaughter;
                return animals.FirstOrDefault(p => surplus.Contains(p) && p.ShouldBeSlaughtered());
            }
        }

        protected override bool WorkInterruption(Pawn working)
        {
            return working == null || working.Dead || !working.Spawned || working.Map != Map || StockReservations.Busy(Map, working);
        }

        protected override bool TryStartWorking(out Pawn target, out float workAmount)
        {
            workAmount = FarmCycle.Duration(PowerWorkSetting.GetSpeedFactor());
            target = null;
            var animals = GetTargetCells()
                .Where(c => c.InBounds(Map))
                .SelectMany(c => c.GetThingList(Map))
                .OfType<Pawn>()
                .Where(p => useColonyRules || slaughterSettings.ContainsKey(p.def))
                .Where(p => !SlaughterVisuals.Claimed(p) && !StockReservations.Busy(Map, p))
                .ToList();
            if (animals.Count == 0)
            {
                return false;
            }
            if (useColonyRules)
            {
                target = ColonyTarget(animals);
            }
            else
            {
                var targets = ShouldSlaughterPawns();
                target = animals.FirstOrDefault(targets.Contains);
            }
            if (target != null)
            {
                if ((SlaughterEffects.Predict(target) & SlaughterEffect.Unknown) != 0)
                    WarnUnknown(target.def);
                PawnUtility.ForceWait(target, 15000, null, true);
                // Claim immediately, before another overlapping station scans this tick.
                SlaughterVisuals.Track(target, this);
            }
            return target != null;
        }

        private IntVec3[] PlanDrops(Pawn pawn)
        {
            // Rebuild the same perimeter pattern after loading between bursts.
            var cells = GenAdj.CellsAdjacent8Way(this)
                .Where(c => c != pawn.Position && c.InBounds(Map) && c.WalkableByAny(Map))
                .ToList();
            if (cells.Count == 0) return [];
            int seed = Gen.HashCombineInt(thingIDNumber, pawn.thingIDNumber);
            int count = Mathf.Max(Mathf.FloorToInt(pawn.BodySize * 8f + Rand.ValueSeeded(seed)), 1);
            int start = Rand.RangeSeeded(0, cells.Count, ~seed);
            var pattern = new IntVec3[count];
            for (int i = 0; i < count; i++)
                pattern[i] = cells[(start + i * cells.Count / count) % cells.Count];
            return pattern;
        }

        private void ScatterBlood()
        {
            if (State != WorkingState.Working || !IsActive() || WorkInterruption(Working)) return;
            // Alternate destinations so both bursts spread in different directions.
            int first = ElapsedWorkTicks == FarmCycle.ImpactTick((int)TotalWorkAmount, 1) ? 1 : 0;
            string source = Working.LabelIndefinite();
            for (int i = first; i < drops.Length; i += LegacyCycle ? 1 : 2)
            {
                if (drops[i] != Working.Position)
                    FilthMaker.TryMakeFilth(drops[i], Map, blood, out _, source, shouldPropagate: false);
            }
        }

        protected override bool FinishWorking(Pawn working, out List<Thing> outputProducts)
        {
            if (working.jobs?.curJob?.def == JobDefOf.Wait_MaintainPosture)
            {
                working.jobs.EndCurrentJob(JobCondition.InterruptForced, true);
            }
            if (LegacyCycle) ScatterBlood();
            if (Map.designationManager.DesignationOn(working, DesignationDefOf.Slaughter) == null)
                Map.designationManager.AddDesignation(new Designation(working, DesignationDefOf.Slaughter));
            if (SlaughterChamber.Kill(this, working) && Spawned)
            {
                // Internal damage is applied once even when several effects fire.
                HitPoints = Math.Max(1, HitPoints - MaxHitPoints / 4);
                Map.listerBuildingsRepairable.Notify_BuildingTookDamage(this);
                var mechanism = GetComp<CompBreakdownable>();
                if (!mechanism.BrokenDown) mechanism.DoBreakdown();
                scorched = true;
            }
            outputProducts = [];
            if (working.Corpse is not { Destroyed: false } corpse || !Spawned) return true;
            if (StockReservations.Busy(Map, corpse)) return true;
            if (corpse.Spawned) corpse.DeSpawn();
            corpse.SetForbidden(false);
            outputProducts.Add(corpse);
            return true;
        }

    }

}
