using System;
using UnityEngine;

namespace DarkGalleryUpgrade
{
    [Serializable]
    public sealed class VisitEntry
    { public string id, title, theme; }

    public sealed class GalleryVisitCatalog : ScriptableObject
    {
        public string storageKey;
        public VisitEntry[] entries = Array.Empty<VisitEntry>();
    }
}
