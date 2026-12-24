using ProjectRimFactory.Common;
using ProjectRimFactory.Common.HarmonyPatches;
using RimWorld;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.SAL3.Tools;
using Verse;
using Verse.AI;

namespace ProjectRimFactory
{
    public partial class PRFGameComponent
    {
        internal Drones.DroneLaunchSchedule DroneLaunches { get; } = new();
    }
}
