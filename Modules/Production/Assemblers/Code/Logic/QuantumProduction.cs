using System.Collections.Generic;

namespace ProjectRimFactory.SAL3.Things.Assemblers.Special;

internal struct QualityTotals
{
    internal long Legendary, Masterwork;
    internal readonly bool Any => Legendary != 0 || Masterwork != 0;

    public static QualityTotals operator +(QualityTotals a, QualityTotals b) =>
        new() { Legendary = a.Legendary + b.Legendary, Masterwork = a.Masterwork + b.Masterwork };
}

internal sealed partial class QuantumCount
{
    internal QualityTotals Total, Recent;
}

// Keep only counters. Items may be sold, uninstalled or destroyed after production.
internal sealed partial class QuantumProduction
{
    private Dictionary<string, QuantumCount> products = new();
    // The delay belongs to the current session. Only closing a populated report restarts it.
    private const long QuietPeriodMs = 5_000;
    private long nextAlertMs;
    internal IReadOnlyDictionary<string, QuantumCount> Products => products;
    internal QualityTotals Total { get; private set; }
    internal QualityTotals Recent { get; private set; }

    internal void Record(string defName, bool legendary, int amount)
    {
        if (amount <= 0) return;
        if (!products.TryGetValue(defName, out var row)) products.Add(defName, row = new());
        var added = legendary ? new QualityTotals { Legendary = amount } : new QualityTotals { Masterwork = amount };
        row.Total += added;
        row.Recent += added;
        Total += added;
        Recent += added;
    }

    internal bool ShouldAlert(long nowMs) => Recent.Any && nowMs >= nextAlertMs;

    internal void MarkRead(long nowMs)
    {
        if (!Recent.Any) return;
        foreach (var row in products.Values) row.Recent = default;
        Recent = default;
        nextAlertMs = nowMs + QuietPeriodMs;
    }

    private void Recount()
    {
        Total = Recent = default;
        foreach (var row in products.Values)
        {
            Total += row.Total;
            Recent += row.Recent;
        }
    }
}
