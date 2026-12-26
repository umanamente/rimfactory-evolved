using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using HarmonyLib;
using RimWorld;
using Steamworks;
using UnityEngine;
using Verse;

namespace ModReports;

/// <summary>
/// Everything a report contains. <see cref="Collect"/> reads the game on the main thread.
/// <see cref="Pack"/> reads and compresses files and may run on another thread.
/// </summary>
internal sealed class ReportData
{
    // The server refuses larger files.
    internal const long MaxArchive = 10 * 1024 * 1024;
    private const int MaxMachine = 40000;

    internal string What { get; private set; }
    internal string Contact { get; private set; }
    internal string Steam { get; private set; }
    internal string Mod { get; private set; }
    internal string Game { get; private set; }
    internal string System { get; private set; }
    internal string Language { get; private set; }
    internal string Selected { get; private set; }
    internal string FirstError { get; private set; }
    internal string Fingerprint { get; private set; }
    internal string Summary { get; private set; }
    internal string SavePath { get; private set; }
    private byte[] picture;
    private readonly Dictionary<string, string> texts = [];
    private string log, settings, crashes;

    internal static string Folder => Path.Combine(GenFilePaths.SaveDataFolderPath, ReportMod.Current.Folder);
    internal static string Archive => Path.Combine(Folder, ReportMod.Current.Archive);
    internal static FileInfo LastSave => GenFilePaths.AllSavedGameFiles.FirstOrDefault();

    internal string Facts => $"{ReportMod.Current.Name} {Mod}, RimWorld {Game}, {System}, {LoadedModManager.RunningModsListForReading.Count} mods";

    private static string Clean(string text) => ReportText.Clean(text, Environment.UserName, Environment.MachineName);

    internal static LogMessage FirstOwnError() => Log.Messages.FirstOrDefault(m => m.type == LogMessageType.Error &&
        IsOurs(m));

    private static bool IsOurs(LogMessage message) =>
        ReportText.Mentions(message.text, ReportMod.Current.Namespaces) || ReportText.Mentions(message.StackTrace, ReportMod.Current.Namespaces);

    internal static ReportData Collect(string what, string contact, bool withSteam, byte[] picture, bool withSave)
    {
        var error = FirstOwnError();
        string errorText = error == null ? "" : Clean(error.text + "\n" + error.StackTrace);
        var selected = Current.ProgramState == ProgramState.Playing
            ? Find.Selector.SelectedObjects.OfType<Building>().Where(b => b.Spawned).Take(3).ToList() : [];
        var data = new ReportData
        {
            What = what.Trim(),
            Contact = contact.Trim(),
            Steam = withSteam ? $"{SteamFriends.GetPersonaName()} https://steamcommunity.com/profiles/{SteamUser.GetSteamID()}" : "",
            Mod = ReportMod.Current.Version,
            Game = VersionControl.CurrentVersionStringWithRev,
            System = SystemInfo.operatingSystem,
            Language = LanguageDatabase.activeLanguage?.folderName ?? "",
            Selected = string.Join(", ", selected.Select(b => $"{b.def.defName} {b.Position}")),
            FirstError = ReportText.Shorten(errorText, 4000, 1000),
            Fingerprint = ReportText.Fingerprint(errorText, ReportMod.Current.Namespaces),
            SavePath = withSave ? LastSave?.FullName : null,
            picture = picture,
            log = Application.consoleLogPath,
            crashes = Path.Combine(Application.persistentDataPath, "Crashes"),
            settings = GenFilePaths.ConfigFolderPath
        };
        var summary = new StringBuilder();
        data.Section(summary, "Game", GameFacts);
        data.Section(summary, "Errors", Errors);
        data.Section(summary, "Other mods that change the same methods", SharedPatches);
        foreach (var building in selected) data.Section(summary, building.def.defName, () => Machine(building));
        data.texts["report.txt"] = $"{data.What}\n\n{data.Facts}\n\n{summary}";
        data.texts["mods.txt"] = Mods();
        data.Summary = ReportText.Shorten(summary.ToString(), 15000, 4000);
        return data;
    }

    // A report about a broken game must not fail because one part of the game is broken.
    private void Section(StringBuilder text, string title, Func<string> content)
    {
        string value;
        try { value = content(); }
        catch (Exception e) { value = "Could not read: " + e; }
        text.Append("== ").Append(title).Append(" ==\n").Append(Clean(value)).Append("\n\n");
    }

    private static string GameFacts()
    {
        var text = new StringBuilder();
        text.Append("Expansions: ").AppendJoin(", ", ModsConfig.ActiveModsInLoadOrder.Where(m => m.Official && !m.IsCoreMod).Select(m => m.Name)).Append('\n');
        text.Append($"Graphics: {SystemInfo.graphicsDeviceName}, {Screen.width}x{Screen.height}, UI scale {Prefs.UIScale}\n");
        text.Append($"Developer mode: {Prefs.DevMode}\n{ReportMod.Current.Facts()}\n");
        if (Current.ProgramState != ProgramState.Playing) return text.Append("No colony is loaded\n").ToString();
        text.Append($"Tick {Find.TickManager.TicksGame}, colony started in {Find.TickManager.gameStartAbsTick}\n");
        foreach (var map in Find.Maps)
            text.Append($"Map {map.uniqueID}: {map.Size.x}x{map.Size.z}, {map.Biome?.defName}, {map.mapPawns.FreeColonistsSpawnedCount} colonists, " +
                        $"{map.listerThings.AllThings.Count} things, {map.listerBuildings.allBuildingsColonist.Count} buildings\n");
        return text.ToString();
    }

    private static string Errors()
    {
        var problems = Log.Messages.Where(m => m.type != LogMessageType.Message).ToList();
        var text = new StringBuilder($"{problems.Count} errors and warnings are still in the game's list\n");
        foreach (var message in problems.OrderByDescending(IsOurs).Take(25))
            text.Append($"[{message.type}, {message.repeats}x] {ReportText.Shorten(message.text, 1200, 300)}\n")
                .Append(message.type == LogMessageType.Error ? ReportText.Shorten(message.StackTrace, 1500, 0) + "\n" : "");
        return text.ToString();
    }

    // Two mods in one method are the usual cause of a conflict.
    private static string SharedPatches()
    {
        string own = ReportMod.Current.HarmonyId;
        var lines = new List<string>();
        foreach (var method in Harmony.GetAllPatchedMethods())
        {
            var owners = Harmony.GetPatchInfo(method)?.Owners;
            if (owners == null || owners.Count < 2 || !owners.Contains(own)) continue;
            lines.Add($"{method.DeclaringType?.FullName}.{method.Name}: {string.Join(", ", owners.Where(o => o != own))}");
        }
        return lines.Count == 0 ? "none" : string.Join("\n", lines.Order(StringComparer.Ordinal).Take(200));
    }

    private static string Machine(Building building)
    {
        var text = new StringBuilder($"{building.LabelCap}, map {building.Map.uniqueID}, {building.Position}, rotation {building.Rotation.AsInt}\n");
        if (building.TryGetComp<CompPowerTrader>() is { } power)
            text.Append($"Power: {(power.PowerOn ? "on" : "off")}, {power.PowerOutput} W\n");
        text.Append(building.GetInspectString()).Append("\n\nCells around it:\n");
        foreach (var cell in building.OccupiedRect().ExpandedBy(1).ClipInsideMap(building.Map))
        {
            var things = cell.GetThingList(building.Map).Where(t => t != building).Take(8).Select(t => $"{t.def.defName} x{t.stackCount}").ToList();
            if (things.Count > 0) text.Append(cell).Append(": ").AppendJoin(", ", things).Append('\n');
        }
        // The saved state of a full archive takes seconds to write and says nothing new.
        if ((building as IThingHolder)?.GetDirectlyHeldThings()?.Count > 200) return text.ToString();
        return text.Append("\nSaved state:\n").Append(ReportText.Shorten(Scribe.saver.DebugOutputFor(building), MaxMachine, 0)).ToString();
    }

    private static string Mods() => string.Join("\n", LoadedModManager.RunningModsListForReading.Select((mod, index) =>
        $"{index + 1}. {mod.Name} | {mod.PackageIdPlayerFacing} | {mod.ModMetaData?.ModVersion} | " +
        (mod.ModMetaData?.OnSteamWorkshop == true ? "Workshop " + mod.ModMetaData.GetPublishedFileId() : mod.ModMetaData?.Source.ToString())));

    /// <summary>Writes the zip file. Returns false when the save had to be left out because of its size.</summary>
    internal bool Pack()
    {
        Directory.CreateDirectory(Folder);
        AddLog();
        foreach (var file in Directory.Exists(settings) ? Directory.GetFiles(settings, $"Mod_{ReportMod.Current.Content.FolderName}_*.xml") : [])
            texts["settings/" + Path.GetFileName(file)] = Clean(ReadShared(file, 500000, 0));
        AddCrash();
        Write(SavePath);
        if (SavePath == null || new FileInfo(Archive).Length <= MaxArchive) return true;
        Write(null);
        return false;
    }

    private void AddLog()
    {
        if (File.Exists(log)) texts["Player.log"] = Clean(ReadShared(log, 1_000_000, 3_000_000));
    }

    // RimWorld 1.7 writes a zip for each crash. Its memory dump can contain anything, so only two texts are taken.
    private void AddCrash()
    {
        if (!Directory.Exists(crashes)) return;
        var latest = new DirectoryInfo(crashes).GetFiles("*.zip").MaxBy(f => f.LastWriteTimeUtc);
        if (latest == null || latest.LastWriteTimeUtc < DateTime.UtcNow.AddDays(-2)) return;
        try
        {
            using var zip = ZipFile.OpenRead(latest.FullName);
            foreach (string name in new[] { "summary.txt", "Player.log" })
            {
                if (zip.GetEntry(name) is not { } entry) continue;
                using var reader = new StreamReader(entry.Open());
                texts["crash/" + name] = Clean(ReportText.Shorten(reader.ReadToEnd(), 1_000_000, 1_000_000));
            }
        }
        catch (Exception e) when (e is IOException or InvalidDataException) { texts["crash/error.txt"] = Clean(e.Message); }
    }

    private void Write(string save)
    {
        using var zip = new ZipArchive(File.Create(Archive), ZipArchiveMode.Create);
        foreach (var (name, text) in texts)
        {
            using var writer = new StreamWriter(zip.CreateEntry(name).Open());
            writer.Write(text);
        }
        if (picture != null)
        {
            using var stream = zip.CreateEntry("screenshot.jpg", CompressionLevel.NoCompression).Open();
            stream.Write(picture);
        }
        if (save == null) return;
        using var source = new FileStream(save, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var target = zip.CreateEntry("save.rws").Open();
        source.CopyTo(target);
    }

    // The game keeps its log open, and a log of a broken game can take gigabytes.
    private static string ReadShared(string path, int head, int tail)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        if (stream.Length <= head + tail)
        {
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
        var buffer = new byte[head + tail];
        stream.ReadExactly(buffer, 0, head);
        long skipped = stream.Length - head - tail;
        stream.Seek(-tail, SeekOrigin.End);
        stream.ReadExactly(buffer, head, tail);
        return Encoding.UTF8.GetString(buffer, 0, head) + $"\n\n... {skipped} bytes left out ...\n\n" + Encoding.UTF8.GetString(buffer, head, tail);
    }
}
