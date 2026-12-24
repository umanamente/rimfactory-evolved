using System.Reflection;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

internal static class AssemblerStyles
{
    public static void Run(Map map, Action<string> report)
    {
        if (!ModsConfig.IdeologyActive || !ModsConfig.RoyaltyActive)
            throw new InvalidOperationException("Enable Ideology and Royalty for the style scenario.");

        var machine = ThingMaker.MakeThing(ThingDef.Named("PRF_TypeOneAssembler_I"));
        machine.SetFactionDirect(Faction.OfPlayer);
        var wire = ThingMaker.MakeThing(ThingDef.Named("PowerConduit"));
        wire.SetFactionDirect(Faction.OfPlayer);
        GenSpawn.Spawn(wire, map.Center, map);
        GenSpawn.Spawn(machine, map.Center, map, Rot4.North);
        machine.TryGetComp<CompPowerTrader>().PowerOn = true;
        var recipes = (List<RecipeDef>)machine.GetType().GetField("Recipes").GetValue(machine);
        var output = (IntVec3)machine.GetType().GetMethod("OutputCell").Invoke(machine, null);
        var cells = (IEnumerable<IntVec3>)machine.GetType().GetProperty("IngredientStackCells").GetValue(machine);
        var inputs = cells.Where(c => c != output && c.GetEdifice(map) == null && c.Standable(map)).ToArray();
        var running = machine.GetType().GetField("CurrentBillReport", BindingFlags.Instance | BindingFlags.NonPublic);
        var tracker = Faction.OfPlayer.ideos.PrimaryIdeo.style;
        var helmet = ThingDef.Named("Apparel_ArmorHelmetCataphract");
        var rifle = ThingDef.Named("Gun_ChargeRifle");
        var morbid = DefDatabase<ThingStyleDef>.GetNamed("Morbid_CataphractHelmet");
        var totemic = DefDatabase<ThingStyleDef>.GetNamed("Totemic_CataphractHelmet");
        tracker.SetStyleForThingDef(helmet, new() { styleDef = morbid, category = morbid.Category });
        int failed = 0;
        foreach (var def in new[] { helmet, rifle })
        {
            var styles = def.RelevantStyleCategories.SelectMany(c => c.thingDefStyles)
                .Where(s => s.ThingDef == def).Select(s => s.StyleDef).ToList();
            report($"{def} styles={string.Join(",", styles)} randomChance={def.randomStyleChance}");
            if (def == helmet && (!styles.Contains(morbid) || !styles.Contains(totemic)))
                throw new InvalidOperationException("Helmet styles missing");
            var recipe = DefDatabase<RecipeDef>.GetNamed("Make_" + def.defName);
            if (!recipes.Contains(recipe)) recipes.Add(recipe);

            for (int i = 0; i < 12; i++)
            {
                var bill = new Bill_Production(recipe)
                {
                    repeatMode = BillRepeatModeDefOf.RepeatCount, repeatCount = 1,
                    globalStyle = i % 3 == 0, style = i % 3 == 1 && def == helmet ? totemic : null
                };
                var expected = bill.globalStyle ? tracker.StyleForThingDef(def)?.styleDef : bill.style;
                var stock = new List<Thing>();
                foreach (var cost in def.costList)
                {
                    var item = ThingMaker.MakeThing(cost.thingDef);
                    item.stackCount = cost.count;
                    GenSpawn.Spawn(item, inputs[stock.Count], map);
                    stock.Add(item);
                }
                var stack = ((IBillGiver)machine).BillStack;
                stack.AddBill(bill);
                int ticks = 0;
                while (output.GetFirstItem(map) == null && ticks++ < 1000)
                {
                    Find.TickManager.DoSingleTick();
                    // Skip only the long work countdown. Keep ingredient selection, production and delivery.
                    if (running.GetValue(machine) is { } work)
                        work.GetType().GetField("WorkLeft").SetValue(work, 1f);
                }
                var product = output.GetFirstItem(map);
                if (product?.def != def || product.stackCount != 1 || bill.repeatCount != 0 || stock.Any(t => !t.Destroyed))
                    throw new InvalidOperationException($"Incomplete {def} at {output}: {product}, remaining={bill.repeatCount}, {machine.GetInspectString()}");
                bool ok = product.StyleDef == expected;
                report($"{product.ThingID} ticks={ticks} global={bill.globalStyle} expected={expected?.defName ?? "basic"} actual={product.StyleDef?.defName ?? "basic"} match={ok}");
                if (!ok) failed++;
                product.DeSpawn();
                stack.Delete(bill);
            }
        }
        if (failed != 0) throw new InvalidOperationException($"{failed} assembler products ignored the bill style");
    }
}
