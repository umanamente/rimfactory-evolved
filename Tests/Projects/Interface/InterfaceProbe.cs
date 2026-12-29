using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;
using HarmonyLib;
using ProjectRimFactory.Common;
using ProjectRimFactory.Drones;
using ProjectRimFactory.SAL3.Things.Assemblers;
using ProjectRimFactory.Storage;
using RimWorld;
using UnityEngine;
using Verse;
using static RimFactory.MachineTests.Events;

namespace RimFactory.MachineTests;

public sealed partial class InterfaceProbe : GameComponent
{
    private bool ready, loaded, done, flying;
    private IEnumerator<int> steps;
    private int delay;
    private static string Profile => GenFilePaths.SaveDataFolderPath;
    private static Map Map => Find.CurrentMap;
    private static int Tick => Find.TickManager.TicksGame;
    private UiRequest request;
    private readonly UiResult result = new();
    private readonly List<Building_MassStorageUnitPowered> stores = [];
    private Building_StorageUnitIOPort port;
    private Building_SimpleAssembler cooker;
    private Building_DroneCultivator dock;
    private static IntVec3 P(int x, int z) => Map.Center + new IntVec3(x, 0, z);
    private OutputSettings Limits => (OutputSettings)AccessTools.Property(typeof(Building_StorageUnitIOBase), "OutputSettings").GetValue(port);

    public InterfaceProbe(Game game) { }
    public override void StartedNewGame() => Start(false);
    public override void LoadedGame() => Start(true);
    private void Start(bool resume)
    {
        if (!Enabled) return;
        ready = true;
        loaded = resume;
        Find.TickManager.Pause();
    }

    public override void GameComponentUpdate()
    {
        if (!ready || done || LongEventHandler.AnyEventNowOrWaiting || Map == null) return;
        try
        {
            if (!flying) Find.TickManager.Pause();
            if (delay-- > 0) return;
            steps ??= Scenario().GetEnumerator();
            if (steps.MoveNext()) { delay = steps.Current; return; }
        }
        catch (Exception e) { result.Failures.Add(e.ToString()); }
        done = true;
        File.WriteAllText(Path.Combine(Profile, "ui-result.json"), JsonSerializer.Serialize(result,
            new JsonSerializerOptions { WriteIndented = true }));
        Application.Quit();
    }

    private static string Hash(string file)
    {
        using var stream = File.OpenRead(file);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    private void Identify()
    {
        request = JsonSerializer.Deserialize<UiRequest>(File.ReadAllText(Path.Combine(Profile, "ui-request.json")));
        GenCommandLine.TryGetCommandLineArg("rfe-interface", out var run);
        result.RunId = run;
        result.Profile = Profile;
        result.Pid = Environment.ProcessId;
        result.Version = VersionControl.CurrentVersionStringWithRev;
        result.Mods = LoadedModManager.RunningModsListForReading.Select(p => p.PackageId).ToArray();
        result.Dll = typeof(Building_StorageUnitIOPort).Assembly.Location;
        result.Hash = Hash(result.Dll);
        result.Helper = Hash(GetType().Assembly.Location);
        result.Harmony = Hash(typeof(Harmony).Assembly.Location);
        result.Input = loaded ? Hash(Path.Combine(Profile, "Saves/autostart.rws")) : null;
        result.Language = LanguageDatabase.activeLanguage.folderName;
        result.Width = Screen.width;
        result.Height = Screen.height;
        result.Scale = Prefs.UIScale;
        if (run != request.RunId || Profile != request.Profile || result.Hash != request.Hash ||
            result.Input != request.Input || !result.Mods.SequenceEqual(DisplayPlan.Active) || result.Helper != request.Helper)
            throw new InvalidDataException("Unrecognized test profile, save or build.");
        Result = result;
        var lang = LanguageDatabase.activeLanguage;
        result.Keys.AddRange(lang.keyedReplacements.Where(kv => !kv.Value.isPlaceholder &&
            (kv.Key.StartsWith("RFE") || kv.Key.StartsWith("PRF") ||
            (kv.Value.fileSourceFullPath ?? "").Replace('\\','/').Contains("/Mods/Evolved/")))
            .Select(kv => kv.Key).Order());
        result.TranslationErrors.AddRange(lang.loadErrors);
        foreach (var package in lang.defInjections)
            result.TranslationErrors.AddRange(package.loadErrors.Select(s => package.defType.Name + ": " + s));
        if (result.TranslationErrors.Count > 0)
            result.Warnings.Add($"Language loader: {result.TranslationErrors.Count} messages for all active packages. See TranslationErrors.");
        var keys = new[] { "RFE_Ports_Port", "RFE_Ports_Store", "RFE_Ports_Close", "RFE_Output_Button", "RFE_MachineSettings_Group" };
        var texts = keys.Select(k => k.Translate().ToString()).ToArray();
        string formatted = "RFE_MachineSettings_GroupName".Translate("Store 08", 37).ToString();
        Check("format", formatted.Contains("Store 08") && formatted.Contains("37") &&
            !formatted.Contains('{') && !formatted.Contains('}'), formatted);
        Check("language", result.Language == request.Language && keys.All(k => k.CanTranslate() || LanguageDatabase.defaultLanguage.TryGetTextFromKey(k, out _)) &&
            texts.All(s => !string.IsNullOrWhiteSpace(s) && !s.Contains('\uFFFD') && !s.Contains("RFE_")), string.Join(" / ", texts));
        var englishDirectory = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(result.Dll)), "Languages/English/Keyed");
        var requiredKeys = Directory.EnumerateFiles(englishDirectory, "*.xml", SearchOption.AllDirectories)
            .SelectMany(path => XDocument.Load(path).Root.Elements()).Select(element => element.Name.LocalName).ToHashSet();
        var missing = requiredKeys.Except(result.Keys).OrderBy(key => key).ToArray();
        Check("catalog-coverage", missing.Length == 0, $"{requiredKeys.Count - missing.Length}/{requiredKeys.Count} English source keys loaded");
        foreach (var key in missing)
        {
            result.Fallback.Add(key);
            result.Warnings.Add("English fallback: " + key);
        }
        if (request.Plan.Name == "en" && !loaded) Descriptions(lang);
        File.WriteAllText(Path.Combine(Profile, "loaded.json"), JsonSerializer.Serialize(result));
    }

    /// <summary>Fills in the descriptions of every language of the mod with the values of the loaded Defs.</summary>
    private void Descriptions(LoadedLanguage active)
    {
        var apply = AccessTools.Method(AccessTools.TypeByName("ProjectRimFactory.Common.DefDescriptionFields"), "Apply", [typeof(ThingDef)]);
        var names = (IReadOnlyCollection<string>)AccessTools.Property(
            AccessTools.TypeByName("ProjectRimFactory.Common.DescriptionValues"), "Names").GetValue(null);
        // The game adds the native name to its folders, such as "German (Deutsch)".
        string Folder(LoadedLanguage language) => language.folderName.Split(" (")[0];
        bool Raw(string text) => names.Any(name => text.Contains("{" + name + "}"));
        var ours = DisplayPlan.All.Select(plan => plan.Language).ToHashSet();
        var bad = DefDatabase<ThingDef>.AllDefs.Where(def => def.description != null && Raw(def.description))
            .Select(def => "English/" + def.defName).ToList();
        try
        {
            foreach (var language in LanguageDatabase.AllLoadedLanguages.Where(l => ours.Contains(Folder(l)) && l != active).ToList())
            {
                LanguageDatabase.activeLanguage = language;
                language.LoadData();
                foreach (var entry in language.defInjections.Where(p => p.defType == typeof(ThingDef)).SelectMany(p => p.injections.Values))
                {
                    if (!entry.path.EndsWith(".description") || entry.injection == null || !Raw(entry.injection) ||
                        DefDatabase<ThingDef>.GetNamedSilentFail(entry.path[..^".description".Length]) is not { } def) continue;
                    string shown = def.description;
                    def.description = entry.injection;
                    apply.Invoke(null, [def]);
                    result.Descriptions.Add($"{Folder(language)}/{def.defName}: {def.description}");
                    if (Raw(def.description)) bad.Add(Folder(language) + "/" + def.defName);
                    def.description = shown;
                }
            }
        }
        finally { LanguageDatabase.activeLanguage = active; }
        Check("descriptions", bad.Count == 0 && result.Descriptions.Select(text => text.Split('/')[0]).Distinct().Count() == ours.Count - 1,
            $"{result.Descriptions.Count} translations filled in, bad: {string.Join(", ", bad)}");
    }

    private void Check(string key, bool ok, string detail)
    {
        if (ok) result.Checks[key] = detail;
        else result.Failures.Add(key + " — " + detail);
    }

    private void Shot(string name, Rect? area = null)
    {
        var r = area ?? new Rect(UI.screenWidth * .2f, UI.screenHeight * .2f, UI.screenWidth * .6f, UI.screenHeight * .55f);
        var s = Prefs.UIScale;
        result.Shots.Add(new Shot(name, Time.frameCount, Tick, (int)(r.x * s), (int)(r.y * s), (int)(r.width * s), (int)(r.height * s)));
        ScreenCapture.CaptureScreenshot(Path.Combine(Profile, name + ".png"));
    }

    private IEnumerable<int> Scenario()
    {
        Identify();
        DebugSettings.enableStoryteller = false;
        DebugSettings.unlimitedPower = true;
        Map.Biome.constantOutdoorTemperature = 21;
        if (!loaded) Prepare();
        Bind();
        Camera();
        yield return 30;
        if (loaded)
        {
            result.State = State();
            Check("restore", port.BoundStorageUnit == stores[0] && Limits.Min == 12 && Limits.Max == 37, result.State);
            Select(port);
            yield return 5;
            Command("PortCommand");
            yield return 5;
            Check("port", Window != null, "Reopened port settings after cold start");
            Shot("restored");
            yield return 8;
            yield break;
        }
        Shot("day");
        yield return 4;
        SetTime(0);
        yield return 14;
        Shot("night");
        yield return 4;
        SetTime(.5f);
        yield return 12;
        foreach (var phase in new Func<IEnumerable<int>>[] { Architecture, PortControls, Output, Group, Production, ManualOrder, Batches, Archive, Wagons, Clearing, Reports, Looks })
        {
            using var task = phase().GetEnumerator();
            while (true)
            {
                try { if (!task.MoveNext()) break; }
                catch (Exception e) { result.Failures.Add(phase.Method.Name + ": " + e); break; }
                yield return task.Current;
            }
            DebugSettings.godMode = false;
            showing = null;
            foreach (var w in Find.WindowStack.Windows.Where(w => w is FloatMenu || w.GetType().Assembly == typeof(CompOutputAdjustable).Assembly).ToArray())
                w.Close(false);
            Find.Selector.ClearSelection();
            yield return 4;
        }
        var font = Text.CurFontStyle.font;
        var visible = string.Join("", result.Icons.Select(i => i.Label).Concat(result.Labels).Append(result.Checks.GetValueOrDefault("language")));
        foreach (char glyph in visible.Distinct().Where(c => !char.IsWhiteSpace(c) && !font.HasCharacter(c)))
            result.MissingGlyphs.Add($"{glyph} U+{(int)glyph:X4}");
        if (result.MissingGlyphs.Count > 0)
            result.Warnings.Add("Missing primary font glyphs (check fallback rendering): " + string.Join(", ",result.MissingGlyphs.Take(20)));
        if (request.Plan.Restart)
        {
            result.State = State();
            var components = Current.Game.components;
            int index = components.IndexOf(this);
            components.RemoveAt(index);
            try { GameDataSaveLoader.SaveGame("checkpoint"); }
            finally { components.Insert(index, this); }
            result.Output = Hash(Path.Combine(Profile,"Saves/checkpoint.rws"));
        }
        yield return 10;
    }

    private string State() => $"tick={Tick} {port.ThingID}->{(port.BoundStorageUnit as Thing)?.ThingID} " +
        $"limits={Limits.Min},{Limits.Max} output={cooker.GetComp<CompOutputAdjustable>().CurrentCell} " +
        $"meals={Count("MealSimple")} rice={Count("RawRice")}";

    private static void Camera() => Find.CameraDriver.SetRootPosAndSize(Map.Center.ToVector3Shifted(), 13);
    private static void SetTime(float day) => Find.TickManager.DebugSetTicksGame(Tick +
        Mathf.RoundToInt(Mathf.Repeat(day - GenLocalDate.DayPercent(Map), 1) * GenDate.TicksPerDay));

    private static void Prepare()
    {
        SetTime(.5f);
        var parking = new Queue<IntVec3>(CellRect.CenteredOn(P(0,39),29,6)
            .Where(c => c.Standable(Map) && !c.Fogged(Map) && c.GetFirstPawn(Map) == null));
        foreach (var p in Map.mapPawns.AllPawnsSpawned.ToArray())
        {
            p.Position = parking.Dequeue();
            p.Notify_Teleported(false);
            if (p.Faction == Faction.OfPlayer) p.workSettings?.DisableAll();
        }
        foreach (var zone in Map.zoneManager.AllZones.ToArray()) zone.Delete();
        foreach (var cell in CellRect.CenteredOn(Map.Center, 30))
        {
            Map.fogGrid.Unfog(cell);
            Map.roofGrid.SetRoof(cell, null);
            foreach (var t in cell.GetThingList(Map).ToArray())
                if (t.def.category is ThingCategory.Building or ThingCategory.Plant or ThingCategory.Item or ThingCategory.Filth) t.DeSpawn();
            if (Map.terrainGrid.CanRemoveTopLayerAt(cell)) Map.terrainGrid.RemoveTopLayer(cell, false);
            Map.terrainGrid.SetTerrain(cell, cell.z >= Map.Center.z + 4 ? TerrainDefOf.Soil : TerrainDefOf.Concrete);
            Map.snowGrid.SetDepth(cell, 0);
            Map.areaManager.Home[cell] = true;
        }
        foreach (var t in Map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver).ToArray())
            if (t.def.category == ThingCategory.Item) t.DeSpawn();
        Map.weatherManager.TransitionTo(DefDatabase<WeatherDef>.GetNamed("Clear"));
    }

    private T Place<T>(string id,int x,int z) where T : Building
    {
        if (loaded) return P(x,z).GetThingList(Map).OfType<T>().Single(t => t.def.defName == id);
        var t = (T)ThingMaker.MakeThing(ThingDef.Named(id));
        t.SetFactionDirect(Faction.OfPlayer);
        GenSpawn.Spawn(t, P(x,z), Map, Rot4.North);
        t.PostMapInit();
        if (t.GetComp<CompPowerTrader>() is { } power) power.PowerOn = true;
        return t;
    }

    private void Bind()
    {
        for (int i = 0; i < 9; i++)
        {
            var store = Place<Building_MassStorageUnitPowered>("PRF_DigitalStorageUnit_I", -11 + i % 3 * 5, 2 - i / 3 * 5);
            stores.Add(store);
            if (!loaded) store.RenamableLabel = $"Store {i:D2}";
        }
        port = Place<Building_StorageUnitIOPort>("PRF_IOPort_I", 3, 1);
        cooker = Place<Building_SimpleAssembler>("PRF_SelfCookerI", 8, 0);
        dock = Place<Building_DroneCultivator>("PRF_DroneCultivator_III", 1, 7);
        if (loaded) return;
        port.IOMode = StorageIOMode.Output;
        port.BoundStorageUnit = stores[0];
        Limits.Min = 25; Limits.Max = 75; Limits.UseMin = Limits.UseMax = true;
        var item = ThingMaker.MakeThing(ThingDefOf.Steel);
        item.stackCount = 23;
        stores[0].HandleNewItem(item);
    }
}
