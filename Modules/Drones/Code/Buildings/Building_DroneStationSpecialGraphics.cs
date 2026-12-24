using ProjectRimFactory.Common;
using RimWorld;
using System.Linq;
using Verse;

namespace ProjectRimFactory.Drones
{
    public class Building_DroneStationSpecialGraphics : Building_DroneStationRefuelable
    {
        public override void ExposeData()
        {
            // Scribe omits zero fuel. In old saves the only fuel element can belong
            // to the unused second store, between the two auto-refuel flags.
            // Discard it before the inherited component reads the first match.
            if (Scribe.mode == LoadSaveMode.LoadingVars && Scribe.loader.curXmlParent is { } node &&
                node["def"]?.InnerText == "WarDroneStation" &&
                node.SelectSingleNode("fuel[1][preceding-sibling::allowAutoRefuel and following-sibling::allowAutoRefuel]") is { } stale)
            {
                var station = DefDatabase<ThingDef>.GetNamedSilentFail("WarDroneStation");
                if (station?.modContentPack?.PackageId == "spdskatr.projectrimfactory.drones" &&
                    station.comps.OfType<CompProperties_Refuelable>().ToArray() is [{ fuelCapacity: 20 }])
                    node.RemoveChild(stale);
            }
            base.ExposeData();
        }

        protected override void DrawDormantDrones()
        {
            if (DronesLeft > 0)
            {
                // Instead of drawing drone graphic on all occupied cells, it is only drawn on Position cell
                PRFDefOf.PRFDrone.graphic.DrawFromDef(Position.ToVector3ShiftedWithAltitude(AltitudeLayer.LayingPawn), default(Rot4), PRFDefOf.PRFDrone);
            }
        }
    }
}
