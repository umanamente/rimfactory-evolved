using ProjectRimFactory.Common;
using ProjectRimFactory.SAL3;
using ProjectRimFactory.SAL3.Tools;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.Sound;
using static ProjectRimFactory.AutoMachineTool.Ops;

namespace ProjectRimFactory.AutoMachineTool
{
    public abstract class SAL_TargetBench : IExposable
    {
        protected Building_AutoMachineTool mySAL;
        protected IntVec3 Position;
        protected Map map;
        protected Rot4 Rotation;

        //For IExposable
        public SAL_TargetBench()
        {

        }

        public SAL_TargetBench(Building_AutoMachineTool mySAL, IntVec3 position, Map map, Rot4 rotation)
        {
            this.mySAL = mySAL;
            Position = position;
            this.map = map;
            Rotation = rotation;
        }

        public abstract bool Ready();
        public abstract void Reserve();
        public abstract void Free();
        public abstract void WorkDone(out List<Thing> products);
        public abstract bool TryStartWork(out float workAmount);
        public abstract TargetInfo TargetInfo();

        public virtual void Reset(WorkingState workingState)
        {

        }
        public virtual void CreateWorkingEffect(MapTickManager mapTickManager)
        {

        }
        public virtual void CleanupWorkingEffect(MapTickManager mapTickManager)
        {

        }


        internal bool HasReservation { get; private set; }

        // Reinstall orders live on the destination blueprint, unlike uninstall and deconstruct.
        internal static bool NeedsWorker(Thing bench)
        {
            var orders = bench.Map.designationManager;
            return bench.IsBrokenDown() || orders.DesignationOn(bench, DesignationDefOf.Uninstall) != null
                || orders.DesignationOn(bench, DesignationDefOf.Deconstruct) != null
                || InstallBlueprintUtility.ExistingBlueprintFor(bench) != null;
        }

        protected void GeneralReserve(Building tb)
        {
            HasReservation = false;
            if (tb == null || !tb.Spawned || tb.Map != map) return;
            if (NeedsWorker(tb))
            {
                GeneralRelease(tb);
                return;
            }

            if (PRFGameComponent.PRF_StaticPawn == null) PRFGameComponent.GenStaticPawn();
            PRFGameComponent.PRF_StaticJob ??= new Job(PRFDefOf.PRFStaticJob);

            var manager = map.reservationManager;
            if (manager.IsReserved(tb))
            {
                HasReservation = manager.ReservedBy(tb, PRFGameComponent.PRF_StaticPawn, PRFGameComponent.PRF_StaticJob);
                return;
            }

            // The shared worker is unspawned, so ReservationManager.Reserve cannot claim the bench for it.
            var reservations = (List<ReservationManager.Reservation>)ReflectionUtility.SalReservations.GetValue(manager);
            reservations.Add(new ReservationManager.Reservation(PRFGameComponent.PRF_StaticPawn, PRFGameComponent.PRF_StaticJob, 1, -1, tb, null));
            HasReservation = true;
        }

        protected void GeneralRelease(Building tb)
        {
            HasReservation = false;
            var pawn = PRFGameComponent.PRF_StaticPawn;
            var job = PRFGameComponent.PRF_StaticJob;
            if (tb == null || tb.Destroyed || pawn == null || job == null) return;

            var manager = (map ?? mySAL?.Map)?.reservationManager;
            if (manager?.ReservedBy(tb, pawn, job) == true)
                manager.Release(tb, pawn, job);
        }

        public virtual void ExposeData()
        {
            Scribe_References.Look(ref map, "map");
            Scribe_References.Look(ref mySAL, "mySAL");
            Scribe_Values.Look(ref Position, "Position");
            Scribe_Values.Look(ref Rotation, "Rotation");
        }
    }

    internal enum SalStartIssue { None, Ingredients, Skill, Bench }

    public class SAL_TargetWorktable : SAL_TargetBench
    {
        public Building_WorkTable my_workTable;
        internal SalStartIssue Issue { get; private set; }
        internal Bill WaitingBill { get; private set; }
        internal IngredientCount Missing { get; private set; }

        private Bill bill;
        internal ThingDef ActiveProduct => bill?.recipe?.ProducedThingDef ?? bill?.recipe?.UIIconThing;
        private List<Thing> ingredients;
        private Thing dominant;
        private UnfinishedThing unfinished;

        [Unsaved]
        private Effecter workingEffect = null;
        [Unsaved]
        private Sustainer workingSound = null;

        //For IExposable
        public SAL_TargetWorktable()
        {

        }

        public SAL_TargetWorktable(Building_AutoMachineTool mySAL, IntVec3 position, Map map, Rot4 rotation, Building_WorkTable my_workTable) : base(mySAL, position, map, rotation)
        {
            this.my_workTable = my_workTable;
        }

        public override bool Ready()
        {
            if(my_workTable is null) return false; 

            return !(!my_workTable.CurrentlyUsableForBills() || !my_workTable.billStack.AnyShouldDoNow);
        }

        internal bool CanResumeBill() =>
            my_workTable is { Spawned: true } && my_workTable.Map == map && my_workTable.InteractionCell == Position
            && bill != null && my_workTable.billStack.Bills.Contains(bill) && bill.ShouldDoNow();

        public override void Free()
        {
            AllowBills();
            GeneralRelease(my_workTable);
        }
        public override void Reserve()
        {
            GeneralReserve(my_workTable);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Deep.Look(ref unfinished, "unfinished");
            Scribe_References.Look(ref bill, "bill");
            // Stone chunks and other non-stuff inputs use a temporary material.
            // Only actual ingredients have a saved object to reference.
            if (Scribe.mode != LoadSaveMode.Saving || ingredients?.Contains(dominant) == true)
                Scribe_References.Look(ref dominant, "dominant");
            Scribe_References.Look(ref my_workTable, "my_workTable");
            if (unfinished == null)
            {
                Scribe_Collections.Look(ref ingredients, "ingredients", LookMode.Deep);
            }
            else
            {
                Scribe_Collections.Look(ref ingredients, "ingredients", LookMode.Reference);
            }

            if (Scribe.mode == LoadSaveMode.PostLoadInit && dominant == null && bill?.recipe != null && ingredients != null)
                dominant = ProjectSal_Utilities.CalculateDominantIngredient(bill.recipe, ingredients);
        }

        public interface IBill_PawnForbidded
        {
            Bill Original { get; set; }
        }

        /// <summary>
        /// Unforbid Bills by restoring them to the correct class Called after ForbidBills
        /// //May be removed once we think all/most old Saves have been converted 
        /// </summary>
        private void AllowBills()
        {
            if(my_workTable is null) return;
            if (my_workTable.BillStack.Bills.Any(b => b is IBill_PawnForbidded))
            {
                var tmp = my_workTable.BillStack.Bills.ToList();
                my_workTable.BillStack.Clear();
                my_workTable.BillStack.Bills.AddRange(tmp.SelectMany(b =>
                {
                    var forbidden = b as IBill_PawnForbidded;
                    var unForbidden = b;
                    if (forbidden == null) return Option(unForbidden);
                    if (b is Bill_ProductionWithUft productionWithUft)
                    {
                        unForbidden = productionWithUft.CopyTo((Bill_ProductionWithUft)Activator
                            .CreateInstance(forbidden.Original?.GetType() ?? typeof(Bill_ProductionWithUft), productionWithUft.recipe, productionWithUft.precept));
                    }
                    else if (b is Bill_Production billProduction)
                    {
                        unForbidden = billProduction.CopyTo((Bill_Production)Activator
                            .CreateInstance(forbidden.Original?.GetType() ?? typeof(Bill_Production), billProduction.recipe, billProduction.precept));
                    }
                    return Option(unForbidden);
                }));
            }
        }

        internal PickupWait PickupWait;

        private List<Thing> Consumable(MachineStock stock, out List<Thing> busy)
        {
            var items = mySAL.GetAllTargetCells().SelectMany(c =>
            {
                stock.Visit(c);
                return c.AllThingsInCellForUse(map, false);
            });
            return PickupWait.Ingredients(map, stock.WithPorts(items, bills: my_workTable.billStack.Bills).Distinct(), out busy);
        }

        internal void UnbindForMove()
        {
            // Vanilla cancellation consumes 25% of the material. The assembler still
            // owns every input, so discard just the wrapper and let Reset return them.
            unfinished?.Destroy(DestroyMode.Vanish);
            unfinished = null;
        }

        public override void Reset(WorkingState workingState)
        {
            if (workingState == WorkingState.Working)
            {

                if (unfinished == null)
                {
                    var deliveries = map.GetComponent<PRFMapComponent>();
                    foreach (var input in ingredients)
                        deliveries.ReturnIngredient(input, Position);
                }
                else
                {
                    GenPlace.TryPlaceThing(unfinished, Position, map, ThingPlaceMode.Near);
                    unfinished.Destroy(DestroyMode.Cancel);
                }
            }

            bill = null;
            dominant = null;
            unfinished = null;
            ingredients = null;

            base.Reset(workingState);
        }

        public override void CreateWorkingEffect(MapTickManager mapTickManager)
        {
            my_workTable?.GetComp<CompMachiningDisplay>()?.SetAutomatedRecipe(bill.recipe);
            workingEffect = bill.recipe.effectWorking?.Spawn();
            var sound = bill.recipe.soundWorking;

            if (sound?.sustain ?? false)
            {
                workingSound = sound?.TrySpawnSustainer(my_workTable);
                workingSound?.Maintain();
            }
            else if (sound != null)
            {
                sound.PlayOneShot(my_workTable);
            }
            

            mapTickManager.EachTickAction(EffectTick);

            base.CreateWorkingEffect(mapTickManager);
        }
        public override void CleanupWorkingEffect(MapTickManager mapTickManager)
        {
            my_workTable?.GetComp<CompMachiningDisplay>()?.SetAutomatedRecipe(null);
            workingEffect?.Cleanup();
            workingEffect = null;

            workingSound?.End();
            workingSound = null;

            mapTickManager.RemoveEachTickAction(EffectTick);
            base.CleanupWorkingEffect(mapTickManager);
        }
        protected bool EffectTick()
        {
            workingEffect?.EffectTick(new TargetInfo(mySAL), new TargetInfo(my_workTable));

            return workingEffect == null;
        }
        private sealed class ThingDefGroup
        {
            public ThingDef def;
            public List<ThingAmount> consumable;
            public int remaining;
            public float valuePerUnit;
        }

        private List<ThingAmount> Ingredients(Bill bill, List<Thing> consumable)
        {
            var groups = consumable.GroupBy(thing => thing.def).ToDictionary(group => group.Key, group => new ThingDefGroup
            {
                def = group.Key,
                consumable = group.Select(thing => new ThingAmount(thing, thing.stackCount)).ToList(),
                remaining = group.Sum(thing => thing.stackCount),
                valuePerUnit = bill.recipe.IngredientValueGetter.ValuePerUnitOf(group.Key)
            });

            List<ThingDefGroup> Order(IEnumerable<ThingDefGroup> previous) => IngredientGroupOrder.ByRemainingValue(
                previous, group => group.def.IsStuff, group => group.remaining * group.valuePerUnit);
            var grouped = Order(groups.Values);

            var ingredients = bill.recipe.ingredients.Select(i =>
            {
                var result = new List<ThingAmount>();
                var remain = i.GetBaseCount();

                foreach (var things in grouped)
                {
                    foreach (var amount in things.consumable)
                    {
                        var thing = amount.thing;
                        if (i.filter.Allows(thing) && (bill.ingredientFilter.Allows(thing) || i.IsFixedIngredient))
                        {
                            remain -= things.valuePerUnit * amount.count;
                            var consumption = amount.count;
                            if (remain <= 0.0f)
                            {
                                consumption -= Mathf.RoundToInt(-remain / things.valuePerUnit);
                                remain = 0.0f;
                            }
                            result.Add(new ThingAmount(thing, consumption));
                        }
                        if (remain <= 0.0f)
                            break;
                    }
                    if (remain <= 0.0f)
                        break;

                    if ((things.def.IsStuff && bill.recipe.productHasIngredientStuff) || !bill.recipe.allowMixingIngredients)
                    {
                        // ミックスしたり、stuffの場合には、一つの要求素材に複数種類のものを混ぜられない.
                        // なので、この種類では満たせなかったので、残りを戻して、中途半端に入った利用予定を空にする.
                        remain = i.GetBaseCount();
                        result.Clear();
                    }
                }

                if (remain <= 0.0f)
                {
                    // 残りがなく、必要分が全て割り当てられれば、割り当てた分を減らして、その状態でソートして割り当て分を返す.
                    result.ForEach(r =>
                    {
                        var group = groups[r.thing.def];
                        var list = group.consumable;
                        group.remaining -= r.count;
                        var c = list.Find(x => x.thing == r.thing);
                        list.Remove(c);
                        c.count = c.count - r.count;
                        list.Add(c);
                    });
                    grouped = Order(grouped);
                    return result;
                }

                // 割り当てできなければ、空リスト.
                Missing ??= i;
                return [];
            }).ToList();

            if (ingredients.All(x => x.Count > 0))
            {
                return ingredients.SelectMany(c => c).ToList();
            }

            return [];
        }

        private readonly object ingredientBudgetKey = new();

        private Bill GetNextBill(out List<ThingAmount> billIngredients, out MachineStock stock)
        {
            stock = null;
            Issue = SalStartIssue.None;
            WaitingBill = null;
            Missing = null;
            billIngredients = [];
            PickupWait = default;
            List<Thing> busy = null;
            List<Thing> consumable = null;
            //Return null as Workbench is not ready
            if (!my_workTable.CurrentlyUsableForBills()) return null;
            foreach (var nextBill in my_workTable.billStack)
            {
                //Ready to start?
                if (!nextBill.ShouldDoNow() || !nextBill.recipe.AvailableNow) continue;
                if (!GenRecipe2.SupportsSpecialProducts(nextBill.recipe)) continue;
                //Sufficient skills?
                if (!nextBill.recipe.skillRequirements?.All(r => r.minLevel <= mySAL.GetSkillLevel(r.skill)) ?? false)
                {
                    if (WaitingBill == null)
                    {
                        Issue = SalStartIssue.Skill;
                        WaitingBill = nextBill;
                    }
                    continue;
                }

                if (nextBill.recipe.ingredients.Count == 0)
                {
                    billIngredients = null;
                    return nextBill;
                }
                if (consumable == null)
                {
                    var budget = Current.Game.GetComponent<PRFGameComponent>().DeferredSearch;
                    if (!budget.TryValidate(ingredientBudgetKey, Find.TickManager.TicksGame))
                    {
                        Issue = SalStartIssue.None;
                        return null;
                    }
                    stock = new MachineStock(mySAL);
                    consumable = Consumable(stock, out busy);
                }
                billIngredients = Ingredients(nextBill, consumable);
                if (billIngredients.Count > 0) return nextBill;
                if (Issue != SalStartIssue.Ingredients)
                {
                    Issue = SalStartIssue.Ingredients;
                    WaitingBill = nextBill;
                }
            }
            if (busy != null && Issue == SalStartIssue.Ingredients && busy.Any(t => WaitingBill.IsFixedOrAllowedIngredient(t)))
            {
                foreach (var part in Ingredients(WaitingBill, consumable.Concat(busy).ToList()))
                    if (part.count > 0 && busy.Contains(part.thing)) PickupWait.Skipped(part.thing);
            }
            billIngredients = [];
            return null;

        }

        public override void WorkDone(out List<Thing> products)
        {
            // A bill saved mid-cycle can bypass the checks in GetNextBill.
            var recipe = bill.recipe;
            if (!GenRecipe2.SupportsSpecialProducts(recipe))
            {
                products = [];
                UnbindForMove();
                Reset(WorkingState.Working);
                return;
            }

            products = GenRecipe2.MakeRecipeProducts(recipe, mySAL, ingredients, dominant, my_workTable, bill.precept).ToList();
            List<Thing> recovered = null;
            if (CorpseItemRecovery.ShouldStrip(recipe))
                foreach (var corpse in ingredients.OfType<Corpse>())
                    CorpseItemRecovery.Collect(corpse, recovered ??= []);

            ingredients.ForEach(i => recipe.Worker.ConsumeIngredient(i, recipe, map));
            Option(unfinished).ForEach(u => u.Destroy(DestroyMode.Vanish));
            bill.Notify_IterationCompleted(null, ingredients);

            bill = null;
            dominant = null;
            unfinished = null;
            ingredients = null;
            // Because we use custom GenRecipe2, we have to handle bonus items and product modifications directly:
            mySAL.ModifyProductExt?.ProcessProducts(products, my_workTable, mySAL, recipe);
            if (recovered != null) products.AddRange(recovered);
        }

        public override bool TryStartWork(out float workAmount)
        {
            workAmount = 0;


            var nextBill = GetNextBill(out var things, out var stock);
            if (nextBill == null) return false;
            if (!my_workTable.billStack.Bills.Contains(nextBill) || !nextBill.ShouldDoNow())
            {
                Issue = SalStartIssue.None;
                return false;
            }
            if (things != null && !IngredientAmounts.CanTake(things, entry => entry.thing, entry => entry.count, thing =>
                !thing.Destroyed && thing.MapHeld == map && (thing.Spawned || thing.ParentHolder is Building)
                && stock.CanTake(thing) ? thing.stackCount : 0))
            {
                Issue = SalStartIssue.Ingredients;
                WaitingBill = nextBill;
                Missing = null;
                return false;
            }
            bill = nextBill;
            Issue = SalStartIssue.None;
            WaitingBill = null;
            Missing = null;

            ingredients = things?.Where(t => t.count > 0).Select(t => stock.Take(t.thing, t.count))?.ToList() ?? [];

            //Get dominant ingredient
            dominant = ProjectSal_Utilities.CalculateDominantIngredient(bill.recipe,ingredients);


            if (bill.recipe.UsesUnfinishedThing)
            {
                var stuff = (!bill.recipe.unfinishedThingDef.MadeFromStuff) ? null : dominant.def;
                unfinished = (UnfinishedThing)ThingMaker.MakeThing(bill.recipe.unfinishedThingDef, stuff);
                unfinished.BoundBill = (Bill_ProductionWithUft)bill;
                unfinished.ingredients = ingredients;
                var compColorable = unfinished.TryGetComp<CompColorable>();
                compColorable?.SetColor(dominant.DrawColor);
            }

            ThingDef thingDef = null;
            if (bill.recipe.UsesUnfinishedThing && bill.recipe.unfinishedThingDef.MadeFromStuff)
            {
                thingDef = bill.recipe.UsesUnfinishedThing ? dominant?.def : null;
            }
            workAmount = bill.recipe.WorkAmountForStuff(thingDef);

            var speedFact = my_workTable.GetStatValue(StatDefOf.WorkTableWorkSpeedFactor);

            workAmount /= speedFact;
            return true;


        }

        public override TargetInfo TargetInfo()
        {
            return my_workTable;
        }

        /// <summary>
        /// Used to reseve the workbench
        /// </summary>
        public class Bill_ProductionPawnForbidded : Bill_Production, IBill_PawnForbidded
        {
            public Bill_ProductionPawnForbidded() : base()
            {
            }

            public Bill_ProductionPawnForbidded(RecipeDef recipe) : base(recipe)
            {
            }

            public override bool PawnAllowedToStartAnew(Pawn p)
            {
                return false;
            }

            public override void ExposeData()
            {
                base.ExposeData();
                Scribe_Deep.Look(ref original, "original");
                if (Scribe.mode == LoadSaveMode.PostLoadInit)
                {
                    original.billStack = billStack;
                }
            }

            public Bill original;

            public Bill Original { get => original; set => original = value; }

            public override Bill Clone()
            {
                var clone = (Bill_Production)original.Clone();
                return this.CopyTo(clone);
            }

            public override void Notify_DoBillStarted(Pawn billDoer)
            {
                base.Notify_DoBillStarted(billDoer);
                Option(original).ForEach(o => o.Notify_DoBillStarted(billDoer));
            }

            public override void Notify_IterationCompleted(Pawn billDoer, List<Thing> ingredients)
            {
                base.Notify_IterationCompleted(billDoer, ingredients);
                Option(original).ForEach(o => o.Notify_IterationCompleted(billDoer, ingredients));
            }

            public override void Notify_PawnDidWork(Pawn p)
            {
                base.Notify_PawnDidWork(p);
                Option(original).ForEach(o => o.Notify_PawnDidWork(p));
            }

            // proxy call. override other properties and methods.
        }
        /// <summary>
        /// Used to reseve the workbench
        /// </summary>
        public class Bill_ProductionWithUftPawnForbidded : Bill_ProductionWithUft, IBill_PawnForbidded
        {
            public Bill_ProductionWithUftPawnForbidded() : base()
            {
            }

            public Bill_ProductionWithUftPawnForbidded(RecipeDef recipe) : base(recipe)
            {
            }

            public override bool PawnAllowedToStartAnew(Pawn p)
            {
                return false;
            }

            public override void ExposeData()
            {
                base.ExposeData();
                Scribe_Deep.Look(ref original, "original");
                if (Scribe.mode == LoadSaveMode.PostLoadInit)
                {
                    original.billStack = billStack;
                }
            }

            public Bill original;

            public Bill Original { get => original; set => original = value; }

            public override Bill Clone()
            {
                var clone = (Bill_ProductionWithUft)original.Clone();
                return this.CopyTo(clone);
            }

            public override void Notify_DoBillStarted(Pawn billDoer)
            {
                base.Notify_DoBillStarted(billDoer);
                Option(original).ForEach(o => o.Notify_DoBillStarted(billDoer));
            }

            public override void Notify_IterationCompleted(Pawn billDoer, List<Thing> ingredients)
            {
                base.Notify_IterationCompleted(billDoer, ingredients);
                Option(original).ForEach(o => o.Notify_IterationCompleted(billDoer, ingredients));
            }

            public override void Notify_PawnDidWork(Pawn p)
            {
                base.Notify_PawnDidWork(p);
                Option(original).ForEach(o => o.Notify_PawnDidWork(p));
            }

            // proxy call. override other properties and methods.
        }

        private class ThingAmount
        {
            public ThingAmount(Thing thing, int count)
            {
                this.thing = thing;
                this.count = count;
            }

            public Thing thing;

            public int count;
        }

    }
    public class SAL_TargetResearch : SAL_TargetBench
    {
        private Building_ResearchBench researchBench;

        //For IExposable
        public SAL_TargetResearch()
        {

        }
        public SAL_TargetResearch(Building_AutoMachineTool mySAL, IntVec3 position, Map map, Rot4 rotation, Building_ResearchBench researchBench) : base(mySAL, position, map, rotation)
        {
            this.researchBench = researchBench;
        }

        public override void CreateWorkingEffect(MapTickManager mapTickManager) =>
            CompResearchDisplay.WorkChanged(researchBench);

        public override void CleanupWorkingEffect(MapTickManager mapTickManager) =>
            CompResearchDisplay.WorkChanged(researchBench);

        public override bool Ready()
        {
            var currentProj = Find.ResearchManager.GetProject(null);
            return !(currentProj == null || !currentProj.CanBeResearchedAt(researchBench, false));
        }
        public override void Free()
        {
            GeneralRelease(researchBench);
        }
        public override void Reserve()
        {
            GeneralReserve(researchBench);
        }

        public override void WorkDone(out List<Thing> products)
        {
            products = [];
            var researchProject = Find.ResearchManager.GetProject(null);
            if (researchProject == null) return;
            var statValue = Mathf.Max(mySAL.PowerWorkSetting.GetSpeedFactor() * (mySAL.GetSkillLevel(SkillDefOf.Intellectual) * 0.115f + 0.08f), 0.1f);
            statValue *= researchBench.GetStatValue(StatDefOf.ResearchSpeedFactor);

            statValue /= researchProject.CostFactor(Faction.OfPlayer.def.techLevel);
            //Tuned the factor to 1000 from 100
            statValue *= 1000;

            Find.ResearchManager.ResearchPerformed(statValue, null);
        }

        public override bool TryStartWork(out float workAmount)
        {
            workAmount = 0;
            if (Find.ResearchManager.GetProject() is null) return false;
            workAmount = 1000f;
            return true;

        }

        public override TargetInfo TargetInfo()
        {
            return researchBench;
        }

        public override void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                Free();
            }

            base.ExposeData();
            Scribe_References.Look(ref researchBench, "researchBench");

            if (Scribe.mode == LoadSaveMode.Saving)
            {
                Reserve();
            }

        }
    }
    public class SAL_TargetDeepDrill : SAL_TargetBench
    {
        private Building drilltypeBuilding;
        private CompDeepDrill compDeepDrill;

        //Based Upon Vanilla but capped at 1 to reduce unessesary calculations
        private readonly float[] miningYieldFactors = [0.6f, 0.7f, 0.8f, 0.85f, 0.9f, 0.925f, 0.95f, 0.975f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f];

        private const float DeepDrillWorkAmount = 1000f;

        //For IExposable
        public SAL_TargetDeepDrill()
        {

        }
        public SAL_TargetDeepDrill(Building_AutoMachineTool mySAL, IntVec3 position, Map map, Rot4 rotation, Building drilltypeBuilding) : base(mySAL, position, map, rotation)
        {
            this.drilltypeBuilding = drilltypeBuilding;
            compDeepDrill ??= drilltypeBuilding.TryGetComp<CompDeepDrill>();
        }
        public override bool Ready()
        {
            return !(drilltypeBuilding.TryGetComp<CompDeepDrill>().CanDrillNow() == false || (drilltypeBuilding.GetComp<CompForbiddable>()?.Forbidden ?? false));
        }
        public override void Free()
        {
            GeneralRelease(drilltypeBuilding);
        }
        public override void Reserve()
        {
            GeneralReserve(drilltypeBuilding);
        }

        public override void WorkDone(out List<Thing> products)
        {
            products = new List<Thing>();
            // From my understanding this WorkDone is added each pawn.tick
            //We dont want this with reflection so i will use a multiplier instead --> DeepDrill_WorkAmount

            var localCompDeepDrill = drilltypeBuilding.TryGetComp<CompDeepDrill>();

            //Vanilla Mining Speed Calc may need an Update if Vanilla is Updated 
            float statValue = DeepDrillWorkAmount * Mathf.Max(mySAL.PowerWorkSetting.GetSpeedFactor() * (mySAL.GetSkillLevel(SkillDefOf.Mining) * 0.12f + 0.04f), 0.1f);

            ReflectionUtility.DrillPortionProgress.SetValue(localCompDeepDrill, (float)ReflectionUtility.DrillPortionProgress.GetValue(localCompDeepDrill) + statValue);
            ReflectionUtility.DrillPortionYieldPct.SetValue(localCompDeepDrill, (float)ReflectionUtility.DrillPortionYieldPct.GetValue(localCompDeepDrill) + statValue * miningYieldFactors[mySAL.GetSkillLevel(SkillDefOf.Mining)] / 10000f);
            ReflectionUtility.DrillLastUsedTick.SetValue(localCompDeepDrill, Find.TickManager.TicksGame);
            if ((float)ReflectionUtility.DrillPortionProgress.GetValue(localCompDeepDrill) > 10000f)
            {
                ReflectionUtility.DrillTryProducePortion.Invoke(localCompDeepDrill, new[] { ReflectionUtility.DrillPortionYieldPct.GetValue(localCompDeepDrill), null });
                ReflectionUtility.DrillPortionProgress.SetValue(localCompDeepDrill, 0);
                ReflectionUtility.DrillPortionYieldPct.SetValue(localCompDeepDrill, 0);
            }
        }

        public override bool TryStartWork(out float workAmount)
        {
            workAmount = 0;
            compDeepDrill ??= drilltypeBuilding.TryGetComp<CompDeepDrill>();
            if (!compDeepDrill.CanDrillNow()) return false;
            workAmount = DeepDrillWorkAmount;
            return true;
        }

        public override TargetInfo TargetInfo()
        {
            return drilltypeBuilding;
        }
        public override void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                Free();
            }

            base.ExposeData();
            Scribe_References.Look(ref drilltypeBuilding, "drilltypeBuilding");
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                Reserve();
            }
        }
    }
}
