using UnityEngine;

namespace GalleryWorldPolish
{
    [DisallowMultipleComponent]
    public sealed class GalleryGentleMotion : MonoBehaviour
    {
        public float bob = .025f;
        public float cyclesPerSecond = .45f;
        public float tilt = 2;
        public float phase;
        private Vector3 origin;
        private Quaternion rotation;
        private void OnEnable() { origin = transform.localPosition; rotation = transform.localRotation; }
        private void Update()
        {
            float t = Time.time * cyclesPerSecond * Mathf.PI * 2 + phase;
            transform.localPosition = origin + Vector3.up * (Mathf.Sin(t) * bob);
            transform.localRotation = rotation * Quaternion.Euler(0, 0, Mathf.Sin(t * .63f) * tilt);
        }
        private void OnDisable() { transform.localPosition = origin; transform.localRotation = rotation; }
    }
}
