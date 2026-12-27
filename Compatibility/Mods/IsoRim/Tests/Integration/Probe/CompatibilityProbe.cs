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
    private int wait = 300; // IsoRim loads its models during the first frames
    private Map map;
    public CompatibilityProbe(Game game) {}
    public override void StartedNewGame() => pending = GenCommandLine.CommandLineArgPassed("compat-probe");
    public override void GameComponentUpdate()
    {
        if (!pending || LongEventHandler.AnyEventNowOrWaiting || Find.CurrentMap == null) return;
        View(true);
        if (wait-- > 0) return;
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
            if (GenCommandLine.CommandLineArgPassed("isorim")) IsoRimStorage();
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
}
