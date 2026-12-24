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
        public readonly Dictionary<Building_BeltConveyor, IBeltConveyorLinkable> NextBeltCache = new();
        internal TunnelConnections TunnelConnections { get; } = new();
        internal BeltSpeeds BeltSpeeds { get; } = new();
        internal HashSet<Building_BeltConveyor> Belts { get; } = [];
    }
}
