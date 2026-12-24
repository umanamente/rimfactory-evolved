using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Archo.Things
{
    // ReSharper disable once ClassNeverInstantiated.Global
    public class Building_HexCapacitor : Building
    {
        private CompPowerBattery batteryComp;
        private CompFieldCaseBattery fieldCase;

        public override Graphic Graphic => fieldCase?.BrokenGraphic ?? base.Graphic;

        public override void DrawGUIOverlay()
        {
            base.DrawGUIOverlay();
            if (fieldCase != null || Find.CameraDriver.CurrentZoom >= CameraZoomRange.Middle)
                return;

            GenMapUI.DrawThingLabel(GenMapUI.LabelDrawPosFor(this, 0f), batteryComp.StoredEnergy.ToString("F0"), Color.white);
        }

        public override void PostMake()
        {
            base.PostMake();
            batteryComp = GetComp<CompPowerBattery>();
            fieldCase = GetComp<CompFieldCaseBattery>();
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            batteryComp = GetComp<CompPowerBattery>();
            fieldCase = GetComp<CompFieldCaseBattery>();
            base.SpawnSetup(map, respawningAfterLoad);
        }
    }
}
