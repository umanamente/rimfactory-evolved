using HarmonyLib;
using ProjectRimFactory.Storage;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimFactory.MachineTests;

// Bills supplied by a storage unit the pawn can only use through a port.
internal sealed partial class RemotePortJobs
{
    private Building_AdvancedStorageUnitIOPort second;
    private Building_WorkTable stove;
    private Bill_Production bill;

    private void RunBills()
    {
        void Meals(Setup s) => Cook(s, "CookMealSimple", Rice);
        void Pemmican(Setup s) => Cook(s, "Make_Pemmican", Rice, Meat);

        if (Selected("bill1")) Matrix("bill1", Meals);
        if (Selected("bill2")) Matrix("bill2", Pemmican);
        if (Selected("denied"))
            foreach (string fault in new[] { "unpowered", "occupied", "forbidden" })
                Case(new Setup($"denied: bill, {fault} port", true, true) { PortFault = fault }, Meals);
        if (Selected("ports"))
        {
            Case(new Setup("ports: two free", true, true) { SecondPort = true }, Pemmican);
            Case(new Setup("ports: first occupied", true, true) { SecondPort = true, PortFault = "occupied" }, Pemmican);
            Case(new Setup("ports: near walled in", true, true) { NearSealed = true }, Pemmican);
            Case(new Setup("ports: bench beside the port", true, true) { BenchAtPort = true }, Pemmican);
            Case(new Setup("ports: two stacks of one kind", true, true) { TwoStacks = true },
                s => Cook(s, "CookMealSimpleBulk", Rice));
        }
        if (Selected("interrupted"))
            foreach (string moment in new[] { "before pickup", "after pickup", "port loses power" })
                Case(new Setup("interrupted: " + moment, true, true) { Interrupt = moment }, Pemmican);
        if (Selected("bypass"))
        {
            Case(new Setup("bypass: one ingredient, sealed", true, true) { Bypass = true }, Meals);
            Case(new Setup("bypass: two ingredients, sealed", true, true) { Bypass = true }, Pemmican);
            Case(new Setup("bypass: two ingredients, open", false, true) { Bypass = true }, Pemmican);
        }
    }

    private void Cook(Setup _, string recipeName, params ThingDef[] ingredients)
    {
        Prepare(ingredients);
        foreach (var def in ingredients)
            if (setup.TwoStacks) SupplyTwoStacks(def);
            else Supply(def, 50);
        stove = Place<Building_WorkTable>("ElectricStove", setup.BenchAtPort ? At(3, 2) : At(-5, 4));
        var recipe = DefDatabase<RecipeDef>.GetNamed(recipeName);
        var product = recipe.products.Single();
        bill = new Bill_Production(recipe) { repeatMode = BillRepeatModeDefOf.RepeatCount, repeatCount = 1 };
        bill.SetStoreMode(BillStoreModeDefOf.DropOnFloor);
        stove.BillStack.AddBill(bill);
        Finish();
        var used = ingredients.ToDictionary(d => d, d =>
            recipe.ingredients.First(i => i.filter.Allows(d)).CountRequiredOfFor(d, recipe, bill));
        bool Done() => bill.repeatCount == 0 && Count(product.thingDef) == product.count;

        if (setup.Bypass)
        {
            var chosen = used.Select(u => new ThingCount(stock.First(t => t.def == u.Key), u.Value)).ToList();
            pawn.jobs.StartJob(WorkGiver_DoBill.TryStartNewDoBillJob(pawn, bill, stove, chosen, out Job _),
                JobCondition.InterruptForced);
        }
        else
        {
            pawn.workSettings.SetPriority(DefDatabase<WorkTypeDef>.GetNamed("Cooking"), 1);
            if (!Granted)
            {
                CheckDenied(1300);
                return;
            }
        }
        if (setup.Interrupt != null)
        {
            Interrupt(ingredients);
            return;
        }

        bool done = Until(Done, 5000);
        if (done) Tick();
        Check(done && jobs.Count == 1 && ends.All(e => e == nameof(JobCondition.Succeeded)),
            $"bill completed in one attempt: {Summary}, ticks={Age}, product={Count(product.thingDef)}/{product.count}");
        if (setup.Sealed) Check(visited.Contains(port) || visited.Contains(second), "the ingredients came through a port");
        if (near != null) Check(!visited.Contains(near), "nothing was sent to the unusable near port");
        CheckBalance(ingredients.Select(d => (d, 50 - (done ? used[d] : 0))).ToArray());
    }

    private void SupplyTwoStacks(ThingDef def)
    {
        // Full stacks do not merge on their way in.
        Supply(def, def.stackLimit);
        Supply(def, def.stackLimit);
        foreach (var item in stock) item.SplitOff(def.stackLimit - 25).Destroy();
        stocked[def.defName] = 50;
        if (stock.Distinct().Count() != 2 || !InStore) throw new InvalidOperationException("Expected two stacks");
    }

    private void Interrupt(ThingDef[] ingredients)
    {
        bool pickup = setup.Interrupt != "before pickup";
        bool reached = Until(() => pickup ? pawn.carryTracker.CarriedThing != null : visited.Contains(port), 2500);
        Check(reached && pawn.CurJob?.bill == bill, $"the job reached the moment: {Summary}");
        var full = ingredients.Select(d => (d, 50)).ToArray();
        if (setup.Interrupt == "port loses power")
        {
            port.GetComp<CompFlickable>().SwitchIsOn = false;
            bool stopped = Until(() => pawn.CurJob?.bill != bill, 2500);
            for (int i = 0; i < 1300; i++) Tick();
            Check(stopped && jobs.Count == 1, $"the job gives up and does not repeat: {Summary}");
            Check(full.All(e => Count(e.d) == 50), $"nothing is lost: {string.Join(", ", ingredients.Select(Where))}");
            return;
        }

        pawn.workSettings.DisableAll();
        pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
        CheckBalance(full);
        Check(pickup || InStore, "unused stock is back in the storage unit");
    }
}
