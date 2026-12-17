using UnityEngine;

namespace ExistingGalleryFix
{
    [DisallowMultipleComponent]
    public sealed class GalleryDoor : MonoBehaviour
    {
        public Transform[] hinges = new Transform[0];
        public Rigidbody[] bodies = new Rigidbody[0];
        public BoxCollider[] leaves = new BoxCollider[0];
        public float[] swingDirections = new float[0];
        public float openAngle = 90;
        public float degreesPerSecond = 85;
        public bool IsOpen { get; private set; }
        public bool IsBlocked { get; private set; }
        private Quaternion[] closed;
        private float angle;
        private float side = 1;
        private readonly Collider[] overlaps = new Collider[64];
        private Quaternion[] nextRotations;

        private void Awake()
        {
            closed = new Quaternion[hinges.Length];
            nextRotations = new Quaternion[hinges.Length];
            for (int i = 0; i < hinges.Length; i++) if (hinges[i] != null) closed[i] = hinges[i].rotation;
        }
        public void Toggle(Vector3 visitorPosition)
        {
            if (!IsOpen && angle < .5f)
                side = Vector3.Dot(visitorPosition - transform.position, transform.forward) >= 0 ? 1 : -1;
            IsOpen = !IsOpen;
        }
        private void FixedUpdate()
        {
            if (closed == null) return;
            float next = Mathf.MoveTowards(angle, IsOpen ? openAngle : 0, degreesPerSecond * Time.fixedDeltaTime);
            if (Mathf.Approximately(next, angle)) { IsBlocked = false; return; }
            IsBlocked = false;
            for (int i = 0; i < hinges.Length; i++)
            {
                if (hinges[i] == null) continue;
                float direction = i < swingDirections.Length ? swingDirections[i] : (i == 0 ? 1 : -1);
                nextRotations[i] = Quaternion.AngleAxis(next * side * direction, transform.up) * closed[i];
                if (i >= leaves.Length || leaves[i] == null) continue;
                var leaf = leaves[i];
                var delta = nextRotations[i] * Quaternion.Inverse(hinges[i].rotation);
                Vector3 center = hinges[i].position + delta * (leaf.transform.TransformPoint(leaf.center) - hinges[i].position);
                Vector3 scale = leaf.transform.lossyScale;
                Vector3 half = Vector3.Scale(leaf.size * .5f, new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
                int count = Physics.OverlapBoxNonAlloc(center, half, overlaps, delta * leaf.transform.rotation, ~0, QueryTriggerInteraction.Ignore);
                if (count == overlaps.Length) { IsBlocked = true; return; }
                for (int n = 0; n < count; n++)
                {
                    var hit = overlaps[n];
                    if (hit == null || hit.transform.IsChildOf(transform)) continue;
                    if (hit.GetComponentInParent<CharacterController>() != null ||
                        (hit.attachedRigidbody != null && !hit.attachedRigidbody.isKinematic))
                    { IsBlocked = true; return; }
                }
            }
            angle = next;
            for (int i = 0; i < hinges.Length; i++)
            {
                if (hinges[i] == null) continue;
                if (i < bodies.Length && bodies[i] != null) bodies[i].MoveRotation(nextRotations[i]);
                else hinges[i].rotation = nextRotations[i];
            }
        }
    }
}
