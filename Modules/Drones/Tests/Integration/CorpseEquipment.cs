using System.Reflection;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimFactory.MachineTests;

internal static class CorpseEquipment
{
    public static void Run(Map map, Action<string> report)
    {
        var recipe = DefDatabase<RecipeDef>.GetNamed("ButcherCorpseFlesh");
        var failures = new List<string>();
        report($"Corpse equipment: {recipe.defName}, autoStripCorpses={recipe.autoStripCorpses}");
        for (int lane = 0; lane < 3; lane++)
        {
            string name = new[] { "manual", "S.A.L.", "assembler" }[lane];
            var cell = map.Center + new IntVec3(-17 + lane * 17, 0, 10);
            Thing giver = Place(lane == 2 ? "PRF_TypeOneAssembler_I" : "TableButcher", cell, map);
            Thing machine = lane == 1 ? Place("PRF_AutoCrafter", giver.InteractionCell, map) : giver;
            var corpseCell = lane == 0 ? giver.InteractionCell + IntVec3.West : machine.Position + IntVec3.West;
            IntVec3 output = IntVec3.Invalid;
            if (lane != 0)
            {
                output = (IntVec3)machine.GetType().GetMethod("OutputCell").Invoke(machine, null);
                if (lane == 2)
                {
                    var inputs = (IEnumerable<IntVec3>)machine.GetType().GetProperty("IngredientStackCells").GetValue(machine);
                    corpseCell = inputs.First(c => c != output && c.GetEdifice(map) == null && c.Standable(map));
                }
            }
            var (corpse, items) = MakeCorpse(corpseCell, map);
            var bill = new Bill_Production(recipe)
            {
                repeatMode = BillRepeatModeDefOf.RepeatCount, repeatCount = 1
            };
            bill.ingredientFilter.SetAllow(corpse.def, true);
            bill.ingredientFilter.SetAllow(DefDatabase<SpecialThingFilterDef>.GetNamed("AllowCorpsesStranger"), true);
            bill.ingredientFilter.SetAllow(DefDatabase<SpecialThingFilterDef>.GetNamed("AllowCorpsesColonist"), true);
            bill.SetStoreMode(BillStoreModeDefOf.DropOnFloor);
            if (lane == 2)
            {
                // Both providers expose the imported list; use the same recipe on each binary.
                var recipes = (List<RecipeDef>)giver.GetType().GetField("Recipes").GetValue(giver);
                if (!recipes.Contains(recipe)) recipes.Add(recipe);
            }
            ((IBillGiver)giver).BillStack.AddBill(bill);
            report($"{name} setup corpse={corpse.Position} machine={machine.Position} allowed={bill.IsFixedOrAllowedIngredient(corpse)} fixed={recipe.fixedIngredientFilter.Allows(corpse)} filter={bill.ingredientFilter.Allows(corpse)} forbidden={corpse.IsForbidden(Faction.OfPlayer)} power={machine.TryGetComp<CompPowerTrader>()?.PowerOn}");
            var bufferField = lane == 0 ? null : machine.GetType().GetField(lane == 1 ? "Products" : "ThingQueue",
                BindingFlags.Instance | BindingFlags.NonPublic);
            IEnumerable<Thing> Buffer() => (IEnumerable<Thing>)bufferField?.GetValue(machine) ?? [];
            string ItemState(Thing item) => State(item, Buffer());
            var expected = items.Select(item => Details(item)).ToArray();
            var expectedIdentity = items.Select(item => Details(item, includeHitPoints: false)).ToArray();
            var intactAtTransfer = new bool[items.Length];
            var states = items.Select(ItemState).ToArray();
            for (int i = 0; i < items.Length; i++)
                report($"{name} initial {expected[i]} {states[i]}");
            if (!corpse.InnerPawn.AnythingToStrip() || items.Any(t => t.Destroyed || t.Spawned || t.holdingOwner == null))
                throw new InvalidOperationException($"{name}: invalid equipped corpse fixture");

            Pawn worker = null;
            if (lane == 0)
            {
                do
                {
                    worker = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
                } while (worker.WorkTypeIsDisabled(DefDatabase<WorkTypeDef>.GetNamed("Cooking")));
                worker.skills.GetSkill(SkillDefOf.Cooking).Level = 20;
                GenSpawn.Spawn(worker, giver.InteractionCell, map);
                var job = WorkGiver_DoBill.TryStartNewDoBillJob(worker, bill, (IBillGiver)giver,
                    [new ThingCount(corpse, 1)], out _, false);
                worker.jobs.StartJob(job, JobCondition.InterruptForced);
            }

            int delivered = 0;
            int completedTicks = 0;
            for (int tick = 0; tick < 8000; tick++)
            {
                Find.TickManager.DoSingleTick();
                for (int i = 0; i < items.Length; i++)
                {
                    var state = ItemState(items[i]);
                    if (state == states[i]) continue;
                    states[i] = state;
                    report($"{name} +{tick + 1} {Details(items[i])} {state}");
                    if (!items[i].Destroyed && (items[i].Spawned || Buffer().Contains(items[i])) &&
                        Details(items[i]) == expected[i])
                        intactAtTransfer[i] = true;
                }
                // Clear the output for subsequent stacks after observing map ownership.
                // Each delivered stack keeps its original ID and is moved to an empty cell.
                if (lane != 0 && corpse.Destroyed)
                {
                    foreach (var product in output.GetThingList(map).Where(t => t.def.category == ThingCategory.Item).ToArray())
                    {
                        var destination = cell + new IntVec3(-4 + delivered % 8, 0, -6 - delivered / 8);
                        product.DeSpawn();
                        GenSpawn.Spawn(product, destination, map);
                        delivered++;
                    }
                }
                if (corpse.Destroyed && bill.repeatCount == 0 && ++completedTicks >= (lane == 0 ? 1 : 600))
                    break;
            }

            report($"{name} machine={machine.GetInspectString()} corpse spawned={corpse.Spawned} owner={corpse.holdingOwner?.Owner?.GetType().Name}");
            bool completed = corpse.Destroyed && bill.repeatCount == 0;
            var cuts = map.listerThings.AllThings.Where(t => t.Spawned && t.Position.InHorDistOf(cell, 8)
                && (t.def == ThingDef.Named("Meat_Human") || t.def == ThingDef.Named("Leather_Human"))).ToArray();
            report($"{name} completed={completed}, bill={bill.repeatCount}, corpse destroyed={corpse.Destroyed}, cuts={string.Join(",", cuts.Select(t => t.def.defName + ":" + t.stackCount))}");
            if (!completed || cuts.Length == 0)
                failures.Add($"{name}: bill or products incomplete");
            for (int i = 0; i < items.Length; i++)
            {
                var item = items[i];
                int count = map.listerThings.AllThings.Count(t => t.ThingID == item.ThingID);
                bool kept = item.Spawned && item.Map == map && !item.Destroyed && item.holdingOwner?.Owner == map
                    && count == 1 && intactAtTransfer[i] && Details(item, includeHitPoints: false) == expectedIdentity[i];
                report($"{name} final kept={kept} intactAtTransfer={intactAtTransfer[i]} occurrences={count} {Details(item)} {ItemState(item)}");
                if (!kept) failures.Add($"{name}: {item.ThingID} lost or changed");
            }
            if (worker != null) worker.DeSpawn();
        }
        if (failures.Count > 0)
            throw new InvalidOperationException(string.Join("; ", failures));
    }

    private static (Corpse, Thing[]) MakeCorpse(IntVec3 cell, Map map)
    {
        Rand.PushState(715);
        try
        {
            var pawn = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, null);
            pawn.apparel.DestroyAll();
            pawn.equipment.DestroyAllEquipment();
            pawn.inventory.DestroyAll();
            var shirt = (Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_BasicShirt"), ThingDefOf.Cloth);
            shirt.GetComp<CompQuality>().SetQuality(QualityCategory.Excellent, ArtGenerationContext.Colony);
            shirt.HitPoints = shirt.MaxHitPoints - 11;
            pawn.apparel.Wear(shirt);
            GenSpawn.Spawn(pawn, cell, map);
            pawn.Kill(null);
            var corpse = pawn.Corpse;
            corpse.SetForbidden(false);
            // Death normally drops equipment and inventory. Put these on the corpse explicitly
            // to model bodies that still hold them, and test the exact objects rather than new copies.
            var weapon = (ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("Gun_Revolver"));
            weapon.GetComp<CompQuality>().SetQuality(QualityCategory.Good, ArtGenerationContext.Colony);
            weapon.HitPoints = weapon.MaxHitPoints - 7;
            if (!pawn.equipment.GetDirectlyHeldThings().TryAdd(weapon, false))
                throw new InvalidOperationException("Cannot add equipment to corpse");
            var inventory = ThingMaker.MakeThing(ThingDefOf.Silver);
            inventory.stackCount = 13;
            if (!pawn.inventory.innerContainer.TryAdd(inventory, false))
                throw new InvalidOperationException("Cannot add inventory to corpse");
            return (corpse, [shirt, weapon, inventory]);
        }
        finally { Rand.PopState(); }
    }

    private static Thing Place(string name, IntVec3 cell, Map map)
    {
        var def = ThingDef.Named(name);
        var thing = ThingMaker.MakeThing(def, def.MadeFromStuff ? ThingDefOf.Steel : null);
        thing.SetFactionDirect(Faction.OfPlayer);
        if (thing.TryGetComp<CompPowerTrader>() != null) Place("PowerConduit", cell, map);
        GenSpawn.Spawn(thing, cell, map, Rot4.North);
        if (thing.TryGetComp<CompPowerTrader>() is { } power) power.PowerOn = true;
        return thing;
    }

    private static string Details(Thing thing, bool includeHitPoints = true)
    {
        string quality = thing.TryGetQuality(out var value) ? value.ToString() : "-";
        string tainted = thing is Apparel clothing ? clothing.WornByCorpse.ToString() : "-";
        string health = includeHitPoints ? $" hp={thing.HitPoints}" : "";
        return $"{thing.ThingID} {thing.def.defName} stack={thing.stackCount}{health} stuff={thing.Stuff?.defName} quality={quality} tainted={tainted}";
    }

    private static string State(Thing thing, IEnumerable<Thing> buffer) =>
        $"owner={thing.holdingOwner?.Owner?.GetType().Name ?? (buffer.Contains(thing) ? "output buffer" : "-")} spawned={thing.Spawned} destroyed={thing.Destroyed}";
}
