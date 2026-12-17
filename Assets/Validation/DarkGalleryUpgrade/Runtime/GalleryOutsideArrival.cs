using System;
using ExistingGalleryFix;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace DarkGalleryUpgrade
{
    [DefaultExecutionOrder(300), DisallowMultipleComponent]
    public sealed class GalleryOutsideArrival : MonoBehaviour
    {
        public const string ControlsText =
            "W A S D  이동\n마우스  둘러보기\nE  작품 감상 · 책 읽기 · 문 열기\n" +
            "E / Esc  감상 창 닫기\n← / →  작품 페이지 넘기기\n" +
            "Esc  마우스 해제 / 계속하기\nF1  조작 안내\n\n" +
            "전시실 오른쪽 위 숫자는 본 액자 수 / 전체 액자 수입니다.";
        private bool applied;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetHooks() { SceneManager.sceneLoaded -= OnSceneLoaded; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register() { SceneManager.sceneLoaded += OnSceneLoaded; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap() { Ensure(SceneManager.GetActiveScene()); }
        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) { Ensure(scene); }
        private static void Ensure(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.name != "Outside") return;
            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponentInChildren<GalleryOutsideArrival>(true) != null) return;
            var host = new GameObject("Outside arrival adjustments");
            SceneManager.MoveGameObjectToScene(host, scene);
            host.AddComponent<GalleryOutsideArrival>();
        }
        private void Start()
        {
            if (applied || gameObject.scene.name != "Outside") return;
            applied = true;
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                foreach (var target in root.GetComponentsInChildren<GalleryTarget>(false))
                    if (target.isActiveAndEnabled && target.kind == GalleryTargetKind.Readable && target.name == "Arrival guide")
                    {
                        target.title = "관람 안내";
                        target.description = ControlsText;
                        target.pages = new[] { ControlsText };
                    }
                foreach (var light in root.GetComponentsInChildren<Light>(false))
                {
                    if (!light.isActiveAndEnabled) continue;
                    float minimum;
                    switch (light.name)
                    {
                        case "Cold moonlight": minimum = .72f; break;
                        case "Gate candle light": minimum = 2f; break;
                        case "Low path light": minimum = 1.25f; break;
                        case "Stone gate grazing light": minimum = 1.1f; break;
                        case "Ledger reading light": minimum = 1.6f; break;
                        default: continue;
                    }
                    light.intensity = Mathf.Max(light.intensity, minimum);
                }
            }
            if (SceneManager.GetActiveScene() == gameObject.scene && RenderSettings.ambientMode == AmbientMode.Trilight)
            {
                RenderSettings.ambientSkyColor = Lift(RenderSettings.ambientSkyColor);
                RenderSettings.ambientEquatorColor = Lift(RenderSettings.ambientEquatorColor);
                RenderSettings.ambientGroundColor = Lift(RenderSettings.ambientGroundColor);
            }
        }
        private static Color Lift(Color color)
            => new Color(Mathf.Clamp01(color.r * 1.35f), Mathf.Clamp01(color.g * 1.35f), Mathf.Clamp01(color.b * 1.35f), color.a);
    }
}
