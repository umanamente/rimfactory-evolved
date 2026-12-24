namespace ProjectRimFactory.Storage;

// Offline reference for RFE_PortMist.vert.glsl.
internal sealed partial class PortCooling
{
    internal static int RestingMistFrame(int ticks, int x, int z) =>
        (int)(((uint)ticks / 3 + (uint)x * 37 + (uint)z * 61) % Frames);

    internal float RestingMistOpacity(bool occupied, bool moving, bool intake, int age)
    {
        if (!Mist || RestingMist <= 0) return 0;
        // The real stack has already left the cell when the intake animation starts.
        if (moving) return intake ? RestingMist * (1 - IcePattern.Smooth(age / 12f)) : 0;
        if (!occupied) return 0;
        return intake ? RestingMist : RestingMist * IcePattern.Smooth((age - PortMotion.Duration) / 36f);
    }

    // One burst per actual transfer. Each wisp starts a few ticks later.
    internal float MistOpacity(int age, bool intake, int index, float seed, out float t)
    {
        t = (age - 5 - index * 5 - 3 * seed - (intake ? 5 : 0)) / 36f;
        return !Mist || t <= 0 || t >= 1 ? 0 :
            MistAmount * .01f * IcePattern.Smooth(t * 4.6f) * IcePattern.Smooth((1 - t) * 1.93f);
    }
}
