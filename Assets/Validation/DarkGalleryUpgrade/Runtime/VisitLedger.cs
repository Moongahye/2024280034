using System;
using System.Collections.Generic;
using System.Linq;

namespace DarkGalleryUpgrade
{
    // Pure state: only explicit artwork opens can call MarkSeen.
    public sealed class VisitLedger
    {
        private readonly HashSet<string> known;
        private readonly HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        public int Total => known.Count;
        public int Count => seen.Count;
        public VisitLedger(IEnumerable<string> ids, string saved)
        {
            known = new HashSet<string>((ids ?? Array.Empty<string>()).Where(Valid), StringComparer.Ordinal);
            foreach (string id in (saved ?? "").Split('|'))
                if (known.Contains(id)) seen.Add(id);
        }
        private static bool Valid(string id) => !string.IsNullOrWhiteSpace(id) && !id.Contains("|");
        public bool IsSeen(string id) => id != null && seen.Contains(id);
        public bool MarkSeen(string id) => id != null && known.Contains(id) && seen.Add(id);
        public string Save() => string.Join("|", seen.OrderBy(id => id, StringComparer.Ordinal));
    }
}
