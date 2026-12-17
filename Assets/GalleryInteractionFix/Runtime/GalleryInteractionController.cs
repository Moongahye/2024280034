using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ExistingGalleryFix
{
    [DefaultExecutionOrder(100), DisallowMultipleComponent]
    public sealed class GalleryInteractionController : MonoBehaviour
    {
        public Camera viewCamera;
        public Behaviour movement;
        public Behaviour playerInput;
        public GalleryReaderUI reader;
        [Min(1)] public float reach = 20;
        public LayerMask interactMask = ~0;
        private readonly RaycastHit[] hits = new RaycastHit[128];
        private readonly Collider[] surrounding = new Collider[32];
        private static readonly HitComparer Comparer = new HitComparer();
        private GalleryTarget selected;
        private bool suspended;
        private bool paused;
        private bool movementBefore;
        private bool inputBefore;
        private int lastInteractFrame = -1;

        private void Start()
        {
            if (reader != null) reader.visitor = this;
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        }
        private void OnDisable()
        {
            RestoreMovement();
            if (reader != null) reader.Hide();
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }
        private void OnApplicationFocus(bool focus)
        {
            if (!focus && isActiveAndEnabled && reader != null && !reader.IsOpen) Pause();
        }
        private void Update()
        {
            if (reader == null || viewCamera == null) return;
            if (reader.IsOpen)
            {
                if (PressedEscape() || PressedInteract()) { CloseReader(); return; }
                if (PressedNext()) reader.ChangePage(1);
                if (PressedPrevious()) reader.ChangePage(-1);
                return;
            }
            if (PressedHelp()) { ShowHelp(); return; }
            if (PressedEscape()) { if (paused) Resume(); else Pause(); return; }
            if (paused)
            {
                reader.SetPrompt("화면 클릭 또는 Esc  ·  관람 계속", false);
                if (PressedClick()) Resume();
                return;
            }
            selected = FindTarget();
            reader.SetPrompt(selected != null ? selected.Prompt : "WASD 이동  ·  E 상호작용  ·  F1 도움말  ·  Esc 마우스 해제", selected != null);
            if (PressedInteract()) Interact();
        }
        private GalleryTarget FindTarget()
        {
            var ray = viewCamera.ViewportPointToRay(new Vector3(.5f, .5f, 0));
            int count = Physics.RaycastNonAlloc(ray, hits, reach, interactMask, QueryTriggerInteraction.Collide);
            // A saturated query cannot safely determine the closest wall or target.
            if (count == hits.Length) return null;
            Array.Sort(hits, 0, count, Comparer);
            GalleryTarget nearest = null;
            float limit = reach;
            for (int i = 0; i < count; i++)
            {
                var collider = hits[i].collider;
                if (collider == null || collider.transform.IsChildOf(transform)) continue;
                var target = collider.GetComponentInParent<GalleryTarget>();
                if (target != null && target.enabled && target.gameObject.activeInHierarchy)
                { nearest = target; limit = hits[i].distance; break; }
                if (!collider.isTrigger) { limit = hits[i].distance; break; }
            }
            // Unity rays do not hit a collider containing their origin. This also covers
            // the original scene's broad Exhibit trigger volumes without removing them.
            int nearbyCount = Physics.OverlapSphereNonAlloc(ray.origin, Mathf.Max(.01f, reach * .001f),
                surrounding, interactMask, QueryTriggerInteraction.Collide);
            if (nearbyCount == surrounding.Length) return nearest;
            for (int i = 0; i < nearbyCount; i++)
            {
                var collider = surrounding[i];
                if (collider == null || !collider.isTrigger || collider.transform.IsChildOf(transform)) continue;
                if ((collider.ClosestPoint(ray.origin) - ray.origin).sqrMagnitude > .0001f) continue;
                var target = collider.GetComponentInParent<GalleryTarget>();
                if (target == null || !target.enabled || !target.gameObject.activeInHierarchy) continue;
                Vector3 difference = collider.bounds.center - ray.origin;
                float distance = Vector3.Dot(difference, ray.direction);
                if (distance <= .01f || distance >= limit || difference.magnitude > reach) continue;
                if (Vector3.Dot(difference.normalized, ray.direction) < .7f) continue;
                nearest = target; limit = distance;
            }
            return nearest;
        }
        private void Interact()
        {
            if (lastInteractFrame == Time.frameCount) return;
            lastInteractFrame = Time.frameCount;
            if (reader != null && reader.IsOpen) { CloseReader(); return; }
            if (!paused) { selected = FindTarget(); if (selected != null) selected.Use(this); }
        }
#if ENABLE_INPUT_SYSTEM
        // Kept as a receiver for the project's existing PlayerInput Send Messages binding.
        // Keyboard polling in Update is the single E-key activation path.
        public void OnInteract(InputValue value) { }
#endif
        public void Read(GalleryTarget target)
        {
            SuspendMovement(); paused = false;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            reader.Show(target.title, target.description, target.pages, target.images, target.imageUVs, target.legacyPanel);
        }
        public void ShowMessage(string title, string body)
        {
            SuspendMovement(); paused = false;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            reader.Show(title, body, null, null, null, null);
        }
        public void ShowHelp()
        {
            ShowMessage("관람 조작 안내", "W A S D  —  이동\n마우스  —  둘러보기\nE  —  문 열기·닫기 / 작품 감상 / 안내 읽기\nE 또는 Esc  —  감상 창 닫기\n← →  —  책의 이전·다음 페이지\nF1  —  이 안내 다시 보기\nEsc  —  마우스 해제 / 관람 계속\n\n대상을 화면 중앙에 두고 가까이 다가가세요.\n[E] 안내가 나타나면 상호작용할 수 있습니다.");
        }
        public void CloseReader()
        {
            if (reader != null) reader.Hide();
            Resume();
        }
        private void Pause()
        {
            paused = true; SuspendMovement();
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }
        private void Resume()
        {
            paused = false; RestoreMovement();
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        }
        private void SuspendMovement()
        {
            if (suspended) return;
            movementBefore = movement != null && movement.enabled;
            inputBefore = playerInput != null && playerInput.enabled;
            if (movement != null) movement.enabled = false;
            if (playerInput != null) playerInput.enabled = false;
            suspended = true;
        }
        private void RestoreMovement()
        {
            if (!suspended) return;
            if (movement != null) movement.enabled = movementBefore;
            if (playerInput != null) playerInput.enabled = inputBefore;
            suspended = false;
        }
        private sealed class HitComparer : System.Collections.Generic.IComparer<RaycastHit>
        { public int Compare(RaycastHit a, RaycastHit b) { return a.distance.CompareTo(b.distance); } }

        private static bool PressedInteract()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.E);
#else
            return false;
#endif
        }
        private static bool PressedEscape()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Escape);
#else
            return false;
#endif
        }
        private static bool PressedHelp()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.F1);
#else
            return false;
#endif
        }
        private static bool PressedClick()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButtonDown(0);
#else
            return false;
#endif
        }
        private static bool PressedNext()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.rightArrowKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.RightArrow);
#else
            return false;
#endif
        }
        private static bool PressedPrevious()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.leftArrowKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.LeftArrow);
#else
            return false;
#endif
        }
    }
}
