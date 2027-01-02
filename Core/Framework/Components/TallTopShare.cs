using System;

namespace ProjectRimFactory.Common;

internal static partial class TallTop
{
    // The sprite of the building behind may hang this far over the common edge.
    internal const float Seam = .3f;

    // The part of the sprite that lies behind the back edge of the building, with the seam.
    internal static float Share(float center, float height, float edge) =>
        center + height / 2 <= edge ? 0 : Math.Clamp((center + height / 2 - edge + Seam) / height, 0, 1);
}
