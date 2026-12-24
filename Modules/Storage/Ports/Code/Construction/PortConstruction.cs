using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.Common;
using ProjectRimFactory.Storage.Editables;
using ProjectRimFactory.Storage.UI.Ports;
using RimWorld;
using Verse;
using Port = ProjectRimFactory.Storage.Building_StorageUnitIOBase;
using Store = ProjectRimFactory.Storage.ILinkableStorageParent;

namespace ProjectRimFactory.Storage;

[StaticConstructorOnStartup]
internal static class PortConstruction
{
    private static readonly List<ThingDef> PortDefs = [], StoreDefs = [];

    static PortConstruction()
    {
        // RimWorld generates separate definitions for blueprints and frames.
        foreach (var def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (def.blueprintDef == null || def.frameDef == null) continue;
            if (typeof(Port).IsAssignableFrom(def.thingClass)) PortDefs.Add(def);
            else if (typeof(Store).IsAssignableFrom(def.thingClass) && def.HasModExtension<DefModExtension_CanUseStorageIOPorts>())
                StoreDefs.Add(def);
            else continue;
            foreach (var site in new[] { def.blueprintDef, def.frameDef })
                site.comps = [.. site.comps, new CompProperties(typeof(CompPortConstruction))];
        }
    }

    internal static ThingDef Definition(Thing thing) => ConstructionTransition.Definition(thing);

    internal static bool IsStore(Thing thing) => thing is Store store ? store.CanUseIOPort :
        thing is Blueprint_Build or Frame && StoreDefs.Contains(Definition(thing));

    internal static bool Available(Thing thing, Map map) => thing is { Spawned: true } &&
        thing.Map == map && thing.Faction == Faction.OfPlayer && IsStore(thing);

    private static IEnumerable<Thing> Sites(Map map, List<ThingDef> definitions)
    {
        foreach (var def in definitions)
        {
            foreach (var plan in map.listerThings.ThingsOfDef(def.blueprintDef)) yield return plan;
            foreach (var frame in map.listerThings.ThingsOfDef(def.frameDef)) yield return frame;
        }
    }

    internal static IEnumerable<Thing> Stores(Map map) =>
        map.listerBuildings.allBuildingsColonist.Where(b => b is Store).Cast<Thing>().Concat(Sites(map, StoreDefs));

    internal static IEnumerable<Thing> Ports(Map map) =>
        map.listerBuildings.allBuildingsColonist.OfType<Port>().Cast<Thing>().Concat(Sites(map, PortDefs));

    // Only run on an actual storage transition. A new order in the same cell
    // never inherits links from a cancelled order.
    internal static void ReplaceStore(Map map, Thing previous, Thing next)
    {
        foreach (var thing in Sites(map, PortDefs))
        {
            var plan = PortEndpoint.For(thing);
            if (plan?.Target == previous && thing.Faction == Faction.OfPlayer)
                plan.Configure(Available(next, map) && plan.Accepts(next) ? next : null, plan.Options);
        }
        if (previous is Store) return;
        foreach (var def in PortDefs)
        foreach (var thing in map.listerThings.ThingsOfDef(def))
        {
            if (thing is not Port port || port.WaitingFor != previous || port.Faction != Faction.OfPlayer) continue;
            var endpoint = PortEndpoint.For(port);
            endpoint.Configure(Available(next, map) && endpoint.Accepts(next) ? next : null, endpoint.Options);
            endpoint.Refresh();
        }
    }
}

internal sealed class CompPortConstruction : CompConstructionSettings
{
    internal PortEndpoint Port;

    public override void Initialize(CompProperties props)
    {
        base.Initialize(props);
        if (typeof(Building_StorageUnitIOBase).IsAssignableFrom(PortConstruction.Definition(parent).thingClass))
            Port = new PortEndpoint(parent);
    }

    public override void PostExposeData() => Port?.ExposeData();

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        if (!parent.Spawned || parent.Faction != Faction.OfPlayer) yield break;
        if (Port == null)
        {
            if (Find.Selector.SingleSelectedThing == parent)
                yield return new PortCommand(parent);
            yield break;
        }
        yield return new PortCommand(parent, PortWindow.PortIcon);
        if (!Port.Advanced) yield break;
        foreach (var toggle in Building_AdvancedStorageUnitIOPort.AccessCommands(
                     () => Port.PawnIntake, () => Port.PawnIntake = !Port.PawnIntake,
                     () => Port.MachineAccess, () => Port.MachineAccess = !Port.MachineAccess))
            yield return toggle;
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        if (Port == null && !ConstructionTransition.Replacing(parent))
            PortConstruction.ReplaceStore(map, parent, null);
    }

    internal override void OnCreated(Thing next, Map map)
    {
        if (next is Port port && parent is Frame frame)
        {
            Port.Apply(port, map);
            // Vanilla copies from the frame into Building_Storage after spawning.
            // Keep that write local to the port, never to the input warehouse.
            frame.storageSettings = new StorageSettings();
            frame.storageSettings.CopyFrom(port.settings);
        }
    }

    internal override void OnReplaced(Thing next, Map map)
    {
        if (Port == null)
            PortConstruction.ReplaceStore(map, parent, next);
        else if (next is Port port)
            port.RefreshPort();
        else if (next != null)
            Port.ContinueAt(next);
    }
}
