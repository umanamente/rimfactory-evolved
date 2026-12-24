using ProjectRimFactory.SAL3.Things.Assemblers;

namespace ProjectRimFactory.Common;

internal enum SignalSurface { Callout, Screen, Strip, Light, DualStrip, DualLight }

// In cells relative to DrawPos. Y points down the screen. On a pair, width
// is the distance between the input and output lights, not the bezel width.
internal readonly record struct SignalPanel(SignalSurface Surface, float X, float Y, float Width, float Height)
{
    internal static SignalPanel For(string defName, int rotation) => defName switch
    {
        "PRF_TypeOneAssembler_I" => new(SignalSurface.Screen, 0, -.52f, 1.72f, 1.24f),
        "PRF_TypeTwoAssembler_I" => new(SignalSurface.Screen, 0, -.57f, 1.81f, 1.14f),
        "PRF_TypeTwoAssembler_II" => new(SignalSurface.Screen, 0, -.62f, 1.90f, 1.09f),
        "PRF_TypeTwoAssembler_III" => new(SignalSurface.Screen, 0, -.56f, 1.72f, 1.18f),
        "PRF_SelfCookerI" => Glass(CookerGlass.Steamer),
        "PRF_SelfCookerII" => Glass(CookerGlass.Range),
        "PRF_SelfCookerIII" => Glass(CookerGlass.Oven),
        "PRF_PartAssembler" => new(SignalSurface.Screen, 0, .30f, 2.18f, .87f),
        "PRF_StoneWorks" => new(SignalSurface.Screen, 0, .59f, 1.39f, .46f),
        "PRF_Recycler" => new(SignalSurface.Screen, 0, .63f, 1.40f, .46f),
        "PRF_MrTsArtMachine" => new(SignalSurface.Screen, 0, .64f, 1.34f, .45f),
        "PRF_MetalRefinery" => new(SignalSurface.Screen, 0, 1.02f, 1.83f, .46f),

        "PRF_MeatGrinder" => new(SignalSurface.Strip, 0, .69f, .81f, .18f),
        "PRF_SelfPrepper" => new(SignalSurface.DualStrip, 0, .73f, 1.37f, .14f),
        "PRF_FermentingBarrel" => new(SignalSurface.DualLight, -.029f, -.035f, .143f, .145f),
        "PRF_Shearer" or "PRF_Milker" or "PRF_GenericAnimalHarvester"
            => new(SignalSurface.Strip, 0, .623f, .51f, .165f),
        "PRF_GenericAnimalHarvester_II" => new(SignalSurface.Strip, 0, .62f, .54f, .13f),
        "PRF_Slaughterhouse" => new(SignalSurface.Strip, 0, .70f, .83f, .18f),
        "PRF_Slaughterhouse_II" => new(SignalSurface.Strip, 0, .62f, .73f, .19f),

        "PRF_FurnaceI" => new(SignalSurface.Screen, .5f, 1.31f, .84f, .52f),
        "PRF_FurnaceII" => new(SignalSurface.Screen, -1.05f, .93f, .65f, .36f),
        "PRF_FurnaceIII" => new(SignalSurface.Screen, 0, .90f, .79f, .39f),
        "PRF_T1_Aquaculture" => new(SignalSurface.DualLight, .125f, 2.03f, .49f, .31f),
        "PRF_T2_Aquaculture" => new(SignalSurface.DualLight, .025f, 2.03f, .49f, .31f),
        "PRF_DeepQuarry_mkI" => new(SignalSurface.Light, -.73f, -.26f, .31f, .31f),
        "PRF_DeepQuarry_mkII" => new(SignalSurface.DualStrip, 0, -.408f, 1.07f, .225f),
        "PRF_DeepQuarry_mkIII" => new(SignalSurface.Strip, 0, 1.18f, .48f, .27f),
        "PRF_BillTypeMiner_I" => new(SignalSurface.Strip, 0, 1.20f, .54f, .19f),

        "PRF_OldTypeCultivator_I" or "PRF_OldTypeCultivator_Sun" or "PRF_OldTypeCultivator_Xl"
            => new(SignalSurface.Strip, -.273f, .288f, .31f, .137f),
        "PRF_SmartHopper" or "PRF_ItemSlide" => rotation switch
        {
            // The east and west graphics are mirrored. The south lamp sits above the base.
            1 => new(SignalSurface.Strip, -.397f, -.063f, .127f, .475f),
            2 => new(SignalSurface.Strip, 0, .25f, .475f, .127f),
            3 => new(SignalSurface.Strip, .397f, -.063f, .127f, .475f),
            _ => new(SignalSurface.Strip, 0, -.397f, .475f, .127f)
        },
        "PRF_MiniHelper" or "PRF_MiniHelperAtomic" or "PRF_MiniHelperFishing"
            => new(SignalSurface.Strip, -.25f, .136f, .39f, .158f),
        "PRF_MiniDroneColumn" => new(SignalSurface.Strip, 0, .115f, .53f, .126f),
        "PRF_IOPort_I" or "PRF_IOPort_IFridge" => new(SignalSurface.Strip, 0, .414f, .45f, .096f),
        "PRF_IOPort_II" => new(SignalSurface.DualStrip, 0, .414f, .298f, .129f),
        "PRF_IOPPusher_I" => new(SignalSurface.Strip, 0, .414f, .39f, .096f),
        _ => default
    };

    private static SignalPanel Glass(CookerGlass glass) =>
        new(SignalSurface.Screen, glass.CenterX, -glass.CenterZ, glass.Width * .94f, glass.Height * .94f);

    internal static float Brightness(SignalMode mode, long milliseconds, int thingId)
    {
        if (mode == SignalMode.Off) return 0f;
        if (mode != SignalMode.Pulse) return .8f;
        const int period = 3000;
        // Stable per-building phase, independent of game speed and frame rate.
        long phase = ((long)thingId * 7919 % period + period) % period;
        double angle = (milliseconds % period + phase) * (2 * System.Math.PI / period);
        return .55f + .25f * (float)System.Math.Cos(angle);
    }
}
