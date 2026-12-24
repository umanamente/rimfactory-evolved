namespace ProjectRimFactory.Storage.UI.Ports;

internal readonly record struct PortOptions(StorageIOMode Direction, bool UseMin, int Min, bool UseMax, int Max, bool Forbid)
{
    public bool Valid => Min >= 0 && Max >= 0 && (!UseMin || !UseMax || Min <= Max);
}

// A missing edit means "keep this port's own value", even in mixed selections.
internal sealed class PortEdit
{
    public StorageIOMode? Direction;
    public bool? UseMin, UseMax, Forbid;
    public int? Min, Max;

    public PortOptions Resolve(PortOptions current, bool switchable, bool supportsLimits)
    {
        var direction = switchable ? Direction ?? current.Direction : current.Direction;
        if (direction != StorageIOMode.Output || !supportsLimits)
            return current with
            {
                Direction = direction
            };

        bool low = UseMin ?? current.UseMin, high = UseMax ?? current.UseMax;
        int min = low ? Min ?? current.Min : current.Min;
        int max = high ? Max ?? current.Max : current.Max;
        // OutputSettings maintains an ordered pair even when one bound is off.
        if (min > max && !high)
            max = min;
        if (min > max && !low)
            min = max;
        return new PortOptions(direction, low, min, high, max, Forbid ?? current.Forbid);
    }
}
