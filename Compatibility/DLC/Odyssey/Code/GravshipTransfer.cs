using RimWorld;
using RimWorld.Planet;
using Verse;

namespace ProjectRimFactory;

internal static class GravshipTransfer
{
    internal static bool Landing => ModsConfig.OdysseyActive && GravshipPlacementUtility.placingGravship;
    internal static bool Departing => ModsConfig.OdysseyActive && GravshipUtility.generatingGravship;
}
