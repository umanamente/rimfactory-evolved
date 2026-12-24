using System;
using System.Diagnostics;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using UnityEngine;
using Verse;
using static ProjectRimFactory.Industry.Machines.MachineGraphics;
using Order = ProjectRimFactory.SAL3.Things.Assemblers.Building_ProgrammableAssembler.BillReport;

namespace ProjectRimFactory.Industry.Machines
{
    public enum IndustrialModel { Mason, Recycler, Printer, Refinery, Parts }

    public sealed class CompProperties_IndustrialDisplay : CompProperties
    {
        public IndustrialModel model;
        public CompProperties_IndustrialDisplay() => compClass = typeof(CompIndustrialDisplay);
    }

    public sealed partial class CompIndustrialDisplay : ThingComp
    {
        internal IndustrialModel Model => ((CompProperties_IndustrialDisplay)props).model;
        private Building_ProgrammableAssembler Machine => (Building_ProgrammableAssembler)parent;
        private CompBreakdownable breakdown;
        private CompPowerTrader power;
        private CompFlickable flick;
        private Order current;
        private float work;
        private Mason.Stone stone;
        private MasonStroke stroke;
        private int completed = -1, lastTick = -1;
        private long lastFrame;
        private bool failed, showingOutput;
        private bool Powered => Machine.DisplayPowered || breakdown?.BrokenDown == true &&
            flick?.SwitchIsOn != false && power?.PowerNet is { } net &&
            (net.CurrentStoredEnergy() > 0 || net.CurrentEnergyGainRate() > 0);

        // Leave the finished piece visible even if a repeat bill starts immediately.
        private bool Revealing => result != null && reveal < .60f && completed >= 0 &&
            Find.TickManager.TicksGame - completed < 480;
        private string caption;

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            breakdown = parent.GetComp<CompBreakdownable>();
            power = parent.GetComp<CompPowerTrader>();
            flick = parent.GetComp<CompFlickable>();
            lastFrame = Stopwatch.GetTimestamp();
        }

        public override void PostExposeData()
        {
            Scribe_Values.Look(ref work, "rfeMachineWork");
            switch (Model)
            {
                case IndustrialModel.Printer:
                    print.Expose();
                    break;
                case IndustrialModel.Refinery:
                    Scribe_Values.Look(ref pressPhase, "rfePressPhase");
                    break;
                case IndustrialModel.Parts:
                    Scribe_Values.Look(ref gearPhase, "rfePartsGearPhase");
                    break;
                case IndustrialModel.Mason:
                    Scribe_Values.Look(ref stroke.From, "rfeMasonFrom");
                    Scribe_Values.Look(ref stroke.Target, "rfeMasonTarget");
                    Scribe_Values.Look(ref stroke.Step, "rfeMasonStep");
                    Scribe_Values.Look(ref stroke.Start, "rfeMasonStart");
                    Scribe_Values.Look(ref stroke.End, "rfeMasonEnd");
                    break;
                case IndustrialModel.Recycler:
                    Scribe_Values.Look(ref running, "rfeRotorWorking", RotorLight.Amber);
                    Scribe_Values.Look(ref waiting, "rfeRotorWaiting", RotorLight.Ice);
                    Scribe_Values.Look(ref fault, "rfeRotorFault", RotorLight.Red);
                    break;
            }
        }

        internal void Begin(Order order)
        {
            current = null;
            if (!Revealing) completed = -1;
            work = order.WorkLeft;
            pressPhase = 0;
            stroke = default;
            if (Model == IndustrialModel.Printer)
            {
                print.Clear();
                print.Resolve(order.Bill, Gen.HashCombineInt(parent.thingIDNumber, Find.TickManager.TicksGame));
                if (completed < 0) result = null;
            }
        }

        internal void Finish(Thing output)
        {
            completed = Find.TickManager.TicksGame;
            work = 0;
            pressPhase = 0;
            stroke = default;
            current = null;
            if (Model == IndustrialModel.Parts && output != null)
            {
                // A job can finish off camera before its display has been bound.
                part = output.def;
                caption = PartCaption(part);
            }
            if (Model == IndustrialModel.Printer)
            {
                ShowOutput(output);
                print.Clear();
                reveal = 0;
            }
        }

        private void Bind(Order order)
        {
            current = order;
            var recipe = order.Bill.recipe;
            var product = recipe.ProducedThingDef;
            var input = order.Selected is { Count: > 0 } ? order.Selected[0] : null;
            Thing stuff = null;
            if (order.Selected != null)
                foreach (var item in order.Selected)
                    if (item?.def.IsStuff == true) { stuff = item; break; }
            // An older save has no initial work or planned shape.
            if (work <= 0) work = Math.Max(order.WorkLeft, recipe.WorkAmountTotal(stuff));
            caption = ShortName(recipe,product,input);
            if (Model == IndustrialModel.Refinery) plate = product;
            if (Model == IndustrialModel.Parts) part = product;
            if (Model == IndustrialModel.Mason) stone = Mason.Sample(input);
            if (Model != IndustrialModel.Printer) return;
            print.Resolve(order.Bill);
            image = PrintImage.For(print.Preview);
            SetSize(product);
            substance = stuff?.def.stuffProps?.color ?? input?.DrawColor ?? Color.white;
        }

        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        {
            lettering?.Release();
            base.PostDeSpawn(map, mode);
        }

        public override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            if (failed || !parent.Spawned) return;
            try
            {
                var canvas = new Canvas(drawLoc, UnitsPerCell);
                DrawMachine(canvas);
                DrawCaption(canvas);
            }
            catch (Exception e)
            {
                failed = true;
                Log.ErrorOnce($"[RimFactory] Industrial display unavailable for {parent.def}: {e}", 1867110 + parent.def.shortHash);
            }
        }

        private void DrawMachine(Canvas canvas)
        {
            var order = Machine.DisplayOrder;
            bool hold = Model == IndustrialModel.Printer && Revealing;
            bool active = !hold && order?.Bill?.recipe != null;
            if (active && current != order) Bind(order);
            if (!active) current = null;
            bool broken = breakdown?.BrokenDown == true;
            bool powered = Powered;
            int now = Find.TickManager.TicksGame;
            long frame = Stopwatch.GetTimestamp();
            float dt = now == lastTick || Find.TickManager.Paused ? 0 :
                Math.Clamp((float)Stopwatch.GetElapsedTime(lastFrame, frame).TotalSeconds,0,.1f);
            if (now != lastTick || Find.TickManager.Paused) lastFrame = frame;
            lastTick = now;
            float speed = Find.TickManager.TickRateMultiplier;
            float p = active ? CookerTiming.Fraction(order.WorkLeft,work) : 0;
            bool finished = Model == IndustrialModel.Printer ? hold :
                !active && completed >= 0 && now - completed <= 60;
            showingOutput = finished;
            switch (Model)
            {
                case IndustrialModel.Mason:
                    if (active) stroke.Update(p,speed > 0 ? speed : Math.Max(1, stroke.Step * 1.5f));
                    Mason.Draw(canvas,stone,stroke,p,active);
                    break;
                case IndustrialModel.Recycler:
                    Shred(canvas,active,broken,powered,speed,dt,now);
                    break;
                case IndustrialModel.Refinery:
                    Refine(canvas,active,powered,broken,speed,dt,finished ? 1 : p);
                    return;
                case IndustrialModel.Parts:
                    AssembleParts(canvas,active,powered,broken,speed,dt,p);
                    return;
                case IndustrialModel.Printer:
                    if (active && image != null && !print.AppliesTo(order.Bill)) image = null;
                    if (finished) reveal += dt;
                    Printer(canvas,p,active,powered && !broken,dt,finished);
                    break;
            }
            if (!powered) return;
            bool tiny = Footprint < 33;
            if (!tiny)
            {
                var ink = new Color(.76f,.83f,.77f);
                if (Model == IndustrialModel.Recycler)
                    canvas.Draw(Recycle,61,212,48,48,8,broken ? new Color(.92f,.67f,.55f) : ink);
                else if (Model == IndustrialModel.Mason)
                    canvas.Draw(Blocks,55,212,62,46,8,active ? stone.Base : ink,
                        active ? stone.Surface : new Vector4(.9f, .93f, .9f, 1));
                else if (finished && result != null && (image != null || reveal > .14f))
                    result.Draw(canvas,ink,85,261,43,1,8);
                else if (active && image != null)
                    image.Draw(canvas,ink,85,261,43,1,8);
                else canvas.Draw(Unknown,63,218,45,45,8);
            }
            canvas.Bar(finished ? 1 : p, Titled, tiny);
        }

        private float UnitsPerCell => 300f / parent.def.size.x;
        private float Footprint => Find.CameraDriver.CellSizePixels * Prefs.UIScale * parent.def.size.x;
        private bool Titled => Footprint >= 105 && Find.CameraDriver.CurrentZoom < CameraZoomRange.Middle;
    }
}
