using Verse;

namespace ProjectRimFactory.AutoMachineTool
{
    public class ModExtension_Conveyor : DefModExtension
    {
        public bool underground = false;
        public bool toUnderground = false;
        public bool matchesNeighborSpeed = false; // turntables always do
        public float carriedItemScale = 0.75f; // 0.0 - 1.0 are expected, but you can try above 1? 0.6 looks good for UG
    }
}
