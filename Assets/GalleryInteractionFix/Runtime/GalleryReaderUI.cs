using UnityEngine;
using PortfolioGalleryAudio;
using UnityEngine.UI;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace ExistingGalleryFix
{
    [DefaultExecutionOrder(-20)]
    public sealed class GalleryReaderUI : MonoBehaviour
    {
        public Font koreanFont;
        public GalleryInteractionController visitor;
        public bool IsOpen { get { return modal != null && modal.activeSelf; } }
        private GameObject modal;
        private Text prompt, titleLabel, bodyLabel, pageLabel;
        private RawImage picture;
        private RectTransform imageArea, bodyArea;
        private AspectRatioFitter aspect;
        private Button previousButton, nextButton;
        private string currentTitle, description;
        private string[] pages;
        private Texture[] images;
        private Rect[] uvs;
        private int page, count;
        private readonly Color ivory = new Color(.95f, .91f, .82f);
        private readonly Color gold = new Color(.84f, .69f, .43f);

        private void Awake()
        {
            if (koreanFont == null) koreanFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvas = new GameObject("Gallery UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<Canvas>().sortingOrder = 600;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            var root = canvas.GetComponent<RectTransform>();
            var banner = Panel("Interaction hint", root, new Color(.06f, .045f, .075f, .88f));
            Place(banner, new Vector2(.18f, .035f), new Vector2(.82f, .10f));
            prompt = Label(banner, "", 25, TextAnchor.MiddleCenter, ivory);
            Label(root, "·", 34, TextAnchor.MiddleCenter, ivory);
            modal = Panel("Artwork and reading panel", root, new Color(.035f, .027f, .048f, .99f)).gameObject;
            Place(modal.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
            var header = Panel("Header", modal.transform, new Color(.12f, .085f, .14f, 1));
            Place(header, new Vector2(0, .89f), Vector2.one);
            titleLabel = Label(header, "", 35, TextAnchor.MiddleLeft, gold);
            titleLabel.rectTransform.offsetMin = new Vector2(48, 0);
            titleLabel.rectTransform.offsetMax = new Vector2(-270, 0);
            var close = MakeButton(modal.transform, "닫기  E / Esc", () => { if (visitor != null) visitor.CloseReader(); });
            Place(close.GetComponent<RectTransform>(), new Vector2(.84f, .915f), new Vector2(.975f, .97f));
            imageArea = Panel("Image area", modal.transform, new Color(.015f, .013f, .024f, 1));
            Place(imageArea, new Vector2(.035f, .15f), new Vector2(.72f, .86f));
            imageArea.gameObject.AddComponent<RectMask2D>();
            var artwork = new GameObject("Original image", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            artwork.transform.SetParent(imageArea, false);
            picture = artwork.GetComponent<RawImage>(); picture.raycastTarget = false;
            aspect = artwork.GetComponent<AspectRatioFitter>(); aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            bodyArea = new GameObject("Text area", typeof(RectTransform)).GetComponent<RectTransform>();
            bodyArea.SetParent(modal.transform, false);
            bodyLabel = Label(bodyArea, "", 29, TextAnchor.UpperLeft, ivory);
            bodyLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyLabel.verticalOverflow = VerticalWrapMode.Truncate;
            bodyLabel.lineSpacing = 1.35f;
            previousButton = MakeButton(modal.transform, "← 이전", () => ChangePage(-1));
            nextButton = MakeButton(modal.transform, "다음 →", () => ChangePage(1));
            Place(previousButton.GetComponent<RectTransform>(), new Vector2(.32f, .045f), new Vector2(.43f, .105f));
            Place(nextButton.GetComponent<RectTransform>(), new Vector2(.57f, .045f), new Vector2(.68f, .105f));
            var pageArea = new GameObject("Page count", typeof(RectTransform)).GetComponent<RectTransform>();
            pageArea.SetParent(modal.transform, false);
            Place(pageArea, new Vector2(.43f, .045f), new Vector2(.57f, .105f));
            pageLabel = Label(pageArea, "", 23, TextAnchor.MiddleCenter, gold);
            modal.SetActive(false);
            EnsureEventSystem();
        }

        public void SetPrompt(string text, bool actionable)
        {
            if (prompt == null) return;
            prompt.text = text; prompt.color = actionable ? gold : ivory;
        }
        public void Show(string title, string body, string[] textPages, Texture[] textures, Rect[] imageUVs, GameObject oldPanel)
        {
            if (modal == null) return;
            if (oldPanel != null) oldPanel.SetActive(false);
            currentTitle = title; description = body; pages = textPages; images = textures; uvs = imageUVs;
            page = 0; count = Mathf.Max(1, pages == null ? 0 : pages.Length, images == null ? 0 : images.Length);
            modal.SetActive(true); RefreshPage(); GalleryAudioService.PlayOpen();
        }
        public void Hide() { if (IsOpen) { modal.SetActive(false); GalleryAudioService.PlayClose(); } }
        public void ChangePage(int offset)
        {
            if (!IsOpen) return;
            int next = Mathf.Clamp(page + offset, 0, count - 1);
            if (next == page) return;
            page = next; RefreshPage(); GalleryAudioService.PlayPage();
        }
        private void RefreshPage()
        {
            titleLabel.text = currentTitle;
            string text = pages != null && page < pages.Length ? pages[page] : description;
            bodyLabel.text = string.IsNullOrWhiteSpace(text) ? "원화 포트폴리오\n\nE 또는 Esc를 눌러 관람으로 돌아갑니다." : text;
            Texture texture = images != null && page < images.Length ? images[page] : null;
            imageArea.gameObject.SetActive(texture != null);
            if (texture != null)
            {
                picture.texture = texture;
                Rect uv = uvs != null && page < uvs.Length && Mathf.Abs(uvs[page].width * uvs[page].height) > .0001f ? uvs[page] : new Rect(0, 0, 1, 1);
                picture.uvRect = uv;
                aspect.aspectRatio = Mathf.Abs(texture.width * uv.width / (texture.height * uv.height));
                Place(bodyArea, new Vector2(.755f, .16f), new Vector2(.96f, .83f));
                bodyLabel.fontSize = 26;
            }
            else
            {
                picture.texture = null;
                Place(bodyArea, new Vector2(.14f, .18f), new Vector2(.86f, .82f));
                bodyLabel.fontSize = 31;
            }
            pageLabel.text = (page + 1) + " / " + count;
            previousButton.gameObject.SetActive(count > 1); nextButton.gameObject.SetActive(count > 1);
            previousButton.interactable = page > 0; nextButton.interactable = page < count - 1;
        }
        private void EnsureEventSystem()
        {
            var system = Object.FindFirstObjectByType<EventSystem>();
            if (system == null)
            {
                var go = new GameObject("Gallery EventSystem", typeof(EventSystem));
                go.transform.SetParent(transform, false); system = go.GetComponent<EventSystem>();
            }
#if ENABLE_INPUT_SYSTEM
            var module = system.GetComponent<InputSystemUIInputModule>();
            if (module == null)
            {
                foreach (var legacy in system.GetComponents<StandaloneInputModule>()) legacy.enabled = false;
                module = system.gameObject.AddComponent<InputSystemUIInputModule>();
                module.AssignDefaultActions();
            }
            module.enabled = true;
#else
            if (system.GetComponent<BaseInputModule>() == null) system.gameObject.AddComponent<StandaloneInputModule>();
#endif
        }
        private RectTransform Panel(string name, Transform parent, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image)); obj.transform.SetParent(parent, false);
            obj.GetComponent<Image>().color = color;
            return obj.GetComponent<RectTransform>();
        }
        private Text Label(Transform parent, string value, int size, TextAnchor anchor, Color color)
        {
            var obj = new GameObject("Text", typeof(RectTransform), typeof(Text)); obj.transform.SetParent(parent, false);
            var text = obj.GetComponent<Text>(); text.font = koreanFont; text.fontSize = size;
            text.alignment = anchor; text.text = value; text.color = color; text.raycastTarget = false;
            Place(text.rectTransform, Vector2.zero, Vector2.one);
            return text;
        }
        private Button MakeButton(Transform parent, string text, UnityEngine.Events.UnityAction action)
        {
            var rect = Panel(text, parent, new Color(.24f, .17f, .23f, 1));
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = rect.GetComponent<Image>();
            button.onClick.AddListener(action); button.navigation = new Navigation { mode = Navigation.Mode.None };
            Label(rect, text, 24, TextAnchor.MiddleCenter, ivory);
            return button;
        }
        private static void Place(RectTransform rect, Vector2 min, Vector2 max)
        { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; }
    }
}
