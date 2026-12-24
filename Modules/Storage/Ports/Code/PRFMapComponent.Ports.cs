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
        public Dictionary<IntVec3, Storage.Building_AdvancedStorageUnitIOPort> GetAdvancedIOLocations { get; } = new();

        public void RegisteradvancedIOLocations(IntVec3 pos, Storage.Building_AdvancedStorageUnitIOPort port)
        {
            GetAdvancedIOLocations.TryAdd(pos, port);
        }

        public void DeRegisteradvancedIOLocations(IntVec3 pos)
        {
            if (GetAdvancedIOLocations.ContainsKey(pos))
            {
                GetAdvancedIOLocations.Remove(pos);
            }

        }
    }
}
