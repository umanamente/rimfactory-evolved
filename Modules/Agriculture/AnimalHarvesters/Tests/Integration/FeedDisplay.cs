using System.Reflection;
using ProjectRimFactory.AnimalStation;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private void FeedDisplay()
    {
        var station = (Building_CompHarvester)Place("PRF_Milker", At(15, -18));
        var fullness = typeof(Building_CompHarvester).Assembly.GetType("ProjectRimFactory.AnimalStation.FeedRack", true)
            .GetMethod("Fullness", BindingFlags.Static | BindingFlags.NonPublic)
            .CreateDelegate<Func<Building_CompHarvester, float>>();
        var clock = Find.TickManager;
        try
        {
            clock.CurTimeSpeed = TimeSpeed.Normal;
            Check(fullness(station) == 0, "New station has no visible feed");
            var food = Place("Hay", station.Position);
            food.stackCount = food.def.stackLimit;
            var fullCell = 1f / station.OccupiedRect().Area;
            Check(fullness(station) == fullCell && fullness(station) == fullCell,
                "Receiving feed refreshes the rack within the tick");
            food.stackCount = 1;
            Advance(1);
            float portion = fullness(station);
            Check(portion > 0 && portion < fullCell, "Partial consumption refreshes on the next tick");
            clock.Pause();
            food.stackCount = food.def.stackLimit;
            Check(fullness(station) == fullCell, "Paused edits immediately refresh the rack");
            clock.CurTimeSpeed = TimeSpeed.Normal;
            Check(fullness(station) == fullCell, "Resuming preserves the current portion");
            food.DeSpawn();
            Check(fullness(station) == 0, "Removing feed clears the rack within the tick");
        }
        finally
        {
            clock.Pause();
        }
    }
}
