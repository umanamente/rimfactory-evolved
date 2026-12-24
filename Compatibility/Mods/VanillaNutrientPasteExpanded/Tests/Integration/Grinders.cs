using ProjectRimFactory.Storage;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private sealed partial class Factory
    {
        private readonly Dictionary<string, Building> grinders = [];
        private Building_NutrientPasteDispenser dispenser;
        private Building feed;

        // One separate grinder for each kind of feeder. The hopper of the game shows that the line itself works.
        private void Grinders()
        {
            Grinder("Hopper", -22, "RawPotatoes", grinderFirst: true);
            Grinder("PRF_SmartHopper", 0, "RawRice", grinderFirst: true);
            Grinder("PRF_IOPort_I", 20, "RawCorn", grinderFirst: false);
            Grinder("PRF_IOPort_IFridge", 20, "RawAgave", grinderFirst: true, z: 24);
            // The dispenser of the game asks for a hopper too.
            dispenser = Building<Building_NutrientPasteDispenser>("NutrientPasteDispenser", 8, -24);
            feed = Building<Building>("PRF_SmartHopper", 8, -26);
            if (probe.loaded) return;
            ((IStoreSettingsParent)feed).GetStoreSettings().filter.SetAllow(ThingDef.Named("RawBerries"), true);
            Item("RawBerries", 75, feed.Position);
        }

        private void Grinder(string feeder, int x, string food, bool grinderFirst, int z = -20)
        {
            if (grinderFirst) Grind();
            var hopper = Building<Building>(feeder, x - 2, z);
            if (!grinderFirst) Grind();
            var port = hopper as Building_StorageUnitIOBase;
            var store = port == null ? null : Building<Building_MassStorageUnitPowered>("PRF_DigitalStorageUnit_I", x - 6, z);
            if (probe.loaded) return;

            if (port != null)
            {
                store.PostMapInit();
                for (int i = 0; i < 3; i++) store.HandleNewItem(Stack(ThingDef.Named(food), 75));
                port.BoundStorageUnit = store;
                port.IOMode = StorageIOMode.Output;
            }
            ((IStoreSettingsParent)hopper).GetStoreSettings().filter.SetAllow(ThingDef.Named(food), true);
            if (feeder == "PRF_SmartHopper")
                for (int i = 0; i < 3; i++) Item(food, 75, P(x - 4, z - 1 + i));
            else if (feeder == "Hopper") Item(food, 75, hopper.Position);

            void Grind()
            {
                grinders[feeder] = Building<Building>("VNPE_NutrientPasteGrinder", x, z);
                Building<Building>("VNPE_NutrientPasteVat", x + 2, z);
            }
        }

        private void Pasted()
        {
            foreach (var (feeder, grinder) in grinders)
            {
                var comp = grinder.AllComps.Single(c => c.GetType().Name == "CompResource");
                var net = comp.GetType().GetProperty("PipeNet").GetValue(comp);
                float meals = (float)net.GetType().GetProperty("Stored").GetValue(net);
                // One meal every 400 ticks.
                Check(meals is >= 9 and <= 11, $"Grinder fed by {feeder} made {meals} meals");
            }
            Check(dispenser.TryDispenseFood()?.def == ThingDefOf.MealNutrientPaste && feed.Position.GetFirstItem(Map)?.stackCount == 69,
                "Dispenser takes six berries from a smart hopper");
        }
    }
}
