using System;
using Verse;

namespace ModReports;

/// <summary>
/// The mod that the reports are about. The code of the reports knows it only through this class,
/// so other mods can use the same code later.
/// </summary>
internal sealed class ReportMod
{
    /// <summary>Set once, when the mod starts.</summary>
    internal static ReportMod Current { get; set; }

    internal required ModContentPack Content { get; init; }
    internal required string Name { get; init; }
    internal required string Version { get; init; }
    /// <summary>Folder for the files of a report, inside the save data of the game.</summary>
    internal required string Folder { get; init; }
    /// <summary>Name of the zip file. The translated steps for GitHub mention it.</summary>
    internal required string Archive { get; init; }
    /// <summary>Beginning of the translation keys.</summary>
    internal required string Keys { get; init; }
    /// <summary>Texture of the button in the panel of a building.</summary>
    internal required string Icon { get; init; }
    /// <summary>Names of the namespaces. An error with one of them belongs to this mod.</summary>
    internal required string[] Namespaces { get; init; }
    internal required string HarmonyId { get; init; }
    /// <summary>Address of the report server, or null. Then reports go only to GitHub and Steam.</summary>
    internal required string Server { get; init; }
    /// <summary>Public copy of the file with the states of all reports, or null.</summary>
    internal string Statuses { get; init; }
    /// <summary>Address of a new issue on GitHub.</summary>
    internal required string Issues { get; init; }
    internal required string Discussions { get; init; }
    /// <summary>False if another mod shows the buttons for reports. Answers to earlier reports still arrive.</summary>
    internal bool HasButtons { get; init; } = true;
    /// <summary>Whether a building shows a warning now.</summary>
    internal Func<Thing, bool> Warns { get; init; } = _ => false;
    /// <summary>More facts for the report, one in each line.</summary>
    internal Func<string> Facts { get; init; } = () => "";

    internal string Prefix => $"[{Name}] ";
}
