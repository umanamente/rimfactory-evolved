namespace ProjectRimFactory.Common;

// Prefer direct pickup on a tie, then a stable port ID independent of registration order.
internal struct PortChoice
{
    internal int Cost { get; private set; }
    private int? portId;

    internal PortChoice(int direct)
    {
        Cost = direct;
    }

    internal bool Consider(int candidate, int id)
    {
        if (candidate > Cost || (candidate == Cost && (!portId.HasValue || id >= portId.Value)))
            return false;
        Cost = candidate;
        portId = id;
        return true;
    }
}
