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
        internal bool ShowQuantumSummary = true;

        public List<IAssemblerQueue> AssemblerQueue = [];

        public void RegisterAssemblerQueue(IAssemblerQueue queue)
        {
            //ensure that there are no duplicates
            //im sure there is a better way
            // AssemblerQueue.RemoveAll(q => queue.ToString() == q.ToString());

            AssemblerQueue.Add(queue);
#if DEBUG
            Debug.Message(Debug.Flag.AssemblerQueue, "RegisterAssemblerQueue " + queue);
#endif
        }

        public void DeRegisterAssemblerQueue(IAssemblerQueue queue)
        {
            AssemblerQueue.RemoveAll(q => queue.ToString() == q.ToString());
        }
    }
}
