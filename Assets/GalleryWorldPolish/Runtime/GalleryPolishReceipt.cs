using UnityEngine;

namespace GalleryWorldPolish
{
    [DisallowMultipleComponent]
    public sealed class GalleryPolishReceipt : MonoBehaviour
    {
        public string version = "1.0";
        public string sourceScene;
        public string backupScene;
        public string generatedAssetFolder;
        [TextArea(3, 10)] public string changes;
    }
}
