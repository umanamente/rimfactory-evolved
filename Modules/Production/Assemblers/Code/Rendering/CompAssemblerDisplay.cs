using System;
using ProjectRimFactory.SAL3.Things.Assemblers.Special;
using ProjectRimFactory.Skins;
using RimWorld;
using UnityEngine;
using Verse;
using Order = ProjectRimFactory.SAL3.Things.Assemblers.Building_ProgrammableAssembler.BillReport;

namespace ProjectRimFactory.SAL3.Things.Assemblers
{
    public sealed class CompProperties_AssemblerDisplay : CompProperties
    {
        public AssemblerModel model;
        public CompProperties_AssemblerDisplay() => compClass = typeof(CompAssemblerDisplay);
    }

    public sealed class CompAssemblerDisplay : ThingComp
    {
        private AssemblerModel Model => ((CompProperties_AssemblerDisplay)props).model;
        private CompPowerTrader power;
        private float totalWork;
        private RecipeDef displayed, completed;
        private float finalReading;
        private int completedAt;
        private Material icon;
        private AssemblerSignal signal;
        private bool failed;

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            power = parent.GetComp<CompPowerTrader>();
        }

        public override void PostExposeData()
        {
            // Save the exact cost chosen from the actual ingredients when work began.
            if (parent is Building_ProgrammableAssembler)
                Scribe_Values.Look(ref totalWork, "rfeAssemblerTotalWork");
        }

        internal void Begin(float work)
        {
            completed = null;
            totalWork = work;
        }

        internal void Complete(RecipeDef recipe)
        {
            completedAt = Find.TickManager.TicksGame;
            finalReading = Reading((Building_ProgrammableAssembler)parent);
            completed = recipe;
            totalWork = 0;
        }

        private float Reading(Building_ProgrammableAssembler machine)
        {
            if (Model == AssemblerModel.Overclocked)
                return machine.EffectiveSpeed;
            return machine is Building_Assembler_Learning learner ? learner.Progress : 0f;
        }

        // Pre-display saves have only work left. Never roll a fresh random
        // dominant ingredient or create a Thing while drawing.
        private static float EstimateWork(Order order)
        {
            if (order.Selected != null)
                foreach (var ingredient in order.Selected)
                    if (ingredient?.def.IsStuff == true)
                        return order.Bill.recipe.WorkAmountTotal(ingredient);
            return order.Bill.recipe.WorkAmountForStuff(ThingDefOf.Steel);
        }

        private void ResetDisplay()
        {
            displayed = completed = null;
            icon = null;
            signal = default;
        }

        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        {
            ResetDisplay();
            base.PostDeSpawn(map, mode);
        }

        public override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            if (failed || !parent.Spawned) return;
            try
            {
                int tick = Find.TickManager.TicksGame;
                if (parent is Building_RecipeHolder database)
                {
                    if (power?.PowerOn == false)
                    {
                        ResetDisplay();
                        return;
                    }
                    var learning = ((IRecipeHolderInterface)database).RecipeLearning;
                    if (learning == null)
                    {
                        ResetDisplay();
                        if (database.Recipes.Count > 0)
                            AssemblerGraphics.DrawCatalog(drawLoc, parent.Rotation);
                        return;
                    }
                    if (learning != displayed)
                        totalWork = database.LearningWorkTotal;
                    Show(drawLoc, tick, learning, CookerTiming.Fraction(database.ProgressLearning, totalWork), 0);
                    return;
                }

                var machine = (Building_ProgrammableAssembler)parent;
                if (machine.DisplayPowered)
                {
                    var order = machine.DisplayOrder;
                    if (order?.Bill?.recipe is { } recipe)
                    {
                        if (totalWork <= 0) totalWork = EstimateWork(order);
                        Show(drawLoc, tick, recipe, CookerTiming.Fraction(order.WorkLeft, totalWork), Reading(machine));
                        return;
                    }
                    // Bridge the normal interval before the next order can start.
                    if (completed != null && tick - completedAt < 60)
                    {
                        Show(drawLoc, tick, completed, 1f, finalReading);
                        return;
                    }
                }
                ResetDisplay();
                SkinLayers.Of(parent.def)?.Draw(drawLoc, parent.Rotation,
                    parent.IsBrokenDown() ? "broken" : machine.DisplayPowered ? "idle" : "off");
            }
            catch (Exception e)
            {
                failed = true;
                Log.ErrorOnce($"[RimFactory] Recipe display unavailable for {parent.def.defName}: {e}",
                    1877801 + parent.def.shortHash);
            }
        }

        private void Show(Vector3 origin, int tick, RecipeDef recipe, float progress, float reading)
        {
            if (displayed != recipe)
            {
                displayed = recipe;
                icon = AssemblerGraphics.Icon(recipe);
                signal = default;
            }
            var model = Model;
            var skin = SkinLayers.Of(parent.def);
            if (skin != null)
            {
                float speed = parent is Building_ProgrammableAssembler machine ? machine.EffectiveSpeed : 0;
                skin.Draw(origin, parent.Rotation, "working", progress, speed > 0 ? totalWork / speed / GenTicks.TicksPerRealSecond : 0, icon.mainTexture);
            }
            if (skin?.Hides("screen") != true)
                AssemblerGraphics.DrawScreen(origin, parent.Rotation, model, icon, progress);
            signal.Update(model, reading, tick);
            if (signal.Level > 0 && skin?.Hides("signal") != true)
                AssemblerGraphics.DrawSignal(origin, model, signal.Level, signal.Sweep(tick));
        }
    }
}
