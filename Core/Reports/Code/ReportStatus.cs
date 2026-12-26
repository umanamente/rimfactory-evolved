using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ModReports;

/// <summary>
/// Reads the public file with the states of all reports. The names in it are hashes, and the answers are encrypted.
/// The key of a report is made by the game that sent it. The server repository writes the file, see core/status.js there.
/// </summary>
internal sealed class ReportStatus
{
    internal readonly record struct Message(long Id, string Text);

    /// <summary>State of the problem, for example "fixed".</summary>
    public string State { get; private init; }
    /// <summary>Version with the fix, or null.</summary>
    public string Version { get; private init; }
    public List<Message> Messages { get; private init; }

    internal static string NewKey() => Guid.NewGuid().ToString();

    /// <summary>Finds the report with this key. Returns null if the file does not have it yet.</summary>
    internal static ReportStatus Find(JsonElement file, string key)
    {
        if (!file.GetProperty("reports").TryGetProperty(Name(key), out var report)) return null;
        int number = report.GetProperty("issue").GetInt32();
        var issue = file.GetProperty("issues").EnumerateArray().First(i => i.GetProperty("issue").GetInt32() == number);
        return new ReportStatus
        {
            State = issue.GetProperty("state").GetString(),
            Version = issue.TryGetProperty("version", out var version) ? version.GetString() : null,
            Messages = report.TryGetProperty("replies", out var replies) ? Read(key, replies.GetBytesFromBase64()) : []
        };
    }

    private static byte[] Hash(string text) => SHA256.HashData(Encoding.UTF8.GetBytes(text));

    private static string Name(string key) => Convert.ToHexStringLower(Hash("name:" + key).AsSpan(0, 16));

    private static List<Message> Read(string key, byte[] data)
    {
        const int nonce = 12, tag = 16;
        var text = new byte[data.Length - nonce - tag];
        using var cipher = new AesGcm(Hash("text:" + key), tag);
        cipher.Decrypt(data.AsSpan(0, nonce), data.AsSpan(nonce, text.Length), data.AsSpan(data.Length - tag), text);
        using var messages = JsonDocument.Parse(text);
        return messages.RootElement.EnumerateArray()
            .Select(m => new Message(m.GetProperty("id").GetInt64(), m.GetProperty("text").GetString())).ToList();
    }
}
