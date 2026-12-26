using System.Linq;
using System.Reflection;
using ModReports;
using Verse;

namespace ProjectRimFactory.Common;

/// <summary>Connects the problem reports to this mod. This is the only link between both.</summary>
internal static class ReportSetup
{
    internal static void Connect(ModContentPack content, string harmonyId)
    {
        var assembly = typeof(ReportSetup).Assembly;
        ReportMod.Current = new ReportMod
        {
            Content = content,
            Name = "RimFactory Evolved",
            Version = assembly.GetName().Version?.ToString(3) ?? "",
            Folder = "RimFactoryReport",
            Archive = "rimfactory-report.zip",
            Keys = "RFE_Report_",
            Icon = "PRFUi/Report",
            Namespaces = ["ProjectRimFactory", "RimFactoryEvolved"],
            HarmonyId = harmonyId,
            // The release build adds the address. Other builds have none.
            Server = ReportText.ServerAddress(assembly.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "ReportServer")?.Value),
            Statuses = "https://raw.githubusercontent.com/umanamente/rfe/reports/reports.json",
            Issues = "https://github.com/umanamente/rimfactory-evolved/issues/new",
            Discussions = "https://steamcommunity.com/sharedfiles/filedetails/discussions/3861838116",
            Warns = MachineOverlay.Warns,
            Facts = () => $"Lite mode: {ProjectRimFactory_ModSettings.PRF_LiteMode}"
        };
    }
}
