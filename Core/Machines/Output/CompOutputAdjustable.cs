using System.Collections.Generic;
using ProjectRimFactory.Common.Output;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Common
{
    public class CompOutputAdjustable : ThingComp
    {
        private int index;
        
        // Normalized to possibleOutputs.Count
        private int Index
        {
            get => index;
            set
            {
                index = value;
                if (index < 0) index += possibleOutputs.Count;
                index %= possibleOutputs.Count;
            }
        }
        
        public bool Visible = true;

        private CompProperties_CompOutputAdjustable Props => (CompProperties_CompOutputAdjustable)props;

        private List<IntVec3> possibleOutputs = [];
        internal IReadOnlyList<IntVec3> OutputCells => possibleOutputs;
        internal void SetOutput(int slot) => Index = slot;
        public IntVec3 CurrentCell => possibleOutputs[Index];

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);

            // The list is empty when the ship was loaded in flight. Fill it before the index is turned.
            if (Props.SupportDiagonal)
            {
                possibleOutputs = [..GenAdj.CellsAdjacent8Way(parent)];
            }
            else
            {
                possibleOutputs = [..GenAdj.CellsAdjacentCardinal(parent)];
            }

            if (GravshipTransfer.Landing)
            {
                var rotInCurrentLanding = Find.CurrentGravship.Rotation;
                var rotInt = rotInCurrentLanding.AsInt;
                rotInt = rotInt switch
                {
                    1 => 3,
                    3 => 1,
                    _ => rotInt
                };

                Index += ((possibleOutputs.Count / 4) * rotInt);
            }
        }
        public override void PostDrawExtraSelectionOverlays()
        {
            base.PostDrawExtraSelectionOverlays();
            if (Visible && !Find.WindowStack.IsOpen<OutputWindow>())
            {
                GenDraw.DrawFieldEdges([CurrentCell], Color.yellow);
            }

        }
        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo g in base.CompGetGizmosExtra()) yield return g;
            if (Visible && possibleOutputs.Count > 0)
                yield return new OutputCommand(this);
        }
        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref index, "outputSlotIndex");
            Scribe_Values.Look(ref Visible, "Visible",true);
        }
    }

    public class CompProperties_CompOutputAdjustable : CompProperties
    {

        public bool SupportDiagonal = false;

        public CompProperties_CompOutputAdjustable()
        {
            this.compClass = typeof(CompOutputAdjustable);
        }

    }
}
