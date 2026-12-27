using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Wagons;

[DefOf]
public static class WagonDefs
{
    public static ThingDef RFE_WagonPlatform, RFE_WagonCourier, RFE_WagonCaravan, RFE_WagonTransit, RFE_WagonService;
    public static ResearchProjectDef RFE_WagonUpgrades;
    public static JobDef RFE_WagonDroneDeliver, RFE_WagonDroneClear, RFE_WagonDroneReturn, RFE_WagonDroneWait;
    public static MainButtonDef RFE_Wagons;
    public static KeyBindingDef RFE_WagonsKey;
    static WagonDefs() => DefOfHelper.EnsureInitializedInCtor(typeof(WagonDefs));
}

[StaticConstructorOnStartup]
internal static class WagonConstruction
{
    static WagonConstruction()
    {
        foreach (var def in DefDatabase<ThingDef>.AllDefsListForReading)
            if (def.building?.blueprintClass == typeof(WagonBlueprint) && def.frameDef != null)
                def.frameDef.thingClass = typeof(WagonFrame);
    }

    internal static int Next(Map map)
    {
        int count = map.GetComponent<WagonFleet>().Count;
        foreach (var group in new[] { ThingRequestGroup.Blueprint, ThingRequestGroup.BuildingFrame })
            foreach (var thing in map.listerThings.ThingsInGroup(group))
                if (thing.Faction == Faction.OfPlayer && thing.def.entityDefToBuild is ThingDef t && t.thingClass == typeof(Wagon)) count++;
        return count + 1;
    }

    internal static List<ThingDefCountClass> Invoice(ThingDef def, int rank, Module module = default)
    {
        bool kit = def == WagonDefs.RFE_WagonService, remote = !kit && def != WagonDefs.RFE_WagonPlatform;
        Price price = kit ? Price.Upgrade(module) : Price.Purchase(rank, remote);
        var entries = new List<ThingDefCountClass>();
        void Add(string id, int amount) { if (amount > 0) entries.Add(new(ThingDef.Named(id), amount)); }
        Add("Steel", price.Steel); Add("Silver", price.Silver); Add("ComponentIndustrial", price.Parts);
        Add("Plasteel", price.Plasteel); Add("ComponentSpacer", price.Advanced); Add("Gold", price.Gold);
        if (remote) { Add("PRF_MachineFrame_III", 2); Add("PRF_ElectronicChip_II", 2); }
        return entries;
    }

    internal static string Bill(IEnumerable<ThingDefCountClass> cost) =>
        string.Join(", ", cost.Select(c => c.thingDef.LabelCap + " × " + c.count));

    internal static WagonFrame Begin(Wagon wagon, Module module)
    {
        var map = wagon.Map;
        var def = WagonDefs.RFE_WagonService;
        foreach (var cell in GenAdj.CellsAdjacent8Way(wagon))
        {
            if (!cell.InBounds(map) || !cell.Standable(map) || cell.GetThingList(map).Any(t => t is Building or Blueprint or Pawn || t.def.category == ThingCategory.Item)
               || cell.GetSlotGroup(map) != null || !GenConstruct.CanPlaceBlueprintAt(def, cell, Rot4.North, map).Accepted) continue;
            var frame = (WagonFrame)ThingMaker.MakeThing(def.frameDef);
            frame.Target = wagon; frame.Upgrade = module;
            frame.SetFactionDirect(wagon.Faction);
            return (WagonFrame)GenSpawn.Spawn(frame, cell, map);
        }
        return null;
    }
}

// A quote belongs to an order, never to a shared ThingDef or the finished vehicle.
public sealed class WagonBlueprint : Blueprint_Build
{
    internal int Rank;
    internal Wagon Target;
    internal Module Upgrade;
    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        if (Rank == 0 && def.entityDefToBuild != WagonDefs.RFE_WagonService) Rank = WagonConstruction.Next(map);
        base.SpawnSetup(map, respawningAfterLoad);
    }
    public override List<ThingDefCountClass> TotalMaterialCost() =>
        WagonConstruction.Invoice((ThingDef)def.entityDefToBuild, Rank, Upgrade);

    protected override Thing MakeSolidThing(out bool shouldSelect)
    {
        var f = (WagonFrame)base.MakeSolidThing(out shouldSelect);
        f.Rank = Rank; f.Target = Target; f.Upgrade = Upgrade;
        return f;
    }
    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref Rank, "wagonRank");
        Scribe_References.Look(ref Target, "wagonTarget");
        Scribe_Values.Look(ref Upgrade, "wagonModule");
    }
    public override IEnumerable<Gizmo> GetGizmos() =>
        def.entityDefToBuild == WagonDefs.RFE_WagonService ? [] : base.GetGizmos();
}

public sealed class WagonFrame : Frame
{
    internal int Rank;
    internal Wagon Target;
    internal Module Upgrade;
    internal bool Service => def.entityDefToBuild == WagonDefs.RFE_WagonService;

    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        // Our quoted blueprint replaces Blueprint_Storage. Vanilla construction
        // still needs a private settings instance to copy to the finished building.
        if (!Service && storageSettings == null)
        {
            storageSettings = new StorageSettings();
            storageSettings.CopyFrom(BuildDef.building.defaultStorageSettings);
        }
        base.SpawnSetup(map, respawningAfterLoad);
    }
    internal List<ThingDefCountClass> Cost => WagonConstruction.Invoice((ThingDef)def.entityDefToBuild, Rank, Upgrade);
    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref Rank, "wagonRank");
        Scribe_References.Look(ref Target, "wagonTarget");
        Scribe_Values.Look(ref Upgrade, "wagonModule");
    }
    public override string GetInspectString() =>
        string.Join("\n", Cost.Select(c => c.thingDef.LabelCap + "  " + resourceContainer.TotalStackCountOfDef(c.thingDef) + " / " + c.count))
        + "\n" + "WorkLeft".Translate() + ": " + WorkLeft.ToStringWorkAmount();
    public override IEnumerable<Gizmo> GetGizmos() =>
        Service ? base.GetGizmos().Where(g => g is not Designator_Build) : base.GetGizmos();
}

[HarmonyPatch(typeof(Ideo), nameof(Ideo.MembersCanBuild))]
internal static class ServiceConstructionPermission
{
    static void Postfix(Thing thing, ref bool __result)
    {
        // The hidden service def has no architect designator, but its work orders
        // are ordinary construction jobs available to members of any ideology.
        if (thing is (WagonFrame or WagonBlueprint) &&
            thing.def.entityDefToBuild == WagonDefs.RFE_WagonService)
            __result = true;
    }
}

[HarmonyPatch(typeof(Frame), nameof(Frame.TotalMaterialCost))]
internal static class FrameQuote
{
    static bool Prefix(Frame __instance, ref List<ThingDefCountClass> __result)
    {
        if (__instance is not WagonFrame f) return true;
        __result = f.Cost; return false;
    }
}

[HarmonyPatch(typeof(Frame), nameof(Frame.CompleteConstruction))]
internal static class FinishUpgrade
{
    static bool Prefix(Frame __instance)
    {
        if (__instance is not WagonFrame { Service: true } f) return true;
        if (f.Target is not { Spawned: true } w || w.Map != f.Map || w.Faction != f.Faction || !w.CanInstall(f.Upgrade))
        {
            f.Destroy(DestroyMode.Cancel); return false;
        }
        if (f.Cost.Any(x => f.resourceContainer.TotalStackCountOfDef(x.thingDef) < x.count)) return false;
        w.Install(f.Upgrade);
        f.resourceContainer.ClearAndDestroyContents();
        f.Destroy();
        return false;
    }
}

[HarmonyPatch(typeof(Frame), nameof(Frame.FailConstruction))]
internal static class RetryQuote
{
    static void Prefix(Frame __instance, out Map __state) => __state = __instance is WagonFrame ? __instance.Map : null;
    static void Postfix(Frame __instance, Map __state)
    {
        if (__state == null || __instance is not WagonFrame f) return;
        foreach (var plan in f.Position.GetThingList(__state).OfType<WagonBlueprint>())
            if (plan.def.entityDefToBuild == f.def.entityDefToBuild)
            { plan.Rank = f.Rank; plan.Target = f.Target; plan.Upgrade = f.Upgrade; }
    }
}

[HarmonyPatch]
internal static class ShowQuote
{
    static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(Designator_Build), "DrawPlaceMouseAttachments");
        yield return AccessTools.Method(typeof(Designator_Build), nameof(Designator_Build.DrawPanelReadout));
    }
    static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        foreach (var op in instructions)
        {
            yield return op;
            if (op.operand is MethodInfo { Name: "CostListAdjusted" } method && method.ReturnType == typeof(List<ThingDefCountClass>))
            {
                yield return new CodeInstruction(OpCodes.Ldarg_0);
                yield return CodeInstruction.Call(typeof(ShowQuote), nameof(Quote));
            }
        }
    }
    static List<ThingDefCountClass> Quote(List<ThingDefCountClass> normal, Designator_Build tool) =>
        tool.PlacingDef is ThingDef d && d.thingClass == typeof(Wagon) && Find.CurrentMap is { } m
          ? WagonConstruction.Invoice(d, WagonConstruction.Next(m)) : normal;
}
