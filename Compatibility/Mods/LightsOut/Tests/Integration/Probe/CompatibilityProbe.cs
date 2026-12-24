using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

[StaticConstructorOnStartup]
public static class Bootstrap
{
    static Bootstrap()
    {
        if (!GenCommandLine.CommandLineArgPassed("compat-probe")) return;
        new Harmony("local.compatprobe").Patch(AccessTools.Method(typeof(Root_Play), nameof(Root_Play.SetupForQuickTestPlay)),
            postfix: new HarmonyMethod(typeof(Bootstrap), nameof(Size)));
    }
    static void Size() => Find.GameInitData.mapSize = 75;
}

public sealed partial class CompatibilityProbe : GameComponent
{
    private bool pending;
    private Map map;
    public CompatibilityProbe(Game game) {}
    public override void StartedNewGame() => pending = GenCommandLine.CommandLineArgPassed("compat-probe");
    public override void GameComponentUpdate()
    {
        if (!pending || LongEventHandler.AnyEventNowOrWaiting || Find.CurrentMap == null) return;
        pending = false;
        Find.TickManager.Pause();
        try
        {
            map = Find.CurrentMap;
            Report($"version={VersionControl.CurrentVersionStringWithRev} mods={string.Join(",", LoadedModManager.RunningModsListForReading.Select(m => m.PackageId))}");
            foreach (var mod in LoadedModManager.RunningModsListForReading)
                foreach (var asm in mod.assemblies.loadedAssemblies)
                    Report($"{mod.PackageId}: {asm.FullName} {asm.Location} {asm.ManifestModule.ModuleVersionId}");
            DebugSettings.unlimitedPower = true;
            foreach (var pawn in map.mapPawns.AllPawnsSpawned.ToArray()) pawn.DeSpawn();
            foreach (var cell in CellRect.CenteredOn(map.Center, 27))
            {
                map.roofGrid.SetRoof(cell, null);
                map.fogGrid.Unfog(cell);
                foreach (var thing in cell.GetThingList(map).ToArray())
                    if (thing.def.category is ThingCategory.Item or ThingCategory.Building or ThingCategory.Filth or ThingCategory.Plant)
                        thing.DeSpawn();
                map.terrainGrid.SetTerrain(cell, TerrainDefOf.Concrete);
            }
            if (GenCommandLine.CommandLineArgPassed("lights")) Lights();
            Report("PASS");
        }
        catch (Exception ex) { Report("FAIL " + ex); }
        UnityEngine.Application.Quit();
    }
    private static void Report(string line) => File.AppendAllText(Path.Combine(GenFilePaths.SaveDataFolderPath, "results.txt"), line + Environment.NewLine);
    private static void Check(bool valid, string description)
    {
        Report($"{valid}: {description}");
        if (!valid) throw new InvalidOperationException(description);
    }
    private IntVec3 At(int x, int z) => map.Center + new IntVec3(x, 0, z);
    private Thing Place(string name, int x, int z, int count=1)
    {
        var def = ThingDef.Named(name);
        var thing = ThingMaker.MakeThing(def, def.MadeFromStuff ? ThingDefOf.Steel : null);
        thing.stackCount = count;
        if (thing is Building)
        {
            thing.SetFactionDirect(Faction.OfPlayer);
            if (thing.TryGetComp<CompPowerTrader>() != null) Place("PowerConduit", x, z);
        }
        GenSpawn.Spawn(thing, At(x,z), map);
        if (thing.TryGetComp<CompPowerTrader>() is { } power) power.PowerOn = true;
        return thing;
    }
    private static void Advance(int ticks) { for(int i=0;i<ticks;i++) Find.TickManager.DoSingleTick(); }
    private void Lights()
    {
        var drill=(Building_WorkTable)Place("PRF_BillTypeMiner_I",0,0);
        var cooker=(Building_WorkTable)Place("PRF_SelfCookerI",10,0);
        var stove=(Building_WorkTable)Place("ElectricStove",-10,0);
        var lights=AccessTools.TypeByName("LightsOut.Common.Tables");
        bool hasLights=lights!=null;
        var isTable=lights?.GetMethod("IsTable");
        var draw=typeof(CompPowerTrader).GetProperty("PowerOutput").GetMethod;
        Report("power patches="+string.Join(",", Harmony.GetPatchInfo(draw)?.Owners ?? Enumerable.Empty<string>()));
        float Watts(Thing t) => -t.TryGetComp<CompPowerTrader>().PowerOutput;
        Advance(100);
        Report($"idle drill={Watts(drill)} cooker={Watts(cooker)} stove={Watts(stove)} classification={isTable?.Invoke(null,[drill])}/{isTable?.Invoke(null,[cooker])}/{isTable?.Invoke(null,[stove])}");
        float drillIdle=Watts(drill), cookerIdle=Watts(cooker), stoveIdle=Watts(stove);
        var recipes=(List<RecipeDef>)drill.GetType().GetField("Recipes").GetValue(drill);
        Report("drill recipe count="+recipes.Count);
        var recipe=recipes.First(r=>r.ProducedThingDef==ThingDefOf.Steel);
        var drillBill=new Bill_Production(recipe){repeatMode=BillRepeatModeDefOf.RepeatCount,repeatCount=1};
        drill.BillStack.AddBill(drillBill);
        var mealBill=new Bill_Production(DefDatabase<RecipeDef>.GetNamed("CookMealSimple")){repeatMode=BillRepeatModeDefOf.RepeatCount, repeatCount=1};
        cooker.BillStack.AddBill(mealBill);
        Place("RawRice",10,2,20);
        float maxDrill=0,maxCooker=0;
        for(int i=0;i<3000;i++) {
            Advance(1);
            maxDrill=Math.Max(maxDrill,Watts(drill));
            maxCooker=Math.Max(maxCooker,Watts(cooker));
        }
        Report($"during +3000 maxDrill={maxDrill} maxCooker={maxCooker} drillRemaining={drillBill.repeatCount} cookerRemaining={mealBill.repeatCount} steel={map.listerThings.ThingsOfDef(ThingDefOf.Steel).Sum(t=>t.stackCount)} meals={map.listerThings.ThingsOfDef(ThingDef.Named("MealSimple")).Sum(t=>t.stackCount)}");
        Check(drillBill.repeatCount==0 && mealBill.repeatCount==0,"both automated orders completed");
        Check(drillIdle>100 && cookerIdle>100 && maxDrill>100 && maxCooker>100,"automated worktables draw power at idle and during orders");
        Check(hasLights ? stoveIdle < 1 : stoveIdle>100,"idle ordinary workbench remains subject to LightsOut");
    }
}
