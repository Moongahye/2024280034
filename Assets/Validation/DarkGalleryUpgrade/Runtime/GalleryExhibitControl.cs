using UnityEngine;

namespace DarkGalleryUpgrade
{
    [DisallowMultipleComponent]
    public sealed class GalleryExhibitControl : MonoBehaviour
    {
        public string turnOn = "장치 작동", turnOff = "장치 정지";
        public Light[] lights = new Light[0];
        public ParticleSystem[] effects = new ParticleSystem[0];
        public Transform movingPart;
        public Vector3 openOffset, openEuler;
        public float transitionSeconds = .7f;
        public float spinDegreesPerSecond;
        private Vector3 restPosition;
        private Quaternion restRotation;
        private float[] brightness;
        private float blend, spin;
        public bool IsOn { get; private set; }
        public string Prompt => "E  " + (IsOn ? turnOff : turnOn);
        private void Awake()
        {
            if (movingPart != null) { restPosition = movingPart.localPosition; restRotation = movingPart.localRotation; }
            brightness = new float[lights.Length];
            for (int i = 0; i < lights.Length; i++) if (lights[i] != null)
            { brightness[i] = lights[i].intensity; lights[i].intensity = 0; lights[i].enabled = false; }
            foreach (var effect in effects) if (effect != null) effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        public void Toggle()
        {
            IsOn = !IsOn;
            foreach (var effect in effects) if (effect != null)
            { if (IsOn) effect.Play(true); else effect.Stop(true, ParticleSystemStopBehavior.StopEmitting); }
        }
        private void Update()
        {
            blend = Mathf.MoveTowards(blend, IsOn ? 1 : 0, Time.deltaTime / Mathf.Max(.05f, transitionSeconds));
            float eased = Mathf.SmoothStep(0, 1, blend);
            for (int i = 0; i < lights.Length; i++) if (lights[i] != null)
            { lights[i].enabled = blend > .001f; lights[i].intensity = brightness[i] * eased; }
            if (movingPart != null)
            {
                spin = Mathf.Repeat(spin + spinDegreesPerSecond * Time.deltaTime * eased, 360);
                movingPart.localPosition = restPosition + openOffset * eased;
                movingPart.localRotation = restRotation * Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(openEuler), eased) * Quaternion.Euler(0, spin, 0);
            }
        }
        private void OnDisable()
        { foreach (var effect in effects) if (effect != null) effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }
    }
}
