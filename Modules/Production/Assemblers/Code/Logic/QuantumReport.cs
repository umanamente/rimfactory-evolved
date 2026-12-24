using ProjectRimFactory.Common;
using RimWorld;
using Verse;

namespace ProjectRimFactory.SAL3.Things.Assemblers.Special;

internal sealed partial class QuantumCount : IExposable
{
    public void ExposeData()
    {
        Scribe_Values.Look(ref Total.Legendary, "legendary");
        Scribe_Values.Look(ref Total.Masterwork, "masterwork");
        Scribe_Values.Look(ref Recent.Legendary, "newLegendary");
        Scribe_Values.Look(ref Recent.Masterwork, "newMasterwork");
    }
}

internal sealed partial class QuantumProduction
{
    internal void ExposeData()
    {
        Scribe_Collections.Look(ref products, "rfeQuantumProducts", LookMode.Value, LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        products ??= new();
        Recount();
    }
}

public sealed class Alert_QuantumProduction : Alert
{
    // Medium alerts do not ring the bell or bounce when they appear.
    public override AlertPriority Priority => AlertPriority.Medium;
    private static QuantumProduction CurrentProduction => Find.CurrentMap?.GetComponent<PRFMapComponent>()?.Quantum;

    public override AlertReport GetReport() =>
        CurrentProduction?.ShouldAlert(System.Environment.TickCount64) == true &&
        Current.Game.GetComponent<PRFGameComponent>().ShowQuantumSummary &&
        !Find.WindowStack.IsOpen<QuantumSummary>();

    public override string GetLabel()
    {
        var recent = CurrentProduction.Recent;
        return recent.Legendary > 0
            ? "RFE.Quantum.LegendaryCount".Translate(recent.Legendary).Colorize(QuantumSummary.Gold)
            : "RFE.Quantum.MasterworkCount".Translate(recent.Masterwork).Colorize(QuantumSummary.Blue);
    }

    public override TaggedString GetExplanation()
    {
        var recent = CurrentProduction.Recent;
        return "RFE.Quantum.Tooltip".Translate(recent.Legendary, recent.Masterwork);
    }

    protected override void OnClick()
    {
        if (GetReport().active) QuantumSummary.Open(Find.CurrentMap);
    }
}
