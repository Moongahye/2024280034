using System;
using System.Collections.Generic;
using System.Text;
using ExistingGalleryFix;
using TMPro;
using UnityEngine;

namespace DarkGalleryUpgrade
{
    [DefaultExecutionOrder(200)]
    public sealed class GalleryVisitHUD : MonoBehaviour
    {
        [Tooltip("전시실 안에서 본 액자 수 / 상호작용 가능한 액자 수를 표시합니다.")]
        public bool showVisitUI = true;
        [HideInInspector] public bool onlyExhibitedArtworks = true;
        public GalleryVisitCatalog catalog;
        public TMP_Text counter, context, pauseLabel;
        public GameObject listPanel, reticle, summaryPanel;
        // Retain serialized references for existing scenes and the editor builder.
        [HideInInspector] public TMP_Text[] rowNames, rowStates, cellLabels;
        [HideInInspector] public UnityEngine.UI.Image[] cellFills;
        [HideInInspector] public UnityEngine.UI.Button closeButton;
        public bool ExhibitionVisible { get; private set; }
        public bool ListOpen => false;
        public event Action CloseRequested;
        private VisitLedger ledger;
        private string storageKey;
        private readonly Dictionary<GalleryTarget, string> frameIds = new Dictionary<GalleryTarget, string>();

        private void Awake()
        {
            if (summaryPanel == null)
            {
                var panel = transform.Find("Visit summary");
                if (panel != null) summaryPanel = panel.gameObject;
            }
            ConfigureNumberOnly();
            SetExhibitionVisible(false);
            SetList(false);
            SetContext(null, true);
            SetPaused(false);
        }
        private void Start()
        {
            BuildLedger();
            Refresh();
        }
        private void BuildLedger()
        {
            frameIds.Clear();
            int interactionMask = 0;
            bool hasVisitor = false;
            var roots = gameObject.scene.GetRootGameObjects();
            foreach (var root in roots)
                foreach (var visitor in root.GetComponentsInChildren<DarkGalleryVisitor>(false))
                    if (visitor.isActiveAndEnabled && visitor.bridge != null)
                    { interactionMask |= visitor.bridge.interactMask.value; hasVisitor = true; }
            if (!hasVisitor)
                foreach (var root in roots)
                    foreach (var visitor in root.GetComponentsInChildren<GalleryInteractionController>(false))
                        if (visitor.isActiveAndEnabled)
                        { interactionMask |= visitor.interactMask.value; hasVisitor = true; }

            var unique = new HashSet<string>(StringComparer.Ordinal);
            if (hasVisitor)
                foreach (var root in roots)
                    foreach (var target in root.GetComponentsInChildren<GalleryTarget>(false))
                    {
                        if (!IsDisplayedFrame(target, interactionMask)) continue;
                        var record = target.GetComponent<GalleryArtworkRecord>();
                        string id = record != null ? record.stableId : null;
                        if (string.IsNullOrWhiteSpace(id) || id.Contains("|")) id = FrameKey(target);
                        if (!unique.Add(id)) { id += ":" + FrameKey(target); unique.Add(id); }
                        frameIds.Add(target, id);
                    }
            storageKey = catalog != null && !string.IsNullOrEmpty(catalog.storageKey)
                ? catalog.storageKey : "gallery.visits:" + gameObject.scene.path;
            ledger = new VisitLedger(unique, PlayerPrefs.GetString(storageKey, ""));
        }
        private static bool IsDisplayedFrame(GalleryTarget target, int interactionMask)
        {
            if (target == null || !target.isActiveAndEnabled || target.kind != GalleryTargetKind.Artwork
                || target.GetComponent<GalleryExhibitControl>() != null) return false;
            bool image = false, surface = false, interaction = false;
            if (target.images != null)
                foreach (var texture in target.images) if (texture != null) { image = true; break; }
            if (!image) return false;
            foreach (var renderer in target.GetComponentsInChildren<Renderer>(false))
                if (renderer.enabled && !renderer.forceRenderingOff && renderer.bounds.size.sqrMagnitude > .000001f
                    && renderer.GetComponentInParent<GalleryTarget>() == target)
                { surface = true; break; }
            foreach (var collider in target.GetComponentsInChildren<Collider>(false))
                if (collider.enabled && collider.GetComponentInParent<GalleryTarget>() == target
                    && (interactionMask & (1 << collider.gameObject.layer)) != 0)
                { interaction = true; break; }
            return surface && interaction;
        }
        private static string FrameKey(GalleryTarget target)
        {
            var path = new Stack<Transform>();
            for (var current = target.transform; current != null; current = current.parent) path.Push(current);
            var key = new StringBuilder("frame:").Append(target.gameObject.scene.path);
            while (path.Count > 0)
            {
                var part = path.Pop();
                key.Append('/').Append(part.GetSiblingIndex()).Append(':').Append(part.name.Replace("|", "%7C"));
            }
            return key.ToString();
        }
        private void ConfigureNumberOnly()
        {
            if (listPanel != null) listPanel.SetActive(false);
            if (summaryPanel != null)
            {
                foreach (Transform child in summaryPanel.transform)
                    if (counter == null || (counter.transform != child && !counter.transform.IsChildOf(child)))
                        child.gameObject.SetActive(false);
                var background = summaryPanel.GetComponent<UnityEngine.UI.Image>();
                if (background != null) background.enabled = false;
                var rect = summaryPanel.transform as RectTransform;
                if (rect != null)
                {
                    rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
                    rect.anchoredPosition = new Vector2(-36, -30);
                    rect.sizeDelta = new Vector2(160, 44);
                }
            }
            if (counter == null) return;
            counter.gameObject.SetActive(true);
            counter.richText = false;
            counter.raycastTarget = false;
            counter.fontSize = 27;
            counter.enableAutoSizing = false;
            counter.textWrappingMode = TextWrappingModes.NoWrap;
            counter.overflowMode = TextOverflowModes.Overflow;
            counter.alignment = TextAlignmentOptions.MidlineRight;
            counter.color = new Color32(239, 235, 226, 255);
            var number = counter.rectTransform;
            number.anchorMin = Vector2.zero; number.anchorMax = Vector2.one;
            number.offsetMin = number.offsetMax = Vector2.zero;
        }
        public void SetExhibitionVisible(bool visible)
        {
            ExhibitionVisible = visible && showVisitUI && ledger != null && ledger.Total > 0;
            if (summaryPanel != null) summaryPanel.SetActive(ExhibitionVisible);
            else if (counter != null) counter.gameObject.SetActive(ExhibitionVisible);
        }
        public void SetList(bool open)
        {
            if (listPanel != null) listPanel.SetActive(false);
            if (open) CloseRequested?.Invoke();
        }
        public void SetPaused(bool paused)
        { if (pauseLabel != null) pauseLabel.gameObject.SetActive(paused); }
        public void SetContext(string message, bool showReticle)
        {
            if (context != null) { context.text = message ?? ""; context.gameObject.SetActive(!string.IsNullOrEmpty(message)); }
            if (reticle != null) reticle.SetActive(showReticle);
        }
        public bool Tracks(GalleryArtworkRecord record)
        {
            var target = record != null ? record.GetComponent<GalleryTarget>() : null;
            return target != null && frameIds.ContainsKey(target);
        }
        public bool Seen(GalleryArtworkRecord record)
        {
            var target = record != null ? record.GetComponent<GalleryTarget>() : null;
            return target != null && frameIds.TryGetValue(target, out string id) && ledger != null && ledger.IsSeen(id);
        }
        public void Record(GalleryArtworkRecord record)
        { if (record != null) Record(record.GetComponent<GalleryTarget>()); }
        public void Record(GalleryTarget target)
        {
            if (target == null || ledger == null || !frameIds.TryGetValue(target, out string id) || !ledger.MarkSeen(id)) return;
            PlayerPrefs.SetString(storageKey, ledger.Save());
            PlayerPrefs.Save();
            Refresh();
        }
        private void Refresh()
        { if (counter != null && ledger != null) counter.text = $"{ledger.Count} / {ledger.Total}"; }
    }
}
