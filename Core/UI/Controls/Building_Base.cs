using ProjectRimFactory.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using static ProjectRimFactory.AutoMachineTool.Ops;

namespace ProjectRimFactory.AutoMachineTool
{
    public enum WorkingState
    {
        Ready,
        Working,
        Placing
    }

    public interface IProductOutput
    {
        IntVec3 OutputCell();
    }

    // Machine speed is stored in tenths of the unit displayed in the info card.
    internal interface ITenthsSpeedDisplay { }

    public abstract class Building_Base<T> : PRF_Building, IProductOutput, ITenthsSpeedDisplay where T : Thing
    {
        private WorkingState state;
        protected T working;
        protected List<Thing> Products = [];
        private bool placementFailed;
        private float totalWorkAmount;
        private int workStartTick;
        [Unsaved]
        private int finishTick;
        [Unsaved]
        private Effecter progressBar;
        [Unsaved]
        protected bool ShowProgressBar = true;
        [Unsaved]
        protected bool ReadyOnStart = false;
        [Unsaved] 
        private const int StartCheckIntervalTicks = 30;

        protected CompOutputAdjustable CompOutputAdjustable;


        public override void PostMake()
        {
            base.PostMake();
            CompOutputAdjustable = GetComp<CompOutputAdjustable>();
        }

        protected MapTickManager MapManager { get; private set; }

        public override Thing GetThingBy(Func<Thing, bool> optionalValidator = null)
        {
            foreach (var thing in Products)
            {
                if ((optionalValidator is null || optionalValidator(thing)) && !StockReservations.Busy(Map, thing))
                {
                    Products.Remove(thing);
                    return thing;
                }
            }
            return null;
        }

        protected WorkingState State
        {
            get => state;
            set
            {
                state = value;
                if (this is Building_BaseMachine<Thing> device) device.Transit?.Changed();
            }
        }

        protected T Working => working;
        protected float TotalWorkAmount => totalWorkAmount;
        protected bool PlacementFailed => placementFailed;
        
        // Capture virtual methods once on first use. Delegates are local to
        // this machine and are never part of its save data.
        private Action readyCallback, placingCallback, checkWorkCallback, startWorkCallback, finishWorkCallback;
        private Action ReadyCallback => readyCallback ??= Ready;
        protected Action PlacingCallback => placingCallback ??= Placing;
        protected Action CheckWorkCallback => checkWorkCallback ??= CheckWork;
        protected Action StartWorkCallback => startWorkCallback ??= StartWork;
        protected Action FinishWorkCallback => finishWorkCallback ??= FinishWork;

        protected virtual void ClearActions()
        {
            MapManager.RemoveAfterAction(ReadyCallback);
            ClearWorkActions();
        }

        protected void ClearWorkActions()
        {
            MapManager.RemoveAfterAction(PlacingCallback);
            MapManager.RemoveAfterAction(CheckWorkCallback);
            MapManager.RemoveAfterAction(StartWorkCallback);
            MapManager.RemoveAfterAction(FinishWorkCallback);
        }

        protected bool ClearingActions { get; private set; }

        private void ResetAndClearActions()
        {
            ClearingActions = true;
            try { Reset(); }
            finally { ClearingActions = false; }
            ClearActions();
        }

        /// <summary>
        /// The mode to use for saving/loading `working` for this class.
        ///   Use LookMode.Deep if no one else saves the object (e.g. if
        ///   the object is not spawned). Use LookMode.Reference if some
        ///   other source also saves the item - a spawned item is saved
        ///   by the map.
        /// </summary>
        protected virtual LookMode WorkingLookMode => LookMode.Reference;

        protected virtual LookMode ProductsLookMode => LookMode.Deep;

        public override void ExposeData()
        {
            base.ExposeData();

            Scribe_Values.Look(ref state, "workingState", WorkingState.Ready);
            Scribe_Values.Look(ref totalWorkAmount, "totalWorkAmount", 0f);
            Scribe_Values.Look(ref workStartTick, "workStartTick", 0);
            Scribe_Collections.Look<Thing>(ref Products, "products", ProductsLookMode);
            if (WorkingLookMode == LookMode.Deep)
            {
                Scribe_Deep.Look<T>(ref working, "working");
            }
            else if (WorkingLookMode == LookMode.Reference)
            {
                Scribe_References.Look<T>(ref working, "working");
            }
        }

        public override void PostMapInit()
        {
            base.PostMapInit();
            Products ??= [];
            if (working == null && State == WorkingState.Working)
                ForceReady();
            if (Products.Count == 0 && State == WorkingState.Placing)
                ForceReady();
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            MapManager = map.GetComponent<MapTickManager>();
            CompOutputAdjustable = GetComp<CompOutputAdjustable>();
            if (ReadyOnStart) // No check for respawning after load?
            {
                State = WorkingState.Ready;
                Reset();
                MapManager.AfterAction(Rand.Range(0, StartCheckIntervalTicks), ReadyCallback);
            }
            else
            {
                switch (State)
                {
                    case WorkingState.Ready:
                        MapManager.AfterAction(Rand.Range(0, StartCheckIntervalTicks), ReadyCallback);
                        break;
                    case WorkingState.Working:
                        MapManager.NextAction(StartWorkCallback);
                        break;
                    case WorkingState.Placing:
                        MapManager.NextAction(PlacingCallback);
                        break;
                }
            }
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            if (!GravshipTransfer.Departing)
            {
                ResetAndClearActions();
            }
            
            base.DeSpawn(mode);
        }

        protected virtual bool IsActive()
        {
            if (Destroyed || !Spawned)
            {
                return false;
            }

            //Check if Output is in Bounds
            return OutputCell().InBounds(Map);
        }

        protected virtual void Reset()
        {
            placementFailed = false;
            if (State != WorkingState.Ready && Products.Count != 0)
            {
                Products.ForEach(t =>
                {
                    if (t is null || t.Destroyed || (t.Spawned && StockReservations.Busy(Map, t))) return;
                    if (t.Spawned)
                    {
                        t.DeSpawn();
                    }
                    if (!PlaceThingUtility.TryPlaceNear(t, Position, Map))
                        Map.GetComponent<PRFMapComponent>().KeepProduct(this, t, Position);
                });
            }
            CleanupWorkingEffect();
            State = WorkingState.Ready;
            totalWorkAmount = 0;
            workStartTick = 0;
            finishTick = 0;
            working = null;
            Products.Clear();
        }

        protected void ForceReady()
        {
            ResetAndClearActions();
            MapManager.NextAction(ReadyCallback);
        }

        protected virtual void CleanupWorkingEffect()
        {
            progressBar?.Cleanup();
            progressBar = null;
        }

        protected virtual void CreateWorkingEffect()
        {
            CleanupWorkingEffect();
            if (ShowProgressBar)
            {
                Option(ProgressBarTarget()).ForEach(t =>
                {
                    progressBar = DefDatabase<EffecterDef>.GetNamed("AutoMachineTool_Effect_ProgressBar").Spawn();
                    progressBar.EffectTick(ProgressBarTarget(), TargetInfo.Invalid);
                    ((MoteProgressBar2)((SubEffecter_ProgressBar)progressBar.children[0]).mote).progressGetter = () => (CurrentWorkAmount / totalWorkAmount);
                });
            }
        }

        protected virtual TargetInfo ProgressBarTarget()
        {
            if (working.Spawned)
            {
                return working;
            }
            return this;
        }

        protected virtual void Ready()
        {
            if (State != WorkingState.Ready || !Spawned)
            {
                return;
            }
            if (!IsActive())
            {
                Reset();
                MapManager.AfterAction(30, ReadyCallback);
                return;
            }

            if (TryStartWorking(out working, out totalWorkAmount))
            {
                State = WorkingState.Working;
                workStartTick = Find.TickManager.TicksAbs;
                finishTick = 0;
                MapManager.NextAction(StartWorkCallback);
            }
            else
            {
                MapManager.AfterAction(StartCheckIntervalTicks, ReadyCallback);
            }
        }

        private int CalcRemainTick()
        {
            if (float.IsInfinity(totalWorkAmount))
            {
                return int.MaxValue;
            }
            return RemainingTicks(totalWorkAmount, ElapsedWorkTicks);
        }

        private int RemainingTicks(float total, int elapsed) =>
            Mathf.Max(1, Mathf.CeilToInt((total - elapsed * WorkAmountPerTick) / WorkAmountPerTick));

        /// <summary>Ticks from the start of a job of this size until its product is placed.</summary>
        protected int CycleTicks(float total) => 2 + RemainingTicks(total, 1);

        /// <summary>
        /// The tick at which the product is placed if nothing stops it. A job starts one tick after it is assigned,
        /// and the product leaves one tick after the job ends. The display uses this to arrive on time.
        /// </summary>
        internal int HandoffTick => finishTick > 0 ? finishTick + 1 :
            Find.TickManager.TicksGame - ElapsedWorkTicks + CycleTicks(totalWorkAmount);

        private void PlanFinish()
        {
            int ticks = CalcRemainTick();
            finishTick = Find.TickManager.TicksGame + ticks;
            ScheduleFinish(ticks);
        }

        protected virtual int ElapsedWorkTicks => Find.TickManager.TicksAbs - workStartTick;

        protected void RestoreWorkTicks(int elapsed) => workStartTick = Find.TickManager.TicksAbs - elapsed;

        // The job keeps the progress it has already made at the old speed.
        protected void ChangeSpeed(ref float speed, float value)
        {
            bool running = State == WorkingState.Working && !float.IsInfinity(totalWorkAmount);
            float done = running ? CurrentWorkAmount : 0f;
            speed = value;
            if (!running) return;
            RestoreWorkTicks(Mathf.RoundToInt(done / WorkAmountPerTick));
            MapManager.RemoveAfterAction(FinishWorkCallback);
            PlanFinish();
        }

        private float CurrentWorkAmount => ElapsedWorkTicks * WorkAmountPerTick;

        protected float WorkLeft => totalWorkAmount - CurrentWorkAmount;

        protected virtual bool CheckOnStart => false;

        protected virtual void StartWork()
        {
            if (State != WorkingState.Working || !Spawned)
            {
                return;
            }
            if (!IsActive())
            {
                ForceReady();
                return;
            }
            CreateWorkingEffect();
            bool checkNow = CheckOnStart;
            if (!checkNow) MapManager.AfterAction(30, CheckWorkCallback);
            if (!float.IsInfinity(totalWorkAmount))
            {
                PlanFinish();
            }
            if (checkNow) CheckWork();
        }

        protected virtual void ScheduleFinish(int ticks) => MapManager.AfterAction(ticks, FinishWorkCallback);

        protected virtual void ForceStartWork(T working, float workAmount)
        {
            ResetAndClearActions();

            State = WorkingState.Working;
            this.working = working;
            totalWorkAmount = workAmount;
            workStartTick = Find.TickManager.TicksAbs;
            finishTick = 0;
            MapManager.NextAction(StartWorkCallback);
        }

        protected virtual void CheckWork()
        {
            if (State != WorkingState.Working || !Spawned)
            {
                return;
            }
            if (!IsActive())
            {
                ForceReady();
                return;
            }
            if (WorkInterruption(working))
            {
                ForceReady();
                return;
            }
            if (CurrentWorkAmount >= totalWorkAmount)
            {
                // 作業中に電力が変更されて終わってしまった場合、次TickでFinish呼び出し.
                // If the power is changed during work and it ends, 
                //     call Finish with the next tick.
                MapManager.NextAction(FinishWorkCallback);
            }
            else
            {
                MapManager.AfterAction(30, CheckWorkCallback);
            }
        }

        protected virtual void FinishWork()
        {
            if (State != WorkingState.Working || !Spawned)
            {
                return;
            }
            MapManager.RemoveAfterAction(CheckWorkCallback);
            MapManager.RemoveAfterAction(FinishWorkCallback);
            if (!IsActive())
            {
                ForceReady();
                return;
            }
            if (WorkInterruption(working))
            {
                ForceReady();
                return;
            }
            if (FinishWorking(working, out Products))
            {
                State = WorkingState.Placing;
                CleanupWorkingEffect();
                working = null;
                if (Products == null || Products.Count == 0)
                {
                    Reset();
                    MapManager.NextAction(ReadyCallback);
                }
                else
                {
                    MapManager.NextAction(PlacingCallback);
                }
            }
            else
            {
                Reset();
                MapManager.NextAction(ReadyCallback);
            }
        }

        protected virtual void Placing()
        {
            if (State != WorkingState.Placing || !Spawned)
            {
                return;
            }
            if (!IsActive())
            {
                ForceReady();
                return;
            }

            if (PlaceProduct(ref Products))
            {
                State = WorkingState.Ready;
                Reset();
                MapManager.NextAction(ReadyCallback);
            }
            else
            {
                // If we are still Placing, try again in 30
                placementFailed = true;
                if (State == WorkingState.Placing) MapManager.AfterAction(30, PlacingCallback);
            }
        }

        protected abstract float WorkAmountPerTick { get; }

        protected abstract bool WorkInterruption(T working);

        protected abstract bool TryStartWorking(out T target, out float workAmount);

        protected abstract bool FinishWorking(T working, out List<Thing> outputProducts);

        protected bool ForcePlace = true;

        protected virtual bool PlaceProduct(ref List<Thing> things)
        {
            // Use Aggregate() to attempt to place each item in products
            //   Any unplaced products accumulate in the new List<Thing>,
            //   and stay in products.
            // Is there any reason this uses `ref List<Thing> products`
            //   instead of `this.products`?
            things = things.Aggregate(new List<Thing>(), (total, target) =>
            {
                if (target.Spawned && StockReservations.Busy(Map, target)) return total.Append(target);
                if (target.Spawned) target.DeSpawn();
                if (this.PRFTryPlaceThing(target, OutputCell(), Map, ForcePlace))
                {
                    return total;
                }
                return total.Append(target);
            });
            // if there are any left in products, we didn't place them all:
            return !this.Products.Any();
        }

        public override IntVec3 OutputCell()
        {
            return FacingCell(Position, def.Size, Rotation.Opposite);
        }

        protected virtual string ReadyStatus => "PRF.AutoMachineTool.StatReady".Translate();
        protected virtual string WorkStatusKey => "PRF.AutoMachineTool.StatWorking";

        public override void DrawGUIOverlay()
        {
            base.DrawGUIOverlay();
            if (this is Building_BeltConveyor belt)
            {
                bool disconnected = belt is Building_BeltConveyorUGConnector { Disconnected: true };
                bool jammed = belt.IsStuck && !belt.Collecting && Products is { Count: > 0 } &&
                    MachineSignal.Jammed(ElapsedWorkTicks, belt.IsEndOfLine) &&
                    (!belt.IsUnderground || OverlayDrawHandler_UGConveyor.ShouldDraw);
                if (disconnected || jammed)
                    MachineOverlay.Draw(this, disconnected ? MachineIssue.Link : MachineIssue.None,
                        jammed ? MachineIssue.Output : MachineIssue.None, product: jammed ? Products[0] : null);
            }
            else if (placementFailed && State == WorkingState.Placing && Products is { Count: > 0 })
                MachineOverlay.Draw(this, output: MachineIssue.Output, product: Products[0], queued: Products.Count);
        }

        public override string GetInspectString()
        {
            if (ParentHolder is MinifiedThing) return base.GetInspectString();
            String msg = base.GetInspectString();
            msg += "\n";
            switch (State)
            {
                case WorkingState.Working:
                    if (float.IsInfinity(totalWorkAmount))
                    {
                        msg += "PRF.AutoMachineTool.StatWorkingNotParam".Translate();
                    }
                    else
                    {
                        msg += WorkStatusKey.Translate(
                            Mathf.RoundToInt(Math.Min(CurrentWorkAmount, totalWorkAmount)),
                            Mathf.RoundToInt(totalWorkAmount),
                            Mathf.RoundToInt(Mathf.Clamp01(CurrentWorkAmount / totalWorkAmount) * 100));
                    }
                    break;
                case WorkingState.Ready:
                    msg += ReadyStatus;
                    break;
                case WorkingState.Placing:
                    if (Products.Count != 1)
                        msg += "PRF.AutoMachineTool.StatPlacing".Translate(Products.Count);
                    else
                        msg += "PRF.AutoMachineTool.PlacingSingle".Translate(Products[0].Label);
                    break;
                default:
                    msg += State.ToString();
                    break;
            }
            return msg;
        }

        public void NortifyReceivable()
        {
            if (State != WorkingState.Placing || !Spawned) return;
            if (MapManager.IsExecutingThisTick(PlacingCallback)) return;
            MapManager.RemoveAfterAction(PlacingCallback);
            MapManager.NextAction(PlacingCallback);
        }
    }
}
