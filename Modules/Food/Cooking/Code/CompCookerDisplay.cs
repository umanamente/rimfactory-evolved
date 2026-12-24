using System.Diagnostics;
using ProjectRimFactory.Common;
using RimWorld;
using UnityEngine;
using Verse;
using Order = ProjectRimFactory.SAL3.Things.Assemblers.Building_ProgrammableAssembler.BillReport;

namespace ProjectRimFactory.SAL3.Things.Assemblers
{
    public enum CookerModel { Steamer, Range, Oven }

    public sealed class CompProperties_CookerDisplay : CompProperties
    {
        public CookerModel model;
        public CompProperties_CookerDisplay() => compClass = typeof(CompCookerDisplay);
    }

    // Visual state only. The assembler owns the order, products and all placement decisions.
    public sealed class CompCookerDisplay : ThingComp
    {
        private Building_ProgrammableAssembler Machine => (Building_ProgrammableAssembler)parent;
        private float totalWork;
        private int startTick = -1;
        private int endTick = -1;
        private int idleTick = -1;
        private struct Slide
        {
            internal IntVec3 Cell;
            internal Vector4 Target;
            internal long Start;
            internal bool Transfer;
            internal ThingDef Item;
            internal Order Order;
            internal Material Icon;
        }

        private Slide slide;
        private bool confirmed;
        private Thing product;
        private Order lastOrder;
        private Order renderedOrder;
        private Material screen;
        private bool failed;

        public override void PostExposeData()
        {
            // Never persist a product reference, a running timer or a render resource.
            Scribe_Values.Look(ref totalWork, "rfeCookerTotalWork");
        }

        internal void Begin(Order order)
        {
            // Keep the same heat and steam phase until the assembler actually idles.
            if (endTick < 0 || idleTick >= 0 || startTick < 0)
                startTick = Find.TickManager.TicksGame;
            endTick = idleTick = -1;
            totalWork = order.WorkLeft;
            lastOrder = null;
            renderedOrder = null;
            product = null;
        }

        internal void Finish(Order order, Thing firstProduct)
        {
            endTick = Find.TickManager.TicksGame;
            // An off-screen order restored from a save may have no visual start yet.
            if (startTick < 0) startTick = endTick - 90;
            lastOrder = order;
            product = firstProduct;
            slide = default;
            confirmed = false;
            totalWork = 0;
        }

        internal void Idle()
        {
            if (endTick >= 0 && idleTick < 0)
                idleTick = Find.TickManager.TicksGame;
        }

        // Called only after normal placement succeeds. Ports, belts and stockpiles
        // can consume, merge or forward the item before the next render frame.
        internal void Delivered(Thing item, IntVec3 cell)
        {
            if (slide.Start == 0 || item != product || slide.Cell != cell || confirmed)
            {
                slide = new Slide
                {
                    Cell = cell,
                    Item = item.def,
                    Order = item == product ? lastOrder : null,
                    Start = Stopwatch.GetTimestamp(),
                    Transfer = true
                };
            }
            confirmed = true;
        }

        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        {
            lastOrder = renderedOrder = null;
            product = null;
            screen = null;
            slide = default;
            confirmed = false;
            startTick = endTick = idleTick = -1;
            base.PostDeSpawn(map, mode);
        }

        public override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            if (failed || !parent.Spawned) return;
            try
            {
                DrawDisplay(drawLoc);
            }
            catch (System.Exception e)
            {
                failed = true;
                Log.ErrorOnce($"[RimFactory] Cooker display unavailable for {parent.def.defName}: {e}",
                    1876109 + parent.def.shortHash);
            }
        }

        private void DrawDisplay(Vector3 drawLoc)
        {
            var machine = Machine;
            var order = machine.DisplayOrder;
            int now = Find.TickManager.TicksGame;
            bool working = order?.Bill?.recipe != null;
            bool powered = machine.DisplayPowered;
            int age = endTick < 0 ? int.MaxValue : now - endTick;
            if (age > 90)
            {
                product = null;
                lastOrder = null;
                if (!working) renderedOrder = null;
            }

            bool heating = working || endTick >= 0 && idleTick < 0;
            bool cooling = idleTick >= 0 && now - idleTick <= 80;
            var layout = CookerGraphics.For(((CompProperties_CookerDisplay)props).model);
            var displayed = working ? order : age <= 22 ? lastOrder : null;
            if (displayed != null && displayed != renderedOrder)
            {
                screen = CookerGraphics.Icon(displayed.Bill.recipe, displayed.Selected);
                renderedOrder = displayed;
            }

            float progress = 1f;
            if (working)
            {
                // Old saves lack the initial work. Ordinary meals have fixed work.
                // Re-selecting a dominant ingredient here could advance the game's RNG.
                var recipe = order.Bill.recipe;
                if (totalWork <= 0 && (recipe.workAmount > 0 ||
                    recipe.products is { Count: > 0 } && !recipe.products[0].thingDef.MadeFromStuff))
                    totalWork = recipe.WorkAmountTotal(null);
                progress = CookerTiming.Fraction(order.WorkLeft, totalWork);
                if (startTick < 0) startTick = now - (progress > 0 ? 90 : 0);
            }

            bool pending = false;
            if (!confirmed && !working && displayed != null && powered)
            {
                var queue = machine.GetThingQueue();
                pending = product != null && !product.Destroyed && !product.Spawned &&
                          queue.Count > 0 && queue[0] == product;
                var cell = machine.OutputCell();
                if (!pending || age >= CookerTiming.OutputInterval || slide.Start != 0 && slide.Cell != cell)
                    slide = default;
                if (slide.Start == 0 && pending && age < CookerTiming.OutputInterval &&
                    product.def == displayed.Bill.recipe.ProducedThingDef && CanPreview(cell, product))
                {
                    slide = new Slide
                    {
                        Cell = cell, Item = product.def, Start = Stopwatch.GetTimestamp(), Icon = screen
                    };
                }
            }
            if (!powered || !DrawSlide(layout, drawLoc))
            {
                bool on = powered && displayed != null;
                layout.DrawScreen(drawLoc, on ? screen : null, powered, progress, default,
                    !working && !pending, !working || totalWork > 0);
            }
            if (powered && (heating || cooling))
            {
                float seconds = startTick < 0 ? 2f : (now - startTick) / 60f;
                float duration = heating ? seconds + 2f : (idleTick - startTick) / 60f;
                layout.DrawHeat(drawLoc, seconds, duration, parent.thingIDNumber, parent.Graphic.MatSingle.mainTexture);
            }
        }

        private bool DrawSlide(CookerGraphics layout, Vector3 origin)
        {
            if (slide.Start == 0) return false;
            float phase = CookerTiming.ExitPhase(Stopwatch.GetElapsedTime(slide.Start).TotalSeconds, slide.Transfer);
            if (confirmed && phase >= 1f)
            {
                slide = default;
                return false;
            }
            if (slide.Target.w == 0f)
            {
                // Use the draw center for even footprints. The shader subtracts its
                // actual icon anchor, which can change even during a camera zoom.
                var delta = slide.Cell.ToVector3Shifted() - origin;
                var point = layout.Glass.Target(delta.x, delta.z, slide.Item.graphicData?.drawSize.x ?? 1f);
                slide.Target = new Vector4(point.X, point.Y, 0, point.Size);
                slide.Icon ??= CookerGraphics.Icon(slide.Order?.Bill?.recipe, slide.Order?.Selected, slide.Item);
            }
            slide.Target.z = phase;
            layout.DrawScreen(origin, slide.Icon, true, 1f, slide.Target, false, true);
            return true;
        }

        private bool CanPreview(IntVec3 output, Thing meal)
        {
            // Storage and transport may redirect or split the result. Never simulate placement.
            var map = parent.Map;
            if (!output.InBounds(map) || output.GetEdifice(map) != null)
                return false;
            if (output.GetSlotGroup(map) is { } group &&
                (group.parent is not Zone_Stockpile || Machine.OutputToEntireStockpile ||
                 Machine.ObeysStorageFilters && !group.parent.Accepts(meal))) return false;
            var existing = output.GetFirstItem(map);
            if (existing != null)
                return existing.stackCount + meal.stackCount <= existing.def.stackLimit && existing.CanStackWith(meal);
            return PlaceThingUtility.CallNoStorageBlockersIn(output, map, meal);
        }
    }
}
