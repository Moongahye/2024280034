namespace DarkGalleryUpgrade
{
    // Kept independent of Unity objects so entrance boundaries can be regression-tested.
    public static class GalleryExhibitionVisibility
    {
        public static bool Contains(float x, float y, float z, float minX, float minY, float minZ, float maxX, float maxY, float maxZ)
            => x >= minX && x <= maxX && y >= minY && y <= maxY && z >= minZ && z <= maxZ;
        public static bool Show(bool sameScene, bool hasArea, bool insideArea)
            => sameScene && hasArea && insideArea;
    }
}
