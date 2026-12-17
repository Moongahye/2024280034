using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PortfolioGalleryAudio
{
    [DisallowMultipleComponent]
    public sealed class GalleryAudioService : MonoBehaviour
    {
        private static GalleryAudioService instance;
        [Range(0, 1)] public float musicVolume = .16f;
        [Range(0, 1)] public float effectsVolume = .65f;
        private AudioSource music, effects;
        private AudioClip click, enter, open, close, page;
        private float fade;
        private int lastEffectFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            SceneManager.sceneLoaded -= SceneLoaded;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register() { SceneManager.sceneLoaded += SceneLoaded; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap() { ConfigureScene(SceneManager.GetActiveScene()); }
        private static bool IsGallery(Scene scene) => scene.name == "Title" || scene.name == "Outside" || scene.name == "mungahye";
        private static void SceneLoaded(Scene scene, LoadSceneMode mode) { ConfigureScene(scene); }
        private static GalleryAudioService Ensure()
        {
            if (instance == null) instance = new GameObject("Gallery Audio").AddComponent<GalleryAudioService>();
            return instance;
        }
        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);
            music = gameObject.AddComponent<AudioSource>();
            effects = gameObject.AddComponent<AudioSource>();
            foreach (var source in new[] { music, effects })
            {
                source.playOnAwake = false; source.spatialBlend = 0; source.dopplerLevel = 0;
            }
            music.loop = true; music.volume = 0; music.priority = 64;
            effects.priority = 32; effects.ignoreListenerPause = true;
            music.clip = Resources.Load<AudioClip>("GalleryAudio/ClairDeLune");
            click = Resources.Load<AudioClip>("GalleryAudio/Click");
            enter = Resources.Load<AudioClip>("GalleryAudio/Enter");
            open = Resources.Load<AudioClip>("GalleryAudio/Open");
            close = Resources.Load<AudioClip>("GalleryAudio/Close");
            page = Resources.Load<AudioClip>("GalleryAudio/Page");
        }
        private void OnDestroy() { if (instance == this) instance = null; }
        private void Update()
        {
            fade = Mathf.MoveTowards(fade, 1, Time.unscaledDeltaTime / 1.8f);
            if (music != null) music.volume = Mathf.Clamp01(musicVolume) * fade;
            if (effects != null) effects.volume = Mathf.Clamp01(effectsVolume);
        }
        private static void ConfigureScene(Scene scene)
        {
            if (!IsGallery(scene)) return;
            var service = Ensure();
            if (service.music.clip != null && !service.music.isPlaying) service.music.Play();
            if (scene.name == "Title") AddMusicCredit(scene);
            foreach (var root in scene.GetRootGameObjects())
                foreach (var button in root.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                    if (button.GetComponent<GalleryButtonSound>() == null && button.GetComponent<SceneLoader>() == null)
                        button.gameObject.AddComponent<GalleryButtonSound>();
        }
        private void Play(AudioClip clip)
        {
            if (clip == null || lastEffectFrame == Time.frameCount) return;
            lastEffectFrame = Time.frameCount;
            effects.volume = Mathf.Clamp01(effectsVolume);
            effects.PlayOneShot(clip);
        }
        public static void PlayClick() { var s = Ensure(); s.Play(s.click); }
        public static void PlayEnter() { var s = Ensure(); s.Play(s.enter); }
        public static void PlayOpen() { var s = Ensure(); s.Play(s.open); }
        public static void PlayClose() { var s = Ensure(); s.Play(s.close); }
        public static void PlayPage() { var s = Ensure(); s.Play(s.page); }
        private static void AddMusicCredit(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
                foreach (var canvas in root.GetComponentsInChildren<Canvas>(true))
                {
                    if (canvas.renderMode == RenderMode.WorldSpace || canvas.transform.Find("Music credit") != null) continue;
                    var sample = canvas.GetComponentInChildren<TMP_Text>(true);
                    if (sample == null || sample.font == null) continue;
                    var go = new GameObject("Music credit", typeof(RectTransform));
                    go.transform.SetParent(canvas.transform, false);
                    var rect = (RectTransform)go.transform;
                    rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
                    rect.anchoredPosition = new Vector2(24, 12); rect.sizeDelta = new Vector2(1160, 58);
                    var text = go.AddComponent<TextMeshProUGUI>(); text.font = sample.font; text.fontSize = 14;
                    text.alignment = TextAlignmentOptions.BottomLeft; text.color = new Color(.9f, .88f, .84f, .65f);
                    text.text = "Clair de lune - Claude Debussy | Piano: Laurens Goedhart (2011)\nCC BY 3.0 - creativecommons.org/licenses/by/3.0/ | Playback volume adjusted | Click for source";
                    var button = go.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = text;
                    button.transition = Selectable.Transition.None;
                    button.onClick.AddListener(() => Application.OpenURL("https://commons.wikimedia.org/wiki/File:Clair_de_lune_(Claude_Debussy)_Suite_bergamasque.ogg"));
                    return;
                }
        }
    }
}
