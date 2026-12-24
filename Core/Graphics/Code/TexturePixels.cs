using System;
using System.Runtime.InteropServices;
using UnityEngine;
using LoadedTextureFormat = Waylith.Rendering.LoadedTextureFormat;

namespace ProjectRimFactory.Common;

internal static class TexturePixels
{
    // Consume the engine's RGBA level synchronously. Never retain or modify the shared data.
    internal static ReadOnlySpan<byte> Read(Texture2D texture, int mip, out bool topDown)
    {
        topDown = false;
        try
        {
            var data = texture.CoreTexture?.EnsureCpuData();
            if (data == null || (uint)mip >= data.Levels.Length || data.Levels[mip] == null)
                return default;
            var bytes = data.Format == LoadedTextureFormat.Rgba32 ? data.Levels[mip] :
                mip == 0 && data.Format == LoadedTextureFormat.Bc7 ? data.GetRgba32OrNull() : null;
            if (bytes != null)
            {
                int length = checked(4 * Math.Max(1, texture.width >> mip) * Math.Max(1, texture.height >> mip));
                if (bytes.Length < length) return default;
                topDown = true;
                return bytes.AsSpan(0, length);
            }
            // Let the game decode packed and compressed formats in its usual bottom-up order.
            return MemoryMarshal.AsBytes(texture.GetPixels32(mip).AsSpan());
        }
        catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException or ArgumentException)
        {
            return default;
        }
    }
}
