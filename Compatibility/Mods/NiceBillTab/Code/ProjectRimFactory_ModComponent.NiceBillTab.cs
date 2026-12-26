namespace ProjectRimFactory.Common
{
    public partial class ProjectRimFactory_ModComponent
    {
        private void LoadNiceBillTabSupport() => HarmonyPatches.Patch_NiceBillTab_Recipes.Install(HarmonyInstance);
    }
}
