using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using static ProjectRimFactory.Industry.Machines.MachineGraphics;

namespace ProjectRimFactory.Industry.Machines
{
    public enum RotorLight { Amber, Ice, Red, Off }

    public sealed partial class CompIndustrialDisplay
    {
        private RotorLight running = RotorLight.Amber, waiting = RotorLight.Ice, fault = RotorLight.Red;
        private float wheel, sparks;
        private int lastRun = -100;

        private static Color Palette(RotorLight light) => light switch
        {
            RotorLight.Amber => new Color32(255,142,48,255),
            RotorLight.Ice => new Color32(61,171,183,255),
            RotorLight.Red => new Color32(233,84,41,255),
            _ => Color.clear
        };

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            if (Model != IndustrialModel.Recycler || parent.Faction != Faction.OfPlayer) yield break;
            yield return new Command_Action
            {
                defaultLabel = "RFE_RotorLights".Translate(),
                defaultDesc = "RFE_RotorLightsDesc".Translate(),
                icon = ContentFinder<Texture2D>.Get("Industry/Machines/Recycle"),
                action = () => Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption>
                {
                    Setting("RFE_LightWorking", running, v => running = v),
                    Setting("RFE_LightWaiting", waiting, v => waiting = v),
                    Setting("RFE_LightFault", fault, v => fault = v)
                }))
            };
        }

        private static FloatMenuOption Setting(string state, RotorLight light, Action<RotorLight> set)
        {
            string Label(RotorLight v) => ("RFE_Rotor" + v).Translate();
            return new FloatMenuOption(state.Translate() + "  ·  " + Label(light), () =>
            {
                var options = new List<FloatMenuOption>();
                foreach (var choice in Enum.GetValues<RotorLight>())
                    options.Add(new FloatMenuOption(Label(choice), () => set(choice)));
                Find.WindowStack.Add(new FloatMenu(options));
            });
        }

        private void Shred(Canvas c, bool active, bool broken, bool powered, float rate, float dt, int now)
        {
            if (active) lastRun = now;
            // Coast through the assembler's brief interval between orders.
            bool spin = powered && !broken && (active || now - lastRun < 60);
            if (spin)
            {
                wheel = (wheel + dt * MachineMotion.TurnsPerSecond(rate)) % .25f;
                sparks = (sparks + dt * .225f) % 1f;
            }
            var light = !powered ? RotorLight.Off : broken ? fault : spin ? running : waiting;
            var color = Palette(light);
            color.a *= spin ? 1 : broken ? .77f : .38f;
            c.Draw(Rotors,22,28,256,160,1,color, new Vector4(wheel, spin ? 1 : 0,0,2));
            if (spin)
                c.Draw(Sparks,-6,1,312,200,2,light == RotorLight.Off ? Color.gray : color,
                    new Vector4(sparks,0,0,3));
        }
    }
}
