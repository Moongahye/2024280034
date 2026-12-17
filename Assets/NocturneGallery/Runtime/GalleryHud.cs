using UnityEngine;
using UnityEngine.UI;

namespace NocturneGallery
{
    public sealed class GalleryHud : MonoBehaviour
    {
        private Text room;
        private Text hint;
        private GameObject viewer;
        private RawImage preview;
        private AspectRatioFitter fit;
        private Text artworkTitle;
        private Text artworkDetails;
        private Font font;

        private void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvasObject = new GameObject("Gallery interface", typeof(Canvas), typeof(CanvasScaler));
            canvasObject.transform.SetParent(transform, false);
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObject.GetComponent<Canvas>().sortingOrder = 30;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            var root = canvasObject.GetComponent<RectTransform>();
            room = Label(root, "NOCTURNE  /  THE VESTIBULE", 25, TextAnchor.UpperLeft,
                new Vector2(36, -30), new Vector2(760, 60), new Vector2(0, 1));
            room.color = GalleryPalette.BrassBright;
            hint = Label(root, "Click to explore", 22, TextAnchor.MiddleCenter,
                new Vector2(0, 35), new Vector2(1500, 70), new Vector2(.5f, 0));
            Label(root, "+", 18, TextAnchor.MiddleCenter, Vector2.zero,
                new Vector2(24, 24), new Vector2(.5f, .5f));
            viewer = new GameObject("Artwork viewer", typeof(RectTransform), typeof(Image));
            viewer.transform.SetParent(root, false);
            Stretch(viewer.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            viewer.GetComponent<Image>().color = new Color(.025f, .02f, .04f, .98f);
            var mount = new GameObject("Image area", typeof(RectTransform));
            mount.transform.SetParent(viewer.transform, false);
            Stretch(mount.GetComponent<RectTransform>(), new Vector2(.04f, .14f), new Vector2(.96f, .91f), Vector2.zero, Vector2.zero);
            var picture = new GameObject("Original artwork", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            picture.transform.SetParent(mount.transform, false);
            preview = picture.GetComponent<RawImage>();
            fit = picture.GetComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            artworkTitle = Label(viewer.transform, "", 29, TextAnchor.UpperLeft,
                new Vector2(45, -26), new Vector2(1400, 65), new Vector2(0, 1));
            artworkTitle.color = GalleryPalette.BrassBright;
            artworkDetails = Label(viewer.transform, "", 23, TextAnchor.LowerLeft,
                new Vector2(45, 35), new Vector2(1360, 95), new Vector2(0, 0));
            Label(viewer.transform, "E / ESC  -  CLOSE", 21, TextAnchor.LowerRight,
                new Vector2(-45, 35), new Vector2(450, 65), new Vector2(1, 0));
            viewer.SetActive(false);
        }

        public void SetNavigation(bool entry, bool captured, GalleryArtwork target)
        {
            if (room == null) return;
            room.text = entry ? "NOCTURNE  /  01  THE VESTIBULE" : "NOCTURNE  /  02  THE GALLERY";
            if (!captured) hint.text = "CLICK TO EXPLORE    /    WASD - WALK    /    MOUSE - LOOK";
            else if (target != null && target.artwork != null) hint.text = "E  -  VIEW  " + target.title.ToUpperInvariant();
            else hint.text = "WASD - WALK    /    E - VIEW ARTWORK    /    R - ENTRANCE    /    ESC - RELEASE MOUSE";
        }

        public void ShowArtwork(GalleryArtwork artwork)
        {
            if (viewer == null) return;
            preview.texture = artwork.artwork;
            fit.aspectRatio = (float)artwork.artwork.width / Mathf.Max(1, artwork.artwork.height);
            artworkTitle.text = artwork.catalogueNumber + "  /  " + artwork.title;
            artworkDetails.text = artwork.description;
            viewer.SetActive(true);
        }
        public void HideArtwork() { if (viewer != null) viewer.SetActive(false); }

        private Text Label(Transform parent, string value, int size, TextAnchor alignment,
            Vector2 position, Vector2 dimensions, Vector2 anchor)
        {
            var obj = new GameObject("Label", typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = dimensions;
            var label = obj.GetComponent<Text>();
            label.font = font; label.fontSize = size; label.alignment = alignment;
            label.color = GalleryPalette.Paper; label.text = value;
            label.raycastTarget = false;
            return label;
        }
        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max, Vector2 low, Vector2 high)
        {
            rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = low; rect.offsetMax = high;
        }
    }
}
