using HarmonyLib;
using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using Verse;
using Store = ProjectRimFactory.Storage.Building_MassStorageUnitPowered;
using Port = ProjectRimFactory.Storage.Building_AdvancedStorageUnitIOPort;

namespace RimFactory.MachineTests;

public sealed partial class MigrationProbe
{
    private static ResearchProjectDef Belts => DefDatabase<ResearchProjectDef>.GetNamed("PRF_BeltsI");
    private static Store Warehouse(int x, int z, params string[] items)
    {
        var store = Build<Store>("PRF_DigitalStorageUnit_I", x, z);
        store.PostMapInit();
        var settings = store.GetStoreSettings();
        settings.Priority = StoragePriority.Critical;
        settings.filter.SetDisallowAll();
        foreach (var item in items) settings.filter.SetAllow(ThingDef.Named(item), true);
        return store;
    }

    private static void BuildBase()
    {
        Find.ResearchManager.FinishProject(Belts, false);
        var store = Warehouse(-23, 16, "Chocolate");
        foreach (int x in new[] { -19, -15 })
        {
            Build<Port>("PRF_IOPort_II", x, 16).BoundStorageUnit = store;
            var arm = Build<Building_ItemPuller>("PRF_SimplePuller_I", x, 20, Rot4.East);
            arm.TakeSingleItems = x == -19;
            arm.settings.filter.SetDisallowAll();
            arm.settings.filter.SetAllow(ThingDef.Named(x == -19 ? "Silver" : "Gold"), true);
        }
        var group = Map.storageGroups.NewGroup("Spare parts");
        foreach (int x in new[] { -26, -22 })
            Build<Building_Storage>("Shelf", x, 23).SetStorageGroup(group);
        group.GetStoreSettings().filter.SetDisallowAll();
        group.GetStoreSettings().filter.SetAllow(ThingDef.Named("ComponentIndustrial"), true);
        var zone = new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile, Map.zoneManager);
        Map.zoneManager.RegisterZone(zone);
        zone.settings.filter.SetDisallowAll();
        zone.settings.filter.SetAllow(ThingDef.Named("Plasteel"), true);
        foreach (var cell in CellRect.CenteredOn(At(-15, 25), 1)) zone.AddCell(cell);
        Build<Building_WorkTable>("TableStonecutter", -28, 12);
        Build<Building_BeltConveyor>("PRF_Conveyor_Simple_I", -20, 11, Rot4.East);
    }

    private static string Filter(StorageSettings settings) =>
        string.Join(",", settings.filter.AllowedThingDefs.Select(d => d.defName).Order());
    private static string Flags(Port port) => $"{Field<bool>(port, "machineAccess")}/{Field<bool>(port, "pawnIntake")}";

    private void CaptureBase(Dictionary<string, string> state)
    {
        var group = Map.storageGroups.StorageGroupsForReading.Single();
        var zone = (Zone_Stockpile)At(-15, 25).GetZone(Map);
        var table = At<Building_WorkTable>(-28, 12);
        var recipes = table.def.AllRecipes.Where(r => r.AvailableNow && r.defName.StartsWith("Make_StoneBlocks"))
            .Select(r => r.defName).Order().ToArray();
        state["recipes"] = string.Join(",", recipes);
        state["research"] = Belts.defName + "/" + Belts.IsFinished;
        state["group"] = $"{group.GetUniqueLoadID()}/{group.RenamableLabel}/{Filter(group.GetStoreSettings())}/" +
            string.Join(",", group.members.Cast<Building>().Select(b => b.ThingID).Order());
        state["zone"] = $"{zone.GetUniqueLoadID()}/{Filter(zone.settings)}/{string.Join(",", zone.Cells.Select(c => c.ToString()).Order())}";
        Check(Belts.IsFinished && recipes.Contains("Make_StoneBlocksGranite") && group.MemberCount == 2 &&
            zone.Cells.Count == 9 && Filter(zone.settings) == "Plasteel" && Filter(group.GetStoreSettings()) == "ComponentIndustrial",
            "Wrong research, recipes, shelf group or stockpile");
        var store = At<Store>(-23, 16);
        state["base.store"] = $"{store.ThingID}/{store.GetStoreSettings().Priority}/{Filter(store.GetStoreSettings())}";
        foreach (int x in new[] { -19, -15 })
        {
            var arm = At<Building_ItemPuller>(x, 20);
            var port = At<Port>(x, 16);
            state[$"arm.{x}"] = $"{arm.ThingID}/{arm.TakeSingleItems}/{Filter(arm.settings)}";
            state[$"port.{x}"] = $"{port.ThingID}/{((Building)port.BoundStorageUnit)?.ThingID}/{port.IOMode}";
            state[$"port.flags.{x}"] = plan.Old ? "absent" : Flags(port);
            Check(port.BoundStorageUnit == store && arm.TakeSingleItems == (x == -19) &&
                Filter(arm.settings) == (x == -19 ? "Silver" : "Gold"), "Incorrect link or arm settings");
            if (!plan.Old)
            {
                bool changed = x == -19 && (plan.Stage != "migration" || result.Samples.Count == 3);
                Check(Flags(port) == (changed ? "True/False" : "False/True"), "Unexpected port flags");
            }
        }
        state["base.delivery"] = BaseDelivered.ToString();
    }

    private static void ChangePorts()
    {
        var port = At<Port>(-19, 16);
        AccessTools.Field(typeof(Port), "machineAccess").SetValue(port, true);
        AccessTools.Field(typeof(Port), "pawnIntake").SetValue(port, false);
    }

    private static int BaseDelivered => At(-19, 11).GetThingList(Map).Where(t => t.def.defName == "Synthread").Sum(t => t.stackCount);
    private static void SubmitBase()
    {
        var cloth = ThingMaker.MakeThing(ThingDef.Named("Synthread"));
        cloth.stackCount = 6;
        Require(At<Building_BeltConveyor>(-20, 11).AcceptsThing(cloth), "Base belt refused shipment");
    }

    private void VerifyBase()
    {
        Check(BaseDelivered == (NewOrder ? 12 : 6), $"Base belt delivered {BaseDelivered} synthread");
        Note($"Base belt delivered {BaseDelivered} synthread");
    }
}
