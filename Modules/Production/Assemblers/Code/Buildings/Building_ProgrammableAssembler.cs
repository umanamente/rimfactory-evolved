using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using ProjectRimFactory.Common.HarmonyPatches;
using ProjectRimFactory.Common.MachineSettings;
using ProjectRimFactory.Industry.Machines;
using ProjectRimFactory.SAL3.Exposables;
using ProjectRimFactory.SAL3.Tools;
using ProjectRimFactory.Skins;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ProjectRimFactory.SAL3.Things.Assemblers
{
    public abstract class Building_ProgrammableAssembler : Building_DynamicBillGiver, IPowerSupplyMachineHolder, IAssemblerQueue
    {
        protected internal class BillReport : IExposable
        {
            public BillReport()
            {
            }
            public BillReport(Bill b, List<Thing> list)
            {
                OriginalBill = b;
                Selected = list;
                WorkLeft = WorkTotal = b.recipe.WorkAmountTotal(ProjectSal_Utilities.CalculateDominantIngredient(b.recipe, list));
            }
            public Bill OriginalBill;
            private Bill workBill;
            public Bill Bill => workBill ?? OriginalBill;
            internal string GroupId;
            internal int OrderId;

            internal void Preserve()
            {
                if (workBill != null || OriginalBill == null) return;
                workBill = BillConfiguration.Snapshot(OriginalBill);
                workBill.billStack = OriginalBill.billStack;
            }

            internal void Restore(BillStack stack)
            {
                if (workBill != null) workBill.billStack = stack;
            }

            internal void Completed(Pawn worker)
            {
                var original = OriginalBill;
                bool sameMode = workBill is not Bill_Production execution || original is Bill_Production configured &&
                    execution.repeatMode == configured.repeatMode;
                if (sameMode && original != null && original.billStack.Bills.Contains(original))
                    original.Notify_IterationCompleted(worker, Selected);
                else Bill.Notify_IterationCompleted(worker, Selected);
            }
            public List<Thing> Selected;
            public float WorkLeft;
            internal float WorkTotal;
            internal float Progress
            {
                get
                {
                    float total = WorkTotal > 0 ? WorkTotal : Bill.recipe.WorkAmountTotal(ProjectSal_Utilities.CalculateDominantIngredient(Bill.recipe, Selected));
                    return total > 0 ? Mathf.Clamp01(1f - WorkLeft / total) : 0f;
                }
            }

            public void ExposeData()
            {
                if (Scribe.mode == LoadSaveMode.Saving && workBill != null &&
                    OriginalBill != null && !OriginalBill.billStack.Bills.Contains(OriginalBill)) OriginalBill = null;
                Scribe_References.Look(ref OriginalBill, "bill");
                Scribe_Deep.Look(ref workBill, "rfeWorkBill");
                Scribe_Values.Look(ref GroupId, "rfeGroupId");
                Scribe_Values.Look(ref OrderId, "rfeOrderId");
                Scribe_Collections.Look(ref Selected, "selected", LookMode.Deep);
                Scribe_Values.Look(ref WorkLeft, "workLeft");
                Scribe_Values.Look(ref WorkTotal, "rfeWorkTotal");
            }
        }
        
        private CompPowerTrader compPowerTrader;
        private CompRefuelable compRefuelable;
        private CompFlickable compFlick;
        private CompOutputAdjustable compOutputAdjustable;
        private CompCookerDisplay cookerDisplay;
        private CompGrinderDisplay grinderDisplay;
        private bool statusBelowBuilding;
        private CompFurnaceDisplay furnaceDisplay;
        private CompIndustrialDisplay industrialDisplay;
        private CompAssemblerDisplay assemblerDisplay;
        private Thing refusedProduct;
        private Bill waitingBill;
        private IngredientCount missingIngredient;
        private PickupWait pickupWait;
        private bool Enabled => compPowerTrader?.PowerOn != false && compFlick?.SwitchIsOn != false;
        internal MachineSignal Signal => MachineSignal.Production(Enabled, compRefuelable?.HasFuel != false,
            CurrentBillReport != null, waitingBill is { suspended: false, DeletedOrDereferenced: false }
                and not Bill_Production { paused: true },
            ThingQueue.Count, MaxThingQueueCount, refusedProduct != null && ThingQueue.FirstOrDefault() == refusedProduct);
        private const int ProductionInterval = 10;
        private float WorkPerUpdate =>
            ProductionInterval * ProductionSpeedFactor * (this.TryGetComp<CompPowerWorkSetting>()?.GetSpeedFactor() ?? 1f);
        internal float EffectiveSpeed => WorkPerUpdate / ProductionInterval;
        internal BillReport DisplayOrder => CurrentBillReport;
        internal void PreserveWorkBill() => CurrentBillReport?.Preserve();
        internal bool SettingsAllowForbidden { get => allowForbidden; set => allowForbidden = value; }
        internal bool DisplayPowered => Active;
        protected AssemblerDefModExtension AssemblerDefModExtension;
        
        public override Graphic Graphic
        {
            get
            {
                if (PackedAssemblerGraphic.For(this) is { } packed) return packed;
                if (!Active) return AssemblerDefModExtension?.PowerOffGrahic ?? base.Graphic;
                return CurrentBillReport == null ? base.Graphic : AssemblerDefModExtension?.WorkingGrahic ?? base.Graphic;
            }
        }

        // The layers of a retexture pack. The assemblers draw theirs with their screens.
        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            var skin = assemblerDisplay == null && Spawned ? SkinLayers.Of(def) : null;
            if (skin?.Hides("animation") != true) base.DrawAt(drawLoc, flip);
            else
            {
                if (def.drawerType == DrawerType.RealtimeOnly) Graphic.Draw(drawLoc, Rotation, this);
                Comps_PostDraw();
            }
            if (skin == null) return;
            var order = Active ? CurrentBillReport : null;
            skin.Draw(drawLoc, Rotation, order != null ? "working" : this.IsBrokenDown() ? "broken" : Active ? "idle" : "off",
                order?.Progress ?? 0, order == null ? 0 : order.WorkTotal / EffectiveSpeed / GenTicks.TicksPerRealSecond,
                order == null ? null : AssemblerGraphics.Icon(order.Bill.recipe).mainTexture);
        }

        internal bool DrawStatus => AssemblerDefModExtension?.drawStatus ?? true;

        // Pawn
        private Pawn buildingPawn;

        private void DoPawn()
        {
            try
            {
                var request = new PawnGenerationRequest(
                    PRFDefOf.PRFSlavePawn, 
                    Faction.OfPlayer,
                    canGeneratePawnRelations: false,
                    colonistRelationChanceFactor: 0f,
                    allowAddictions: false,
                    relationWithExtraPawnChanceFactor: 0f,
                    fixedBiologicalAge: 20f,
                    fixedGender: Gender.Male,
                    forceBaselinerChance: 1f,
                    maximumAgeTraits: 0,
                    forceNoGear: true);
                
                var p = PawnGenerator.GeneratePawn(request);
                p.Name = new NameTriple("...", Label ?? "SAL_Name".Translate(), "...");

                if (p.gender == Gender.Female)
                {
                    Log.Error($"Pawn generated as Female, but that is not allowed");
                    p.gender = Gender.Male;
                }
                
                //Assign skills
                foreach (var s in p.skills.skills)
                {
                    s.Level = ExtensionSkills.GetExtendedSkillLevel(s.def, typeof(Building_ProgrammableAssembler));
                }

                //disable stuff that's not needed
                //also prevents some instances of disabled skills
                if (ModsConfig.IdeologyActive) p.ideo = null;
                if (ModsConfig.BiotechActive) p.genes = null;
                if (ModsConfig.RoyaltyActive) p.royalty = null;
                p.guest = null;

                //Assign Pawn's mapIndexOrState to building's mapIndexOrState
                ReflectionUtility.MapIndexOrState.SetValue(p, ReflectionUtility.MapIndexOrState.GetValue(this));

                //Assign Pawn's position without nasty errors
                p.SetPositionDirect(PositionHeld);

                //Clear pawn relations
                p.relations.ClearAllRelations();

                //Set backstories
                SetBackstoryAndSkills(p);

                //#54 Moved to the end based on testing - now using a function instead of reflection
                p.Notify_DisabledWorkTypesChanged();

                //Pawn work-related stuffs
                for (var i = 0; i < 24; i++)
                {
                    p.timetable.SetAssignment(i, TimeAssignmentDefOf.Work);
                }
                buildingPawn = p;
            }
            catch (Exception ex)
            {
                Log.Error("ERROR=: " + ex);
            }
        }

        private static void SetBackstoryAndSkills(Pawn p)
        {

            p.story.Childhood = PRFDefOf.ChildSpy47;
            p.story.Adulthood = PRFDefOf.ColonySettler53;

            //Clear traits
            p.story.traits.allTraits = [];
            //Reset cache

            //ReflectionUtility.cachedDisabledWorkTypes.SetValue(p.story, null);
            //Reset cache for each skill

            for (var i = 0; i < p.skills.skills.Count; i++)
            {
                ReflectionUtility.CachedTotallyDisabled.SetValue(p.skills.skills[i], BoolUnknown.Unknown);
            }

        }
        
        public override void ExposeData()
        {
            base.ExposeData();
            // TODO Remove Once Saves have been upgraded from 2.9.0 (initial 1.6 Steam Release)
            if (BillStack is null && Scribe.mode == LoadSaveMode.LoadingVars)
            {
                Scribe_Deep.Look(ref billStack, "bills", this);
            }
            Scribe_Deep.Look(ref CurrentBillReport, "currentBillReport");
            Scribe_Collections.Look(ref ThingQueue, "thingQueue", LookMode.Deep);
            Scribe_Values.Look(ref allowForbidden, "allowForbidden");
            Scribe_Deep.Look(ref buildingPawn, "buildingPawn");
            
            // ThingQueue should not be null
            ThingQueue ??= [];
        }
        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo g in base.GetGizmos())
            {
                yield return g;
            }
            yield return new Command_Toggle()
            {
                defaultLabel = "SALToggleForbidden".Translate(),
                defaultDesc = "SALToggleForbidden_Desc".Translate(),
                isActive = () => allowForbidden,
                toggleAction = () => allowForbidden ^= true,
                icon = TexCommand.ForbidOff,
            };
            if (Prefs.DevMode)
            {
                yield return new Command_Action()
                {
                    defaultLabel = "DEBUG: Debug actions",
                    action = () => Find.WindowStack.Add(new FloatMenu(GetDebugOptions().ToList()))
                };
            }
            yield return new Command_Action
            {
                action = MakeMatchingStockpileZone,
                hotKey = KeyBindingDefOf.Misc1,
                defaultDesc = "DesignatorZoneCreateStorageResourcesDesc".Translate(),
                icon = ContentFinder<Texture2D>.Get("UI/Designators/ZoneCreate_Stockpile"),
                defaultLabel = "PRF_MakeStockpileZoneLabel".Translate()
            };
        }

        private void MakeMatchingStockpileZone()
        {
            var stockpileCells = IngredientStackCells
                .Where(c => c != compOutputAdjustable.CurrentCell && !Map.thingGrid.ThingsListAt(c).Any(t => !t.def.CanOverlapZones));
            if (stockpileCells.Any())
            {
                Designator_ZoneAddStockpile_Resources stockpileZone = new();
                stockpileZone.DesignateMultiCell(stockpileCells);
            }
            else
            {
                Messages.Message("PRF_CantCreateStockpile".Translate(), this, MessageTypeDefOf.CautionInput);
            }
        }

        
        protected virtual IEnumerable<FloatMenuOption> GetDebugOptions()
        {
            string StringConverter(Thing t)
            {
                return t.GetUniqueLoadID();
            }
            yield return new FloatMenuOption("View selected things", () =>
            {
                if (CurrentBillReport != null)
                {
                    Log.Message("Selected things: " + string.Join(", ", CurrentBillReport.Selected.Select(StringConverter).ToArray()));
                }
            });
            yield return new FloatMenuOption("View all items available for input", () =>
            {
                Log.Message(string.Join(", ", PickupWait.Ingredients(Map, IngredientCandidates(new MachineStock(this)), out _).Select(StringConverter).ToArray()));
            });
        }

        private MapTickManager MapManager { get; set; }

        private PRFGameComponent prfGameComp = Current.Game.GetComponent<PRFGameComponent>();

        internal void SyncWorkerMap() =>
            ReflectionUtility.MapIndexOrState.SetValue(buildingPawn, ReflectionUtility.MapIndexOrState.GetValue(this));

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            // Required before base SpawnSetup by some Children
            AssemblerDefModExtension = def.GetModExtension<AssemblerDefModExtension>();
            
            base.SpawnSetup(map, respawningAfterLoad);
            compOutputAdjustable = GetComp<CompOutputAdjustable>();
            cookerDisplay = GetComp<CompCookerDisplay>();
            grinderDisplay = GetComp<CompGrinderDisplay>();
            furnaceDisplay = GetComp<CompFurnaceDisplay>();
            statusBelowBuilding = furnaceDisplay != null || GetComp<Industry.Aquaculture.CompFishTank>() != null;
            industrialDisplay = GetComp<CompIndustrialDisplay>();
            assemblerDisplay = GetComp<CompAssemblerDisplay>();
            MapManager = map.GetComponent<MapTickManager>();
            
            // Generate Pawn if missing or impacted by #924 (second clause may be removed by next year) 
            if (buildingPawn == null || buildingPawn.gender ==  Gender.Female)
            {
                DoPawn();
            }

            buildingPawn?.skills.skills.ForEach(s =>
            {
                s.Level = ExtensionSkills.GetExtendedSkillLevel(s.def, typeof(Building_ProgrammableAssembler));
                ReflectionUtility.CachedTotallyDisabled.SetValue(s, BoolUnknown.Unknown);
            });

            compPowerTrader = GetComp<CompPowerTrader>();
            compRefuelable = GetComp<CompRefuelable>();
            compFlick = GetComp<CompFlickable>();
            prfGameComp = Current.Game.GetComponent<PRFGameComponent>();

            SyncWorkerMap();
            //Assign Pawn's position without nasty errors
            buildingPawn!.SetPositionDirect(Position);

            //Need this type of call to set the Powerconsumption on load
            //A normal call will not work
            var rangePowerSupplyMachine = RangePowerSupplyMachine;
            if (rangePowerSupplyMachine != null)
            {
                MapManager.NextAction(rangePowerSupplyMachine.RefreshPowerStatus);
                MapManager.AfterAction(5, rangePowerSupplyMachine.RefreshPowerStatus);
            }
            prfGameComp.RegisterAssemblerQueue(this);

            CurrentBillReport?.Restore(BillStack);
            //Check if the Current Bill still Exists
            if (CurrentBillReport?.Bill is null)
            {
                //Remove Bill
                CurrentBillReport = null;
            }

            Map.GetComponent<MachineGroups>().OnSpawn(this, respawningAfterLoad);
        }

        protected bool Active => Enabled && compRefuelable?.HasFuel != false;

        private IEnumerable<Thing> IngredientCandidates(MachineStock stock) =>
            stock.WithPorts(AllThingsInArea(stock), bills: billStack.Bills).Distinct()
                .Where(t => AllowForbidden || !t.IsForbidden(Faction));

        private IEnumerable<Thing> AllThingsInArea(MachineStock stock)
        {
            foreach (var cell in IngredientStackCells)
            {
                stock.Visit(cell);
                foreach (var thing in Map.thingGrid.ThingsListAt(cell))
                {
                    if (thing is Building and IThingHolder holder)
                    {
                        if (holder.GetDirectlyHeldThings() is not ThingOwner<Thing> owner) continue;
                        foreach (var additionalThing in owner.InnerListForReading) yield return additionalThing;
                    }
                    else if (thing.def.category == ThingCategory.Item)
                    {
                        yield return thing;
                    }
                }
            }
        }

        private IEnumerable<Bill> AllBillsShouldDoNow => from b in billStack.Bills
                                                           where b.ShouldDoNow()
                                                           select b;
        public override Thing GetThingBy(Func<Thing, bool> optionalValidator = null)
        {
            foreach (var t in ThingQueue)
            {
                if ((optionalValidator != null && !optionalValidator(t)) || StockReservations.Busy(Map, t)) continue;
                ThingQueue.Remove(t);
                if (refusedProduct == t) refusedProduct = null;
                return t;
            }
            return null;
        }

        protected override void Tick()
        {
            base.Tick();
            if (!Spawned) return;
            bool productionTick = this.IsHashIntervalTick(ProductionInterval);
            if (productionTick && Active)
            {
                for (int i = 0; i < ThingQueue.Count; i++)
                {
                    var item = ThingQueue[i];
                    if (StockReservations.Busy(Map, item)) continue;
                    var cell = compOutputAdjustable.CurrentCell;
                    if (this.PRFTryPlaceThing(item, cell, Map))
                    {
                        refusedProduct = null;
                        ThingQueue.RemoveAt(i);
                        cookerDisplay?.Delivered(item, cell);
                    }
                    else refusedProduct = item;
                    break;
                }
                if (CurrentBillReport != null)
                {
                    // Resume an existing job after a power or fuel interruption, even off screen.
                    if (furnaceDisplay is { Running: false }) furnaceDisplay.Resume();
                    //Update the Required Work
                    CurrentBillReport.WorkLeft -= WorkPerUpdate;
                    //If Work Finished
                    if (CurrentBillReport.WorkLeft <= 0)
                    {
                        try
                        {
                            bool firstInQueue = ThingQueue.Count == 0;
                            ProduceItems();
                            cookerDisplay?.Finish(CurrentBillReport,
                                firstInQueue && ThingQueue.Count > 0 ? ThingQueue[0] : null);
                            Map.GetComponent<MachineGroups>().Complete(this, CurrentBillReport, buildingPawn);
                            assemblerDisplay?.Complete(CurrentBillReport.Bill.recipe);
                        }
                        catch (Exception ex)
                        {
                            Log.Error($"Error producing items for {GetUniqueLoadID()}: " + ex);
                        }
                        finally
                        {
                            CurrentBillReport = null;
                            Notify_BillEnded();
                        }
                    }
                }
                else if (ingredientSearchPending || this.IsHashIntervalTick(60))
                {
                    bool allowed = AllowProductionThingQueue;
                    if (allowed && (CurrentBillReport = TryGetNextBill()) != null)
                    {
                        Map.GetComponent<MachineGroups>().Begin(this, CurrentBillReport);
                        Notify_BillStarted();
                        cookerDisplay?.Begin(CurrentBillReport);
                        grinderDisplay?.Begin(CurrentBillReport.WorkLeft);
                        furnaceDisplay?.Begin(CurrentBillReport.Bill.recipe);
                        industrialDisplay?.Begin(CurrentBillReport);
                        assemblerDisplay?.Begin(CurrentBillReport.WorkLeft);
                    }
                    else if (!allowed || !ingredientSearchPending)
                    {
                        // An ingredient search deferred by the tick budget is still pending.
                        cookerDisplay?.Idle();
                        grinderDisplay?.Idle();
                        furnaceDisplay?.Idle();
                    }
                }
            }
            else if (productionTick)
            {
                waitingBill = null;
                cookerDisplay?.Idle();
                grinderDisplay?.PowerOff();
                furnaceDisplay?.PowerOff();
            }
            // Effect.
            if (CurrentBillReport != null && Active)
            {
                // Animated worktables provide their own effects. Keep the recipe's sound.
                if (cookerDisplay == null && industrialDisplay == null && grinderDisplay == null)
                {
                    effecter ??= (AssemblerDefModExtension == null
                        ? CurrentBillReport.Bill.recipe?.effectWorking
                        : AssemblerDefModExtension.GetEffecter(CurrentBillReport.Bill.recipe))?.Spawn();
                }
                sound ??=
                    (AssemblerDefModExtension == null ? CurrentBillReport.Bill.recipe?.soundWorking : AssemblerDefModExtension.GetSound(CurrentBillReport.Bill.recipe))
                    ?.TrySpawnSustainer(this);
                effecter?.EffectTick(this, this);
                sound?.SustainerUpdate();
            }
            else
            {
                if (effecter != null)
                {
                    effecter.Cleanup();
                    effecter = null;
                }
                if (sound != null)
                {
                    sound.End();
                    sound = null;
                }
            }
            //Fuel
            if (compRefuelable != null && Active && CurrentBillReport != null)
            {
                compRefuelable.Notify_UsedThisTick();
            }

        }
        private readonly object ingredientBudgetKey = new();
        private bool ingredientSearchPending;

        // TryGetNextBill returns a new BillReport to start if one is available
        protected BillReport TryGetNextBill()
        {
            ingredientSearchPending = false;
            waitingBill = null;
            missingIngredient = null;
            pickupWait = default;
            List<Thing> busy = null;
            List<Thing> allThings = null;
            MachineStock stock = null;
            var allBills = AllBillsShouldDoNow;
            
            foreach (var bill in allBills)
            {
                if (bill.recipe.ingredients.Count == 0)
                {
                    waitingBill = null;
                    return new BillReport(bill, []);
                }
                if (allThings == null)
                {
                    var budget = Current.Game.GetComponent<PRFGameComponent>().DeferredSearch;
                    if (!budget.TryValidate(ingredientBudgetKey, Find.TickManager.TicksGame))
                    {
                        ingredientSearchPending = true;
                        return null;
                    }
                    stock = new MachineStock(this);
                    allThings = PickupWait.Ingredients(Map, IngredientCandidates(stock), out busy);
                }
                var allAccessibleAllowedThings = allThings.Where(x => bill.IsFixedOrAllowedIngredient(x)).ToList();

                if (allAccessibleAllowedThings.Count == 0 && bill.ingredientFilter.AllowedThingDefs.Any())
                {
                    RecordShortage(bill, bill.recipe.ingredients[0]);
                    continue;
                }
                if (!TryFindBestBillIngredientsInSet(allAccessibleAllowedThings, bill, out var chosen, out var missing))
                {
                    RecordShortage(bill, missing);
                    continue;
                }
                if (!billStack.Bills.Contains(bill) || !bill.ShouldDoNow()) continue;
                if (!IngredientAmounts.CanTake(chosen, entry => entry.Thing, entry => entry.Count, thing =>
                    !thing.Destroyed && thing.MapHeld == Map && (thing.Spawned || thing.ParentHolder is Building)
                    && (AllowForbidden || !thing.IsForbidden(Faction)) && bill.IsFixedOrAllowedIngredient(thing)
                    && stock.CanTake(thing) ? thing.stackCount : 0))
                {
                    RecordShortage(bill, null);
                    continue;
                }
                waitingBill = null;
                return new BillReport(bill, chosen.Where(entry => entry.Count > 0)
                    .Select(entry => stock.Take(entry.Thing, entry.Count)).ToList());
            }
            if (waitingBill != null && busy != null && busy.Any(t => waitingBill.IsFixedOrAllowedIngredient(t)))
            {
                var possible = allThings.Concat(busy).Where(t => waitingBill.IsFixedOrAllowedIngredient(t)).ToList();
                if (TryFindBestBillIngredientsInSet(possible, waitingBill, out var parts, out _))
                    foreach (var part in parts)
                        if (part.Count > 0 && busy.Contains(part.Thing)) pickupWait.Skipped(part.Thing);
            }
            return null;
        }

        private ModExtension_Skills ExtensionSkills => def.GetModExtension<ModExtension_Skills>();

        private void RecordShortage(Bill bill, IngredientCount missing)
        {
            if (waitingBill != null) return;
            waitingBill = bill;
            missingIngredient = missing;
        }

        static bool TryFindBestBillIngredientsInSet(List<Thing> accessibleThings, Bill b,
            out List<ThingCount> chosen, out IngredientCount shortage)
        {
            chosen = [];
            //TryFindBestBillIngredientsInSet Expects a List of Both Available & Allowed Things as "accessibleThings"
            List<IngredientCount> missing = []; // Needed for 1.4
            bool found = (bool)ReflectionUtility.TryFindBestBillIngredientsInSet
                .Invoke(null, [accessibleThings, b, chosen, new IntVec3(), false, missing]);
            shortage = missing.FirstOrDefault();
            return found;
        }

        // Vanilla recipe callbacks receive the worker but not the machine running the bill.
        [ThreadStatic] private static Building_ProgrammableAssembler producing;

        internal static Building_ProgrammableAssembler ProducingFor(Pawn worker) =>
            producing != null && producing.buildingPawn == worker ? producing : null;

        internal bool PrintingLargeSculpture => def.defName == "PRF_MrTsArtMachine" &&
            CurrentBillReport?.Bill.recipe.defName == "Make_SculptureLarge";

        private void ProduceItems()
        {
            if (CurrentBillReport == null)
            {
                Log.Error("Project RimFactory :: Tried to make products when assembler isn't engaged in a bill.");
                return;
            }
            // GenRecipe handles creating any bonus products
            if (def == PRFDefOf.PRF_Recycler) Patch_Thing_SmeltProducts.RecyclerProducingItems = true;

            var previous = producing;
            producing = this;
            try
            {
                var bill = CurrentBillReport.Bill;
                bool printer = industrialDisplay?.Model == IndustrialModel.Printer;
                ThingStyleDef style = null;
                int? index = null;
                if (printer) industrialDisplay.ProductOptions(bill, out style, out index);
                else if (ModsConfig.IdeologyActive && bill.recipe.products is { Count: 1 })
                {
                    // Match the single-product style selection in Toils_Recipe.
                    style = BillConfiguration.ProductStyle(bill, bill.recipe.ProducedThingDef);
                    index = bill.graphicIndexOverride;
                }
                var products = GenRecipe.MakeRecipeProducts(bill.recipe, buildingPawn,
                    CurrentBillReport.Selected, 
                    ProjectSal_Utilities.CalculateDominantIngredient(CurrentBillReport.Bill.recipe, CurrentBillReport.Selected),
                    this, bill.precept, style, index).ToList();
                
                
                // TODO I hope that works
                def.GetModExtension<ModExtension_ModifyProduct>()?.ProcessProducts(products, this, this, CurrentBillReport.Bill.recipe);
                
                foreach (var thing in products)
                {
                    // GenRecipe applies the bill's ordinary style after generating the art.
                    if (PrintingLargeSculpture)
                    {
                        var item = thing.GetInnerIfMinified();
                        if (SpecialSculpture.For(item) != null)
                        {
                            item.StyleSourcePrecept = null;
                            item.StyleDef = null;
                            item.overrideGraphicIndex = null;
                        }
                    }
                    PostProcessRecipeProduct(thing);
                    ThingQueue.Add(thing);
                }
                industrialDisplay?.Finish(products.Count == 1 ? products[0] : null);
            }
            finally
            {
                producing = previous;
                Patch_Thing_SmeltProducts.RecyclerProducingItems = false;
            }
            
            // Consume the Input
            for (var i = 0; i < CurrentBillReport.Selected.Count; i++)
            {
                var selected = CurrentBillReport.Selected[i];
                TryGetCorpseItems(selected, CurrentBillReport.Bill.recipe);
                CurrentBillReport.Bill.recipe.Worker.ConsumeIngredient(selected, CurrentBillReport.Bill.recipe, Map);
            }

            ThingQueue.AddRange(from Thing t in CurrentBillReport.Selected where t.Spawned select t);
        }
        
        /// <summary>
        /// Checks if <paramref name="selected"/> is a <see cref="Corpse"/>
        /// If so adds all attached Things to the <see cref="ThingQueue"/>
        /// </summary>
        /// <param name="selected">a processed Item</param>
        /// <param name="recipe">the recipe processing the item</param>
        private void TryGetCorpseItems(Thing selected, RecipeDef recipe)
        {
            if (selected is not Corpse c) return;
            var innerPawn = c.InnerPawn;
            if (innerPawn is null) return;
                    
            if (innerPawn.apparel != null)
            {
                List<Apparel> apparel = [..innerPawn.apparel.WornApparel];
                for (var j = 0; j < apparel.Count; j++)
                {
                    ThingQueue.Add(apparel[j]);
                    innerPawn.apparel.Remove(apparel[j]);
                }
            }

            if (CorpseItemRecovery.ShouldStrip(recipe))
                CorpseItemRecovery.CollectEquipment(innerPawn, ThingQueue);

            if (innerPawn.inventory?.innerContainer == null) return;
            
            var things = innerPawn.inventory.innerContainer.ToList();
            for (var j = 0; j < things.Count; j++)
            {
                ThingQueue.Add(things[j]);
                innerPawn.inventory.innerContainer.Remove(things[j]);
            }
        }

        public override string GetInspectString()
        {
            if (ParentHolder is MinifiedThing) return base.GetInspectString();
            var stringBuilder = new StringBuilder();
            stringBuilder.AppendLine(base.GetInspectString());
            if (Active)
            {
                if (CurrentBillReport == null)
                {
                    // assembler is not working despite power:
                    // show why it is not working:
                    stringBuilder.AppendLine(!AllowProductionThingQueue ? "PRF_OutputBufferWarning".Translate()
                        : Signal.Input == MachineIssue.Ingredients ? "RFE.Signal.Shortage".Translate()
                        : BillStack.AnyShouldDoNow
                        ? "SearchingForIngredients".Translate() // it DOES have bills
                        : "AssemblerNoBills".Translate()); // it DOESN'T have bills:
                }
                else
                { 
                    // assembler is working
                    stringBuilder.AppendLine("SAL3_BillReport".Translate(CurrentBillReport.Bill.Label,
                        CurrentBillReport.WorkLeft.ToStringWorkAmount()));
                }
            }
            // even if it's not active, show any products ready to place:
            //   (we always show this: even if 0 products, it lets new players
            //    know it will hold products until it CAN place them)
            stringBuilder.AppendLine("SAL3_Products".Translate(ThingQueue.Count, MaxThingQueueCount));
            return stringBuilder.ToString().TrimEndNewlines();
        }

        // Settings
        private bool allowForbidden; // internal variable
        private bool AllowForbidden => allowForbidden;
        protected virtual float ProductionSpeedFactor => AssemblerDefModExtension?.workSpeedBaseFactor ?? 1f;

        protected bool SatisfiesSkillRequirements(RecipeDef recipe)
        {
            if (buildingPawn is { skills: not null })
            {
                return recipe.PawnSatisfiesSkillRequirements(buildingPawn);
            }
            return recipe.skillRequirements?.All(s => s.minLevel <= ExtensionSkills.GetExtendedSkillLevel(s.skill, typeof(Building_ProgrammableAssembler))) ?? true;
        }

        public IPowerSupplyMachine RangePowerSupplyMachine => GetComp<CompPowerWorkSetting>();

        public override void DrawExtraSelectionOverlays()
        {
            base.DrawExtraSelectionOverlays();
            MachineGroupOverlay.DrawSelected(this);
            if (GetComp<CompPowerWorkSetting>() == null)
            {
                CellMarker.Draw(IngredientStackCells.ToList(), Color.white);
            }
        }
        public override void DrawGUIOverlay()
        {
            base.DrawGUIOverlay();
            var signal = Signal;
            if (signal != default)
            {
                bool needsInput = signal.Input == MachineIssue.Ingredients;
                var input = needsInput && pickupWait.Draw(this) ? MachineIssue.None : signal.Input;
                MachineOverlay.Draw(this, input, signal.Output, needsInput ? waitingBill : null,
                    needsInput ? missingIngredient : null, ThingQueue.FirstOrDefault(), ThingQueue.Count,
                    refusedProduct != null && ThingQueue.FirstOrDefault() == refusedProduct);
            }
            if (!DrawStatus || Find.CameraDriver.CurrentZoom >= CameraZoomRange.Middle) return;
            
            var label = string.Empty;
            var label2 = string.Empty;
            // only show overlay status text if has power:
            if (industrialDisplay == null && grinderDisplay == null && Active)
            {
                if (CurrentBillReport != null) 
                { 
                    // the assembler is actively working
                    // set the status text to the bill's label:
                    label = CurrentBillReport.Bill.LabelCap;
                }
                else if (furnaceDisplay?.Running != true && signal == default && !ingredientSearchPending)
                {
                    // the assembler is NOT working
                    // show why it is not working:
                    if (!BillStack.AnyShouldDoNow) label = "AssemblerNoBills".Translate();
                }
            }
            else if (industrialDisplay == null && compFlick?.SwitchIsOn == false)
            {
                label = "SwitchedOff".Translate();
            }

            if (ThingQueue.Count > 1 && signal.Output == MachineIssue.None)
            {
                label2 = "SAL3_Products".Translate(ThingQueue.Count, MaxThingQueueCount);
            }
            var vectorPos = GenMapUI.LabelDrawPosFor(this, 0f);
            if (statusBelowBuilding)
                vectorPos.y += Find.CameraDriver.CellSizePixels * (def.size.z * .5f + .45f);
            else if (grinderDisplay != null)
                vectorPos.y += Find.CameraDriver.CellSizePixels * 1.1f;

            //Don't show an Empty Line
            if (label != string.Empty)
            {
                GenMapUI.DrawThingLabel(vectorPos, label, Color.white);
            }

            vectorPos.y += Text.CalcSize(label).y;

            //Don't show an Empty Line
            if (label2 != string.Empty)
            {
                GenMapUI.DrawThingLabel(vectorPos, label2, Color.yellow);
            }
        }

        // Other virtual methods
        protected virtual void PostProcessRecipeProduct(Thing thing)
        {
        }

        protected virtual void Notify_BillStarted()
        {
        }

        protected virtual void Notify_BillEnded()
        {
        }

        public List<Thing> GetThingQueue()
        {
            return ThingQueue;
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            // Destroy also calls DeSpawn. Release a queued product only once,
            // keeping any remainder that could not be placed near the machine.
            for (int i = ThingQueue.Count - 1; i >= 0; i--)
            {
                var item = ThingQueue[i];
                if (item.Destroyed) item.ForceSetStateToUnspawned();
                if (!this.PRFTryPlaceThing(item, Position, Map, true))
                    Map.GetComponent<PRFMapComponent>().KeepProduct(this, item, Position);
                ThingQueue.RemoveAt(i);
            }

            base.DeSpawn(mode);
            prfGameComp.DeRegisterAssemblerQueue(this);
        }

        public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
        {
            MachineGroups.OnDestroy(this);
            base.Destroy(mode);

            prfGameComp.DeRegisterAssemblerQueue(this);
        }

        public override IntVec3 OutputCell()
        {
            return compOutputAdjustable.CurrentCell;
        }

        // (Some) Internal variables:
        // Logic
        protected BillReport CurrentBillReport;

        // thingQueue is List to save properly
        //   List of produced things, waiting to be placed:
        protected List<Thing> ThingQueue = [];
        //max number of items that can be stored in thingQueue before production is halted
        private const int MaxThingQueueCount = 100;

        internal bool AllowProductionThingQueue => ThingQueue.Count < MaxThingQueueCount;

        Map IAssemblerQueue.Map => Map;
        
        public float FoodPoisonChance
        {
            get
            {
                if (!AssemblerDefModExtension?.MayCauseFoodPoisoning ?? false) return 0f;
                // Will not check the Output cell, I feel this would only allow gaming the system.
                // The room of the Assembler should affect the chances
                var room = RegionAndRoomQuery.RoomAt(Position, Map);
                return room?.GetStat(RoomStatDefOf.FoodPoisonChance) ?? RoomStatDefOf.FoodPoisonChance.roomlessScore;
            }
        }

        [Unsaved]
        private Effecter effecter;
        [Unsaved]
        private Sustainer sound;
    }
}
