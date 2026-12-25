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
        // Assembler products that the last ResourceCounter update has included.
        internal HashSet<int> QueuedInCounter { get; } = [];

        internal QuantumProduction Quantum { get; } = new();
    }
}
