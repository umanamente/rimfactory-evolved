namespace ProjectRimFactory.Skins.Layout;

// The part of a picture that is not empty.
internal static class OpaqueArea
{
    private const byte Visible = 16;

    // Null for an empty picture and for one without an empty edge.
    internal static (int Left, int Low, int Width, int Height)? Of(byte[] alpha, int width, int height)
    {
        int left = width, right = -1, low = height, high = -1;
        for (int i = 0; i < alpha.Length; i++)
        {
            if (alpha[i] < Visible) continue;
            int x = i % width, y = i / width;
            if (x < left) left = x;
            if (x > right) right = x;
            if (y < low) low = y;
            high = y;
        }
        return right < 0 || right - left + 1 == width && high - low + 1 == height ? null : (left, low, right - left + 1, high - low + 1);
    }
}
