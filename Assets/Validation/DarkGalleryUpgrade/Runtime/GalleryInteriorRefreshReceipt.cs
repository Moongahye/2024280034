using UnityEngine;
namespace DarkGalleryUpgrade
{
    public sealed class GalleryInteriorRefreshReceipt : MonoBehaviour
    {
        public int version = 3;
        public string backupScene;
        public string generatedAssets;
        public int restoredFrames;
        public int interactiveProps;
    }
}
