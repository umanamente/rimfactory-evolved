using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Storage;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class CompProperties_StorageCooler : CompProperties_TempControl
{
    public CompProperties_StorageCooler()
    {
        compClass = typeof(CompStorageCooler);
        defaultTargetTemperature = -10f;
    }
}

// Cools the items of a storage unit or a port. A supported fridge mod replaces this component with its own.
public sealed class CompStorageCooler : CompTempControl
{
    private const float Unset = -99999f;
    private float temperature = Unset;

    internal float Temperature => temperature;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        if (temperature == Unset) temperature = parent.AmbientTemperature;
    }

    // Own names, because a fridge mod may have saved a target temperature for the same building.
    public override void PostExposeData()
    {
        Scribe_Values.Look(ref targetTemperature, "coolerTarget", Unset);
        Scribe_Values.Look(ref temperature, "coolerTemperature", Unset);
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (!parent.Spawned) return;
        temperature = StorageCooling.Step(temperature, TargetTemperature, parent.AmbientTemperature,
            PowerTrader?.PowerOn ?? true);
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (var gizmo in base.CompGetGizmosExtra())
        {
            // The game resets heaters and coolers to room temperature, which would spoil the food.
            if (gizmo is Command_Action reset && reset.hotKey == KeyBindingDefOf.Misc1)
            {
                reset.defaultDesc = $"{"TargetTemperature".Translate()}: {Props.defaultTargetTemperature.ToStringTemperature("F0")}";
                reset.action = () => InterfaceChangeTargetTemperature(Props.defaultTargetTemperature - TargetTemperature);
            }
            yield return gizmo;
        }
    }

    public override string CompInspectStringExtra() =>
        $"{"Temperature".Translate()}: {temperature.ToStringTemperature("F0")}\n" +
        $"{"TargetTemperature".Translate()}: {TargetTemperature.ToStringTemperature("F0")}";
}
