using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace ProjectRimFactory.Skins;

// Writes the folder of a new retexture pack. Only Pack Studio and the tests use it, the game has no button for it.
internal static class PackMaker
{
    private const string Mod = "umanamente.rimfactoryevolved";

    // The original files of one machine, each with its name in the pack.
    internal sealed record Machine(string Look, IReadOnlyDictionary<string, string> Files);

    // Steam uploads the whole folder of a mod, so the samples are kept in another one.
    // A pack holds only the files that its author changes.
    internal static void Create(string pack, string samples, string name, string author, string gameVersion,
        IReadOnlyCollection<Machine> machines)
    {
        if (Directory.Exists(pack)) throw new IOException($"{pack} exists.");
        try
        {
            Directory.CreateDirectory(Path.Combine(pack, "About"));
            Directory.CreateDirectory(Path.Combine(pack, "Defs"));
            About(name, author, gameVersion).Save(Path.Combine(pack, "About", "About.xml"));
            new XDocument(new XElement("Defs", new XElement("ProjectRimFactory.Skins.SkinPackDef",
                new XElement("defName", "Pack_" + Slug(name)), new XElement("format", 1)))).Save(Path.Combine(pack, "Defs", "Pack.xml"));
            foreach (var machine in machines)
            {
                Directory.CreateDirectory(Path.Combine(pack, "Skin", "Machines", machine.Look));
                string folder = Path.Combine(samples, machine.Look);
                Directory.CreateDirectory(folder);
                foreach (var (file, source) in machine.Files) File.Copy(source, Path.Combine(folder, file), true);
            }
        }
        catch
        {
            if (Directory.Exists(pack)) Directory.Delete(pack, true);
            throw;
        }
    }

    private static XDocument About(string name, string author, string gameVersion) => new(new XElement("ModMetaData",
        new XElement("name", name.Trim()),
        new XElement("author", author.Trim()),
        new XElement("packageId", PackageId(name, author)),
        new XElement("supportedVersions", new XElement("li", gameVersion)),
        new XElement("modDependencies", new XElement("li", new XElement("packageId", Mod),
            new XElement("displayName", "RimFactory Evolved"),
            new XElement("steamWorkshopUrl", "steam://url/CommunityFilePage/3861838116"),
            new XElement("downloadUrl", "https://github.com/umanamente/rimfactory-evolved/releases/latest"))),
        new XElement("loadAfter", new XElement("li", Mod)),
        new XElement("description", $"{name.Trim()} is a retexture pack and an unofficial add-on for RimFactory Evolved.\n\n"
            + "Choose the look of each machine in the mod settings of RimFactory Evolved.\n\n"
            + "RimFactory Evolved: https://steamcommunity.com/sharedfiles/filedetails/?id=3861838116")));

    // The game allows only Latin letters, digits and dots, and 60 characters.
    internal static string PackageId(string name, string author) => $"{Slug(author)}.rfe.{Slug(name)}".ToLowerInvariant();

    internal static string Slug(string text)
    {
        var letters = text.Normalize(NormalizationForm.FormD).Where(char.IsAsciiLetterOrDigit).Take(26).ToArray();
        bool lost = text.Any(c => char.IsLetterOrDigit(c) && !char.IsAsciiLetterOrDigit(c)
            && c.ToString().Normalize(NormalizationForm.FormD).All(d => !char.IsAsciiLetterOrDigit(d)));
        // Names in other scripts keep apart by a number.
        return lost || letters.Length == 0 ? new string(letters.Take(16).ToArray()) + "x" + Number(text) : new string(letters);
    }

    private static string Number(string text) =>
        text.Trim().Aggregate(17u, (sum, c) => sum * 31 + c).ToString("x8", CultureInfo.InvariantCulture);
}
