using System;
using System.Runtime.CompilerServices;
using Verse;
using Waylith.Rendering.Compute;

namespace ProjectRimFactory.Common;

// Both animations use one writable image and a small input block. Keep the
// draw-time fallback available if the graphics device isn't ready at startup.
internal sealed class AnimationKernel<T>(string file) where T : unmanaged
{
    private ComputeKernel kernel;

    internal ComputeKernel Value => kernel ??= ComputeKernelCache.Load(file, "main",
        [new ComputeBinding(0, ComputeBindingType.StorageImage)], Unsafe.SizeOf<T>());

    internal void Preload()
    {
        if (GenCommandLine.CommandLineArgPassed("headless")) return;
        try { _ = Value; }
        catch (Exception ex)
        {
            Log.Warning($"[RimFactory Evolved] Could not preload {file}. Retrying on first draw. {ex.Message}");
        }
    }
}
