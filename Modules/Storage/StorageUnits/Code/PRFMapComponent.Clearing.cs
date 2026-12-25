using ProjectRimFactory.Storage;

namespace ProjectRimFactory.Common;

public partial class PRFMapComponent
{
    private StorageClearings clearings;
    internal StorageClearings Clearings => clearings ??= new StorageClearings(map);

    public override void MapComponentUpdate()
    {
        base.MapComponentUpdate();
        Clearings.Update();
    }

    public override void MapComponentOnGUI()
    {
        base.MapComponentOnGUI();
        Clearings.OnGUI();
    }
}
