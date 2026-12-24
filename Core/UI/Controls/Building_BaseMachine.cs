using ProjectRimFactory.Common;
using RimWorld;
using System;
using Verse;

namespace ProjectRimFactory.AutoMachineTool
{
    public abstract class Building_BaseMachine<T> : Building_Base<T>, IPowerSupplyMachineHolder, IBeltConveyorSender where T : Thing
    {

        public CompPowerWorkSetting PowerWorkSetting;

        public IPowerSupplyMachine RangePowerSupplyMachine => PowerWorkSetting;

        protected virtual int? SkillLevel => null;

        private CompPowerTrader powerComp;

        [Unsaved] internal TransitEntry Transit;
        internal float TransitRate => State == WorkingState.Working ? WorkAmountPerTick : 0;
        internal bool MotorPowered => powerComp is { PowerOn: true };
        internal float TransportProgress => State == WorkingState.Working
            ? UnityEngine.Mathf.Clamp01(1f - WorkLeft) : 1f;

        internal void DrawTransportComps(UnityEngine.Vector3 position, bool flip)
        {
            Comps_DrawAt(position, flip);
            Comps_PostDraw();
        }


        public override void ExposeData()
        {
            base.ExposeData();
            PowerWorkSetting = GetComp<CompPowerWorkSetting>();
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            powerComp = this.TryGetComp<CompPowerTrader>();
            PowerWorkSetting = GetComp<CompPowerWorkSetting>();

            MapManager.NextAction(PowerWorkSetting.RefreshPowerStatus);
            MapManager.AfterAction(5, PowerWorkSetting.RefreshPowerStatus);
        }

        protected override bool IsActive()
        {
            return powerComp is { PowerOn: true } && base.IsActive();
        }

        protected override float WorkAmountPerTick => 10 * PowerWorkSetting.GetSpeedFactor();

        public virtual bool Glowable => false;

        public virtual bool Glow { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

        protected override void ReceiveCompSignal(string signal)
        {
            if (signal is CompPowerTrader.PowerTurnedOffSignal or CompPowerTrader.PowerTurnedOnSignal)
            {
                PowerWorkSetting.RefreshPowerStatus();
                Transit?.Changed();
            }
        }
    }
}
