using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using HarmonyLib;
using Verse;

namespace ModReports;

/// <summary>
/// Remembers the reports of this player and shows news about them in the main menu.
/// A player who never sent a report causes no network traffic.
/// </summary>
internal static class ReportInbox
{
    internal sealed class Entry
    {
        public int Id { get; set; }
        public string Key { get; set; }
        public DateTime Sent { get; set; }
        /// <summary>Number of the last answer that the player has seen.</summary>
        public long Read { get; set; }
        /// <summary>The last state that the player has seen.</summary>
        public string State { get; set; } = "received";
    }

    private const int MaxReports = 10, MaxDays = 120;
    private static string FilePath => Path.Combine(ReportData.Folder, "sent.json");
    private static List<Entry> entries;
    private static Task<List<(Entry, ReportStatus)>> check;

    internal static void Add(int id, string key)
    {
        Load();
        entries.Add(new Entry { Id = id, Key = key, Sent = DateTime.UtcNow });
        Save();
    }

    internal static void MarkRead(Entry entry, ReportStatus status)
    {
        entry.State = status.State;
        if (status.Messages.Count > 0) entry.Read = status.Messages.Max(m => m.Id);
        Save();
    }

    private static void Load()
    {
        if (entries != null) return;
        entries = [];
        try
        {
            if (File.Exists(FilePath)) entries = JsonSerializer.Deserialize<List<Entry>>(File.ReadAllText(FilePath)) ?? [];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { Warn(e); }
        entries.RemoveAll(entry => entry.Sent < DateTime.UtcNow.AddDays(-MaxDays));
        if (entries.Count > MaxReports) entries.RemoveRange(0, entries.Count - MaxReports);
    }

    private static void Save()
    {
        try
        {
            Directory.CreateDirectory(ReportData.Folder);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(entries));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Warn(e); }
    }

    private static void Warn(Exception e) => Log.Warning($"{ReportMod.Current.Prefix}The list of sent reports is not available. {e.Message}");

    private static async Task<List<(Entry, ReportStatus)>> Fetch(List<Entry> reports)
    {
        using var file = await ReportServer.Statuses().ConfigureAwait(false);
        return reports.Select(entry => (entry, status: ReportStatus.Find(file.RootElement, entry.Key)))
            .Where(r => r.status != null && (r.status.State != r.entry.State || r.status.Messages.Any(m => m.Id > r.entry.Read))).ToList();
    }

    /// <summary>Asks once for each start of the game. The patch runs only in the main menu, so a colony pays nothing.</summary>
    [HarmonyPatch(typeof(UIRoot_Entry), nameof(UIRoot_Entry.UIRootUpdate))]
    private static class MainMenu
    {
        private static bool done;

        private static void Postfix()
        {
            if (done || LongEventHandler.AnyEventNowOrWaiting) return;
            if (check == null)
            {
                Load();
                if (ReportMod.Current.Server == null || entries.Count == 0) { done = true; return; }
                var reports = entries.ToList();
                check = Task.Run(() => Fetch(reports));
            }
            if (!check.IsCompleted) return;
            done = true;
            // Without a connection the next start asks again.
            if (!check.IsCompletedSuccessfully) return;
            foreach (var (entry, status) in check.Result) Find.WindowStack.Add(new ReplyWindow(entry, status));
        }
    }
}
