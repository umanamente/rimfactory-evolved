using ProjectRimFactory.Common;
using RimWorld;
using System.Collections.Generic;
using Verse;

namespace ProjectRimFactory.AutoMachineTool
{

    public partial class Building_AutoMachineTool : Building_BaseRange<Building_AutoMachineTool>, IRecipeProductWorker
    {

        public override bool ProductLimitationDisable => true;

        public override Graphic Graphic => PackedAssemblerGraphic.For(this) ?? base.Graphic;

        public Building_AutoMachineTool()
        {
            ForcePlace = false;
            ShowProgressBar = false;
            targetEnumrationCount = 0;
        }

        private bool forbidItem = false;

        private SAL_TargetBench salTarget = null;
        private int pausedWorkTicks = -1;
        private SalStartIssue startIssue;

        public override void DrawGUIOverlay()
        {
            base.DrawGUIOverlay();
            if (State == WorkingState.Placing || !IsActive()) return;
            if (salTarget == null || pausedWorkTicks >= 0 || !salTarget.HasReservation)
                MachineOverlay.Draw(this, MachineIssue.Bench);
            else if (State == WorkingState.Ready && startIssue != SalStartIssue.None && salTarget is SAL_TargetWorktable table)
            {
                if (startIssue == SalStartIssue.Bench) MachineOverlay.Draw(this, MachineIssue.Bench);
                else if (table.WaitingBill is { suspended: false, DeletedOrDereferenced: false } && !table.PickupWait.Draw(this))
                    MachineOverlay.Draw(this, startIssue == SalStartIssue.Skill ? MachineIssue.Skill : MachineIssue.Ingredients,
                        order: table.WaitingBill, missing: table.Missing);
            }
        }

        protected override int ElapsedWorkTicks => pausedWorkTicks >= 0 ? pausedWorkTicks : base.ElapsedWorkTicks;

        protected override string ReadyStatus => salTarget == null
            ? "PRF.AutoMachineTool.WaitingForBench".Translate() : base.ReadyStatus;
        protected override string WorkStatusKey => pausedWorkTicks >= 0
            ? "PRF.AutoMachineTool.StatPaused" : base.WorkStatusKey;

        ModExtension_Skills extension_Skills;

        public ModExtension_ModifyProduct ModifyProductExt => def.GetModExtension<ModExtension_ModifyProduct>();

        public int GetSkillLevel(SkillDef skillDef)
        {
            return extension_Skills?.GetExtendedSkillLevel(skillDef, typeof(Building_AutoMachineTool)) ?? SkillLevel ?? 0;
        }

        protected override int? SkillLevel => def.GetModExtension<ModExtension_Tier>()?.skillLevel;

        public override bool Glowable => false;

        public override void ExposeData()
        {
            Scribe_Deep.Look<SAL_TargetBench>(ref salTarget, "salTarget");
            base.ExposeData();
            Scribe_Values.Look(ref pausedWorkTicks, "pausedWorkTicks", -1);
            Scribe_Values.Look<bool>(ref forbidItem, "forbidItem");

        }
        
        internal static Building FindBench(IntVec3 pos, Rot4 rot, Map map, bool includeInstall = false)
        {
            var facing = pos + rot.FacingCell;
            if (!facing.InBounds(map)) return null;
            foreach (var thing in facing.GetThingList(map))
            {
                // A blueprint is a valid placement preview, never a live connection.
                var install = includeInstall ? thing as Blueprint_Install : null;
                var bench = (install == null ? thing : install.ThingToInstall) as Building;
                if (bench == null || (bench is not (Building_WorkTable or Building_ResearchBench)
                    && bench.TryGetComp<CompDeepDrill>() == null)) continue;

                var cell = install == null ? bench.InteractionCell :
                    ThingUtility.InteractionCellWhenAt(bench.def, install.Position, install.Rotation, map);
                if (cell == pos) return bench;
            }
            return null;
        }

        public bool GetTarget(IntVec3 pos, Rot4 rot, Map map, bool spawned = false)
        {
            var bench = FindBench(pos, rot, map);
            if (!spawned || IsTarget(bench)) return bench != null;
            if (salTarget != null) NotifyBenchRemoved();
            if (bench == null) return false;
            salTarget = bench switch
            {
                Building_WorkTable table => new SAL_TargetWorktable(this, pos, map, rot, table),
                Building_ResearchBench research => new SAL_TargetResearch(this, pos, map, rot, research),
                _ => new SAL_TargetDeepDrill(this, pos, map, rot, bench)
            };
            startIssue = SalStartIssue.None;
            CompOutputAdjustable.Visible = salTarget is SAL_TargetWorktable;
            PowerWorkSetting.RangeSettingHide = salTarget is not SAL_TargetWorktable;
            RefreshReservation();
            DisplayChanged();
            return true;
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            if (salTarget == null && State == WorkingState.Working) State = WorkingState.Ready;
            base.SpawnSetup(map, respawningAfterLoad);

            if (salTarget == null && !respawningAfterLoad) GetTarget(Position, Rotation, map, true);
            extension_Skills = def.GetModExtension<ModExtension_Skills>();
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            MapManager.RemoveAfterAction(RefreshReservation);
            if (!GravshipTransfer.Departing && State == WorkingState.Working && salTarget is SAL_TargetWorktable table)
                table.UnbindForMove();
            salTarget?.Free();
            base.DeSpawn(mode);
            salTarget = null;
        }

        public override void PostMapInit()
        {
            base.PostMapInit();
            // Reconcile old saves after all buildings, blueprints and orders have loaded.
            if (salTarget != null && !IsTarget(FindBench(Position, Rotation, Map))) NotifyBenchRemoved();
            if (salTarget == null) GetTarget(Position, Rotation, Map, true);
            else RefreshReservation();
        }

        internal bool IsTarget(Thing bench) => bench != null && salTarget?.TargetInfo().Thing == bench;
        internal Building_WorkTable SettingsBench => (salTarget as SAL_TargetWorktable)?.my_workTable;
        internal bool SettingsBenchBusy => State == WorkingState.Working;

        internal void NotifyBenchRemoved()
        {
            MapManager.RemoveAfterAction(RefreshReservation);
            salTarget.Free();
            // An already completed batch still belongs to the output queue.
            if (State == WorkingState.Working)
            {
                if (salTarget is SAL_TargetWorktable table) table.UnbindForMove();
                ForceReady();
            }
            salTarget = null;
            DisplayChanged();
        }

        internal void PackWithBench()
        {
            if (!Spawned || !def.Minifiable) return;
            var map = Map;
            var orders = map.designationManager;
            if (orders.DesignationOn(this, DesignationDefOf.Deconstruct) != null) return;

            // A queued or active haul already targets the standing assembler. Let its
            // worker pack it. Unclaimed install blueprints follow the packed item.
            if (map.reservationManager.IsReserved(this) &&
                (InstallBlueprintUtility.ExistingBlueprintFor(this) != null ||
                 orders.DesignationOn(this, DesignationDefOf.Uninstall) != null)) return;

            orders.TryRemoveDesignationOn(this, DesignationDefOf.Uninstall);
            this.Uninstall();
        }

        internal bool IsResearching(Thing bench) =>
            State == WorkingState.Working && salTarget is SAL_TargetResearch && IsTarget(bench);

        internal void NotifyBenchConditionChanged()
        {
            // The repair job still owns the bench inside Notify_Repaired.
            if (SAL_TargetBench.NeedsWorker(salTarget.TargetInfo().Thing)) RefreshReservation();
            else MapManager.NextAction(RefreshReservation);
        }

        internal void RefreshReservation()
        {
            if (!Spawned || salTarget?.TargetInfo().Thing is not Building bench || bench.Map != Map) return;

            bool reserved = salTarget.HasReservation;
            salTarget.Reserve();
            if (reserved != salTarget.HasReservation) DisplayChanged();
            if (salTarget.HasReservation) return;
            if (!SAL_TargetBench.NeedsWorker(bench)) MapManager.AfterAction(30, RefreshReservation);

            // Retain the current bill and inputs until a repair or a cancelled order lets us resume.
            if (pausedWorkTicks < 0 && State == WorkingState.Working && salTarget is SAL_TargetWorktable)
            {
                pausedWorkTicks = ElapsedWorkTicks;
                DisplayChanged();
                ClearActions();
                CleanupWorkingEffect();
                MapManager.AfterAction(30, StartWork);
            }
        }

        protected override void StartWork()
        {
            if (pausedWorkTicks >= 0 && State == WorkingState.Working && Spawned)
            {
                if (salTarget is not SAL_TargetWorktable table || !table.CanResumeBill())
                {
                    ForceReady();
                    return;
                }

                // The power network may reconnect the bench several ticks after the repair.
                if (!table.HasReservation || !IsActive() || !table.my_workTable.CurrentlyUsableForBills())
                {
                    MapManager.AfterAction(30, StartWork);
                    return;
                }

                RestoreWorkTicks(pausedWorkTicks);
                pausedWorkTicks = -1;
                DisplayChanged();
            }
            base.StartWork();
        }

        protected override void Reset()
        {
            if (State != WorkingState.Ready || startIssue != SalStartIssue.None) DisplayChanged();
            startIssue = SalStartIssue.None;
            pausedWorkTicks = -1;
            salTarget?.Reset(State);

            base.Reset();
        }

        protected override void CleanupWorkingEffect()
        {
            base.CleanupWorkingEffect();
            salTarget?.CleanupWorkingEffect(MapManager);
        }

        protected override void CreateWorkingEffect()
        {
            base.CreateWorkingEffect();
            salTarget?.CreateWorkingEffect(MapManager);
        }



        protected override TargetInfo ProgressBarTarget()
        {
            return salTarget?.TargetInfo() ?? TargetInfo.Invalid;
        }

        protected override void Ready()
        {
            if (Spawned && salTarget == null) GetTarget(Position, Rotation, Map, true);
            var previous = startIssue;
            base.Ready();
            if (startIssue != previous || State == WorkingState.Working) DisplayChanged();
        }

        protected override void Placing()
        {
            // Leave the full meter visible until the first output attempt. Repeated
            // retries on a blocked cell must not invalidate the section again.
            bool blocked = PlacementFailed;
            base.Placing();
            if (State != WorkingState.Placing || blocked != PlacementFailed) DisplayChanged();
        }

        /// <summary>
        /// Try to start a new Bill to work on
        /// </summary>
        /// <param name="target"></param>
        /// <param name="workAmount"></param>
        /// <returns></returns>
        protected override bool TryStartWorking(out Building_AutoMachineTool target, out float workAmount)
        {
            target = this;
            workAmount = 0;

            //Return if not ready
            startIssue = SalStartIssue.None;
            if (salTarget is not { HasReservation: true }) return false;
            if (!salTarget.Ready())
            {
                if (salTarget is SAL_TargetWorktable { my_workTable: { } bench } &&
                    !bench.CurrentlyUsableForBills() && bench.billStack.AnyShouldDoNow)
                    startIssue = SalStartIssue.Bench;
                return false;
            }
            if (salTarget.TryStartWork(out workAmount)) return true;
            if (salTarget is SAL_TargetWorktable table) startIssue = table.Issue;
            return false;
        }

        protected override bool FinishWorking(Building_AutoMachineTool _, out List<Thing> outputProducts)
        {
            salTarget.WorkDone(out outputProducts);
            return true;
        }

        public override IntVec3 OutputCell()
        {
            return CompOutputAdjustable.CurrentCell;
        }
        
        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (var g in base.GetGizmos())
            {
                yield return g;
            }
        }

        public Room GetRoom(RegionType type)
        {
            return RegionAndRoomQuery.GetRoom(this, type);
        }


        protected override bool WorkInterruption(Building_AutoMachineTool _)
        {
            //Interrupt if worktable changed or is null
            if (salTarget is not { HasReservation: true } || !IsTarget(FindBench(Position, Rotation, Map)))
            {
                return true;
            }
            //Interrupt if worktable is not ready for work
            return !salTarget.Ready();
        }

    }

}
