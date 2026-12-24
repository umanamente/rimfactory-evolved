using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using static RimFactoryEvolved.CoreProvider;

namespace RimFactoryEvolved.Conflict;

internal sealed class ModProfile
{
    private readonly string path;
    private readonly byte[] original;
    private readonly string[] expansions;
    private bool attempted;

    internal readonly string[] Active;
    internal string BackupPath { get; private set; }

    internal ModProfile(string path)
    {
        this.path = path;
        original = File.ReadAllBytes(path);
        (Active, expansions) = Parse(original);
    }

    private static (string[], string[]) Parse(byte[] bytes)
    {
        var root = XDocument.Load(new MemoryStream(bytes)).Element("ModsConfigData")
            ?? throw new InvalidDataException();

        string[] List(string name) => root.Elements(name).Single().Elements()
            .Select(e => e.Name == "li" && !e.HasElements && !string.IsNullOrWhiteSpace(e.Value)
                ? e.Value : throw new InvalidDataException()).ToArray();

        return (List("activeMods"), List("knownExpansions"));
    }

    internal bool Unchanged() => File.ReadAllBytes(path).AsSpan().SequenceEqual(original);

    internal bool TrySave(Package[] mods, IEnumerable<string> loaded, Action<List<string>> save, string version)
    {
        if (attempted || !SwitchPlan.MatchesProfile(mods, loaded, Active) || !Unchanged())
            return false;
        attempted = true;
        var next = mods.Where(m => !Matches(m.BaseId, Revived)).Select(m => m.Id).ToArray();

        var backup = $"{path}.rfe-{Guid.NewGuid():N}.bak";
        using (var file = new FileStream(backup, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            file.Write(original);
            file.Flush(true);
        }
        if (!File.ReadAllBytes(backup).AsSpan().SequenceEqual(original))
            return false;
        BackupPath = backup;
        if (!Unchanged())
            return false;

        // RimWorld's writer returns void and can report an I/O failure without throwing.
        bool verified = false;
        try
        {
            save(next.ToList());
            var (written, known) = Parse(File.ReadAllBytes(path));
            verified = written.SequenceEqual(next) && known.SequenceEqual(expansions);
            return verified;
        }
        finally
        {
            if (!verified)
                RestoreTruncatedWrite(next, version);
        }
    }

    private void RestoreTruncatedWrite(string[] next, string version)
    {
        // Only repair an interrupted 1.7 write. Leave unrelated edits and even
        // well-formed but unexpected lists untouched, with the backup available.
        var expected = new XDocument(new XElement("ModsConfigData", new XElement("version", version),
            new XElement("activeMods", next.Select(id => new XElement("li", id))),
            new XElement("knownExpansions", expansions.Select(id => new XElement("li", id)))));
        using var bytes = new MemoryStream();
        expected.Save(bytes);
        using var file = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        if (file.Length >= bytes.Length)
            return;
        var current = new byte[file.Length];
        file.ReadExactly(current);
        if (!bytes.ToArray().AsSpan().StartsWith(current))
            return;

        file.Position = 0;
        file.Write(original);
        file.SetLength(original.Length);
        file.Flush(true);
    }
}
