using ProjectRimFactory.Drones;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private void DroneZones()
    {
        var manager = map.areaManager;
        var ids = new HashSet<string>();
        var areas = new List<DroneArea>();
        Rand.PushState(10856);
        try
        {
            for (int i = 0; i < 12; i++)
            {
                var area = new DroneArea(manager, i == 0 ? "Custom" : null);
                manager.AllAreas.Add(area);
                areas.Add(area);
                area[At(i, 0)] = true;
                if (area.Map != map || !area[At(i, 0)] || area.TrueCount != 1 ||
                    area.Label != "DroneZone" || area.Mutable || area.ListPriority != 3000 ||
                    !area.GetUniqueLoadID().EndsWith("_DroneArea") || !ids.Add(area.GetUniqueLoadID()))
                    throw new InvalidOperationException($"Invalid station area {i}");
            }
            Check(ids.Count == 12, "Twelve independent drone areas with unique load IDs");
        }
        finally
        {
            Rand.PopState();
            foreach (var area in areas)
            {
                area.SetMutable(true);
                area.Delete();
            }
        }
    }
}
