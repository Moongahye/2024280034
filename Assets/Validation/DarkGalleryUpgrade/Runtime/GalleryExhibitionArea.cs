using UnityEngine;

namespace DarkGalleryUpgrade
{
    // Uses the existing gallery coordinates; no physics trigger or layer changes required.
    public sealed class GalleryExhibitionArea : MonoBehaviour
    {
        public Transform coordinateSpace;
        public Vector3 minimum = new Vector3(-11.2f, -2, -19.5f);
        public Vector3 maximum = new Vector3(11.2f, 8, 6.3f);
        public bool Contains(Vector3 worldPosition)
        {
            if (!isActiveAndEnabled || coordinateSpace == null) return false;
            Vector3 p = coordinateSpace.InverseTransformPoint(worldPosition);
            return GalleryExhibitionVisibility.Contains(p.x, p.y, p.z, minimum.x, minimum.y, minimum.z, maximum.x, maximum.y, maximum.z);
        }
    }
}
