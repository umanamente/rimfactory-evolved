using System.Reflection;
using ProjectRimFactory.Industry;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private void QuarryFuel()
    {
        var drill = (Building_DeepQuarry)Place("PRF_DeepQuarry_mkI", At(14, 0));
        var fuel = drill.GetComp<CompRefuelable>();
        var powerSwitch = drill.GetComp<CompFlickable>();
        var breakdown = drill.GetComp<CompBreakdownable>();
        var config = drill.def.GetModExtension<DeepQuarryDefModExtension>();
        var hours = config.TickCount;
        int Read(string field) => (int)typeof(Building_DeepQuarry)
            .GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(drill);
        void Verify(string stage, float expectedFuel, int progress, int produced)
        {
            int ticks = Read("productionTime");
            int total = Read("producedChunksTotal");
            Check(Math.Abs(fuel.Fuel - expectedFuel) < 0.001f && ticks == progress && total == produced,
                $"{stage} fuel={fuel.Fuel:R} progress={ticks} produced={total}");
        }

        // Remove random breakdowns and guarantee a drop at each production check.
        map.GetComponent<BreakdownManager>().Deregister(breakdown);
        config.TickCount = 0.01f;
        try
        {
            fuel.ConsumeFuel(fuel.Fuel);
            Advance(2500);
            Verify("Empty", 0, 0, 0);
            fuel.Refuel(70);
            Advance(5000);
            Verify("Running", 70 - 10f / 12, 1000, 2);
            DebugSettings.unlimitedPower = false;
            Advance(60000);
            Verify("One more day", 60 - 10f / 12, 1000, 32);
            powerSwitch.SwitchIsOn = false;
            Advance(5000);
            Verify("Switched off", 60 - 10f / 12, 1000, 32);
            powerSwitch.SwitchIsOn = true;
            breakdown.DoBreakdown();
            Advance(2500);
            Verify("Broken down", 60 - 10f / 12, 1000, 32);
            breakdown.Notify_Repaired();

            fuel.ConsumeFuel(fuel.Fuel);
            fuel.Refuel(10f * 125 / 60000);
            Advance(250);
            Verify("Last half interval", 0, 1125, 32);
            Advance(5000);
            Verify("Depleted", 0, 1125, 32);
            fuel.Refuel(10);
            Advance(3000);
            Verify("Refueled", 9.5f, 125, 34);
        }
        finally
        {
            config.TickCount = hours;
            map.GetComponent<BreakdownManager>().Register(breakdown);
        }
    }
}
