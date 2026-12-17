using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DarkGalleryUpgrade.Editor
{
    internal static class GalleryHUDBuilder
    {
        private static readonly Color Paper = new Color32(231, 226, 214, 255);
        private static readonly Color Muted = new Color32(167, 174, 180, 255);
        private static readonly Color Gold = new Color32(190, 163, 112, 255);
        internal static GalleryVisitHUD Build(Transform parent, GalleryVisitCatalog catalog, TMP_FontAsset font)
        {
            var root = new GameObject("Visitor HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(parent, false);
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 450;
            var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            var hud = root.AddComponent<GalleryVisitHUD>(); hud.catalog = catalog;
            var summary = Panel("Visit summary", root.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -32), new Vector2(400, 110), new Color32(17, 21, 26, 230), false);
            Panel("Rule", summary, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(0, 0), new Vector2(2, 110), Gold, false);
            hud.counter = Label("Count", summary, font, "관람  00 / 00", 27, Paper, new Vector2(20, -14), new Vector2(235, 34));
            Label("List shortcut", summary, font, "Tab  관람 목록", 17, Muted, new Vector2(260, -22), new Vector2(122, 25));
            int n = catalog.entries.Length;
            hud.cellFills = new Image[n]; hud.cellLabels = new TMP_Text[n]; hud.rowNames = new TMP_Text[n]; hud.rowStates = new TMP_Text[n];
            float gap = 5, width = Mathf.Min(35, (360 - Mathf.Max(0, n - 1) * gap) / Mathf.Max(1, n));
            for (int i = 0; i < n; i++)
            {
                var cell = Panel("Artwork " + (i + 1), summary, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(20 + i * (width + gap), -63), new Vector2(width, 28), new Color32(56, 61, 67, 255), false);
                hud.cellFills[i] = cell.GetComponent<Image>();
                hud.cellLabels[i] = Label("Number", cell, font, (i + 1).ToString("00"), 15, Paper, Vector2.zero, new Vector2(width, 28));
                hud.cellLabels[i].alignment = TextAlignmentOptions.Center;
            }
            var list = Panel("Visit checklist", root.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -156), new Vector2(500, 150 + n * 48), new Color32(17, 21, 26, 250), true);
            hud.listPanel = list.gameObject;
            Label("Heading", list, font, "관람 기록", 28, Paper, new Vector2(24, -19), new Vector2(355, 42));
            Label("Legend", list, font, "작품을 열면 기록됩니다 · 금색은 관람 완료", 17, Muted, new Vector2(24, -68), new Vector2(452, 30));
            for (int i = 0; i < n; i++)
            {
                float y = -112 - i * 48;
                Panel("Divider " + i, list, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, y - 41), new Vector2(452, 1), new Color32(46, 51, 57, 255), false);
                hud.rowNames[i] = Label("Title " + i, list, font, catalog.entries[i].title, 19, Paper, new Vector2(24, y), new Vector2(335, 36));
                hud.rowStates[i] = Label("State " + i, list, font, "미관람", 17, Muted, new Vector2(365, y), new Vector2(110, 36));
                hud.rowStates[i].alignment = TextAlignmentOptions.MidlineRight;
            }
            var button = Panel("Close list", list, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-16, -16), new Vector2(88, 40), new Color32(43, 49, 57, 255), true);
            hud.closeButton = button.gameObject.AddComponent<Button>(); hud.closeButton.targetGraphic = button.GetComponent<Image>();
            var colors = hud.closeButton.colors; colors.highlightedColor = new Color(.8f, .82f, .84f); colors.pressedColor = Gold; hud.closeButton.colors = colors;
            var close = Label("Close text", button, font, "닫기", 18, Paper, Vector2.zero, new Vector2(88, 40)); close.alignment = TextAlignmentOptions.Center;
            var reticle = Panel("Quiet reticle", root.transform, Vector2.one * .5f, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, new Vector2(3, 3), new Color32(220, 218, 210, 190), false);
            hud.reticle = reticle.gameObject;
            var promptRect = Rect("Context only", root.transform, Vector2.one * .5f, Vector2.one * .5f, new Vector2(.5f, 1), new Vector2(0, -32), new Vector2(640, 40));
            var prompt = promptRect.gameObject.AddComponent<TextMeshProUGUI>(); prompt.font = font; prompt.fontSize = 20; prompt.color = Paper; prompt.alignment = TextAlignmentOptions.Center;
            prompt.raycastTarget = false; prompt.outlineWidth = .14f; prompt.outlineColor = new Color32(6, 8, 10, 240); hud.context = prompt;
            var paused = Rect("Pause state", root.transform, Vector2.one * .5f, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, new Vector2(600, 64));
            var pauseText = paused.gameObject.AddComponent<TextMeshProUGUI>(); pauseText.font = font; pauseText.fontSize = 24; pauseText.color = Paper;
            pauseText.alignment = TextAlignmentOptions.Center; pauseText.raycastTarget = false; pauseText.text = "일시 정지 · 클릭 또는 Esc로 계속"; hud.pauseLabel = pauseText;
            list.gameObject.SetActive(false); promptRect.gameObject.SetActive(false); paused.gameObject.SetActive(false);
            return hud;
        }
        private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform)); var r = (RectTransform)go.transform; r.SetParent(parent, false);
            r.anchorMin = min; r.anchorMax = max; r.pivot = pivot; r.sizeDelta = size; r.anchoredPosition = position; return r;
        }
        private static RectTransform Panel(string name, Transform p, Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size, Color color, bool raycast)
        { var r = Rect(name, p, min, max, pivot, pos, size); var image = r.gameObject.AddComponent<Image>(); image.color = color; image.raycastTarget = raycast; return r; }
        private static TMP_Text Label(string name, Transform p, TMP_FontAsset font, string text, int size, Color color, Vector2 pos, Vector2 bounds)
        {
            var r = Rect(name, p, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), pos, bounds);
            var t = r.gameObject.AddComponent<TextMeshProUGUI>(); t.font = font; t.text = text; t.fontSize = size; t.color = color;
            t.alignment = TextAlignmentOptions.MidlineLeft; t.textWrappingMode = TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Ellipsis; t.raycastTarget = false; return t;
        }
    }
}
