using UnityEngine;
using Verse;
using static ProjectRimFactory.AnimalStation.SlaughterVisuals;

namespace ProjectRimFactory.AnimalStation;

[StaticConstructorOnStartup]
internal static class ArmoredHatch
{
    private static readonly Material Spots = Panels("BoltSpots");
    private static readonly Material Blast = Panels("BoltBlast");
    private static readonly Material Gas = Panels("BoltGas");
    // The locks and window are absent during pickup. The jaws can use the
    // texture slot otherwise occupied by the bars.
    internal static readonly Material Pickup = Panels("BoltSpots", "SlaughterGrip");
    private static readonly Mesh Doors = Parts.Build("Hatch doors", 2, 0, -1, 1);
    private static readonly Mesh Locked = Parts.Build("Locked hatch", 2, 0, -1, 1, -3, -4, 3, 4);
    private static readonly Mesh Window = Parts.Build("Hatch with window", 2, 0, -1, 1, -3, -4, 3, 4, 5);

    private static Material Panels(string sheet, string part = "BoltBar")
    {
        var material = new Material(DefDatabase<ShaderTypeDef>.GetNamed("RFE_StationParts").Shader)
        {
            mainTexture = ContentFinder<Texture2D>.Get("Farm/" + part)
        };
        material.SetTexture("_Doorway", ContentFinder<Texture2D>.Get("Farm/BoltOpen"));
        material.SetTexture("_LeftDoor", ContentFinder<Texture2D>.Get("Farm/BoltLeft"));
        material.SetTexture("_RightDoor", ContentFinder<Texture2D>.Get("Farm/BoltRight"));
        material.SetTexture("_Window", ContentFinder<Texture2D>.Get("Farm/" + sheet));
        return material;
    }

    internal static void Draw(Vector3 center, Pawn pawn, Vector4 clock, SlaughterEffect effects)
    {
        bool blast = (effects & SlaughterEffect.Blast) != 0;
        bool gas = (effects & SlaughterEffect.Gas) != 0;
        bool window = blast || gas || pawn.RaceProps.BloodDef != null;
        clock.w = blast ? 1 : gas ? 2 : 0;
        var mesh = clock.y <= 0 ? Doors : window ? Window : Locked;
        Parts.Draw(blast ? Blast : gas ? Gas : Spots, mesh, center, clock);
    }
}
