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
        public readonly List<Storage.Building_ColdStorage> ColdStorageBuildings = [];

        public void RegisterColdStorageBuilding(Storage.Building_ColdStorage port)
        {
            if (!ColdStorageBuildings.Contains(port))
            {
                ColdStorageBuildings.Add(port);
            }
        }

        public void DeRegisterColdStorageBuilding(Storage.Building_ColdStorage port)
        {
            if (ColdStorageBuildings.Contains(port))
            {
                ColdStorageBuildings.Remove(port);
            }

        }
    }
}
