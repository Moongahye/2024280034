using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace NocturneGallery
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class GalleryVisitor : MonoBehaviour
    {
        public Camera viewCamera;
        public GalleryHud hud;
        [Range(1f, 6f)] public float walkSpeed = 2.5f;
        [Range(0.02f, 0.5f)] public float lookSensitivity = 0.11f;
        public float inspectDistance = 4.8f;
        public Vector3 entryPosition = new Vector3(0, 0.05f, -5.7f);
        private CharacterController body;
        private GalleryArtwork target;
        private bool inspecting;
        private bool captured;
        private float pitch;
        private float fallVelocity;

        private void Awake() { body = GetComponent<CharacterController>(); }
        private void OnDisable() { ReleasePointer(); }
        private void OnApplicationFocus(bool focus) { if (!focus) ReleasePointer(); }

        private void Update()
        {
            if (viewCamera == null) return;
            ReadInput(out var movement, out var look, out bool click, out bool escape,
                out bool interact, out bool reset, out bool fast);
            if (escape)
            {
                if (inspecting) CloseArtwork(false);
                else ReleasePointer();
            }
            if (inspecting)
            {
                if (interact) CloseArtwork(true);
                return;
            }
            if (click && !captured)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                captured = true;
                look = Vector2.zero;
            }
            if (captured && Cursor.lockState != CursorLockMode.Locked) ReleasePointer();
            if (reset)
            {
                body.enabled = false;
                transform.SetPositionAndRotation(entryPosition, Quaternion.identity);
                body.enabled = true;
                pitch = 0;
                fallVelocity = 0;
            }
            if (captured)
            {
                transform.Rotate(0, look.x * lookSensitivity, 0);
                pitch = Mathf.Clamp(pitch - look.y * lookSensitivity, -75, 75);
                viewCamera.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
                var move = transform.right * movement.x + transform.forward * movement.y;
                if (body.isGrounded && fallVelocity < 0) fallVelocity = -2;
                fallVelocity = Mathf.Max(-30, fallVelocity - 20 * Time.deltaTime);
                body.Move((move * (walkSpeed * (fast ? 1.6f : 1f)) +
                    Vector3.up * fallVelocity) * Time.deltaTime);
            }
            target = null;
            if (Physics.Raycast(viewCamera.ViewportPointToRay(new Vector3(.5f, .5f, 0)),
                    out var hit, inspectDistance, ~0, QueryTriggerInteraction.Ignore))
                target = hit.collider.GetComponentInParent<GalleryArtwork>();
            if (hud != null) hud.SetNavigation(transform.position.z < 0, captured, target);
            if (interact && target != null && target.artwork != null && hud != null)
            {
                inspecting = true;
                hud.ShowArtwork(target);
                ReleasePointer();
            }
        }

        private void CloseArtwork(bool recapture)
        {
            inspecting = false;
            if (hud != null) hud.HideArtwork();
            if (recapture)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                captured = true;
            }
        }
        private void ReleasePointer()
        {
            captured = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private static void ReadInput(out Vector2 movement, out Vector2 look, out bool click,
            out bool escape, out bool interact, out bool reset, out bool fast)
        {
            movement = Vector2.zero; look = Vector2.zero;
            click = escape = interact = reset = fast = false;
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard != null)
            {
                movement.x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0) -
                    (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0);
                movement.y = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0) -
                    (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0);
                escape = keyboard.escapeKey.wasPressedThisFrame;
                interact = keyboard.eKey.wasPressedThisFrame;
                reset = keyboard.rKey.wasPressedThisFrame;
                fast = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            }
            if (mouse != null)
            {
                look = mouse.delta.ReadValue();
                click = mouse.leftButton.wasPressedThisFrame;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            movement.x = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0) -
                (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
            movement.y = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1 : 0) -
                (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1 : 0);
            look = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 10;
            click = Input.GetMouseButtonDown(0);
            escape = Input.GetKeyDown(KeyCode.Escape);
            interact = Input.GetKeyDown(KeyCode.E);
            reset = Input.GetKeyDown(KeyCode.R);
            fast = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#endif
            movement = Vector2.ClampMagnitude(movement, 1);
        }
    }
}
