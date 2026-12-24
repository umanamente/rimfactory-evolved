using UnityEngine;
using Verse;

namespace ProjectRimFactory.Drones;

public class DroneArea : Area
{
    // Older saves store a separate name even though stations always display DroneZone.
    private const string ZoneLabel = "DroneZone";
    private string savedLabel;
    private Color tint;
    private bool mutable;

    public DroneArea() { } // Scribe

    public DroneArea(AreaManager areaManager, string label = null) : base(areaManager)
    {
        savedLabel = label.NullOrEmpty() ? ZoneLabel : label;
        // Keep the three draws in RGB order to preserve the simulation's random stream.
        tint = new Color(Channel(), Channel(), Channel());
    }

    private static float Channel() => Mathf.Lerp(Rand.Value, .5f, .5f);

    public override string Label => ZoneLabel;
    public override Color Color => tint;
    public override int ListPriority => 3000;
    public override bool Mutable => mutable;

    public void SetMutable(bool val) => mutable = val;

    public override string GetUniqueLoadID() => $"Area_{ID}_DroneArea";

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref savedLabel, "label");
        Scribe_Values.Look(ref tint, "color");
    }
}
