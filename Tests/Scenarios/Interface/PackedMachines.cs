using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

internal static class PackedMachines
{
    public static void Run(Map map, Action<string> report)
    {
        int failures = 0;
        string[] defs = ["PRF_PartAssembler", "PRF_AutoCrafterSimple", "PRF_TypeTwoAssembler_I"];
        for (int i = 0; i < defs.Length; i++)
        {
            var def = ThingDef.Named(defs[i]);
            var cell = map.Center + new IntVec3((i - 1) * 9, 0, 0);
            var machine = def.tradeability.TraderCanSell()
                ? StockGeneratorUtility.TryMakeForStockSingle(def, 1, null)
                : ThingMaker.MakeThing(def);
            var box = machine.MakeMinified();
            var wire = ThingMaker.MakeThing(ThingDef.Named("PowerConduit"));
            wire.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(wire, cell, map);

            void Inspect(string phase, bool packed)
            {
                string text = packed ? box.GetInspectString() : machine.GetInspectString();
                string products = "SAL3_Products".Translate(0, 100);
                bool status = i == 1
                    ? text.Contains("PRF.AutoMachineTool.StatReady".Translate().ToString()) ||
                      ("PRF.AutoMachineTool.WaitingForBench".CanTranslate() &&
                       text.Contains("PRF.AutoMachineTool.WaitingForBench".Translate().ToString()))
                    : text.Contains(products);
                bool ok = packed
                    ? box.InnerThing == machine && text.Contains("NotInstalled".Translate().ToString()) &&
                      !status && !text.Contains("AssemblerNoBills".Translate().ToString())
                    : machine.Spawned && status;
                report($"{machine.ThingID} {phase} trade={def.tradeability} ok={ok} inspect=[{text.Replace("\n", " | ")}]");
                if (!ok) failures++;
            }

            void Install()
            {
                if (box.Spawned) box.DeSpawn();
                box.InnerThing = null;
                if (machine.Faction == null) machine.SetFactionDirect(Faction.OfPlayer);
                GenSpawn.Spawn(machine, cell, map, Rot4.North);
                machine.TryGetComp<CompPowerTrader>().PowerOn = true;
            }

            Inspect("new", true);
            Install();
            Inspect("installed", false);
            box = machine.Uninstall();
            Inspect("uninstalled", true);
            Install();
            Inspect("reinstalled", false);
            if (i != 2) continue;

            var recipe = DefDatabase<RecipeDef>.GetNamed("Make_Gun_ChargeRifle");
            var recipes = (List<RecipeDef>)machine.GetType().GetField("Recipes").GetValue(machine);
            recipes.Add(recipe);
            var bill = new Bill_Production(recipe);
            ((IBillGiver)machine).BillStack.AddBill(bill);
            var inputs = (IEnumerable<IntVec3>)machine.GetType().GetProperty("IngredientStackCells").GetValue(machine);
            var cells = inputs.Where(c => c.GetEdifice(map) == null && c.Standable(map)).ToArray();
            int n = 0;
            foreach (var cost in recipe.ProducedThingDef.costList)
            {
                var item = ThingMaker.MakeThing(cost.thingDef);
                item.stackCount = cost.count;
                GenSpawn.Spawn(item, cells[n++], map);
            }
            for (int tick = 0; tick < 125; tick++) Find.TickManager.DoSingleTick();
            string before = machine.GetInspectString();
            box = machine.Uninstall();
            string packed = box.GetInspectString();
            Install();
            string after = machine.GetInspectString();
            bool retained = before.Contains(recipe.label) && !packed.Contains(recipe.label) && after.Contains(recipe.label);
            report($"{machine.ThingID} active order ok={retained} before=[{before}] packed=[{packed}] after=[{after}]");
            if (!retained) failures++;
        }
        if (failures != 0) throw new InvalidOperationException($"{failures} incorrect machine inspections");
    }
}
