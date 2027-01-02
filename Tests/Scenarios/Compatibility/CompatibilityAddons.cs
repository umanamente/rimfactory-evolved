using System.Collections;
using HarmonyLib;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Storage;
using RimWorld;
using UnityEngine;
using Verse;
using static RimFactory.MachineTests.Packages;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    // Scenarios of add-ons from the Workshop. Each builds on the new map and is checked there and after the reload.
    private sealed partial class Factory
    {
        private readonly List<Action> addons = [];

        private void WorkshopAddons()
        {
            if (Has(Vaults)) NecerosVaults();
            if (Has(Totals)) TotalsTab();
            if (Has(Retexture)) Retextured();
            if (Has(Compact)) WallPort();
        }

        private static Thing Stack(ThingDef def, int count)
        {
            var thing = ThingMaker.MakeThing(def);
            thing.stackCount = count;
            return thing;
        }

        private void NecerosVaults()
        {
            int x = -18;
            foreach (var (name, limit) in new[] { ("SmallUndergroundVault", 512), ("UndergroundVault", 1024) })
            {
                var vault = Building<Building_MassStorageUnit>("NEC_" + name, x, 24);
                x += 6;
                if (!probe.loaded)
                {
                    vault.HandleNewItem(Stack(ThingDefOf.Steel, 25));
                    vault.HandleNewItem(Stack(ThingDefOf.Gold, 7));
                }
                int Held(ThingDef def) => vault.StoredItems.Where(t => t.def == def).Sum(t => t.stackCount);
                addons.Add(() =>
                {
                    Check(vault.ModExtensionCrate.limit == limit && Held(ThingDefOf.Steel) == 25 && Held(ThingDefOf.Gold) == 7,
                        $"{name} limit={vault.ModExtensionCrate.limit} steel={Held(ThingDefOf.Steel)} gold={Held(ThingDefOf.Gold)}");
                    if (!probe.loaded) return;
                    vault.StoredItems.Single(t => t.def == ThingDefOf.Gold).DeSpawn();
                    Check(Held(ThingDefOf.Gold) == 0 && vault.StoredItemsCount == 1, name + " counts one stack after the gold left");
                });
            }
        }

        // The tab and its rows are private types of the add-on.
        private void TotalsTab()
        {
            int x = 0;
            foreach (string id in new[] { "PRF_ColdStorageUnit_I", "PRF_DigitalStorageUnit_I" })
            {
                var building = Building<Building>(id, x, 24);
                var store = (ILinkableStorageParent)building;
                x += 7;
                if (!probe.loaded)
                {
                    store.HandleNewItem(Stack(ThingDefOf.Steel, 75));
                    store.HandleNewItem(Stack(ThingDefOf.Steel, 10));
                    store.HandleNewItem(Stack(ThingDefOf.Gold, 7));
                }
                addons.Add(() =>
                {
                    var tabs = building.GetInspectTabs().Where(t => t.GetType().Name == "ITab_ItemTotals").ToArray();
                    Check(tabs.Length == 1, $"{id} has {tabs.Length} totals tab");
                    if (tabs.Length != 1) return;
                    Find.Selector.ClearSelection();
                    Find.Selector.Select(building, false, false);
                    tabs[0].OnOpen();
                    AccessTools.Method(tabs[0].GetType(), "EnsureCache").Invoke(tabs[0], [store]);
                    var rows = (IEnumerable)AccessTools.Field(tabs[0].GetType(), "rows").GetValue(tabs[0]);
                    var counts = rows.Cast<object>().Select(r => AccessTools.Field(r.GetType(), "CountText").GetValue(r)?.ToString()).ToArray();
                    Check(tabs[0].IsVisible && counts.Order().SequenceEqual(["7", "85"]), $"{id} totals={string.Join(",", counts)} visible={tabs[0].IsVisible}");
                    Find.Selector.ClearSelection();
                });
            }
        }

        // A belt that ends at the wall feeds the port of Compact on its last cell.
        private void WallPort()
        {
            var store = Building<Building_MassStorageUnit>("PRF_DigitalStorageUnit_I", -18, 24);
            Building<Building>("Wall", 0, 25);
            var belt = Building<Building_BeltConveyor>("PRF_Conveyor_Simple_I", 0, 24);
            var port = Building<Building_StorageUnitIOBase>("PRFC_WallIOPort_I", 0, 24);
            if (!probe.loaded)
            {
                port.BoundStorageUnit = store;
                port.IOMode = StorageIOMode.Input;
                Require(belt.AcceptsThing(Stack(ThingDefOf.Silver, 21)), "The belt took 21 silver");
            }
            addons.Add(() =>
            {
                int Silver() => store.StoredItems.Where(t => t.def == ThingDefOf.Silver).Sum(t => t.stackCount);
                if (probe.loaded) Check(Silver() == 21, $"The wall port stored {Silver()} of 21 silver, on the belt {belt.GetDirectlyHeldThings().Sum(t => t.stackCount)}");
            });
        }

        private void Retextured()
        {
            var furnace = Building<Building>("PRF_FurnaceI", 14, 24);
            var terminal = Building<Building>("PRF_ResearchTerminal", 22, 24);
            addons.Add(() =>
            {
                var pack = LoadedModManager.RunningModsListForReading.Single(m => m.PackageId == Retexture);
                var own = pack.GetContentHolder<Texture2D>();
                string root = Path.Combine(pack.RootDir, "Textures");
                var paths = Directory.GetFiles(root, "*.png", SearchOption.AllDirectories)
                    .Select(file => Path.ChangeExtension(Path.GetRelativePath(root, file), null).Replace('\\', '/')).ToArray();
                int chosen = paths.Count(path => own.Get(path) is { } texture && ReferenceEquals(texture, ContentFinder<Texture2D>.Get(path, false)));
                Check(paths.Length > 0 && chosen == paths.Length, $"The game chose {chosen} of {paths.Length} textures of the add-on");
                Check(Math.Abs(furnace.def.graphicData.drawSize.x - 5.5f) < 0.001f, "Furnace drawn at the size of the add-on");
                void Drawn(Building building, Rot4 side, string path) =>
                    Check(own.Get(path) is { } texture && ReferenceEquals(texture, building.Graphic.MatAt(side, building).mainTexture), "Drawn with " + path);
                Drawn(furnace, Rot4.North, furnace.def.graphicData.texPath);
                foreach (var (side, suffix) in new[] { (Rot4.North, "north"), (Rot4.East, "east"), (Rot4.South, "south"), (Rot4.West, "west") })
                    Drawn(terminal, side, terminal.def.graphicData.texPath + "_" + suffix);
            });
        }
    }
}
