namespace ProjectRimFactory.Common
{
    public partial class ProjectRimFactory_ModComponent
    {
        private void LoadIsoRimSupport()
        {
            HarmonyPatches.Patch_IsoRim_StoredItems.Install(HarmonyInstance);
        }
    }
}
