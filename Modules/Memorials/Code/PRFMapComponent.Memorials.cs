using ProjectRimFactory.AutoMachineTool;
using System.Collections.Generic;
using ProjectRimFactory.SAL3.Things;
using ProjectRimFactory.SAL3.Things.Assemblers;
using ProjectRimFactory.SAL3.Things.Assemblers.Special;
using Verse;

namespace ProjectRimFactory.Common
{
    public partial class PRFMapComponent
    {
        private void RefreshMemorialShadow(IntVec3 cell)
        {
            var building = cell.GetEdifice(map);
            if (building != null && building.Position == cell &&
                (building.def.graphicData?.graphicClass == typeof(Graphic_Memorial) || SpecialSculpture.For(building) != null))
                building.DirtyMapMesh(map);
        }
    }
}
