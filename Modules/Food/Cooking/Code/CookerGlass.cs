namespace ProjectRimFactory.SAL3.Things.Assemblers
{
    // The artwork uses a top-left pixel origin. Map X goes east and map Z goes north.
    internal readonly struct CookerGlass
    {
        private const float ArtworkSize = 1254f;
        internal static readonly CookerGlass Steamer = new(2, 620, 654, 744, 600);
        internal static readonly CookerGlass Range = new(3, 450, 466, 700, 672);
        internal static readonly CookerGlass Oven = new(3, 625, 463, 666, 518);

        internal readonly float Tiles, CellUnitsPerPixel, CenterX, CenterZ, Width, Height, Aspect;
        private readonly float left, top, inverseHeight;

        private CookerGlass(float tiles, float x, float y, float width, float height)
        {
            Tiles = tiles;
            CellUnitsPerPixel = tiles / ArtworkSize;
            CenterX = (x - ArtworkSize / 2) * CellUnitsPerPixel;
            CenterZ = (ArtworkSize / 2 - y) * CellUnitsPerPixel;
            Width = width * CellUnitsPerPixel;
            Height = height * CellUnitsPerPixel;
            Aspect = width / height;
            left = CenterX - Width / 2;
            top = CenterZ + Height / 2;
            inverseHeight = 1f / Height;
        }

        // Both axes use glass heights, matching the shader's aspect-corrected icon anchor.
        // The output is a point outside the aperture, never a separate world sprite.
        internal (float X, float Y, float Size) Target(float cellX, float cellZ, float itemWidth)
            => ((cellX - left) * inverseHeight, (top - cellZ) * inverseHeight, itemWidth * inverseHeight);
    }
}
