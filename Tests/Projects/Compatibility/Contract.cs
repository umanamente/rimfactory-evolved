namespace RimFactory.MachineTests;

internal static class Packages
{
    internal const string Evolved = "umanamente.rimfactoryevolved", Revived = "spdskatr.projectrimfactory",
        Lite = "zymex.prf.lite", Drones = Revived + ".drones", Materials = "prf.materials",
        Insanity = "com.spdskatr.projectrimfactory.insanity", Xml = "umanamente.rfe.legacyfixture",
        Menu = "umanamente.rfe.compatibilitytests", Fridge = "rimfridge.kv.rw", Atomic = "dubwise.rimatomics",
        Fuse = "ratys.rtfuse", Pickup = "mehni.pickupandhaul", Paste = "vanillaexpanded.vnutriente",
        NiceBills = "andromeda.nicebilltab", Combat = "ceteam.combatextended",
        Vaults = "mlie.rimfactorynecerospatch", Totals = "cherryclaw.prfstoragetotals", Retexture = "aranmaho.prf.retexture",
        Mint = "dubwise.dubsmintmenus", Lights = "juanlopez2008.lightsout", Adaptive = "adaptive.storage.framework",
        Quality = "hatti.qualitybuilder", Social = "vanillaexpanded.vanillasocialinteractionsexpanded", Iso = "peren.isorim17",
        Trade = "drake.buyanything", Ship = "kentington.saveourship2", Vehicles = "smashphil.vehicleframework",
        Powl = "owlchemist.researchpowl", Tree = "mlie.researchtree", Jewelry = "kikohi.jewelry",
        Fishing = "vanillaexpanded.vcef", AlphaBiomes = "sarg.alphabiomes",
        Cooking = "vanillaexpanded.vcooke", Sushi = "vanillaexpanded.vcookesushi",
        Recycling = "vanillaexpanded.recycling", Brewing = "vanillaexpanded.vbrewe",
        FishIndustry = "mlie.fishindustry", Steelmaking = "mlie.vanillaironandsteel", Coal = "mlie.coalexpanded",
        Medieval = "oskarpotocki.vfe.medieval2", Compact = "minhquantran.projectrimfactorycompact",
        ExpandedFramework = "oskarpotocki.vanillafactionsexpanded.core", Core = "ludeon.rimworld",
        Royalty = Core + ".royalty", Ideology = Core + ".ideology", Biotech = Core + ".biotech",
        Odyssey = Core + ".odyssey", Anomaly = Core + ".anomaly";
    internal static readonly string[] Addons = [Drones, Materials, Insanity, Xml];
}

internal sealed record Module(string Path, string Hash);
internal sealed record PackageState(string Id, string Root, string[] Folders, Module[] Modules,
    bool Supported, int Things, string[] Missing);
internal sealed record RuntimeState(string Run, int Pid, string Profile, string Version, PackageState[] Mods,
    string[] Installed, string PortOwner);
internal sealed record MenuState(string Action, string Message, bool Window, bool Restart, string Backup,
    string[] Sorted, string[] Checks, string Error);
internal sealed record FactoryState(int Tick, string[] Ids, string[] Research, string[] Bills, string[] Counts);
internal sealed record FactoryResult(FactoryState AtEntry, FactoryState AtExit, string[] Jobs, string[] Checks,
    string Error);
