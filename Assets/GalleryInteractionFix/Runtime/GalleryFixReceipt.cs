using UnityEngine;

namespace ExistingGalleryFix
{
    public sealed class GalleryFixReceipt : MonoBehaviour
    {
        [TextArea] public string backupScene;
        public string installedVersion = "1.0";
        public int artworkTargets;
        public int doorGroups;
        public Transform guideBook;
        public Transform controlsSign;
    }
}
