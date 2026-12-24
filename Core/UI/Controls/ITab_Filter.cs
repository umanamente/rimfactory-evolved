using RimWorld;
using ProjectRimFactory.AutoMachineTool;
using Verse;

namespace ProjectRimFactory.Common
{
    // Have an ITab_Storage that says "Filter" instead of "Storage"
    // ReSharper disable once InconsistentNaming
    // ReSharper disable once UnusedType.Global
    class ITab_Filter : ITab_Storage
    {
        public ITab_Filter()
        {
            labelKey = "Filter";
        }

        // Vanilla prefers Frame's own storage interface over the filter on its comp.
        protected override IStoreSettingsParent SelStoreSettingsParent =>
            SelObject is Frame frame && frame.TryGetComp<CompArmConstruction>() is { } arm
                ? arm : base.SelStoreSettingsParent;
    }
}
