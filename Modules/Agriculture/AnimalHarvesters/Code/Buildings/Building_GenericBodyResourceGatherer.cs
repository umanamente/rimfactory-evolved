using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.AnimalStation
{
    // ReSharper disable once UnusedType.Global
    public class Building_GenericBodyResourceGatherer : Building_CompHarvester
    {
        private AnimalHarvestMode harvestMode = AnimalHarvestMode.Both;

        internal AnimalHarvestMode HarvestMode
        {
            get => harvestMode;
            set => harvestMode = value;
        }

        protected override bool CompValidator(CompHasGatherableBodyResource comp)
        {
            return comp switch
            {
                CompShearable => harvestMode != AnimalHarvestMode.Milking,
                CompMilkable => harvestMode != AnimalHarvestMode.Shearing,
                _ => true
            };
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref harvestMode, "harvestMode", AnimalHarvestMode.Both);
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
            if (Faction == Faction.OfPlayer) yield return new HarvestModeCommand(this);
        }

        public override string GetInspectString()
        {
            return base.GetInspectString() + "\n" + "RFE_HarvesterModeInspect".Translate(HarvestModeCommand.ChoiceLabel(harvestMode));
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            base.DrawAt(drawLoc, flip);
            if (!Spawned || !Powered || def.defName != "PRF_GenericAnimalHarvester_II") return;
            drawLoc.y += .012f;
            var transform = Matrix4x4.TRS(drawLoc, Quaternion.identity, new Vector3(2f, 1f, 1f));
            Graphics.DrawMesh(MeshPool.plane10, transform, RangeLights.Material, 0);
        }

        [StaticConstructorOnStartup]
        private static class RangeLights
        {
            internal static readonly Material Material = new(DefDatabase<ShaderTypeDef>.GetNamed("RFE_HarvesterLights").Shader);
        }
    }
}
