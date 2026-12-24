using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private void Stonecutting()
    {
        var worker = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
        var manual = (Building_WorkTable)Place("TableStonecutter", At(0, 20));
        var checks = new List<Action>();
        var failures = new List<string>();
        int x = -18;
        foreach (var rock in new[] { "Granite", "Marble" })
        foreach (var suffix in new[] { "Any", rock })
        {
            var recipe = DefDatabase<RecipeDef>.GetNamed("Make_StoneBlocks" + suffix);
            var input = ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("Chunk" + rock));
            var expected = GenRecipe.MakeRecipeProducts(recipe, worker, [input], input, manual).Single();
            recipe.Worker.ConsumeIngredient(input, recipe, map);
            Check(input.Destroyed && expected.def.defName == "Blocks" + rock && expected.stackCount == 20,
                $"Core {rock} {suffix} produced {expected.stackCount} {expected.def}");

            var table = (Building_WorkTable)Place("TableStonecutter", At(x, 10));
            x += 12;
            var sal = Place("PRF_AutoCrafter", table.InteractionCell);
            table.BillStack.AddBill(new Bill_Production(recipe)
            {
                repeatMode = BillRepeatModeDefOf.RepeatCount, repeatCount = 1
            });
            var chunk = Place(input.def.defName, sal.Position + IntVec3.West);
            checks.Add(() =>
            {
                var blocks = map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver)
                    .Where(t => t.def.defName.StartsWith("Blocks") && t.Position.InHorDistOf(sal.Position, 5)).ToList();
                var remaining = table.BillStack.Bills.OfType<Bill_Production>().Single().repeatCount;
                int count = blocks.Sum(t => t.stackCount);
                bool correct = chunk.Destroyed && remaining == 0 && blocks.All(t => t.def == expected.def)
                    && count == expected.stackCount;
                string detail = $"S.A.L. {rock} {suffix} consumed={chunk.Destroyed} remaining={remaining} blocks={count} expected={expected.stackCount} {expected.def}";
                Record(correct, detail);
                if (!correct) failures.Add(detail);
            });
        }
        Advance(3000);
        foreach (var check in checks) check();
        if (failures.Count != 0) throw new InvalidOperationException(string.Join(Environment.NewLine, failures));

        // Simulate an older save whose in-progress recipe now has an unknown product.
        var any = DefDatabase<RecipeDef>.GetNamed("Make_StoneBlocksAny");
        var original = any.specialProducts;
        var bench = (Building_WorkTable)Place("TableStonecutter", At(0, 0));
        var machine = Place("PRF_AutoCrafter", bench.InteractionCell);
        bench.BillStack.AddBill(new Bill_Production(any)
        {
            repeatMode = BillRepeatModeDefOf.RepeatCount, repeatCount = 1
        });
        var stone = Place("ChunkGranite", machine.Position + IntVec3.West);
        Advance(500);
        Check(!stone.Spawned && !stone.Destroyed, "Machine holds the input");
        try
        {
            any.specialProducts = [(SpecialProductType)255];
            Advance(3000);
            Check(stone.Spawned && bench.BillStack.Bills.OfType<Bill_Production>().Single().repeatCount == 1,
                "Unsupported product returns the stone and leaves the order pending");
        }
        finally
        {
            any.specialProducts = original;
        }
    }
}
