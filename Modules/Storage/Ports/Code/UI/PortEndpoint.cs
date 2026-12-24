using RimWorld;
using Verse;
using Port = ProjectRimFactory.Storage.Building_StorageUnitIOBase;
using Store = ProjectRimFactory.Storage.ILinkableStorageParent;

namespace ProjectRimFactory.Storage.UI.Ports;

// A construction site owns its edits. Once built, always read the actual port,
// including changes made through other commands or a machine settings paste.
internal sealed class PortEndpoint(Thing owner)
{
    internal Thing Owner { get; private set; } = owner;
    private Port Built => Owner as Port;
    private ThingDef Definition => PortConstruction.Definition(Owner);
    internal bool Advanced => typeof(Building_AdvancedStorageUnitIOPort).IsAssignableFrom(Definition.thingClass);
    internal bool CanChangeDirection => Built?.CanChangeDirection ??
        typeof(Building_StorageUnitIOPort).IsAssignableFrom(Definition.thingClass);
    internal bool SupportsLimits => Built?.SupportsLimits ?? !Advanced;
    internal string RenamableLabel => Built != null && Built.RenamableLabel != Built.BaseLabel
        ? Built.RenamableLabel : PortWindow.T(Advanced ? "SmartPort" : !CanChangeDirection ? "Pusher" :
            Definition.defName == "PRF_IOPort_IFridge" ? "CooledPort" : "Port");
    internal Thing Target => Built is { } port ? port.Destination : target;
    internal StorageIOMode IOMode => Built?.IOMode ?? (CanChangeDirection ? mode : StorageIOMode.Output);
    internal PortOptions Options => Built?.Options ?? new(IOMode, limits.UseMin, limits.Min, limits.UseMax, limits.Max, forbid);
    internal StorageSettings Filter => Built?.SettingsForCopy ?? (filter ??= new StorageSettings());
    private Thing target;
    private StorageIOMode mode;
    private OutputSettings limits = new("IOPort_Minimum_UseTooltip", "IOPort_Maximum_UseTooltip");
    private bool forbid;
    private StorageSettings filter;
    internal bool PawnIntake = true, MachineAccess = true;

    internal static PortEndpoint For(Thing thing) => thing switch
    {
        Port port => new PortEndpoint(port),
        Blueprint_Build or Frame => thing.TryGetComp<CompPortConstruction>()?.Port,
        _ => null
    };

    internal void ExposeData()
    {
        Scribe_References.Look(ref target, "rfePortTarget");
        Scribe_Values.Look(ref mode, "rfePortMode");
        Scribe_Values.Look(ref PawnIntake, "rfePortPawnIntake", true);
        Scribe_Values.Look(ref MachineAccess, "rfePortMachineAccess", true);
        Scribe_Values.Look(ref forbid, "rfePortForbid");
        Scribe_Deep.Look(ref filter, "rfePortFilter");
        Scribe_Deep.Look(ref limits, "rfePortLimits", "IOPort_Minimum_UseTooltip", "IOPort_Maximum_UseTooltip");
        limits ??= new OutputSettings("IOPort_Minimum_UseTooltip", "IOPort_Maximum_UseTooltip");
    }

    internal bool Accepts(Thing store)
    {
        if (store == null) return true;
        if (store is Store live)
            return Built?.Accepts(live) ?? (live.CanUseIOPort && (!Advanced || live.AdvancedIOAllowed));
        return PortConstruction.IsStore(store) && (!Advanced ||
            typeof(Building_MassStorageUnit).IsAssignableFrom(PortConstruction.Definition(store).thingClass));
    }

    internal void Configure(Thing destination, PortOptions options)
    {
        if (Built != null)
        {
            Built.ConfigureDestination(destination, options);
            return;
        }
        target = destination;
        mode = options.Direction;
        limits.UseMin = options.UseMin;
        limits.UseMax = options.UseMax;
        limits.Min = options.Min;
        limits.Max = options.Max;
        forbid = options.Forbid;
    }

    internal void Refresh() => Built?.RefreshPort();

    internal void Apply(Port port, Map map)
    {
        if (filter != null) port.SettingsForCopy.CopyFrom(filter);
        if (port is Building_AdvancedStorageUnitIOPort advanced)
            advanced.SetAccess(PawnIntake, MachineAccess);
        var destination = port.Faction == Faction.OfPlayer && PortConstruction.Available(target, map) &&
                          Accepts(target) ? target : null;
        port.ConfigureDestination(destination, Options);
        if (port.WaitingFor != null) port.settings.filter.SetDisallowAll();
        else if (port.IOMode == StorageIOMode.Output) port.settings.CopyFrom(port.SettingsForCopy);
        else if (port.BoundStorageUnit != null) port.settings.CopyFrom(port.BoundStorageUnit.GetSettings);
        Owner = port;
    }

    internal void ContinueAt(Thing next)
    {
        Owner = next;
        next.TryGetComp<CompPortConstruction>().Port = this;
    }
}
