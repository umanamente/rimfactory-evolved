using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ModReports;

/// <summary>Sends a report. Called only after the player pressed the button.</summary>
internal static class ReportServer
{
    private static string Address => ReportMod.Current.Server;
    private static readonly HttpClient Client = CreateClient();

    internal readonly record struct Receipt(int Id, string Key, bool Files);

    internal sealed class LimitException : Exception { }

    /// <summary>Tells whether the server would accept a report of this player now.</summary>
    internal static async Task<bool> Accepts(CancellationToken cancel)
    {
        if (Address == null) return false;
        try
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            limit.CancelAfter(TimeSpan.FromSeconds(10));
            using var answer = JsonDocument.Parse(await Client.GetStringAsync(Address + "/v1/health", limit.Token).ConfigureAwait(false));
            return answer.RootElement.GetProperty("accepts").GetBoolean();
        }
        catch (Exception) { return false; }
    }

    /// <summary>The file with the states of all reports.</summary>
    internal static async Task<JsonDocument> Statuses()
    {
        // A local test server has its own reports.
        if (ReportMod.Current.Statuses != null && !new Uri(Address).IsLoopback)
        {
            try
            {
                using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(20));
                return JsonDocument.Parse(await Client.GetStringAsync(ReportMod.Current.Statuses, limit.Token).ConfigureAwait(false));
            }
            // Some networks block GitHub.
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { }
        }
        return JsonDocument.Parse(await Client.GetStringAsync(Address + "/v1/statuses").ConfigureAwait(false));
    }

    internal static async Task Answer(ReportInbox.Entry entry, string text, CancellationToken cancel)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{Address}/v1/reports/{entry.Id}/messages");
        request.Headers.Add("x-reply-key", entry.Key);
        request.Content = new StringContent(text, Encoding.UTF8, "text/plain");
        using var answer = await Client.SendAsync(request, cancel).ConfigureAwait(false);
        answer.EnsureSuccessStatusCode();
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(3) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("RimWorldModReports");
        return client;
    }

    internal static async Task<Receipt> Send(ReportData data, CancellationToken cancel)
    {
        string key = ReportStatus.NewKey();
        string json = JsonSerializer.Serialize(new
        {
            schema = 1,
            key,
            text = data.What,
            contact = data.Contact,
            steam = data.Steam,
            modVersion = data.Mod,
            gameVersion = data.Game,
            system = data.System,
            language = data.Language,
            selected = data.Selected,
            firstError = data.FirstError,
            fingerprint = data.Fingerprint,
            summary = data.Summary
        });
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var answer = await Client.PostAsync(Address + "/v1/reports", content, cancel).ConfigureAwait(false);
        if (answer.StatusCode == HttpStatusCode.TooManyRequests) throw new LimitException();
        answer.EnsureSuccessStatusCode();
        using var receipt = JsonDocument.Parse(await answer.Content.ReadAsStringAsync(cancel).ConfigureAwait(false));
        int id = receipt.RootElement.GetProperty("id").GetInt32();
        bool files = await SendFiles(id, receipt.RootElement.GetProperty("uploadKey").GetString(), cancel).ConfigureAwait(false);
        return new Receipt(id, key, files);
    }

    // The text has arrived by now, so lost files do not make the report fail.
    private static async Task<bool> SendFiles(int id, string key, CancellationToken cancel)
    {
        for (int attempt = 0; attempt < 2; attempt++)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Put, $"{Address}/v1/reports/{id}/archive");
                request.Headers.Add("x-upload-key", key);
                request.Content = new StreamContent(File.OpenRead(ReportData.Archive));
                request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/zip");
                using var answer = await Client.SendAsync(request, cancel).ConfigureAwait(false);
                if (answer.IsSuccessStatusCode) return true;
            }
            catch (Exception e) when (e is HttpRequestException or IOException || e is TaskCanceledException && !cancel.IsCancellationRequested) { }
        }
        return false;
    }
}
