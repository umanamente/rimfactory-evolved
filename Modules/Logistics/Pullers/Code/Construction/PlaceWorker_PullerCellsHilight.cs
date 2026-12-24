using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.AutoMachineTool
{
    class PlaceWorker_PullerCellsHilight : PlaceWorker
    {
        public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing thing = null)
        {
            var inputCell = center + rot.Opposite.FacingCell;
            IntVec3 outputCell;
            if (thing is Building_ItemPuller { IsArm: true } arm)
            {
                inputCell = arm.InputCell;
                outputCell = arm.OutputCell();
            }
            else if (thing?.TryGetComp<CompArmConstruction>() is { } plan)
            {
                if (Find.WindowStack.WindowOfType<RouteWindow>() != null) return;
                var route = plan.Target.Route;
                inputCell = center + new Rot4(route.Input).FacingCell;
                outputCell = center + new Rot4(route.Output).FacingCell;
            }
            else
            {
                var build = def.IsBlueprint || def.IsFrame ? def.entityDefToBuild : def;
                outputCell = build.GetModExtension<ModExtension_Puller>()
                    .GetOutputCell(center, rot, (thing as Building_ItemPuller)?.GetRight ?? false);
            }
            GenDraw.DrawFieldEdges([inputCell], Common.CommonColors.InputCell);
            GenDraw.DrawFieldEdges([outputCell], Common.CommonColors.OutputCell);
        }
    }
}
