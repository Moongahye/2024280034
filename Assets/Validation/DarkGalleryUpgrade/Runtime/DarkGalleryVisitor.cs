using System;
using ExistingGalleryFix;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DarkGalleryUpgrade
{
    // Reuses the installed reader/doors; the old controller is disabled, never destroyed.
    [DefaultExecutionOrder(150), DisallowMultipleComponent]
    public sealed class DarkGalleryVisitor : MonoBehaviour
    {
        public GalleryInteractionController bridge;
        public GalleryVisitHUD hud;
        private readonly RaycastHit[] hits = new RaycastHit[128];
        private readonly Collider[] surrounding = new Collider[32];
        private static readonly HitComparer Comparer = new HitComparer();
        private bool paused, suspended, movementBefore, inputBefore;
        private GalleryExhibitionArea exhibitionArea;
        private void Start()
        {
            bridge.enabled = false;
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                var candidate = root.GetComponentInChildren<GalleryExhibitionArea>(true);
                if (candidate != null) { exhibitionArea = candidate; break; }
            }
            bridge.reader.visitor = bridge;
            // The existing reader constructs these in Awake. Only its permanent hint is retired.
            Transform canvas = bridge.reader.transform.Find("Gallery UI");
            if (canvas != null)
            {
                Transform hint = canvas.Find("Interaction hint"); if (hint != null) hint.gameObject.SetActive(false);
                Transform oldReticle = canvas.Find("Text"); if (oldReticle != null) oldReticle.gameObject.SetActive(false);
            }
            hud.CloseRequested += CloseList;
            SetCursor(false);
        }
        private void OnDisable()
        {
            if (hud != null) { hud.CloseRequested -= CloseList; hud.SetList(false); hud.SetContext(null, false); }
            if (bridge != null && bridge.reader != null && bridge.reader.IsOpen) bridge.CloseReader();
            Restore(); SetCursor(true);
        }
        private void OnApplicationFocus(bool focus)
        { if (!focus && isActiveAndEnabled && bridge != null && !bridge.reader.IsOpen) Pause(); }
        private void Update()
        {
            if (bridge == null || bridge.reader == null || bridge.viewCamera == null || hud == null) return;
            bool showVisits = GalleryExhibitionVisibility.Show(
                exhibitionArea != null && exhibitionArea.gameObject.scene == gameObject.scene,
                exhibitionArea != null, exhibitionArea != null && exhibitionArea.Contains(transform.position));
            hud.SetExhibitionVisible(showVisits);
            if (bridge.reader.IsOpen)
            {
                hud.SetContext(null, false);
                if (Key("escape") || Key("e")) { bridge.CloseReader(); return; }
                if (Key("right")) bridge.reader.ChangePage(1);
                if (Key("left")) bridge.reader.ChangePage(-1);
                return;
            }
            if (Key("f1"))
            {
                Resume(); bridge.ShowMessage("관람 안내", GalleryOutsideArrival.ControlsText); return;
            }
            if (Key("escape")) { if (paused) Resume(); else Pause(); return; }
            if (paused) { hud.SetContext(null, false); if (Click()) Resume(); return; }
            GalleryTarget target = FindTarget();
            GalleryArtworkRecord record = target != null ? target.GetComponent<GalleryArtworkRecord>() : null;
            GalleryExhibitControl control = target != null ? target.GetComponent<GalleryExhibitControl>() : null;
            string hint = target == null ? null : control != null ? control.Prompt : target.kind == GalleryTargetKind.Artwork
                ? "E  " + (record != null && !string.IsNullOrWhiteSpace(record.displayTitle) ? record.displayTitle : target.title)
                : target.Prompt;
            hud.SetContext(hint, true);
            if (Key("e") && target != null)
            {
                if (control != null) { control.Toggle(); return; }
                target.Use(bridge);
                if (target.kind == GalleryTargetKind.Artwork && bridge.reader.IsOpen && HasImage(target)) hud.Record(target);
            }
        }
        private static bool HasImage(GalleryTarget target)
        { if (target.images == null) return false; foreach (var image in target.images) if (image != null) return true; return false; }
        private void Pause() { paused = true; Suspend(); SetCursor(true); if (hud != null) hud.SetPaused(true); }
        private void Resume() { paused = false; Restore(); SetCursor(false); if (hud != null) hud.SetPaused(false); }
        public void CloseList() { hud.SetList(false); Resume(); }
        private static void SetCursor(bool free) { Cursor.visible = free; Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked; }
        private void Suspend()
        {
            if (suspended) return;
            movementBefore = bridge.movement != null && bridge.movement.enabled;
            inputBefore = bridge.playerInput != null && bridge.playerInput.enabled;
            if (bridge.movement != null) bridge.movement.enabled = false;
            if (bridge.playerInput != null) bridge.playerInput.enabled = false;
            suspended = true;
        }
        private void Restore()
        {
            if (!suspended || bridge == null) return;
            if (bridge.movement != null) bridge.movement.enabled = movementBefore;
            if (bridge.playerInput != null) bridge.playerInput.enabled = inputBefore;
            suspended = false;
        }
        private GalleryTarget FindTarget()
        {
            var ray = bridge.viewCamera.ViewportPointToRay(new Vector3(.5f, .5f, 0));
            int count = Physics.RaycastNonAlloc(ray, hits, bridge.reach, bridge.interactMask, QueryTriggerInteraction.Collide);
            if (count == hits.Length) return null;
            Array.Sort(hits, 0, count, Comparer); float limit = bridge.reach; GalleryTarget nearest = null;
            for (int i = 0; i < count; i++)
            {
                var c = hits[i].collider; if (c == null || c.transform.IsChildOf(transform)) continue;
                var t = c.GetComponentInParent<GalleryTarget>();
                if (t != null && t.enabled && t.gameObject.activeInHierarchy) { nearest = t; limit = hits[i].distance; break; }
                if (!c.isTrigger) { limit = hits[i].distance; break; }
            }
            int n = Physics.OverlapSphereNonAlloc(ray.origin, Mathf.Max(.01f, bridge.reach * .001f), surrounding, bridge.interactMask, QueryTriggerInteraction.Collide);
            if (n == surrounding.Length) return nearest;
            for (int i = 0; i < n; i++)
            {
                var c = surrounding[i]; if (c == null || !c.isTrigger || c.transform.IsChildOf(transform)) continue;
                if ((c.ClosestPoint(ray.origin) - ray.origin).sqrMagnitude > .0001f) continue;
                var t = c.GetComponentInParent<GalleryTarget>(); if (t == null || !t.enabled || !t.gameObject.activeInHierarchy) continue;
                Vector3 delta = c.bounds.center - ray.origin; float distance = Vector3.Dot(delta, ray.direction);
                if (distance <= .01f || distance >= limit || delta.magnitude > bridge.reach || Vector3.Dot(delta.normalized, ray.direction) < .7f) continue;
                nearest = t; limit = distance;
            }
            return nearest;
        }
        private sealed class HitComparer : System.Collections.Generic.IComparer<RaycastHit>
        { public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance); }
#if ENABLE_INPUT_SYSTEM
        public void OnInteract(InputValue value) { }
#endif
        private static bool Key(string key)
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current; if (k == null) return false;
            switch (key) { case "e": return k.eKey.wasPressedThisFrame; case "escape": return k.escapeKey.wasPressedThisFrame;
                case "f1": return k.f1Key.wasPressedThisFrame;
                case "left": return k.leftArrowKey.wasPressedThisFrame; case "right": return k.rightArrowKey.wasPressedThisFrame; default: return false; }
#elif ENABLE_LEGACY_INPUT_MANAGER
            switch (key) { case "e": return Input.GetKeyDown(KeyCode.E); case "escape": return Input.GetKeyDown(KeyCode.Escape);
                case "f1": return Input.GetKeyDown(KeyCode.F1);
                case "left": return Input.GetKeyDown(KeyCode.LeftArrow); case "right": return Input.GetKeyDown(KeyCode.RightArrow); default: return false; }
#else
            return false;
#endif
        }
        private static bool Click()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButtonDown(0);
#else
            return false;
#endif
        }
    }
}
