using System;

namespace ProjectRimFactory.AutoMachineTool;

// Saved by name.
internal enum ArmJob { MoveEverything, KeepStocked, Batches }

/// <summary>How many items a transfer arm takes from a stack. Each job remembers its own number.</summary>
internal readonly record struct ArmRule(ArmJob Job, int Keep, int Batch, bool Smaller)
{
    internal const int Largest = 9999;
    internal static readonly ArmRule Default = new(ArmJob.MoveEverything, 20, 20, false);

    /// <summary>The number of the selected job.</summary>
    internal int Amount => Job == ArmJob.Batches ? Batch : Keep;

    internal ArmRule WithAmount(int amount)
    {
        amount = Math.Clamp(amount, 1, Largest);
        return Job switch
        {
            ArmJob.KeepStocked => this with { Keep = amount },
            ArmJob.Batches => this with { Batch = amount },
            _ => this
        };
    }

    /// <summary>Older versions know only this choice.</summary>
    internal bool SingleItems => Job == ArmJob.Batches && Batch == 1;

    internal static ArmRule Load(ArmJob job, int keep, int batch, bool smaller, bool singleItems) =>
        singleItems && job == ArmJob.MoveEverything ? Default with { Job = ArmJob.Batches, Batch = 1 } :
        new(job, Math.Clamp(keep, 1, Largest), Math.Clamp(batch, 1, Largest), smaller);

    /// <param name="stack">Items in the stack.</param>
    /// <param name="limit">Largest stack of this item. A full stack is always a complete batch.</param>
    /// <param name="delivered">Items of this kind that already lie at the output.</param>
    /// <returns>Items to take now. Zero leaves the stack where it is.</returns>
    internal int Portion(int stack, int limit, int delivered) => Job switch
    {
        ArmJob.KeepStocked => Math.Clamp(Keep - delivered, 0, stack),
        ArmJob.Batches => Smaller || stack >= Math.Min(Batch, limit) ? Math.Min(stack, Batch) : 0,
        _ => stack
    };
}
