using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ExistingGalleryFix;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace GalleryWorldPolish.Editor
{
    public static class GalleryWorldPolishInstaller
    {
        internal const string Folder = "Assets/GalleryWorldPolish";
        private static readonly string[] Paths = { "Assets/Scene/mungahye.unity", "Assets/Scene/Outside.unity" };
        private sealed class WorkScene
        { public Scene scene; public string path, backup; public bool wasLoaded, alreadyDone; }

        [MenuItem("Tools/Portfolio Gallery/World/Polish Interior + Outside", priority = 110)]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            { EditorUtility.DisplayDialog("갤러리 꾸미기", "Play를 멈춘 뒤 실행해 주세요.", "확인"); return; }
            foreach (string path in Paths)
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
                { EditorUtility.DisplayDialog("씬 확인", "다음 씬을 찾지 못했습니다.\n" + path, "확인"); return; }
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
            { EditorUtility.DisplayDialog("렌더러 확인", "이 패키지는 현재 프로젝트의 URP 렌더러에 맞춰 제작되었습니다.", "확인"); return; }
            Font font = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/NEXONLv1GothicRegular.ttf");
            if (font == null)
                font = AssetDatabase.FindAssets("t:Font").Select(AssetDatabase.GUIDToAssetPath)
                    .Where(p => p.IndexOf("NEXON", StringComparison.OrdinalIgnoreCase) >= 0 || p.IndexOf("Galmuri", StringComparison.OrdinalIgnoreCase) >= 0)
                    .Select(AssetDatabase.LoadAssetAtPath<Font>).FirstOrDefault(f => f != null);
            if (font == null) { EditorUtility.DisplayDialog("한글 폰트 확인", "프로젝트에 NEXON 또는 Galmuri 한글 폰트가 필요합니다.", "확인"); return; }

            // Back up the live scene state, including unsaved edits, before touching either scene.
            var previous = SceneManager.GetActiveScene(); var work = new List<WorkScene>();
            bool mutationStarted = false; string run = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            string assets = Folder + "/Generated/Run_" + run;
            try
            {
                EnsureFolder(Folder + "/Backups"); EnsureFolder(assets);
                foreach (string path in Paths)
                {
                    Scene scene = SceneManager.GetSceneByPath(path);
                    bool loaded = scene.IsValid() && scene.isLoaded;
                    if (!loaded) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                    var item = new WorkScene { scene = scene, path = path, wasLoaded = loaded,
                        alreadyDone = All<GalleryPolishReceipt>(scene).Any() };
                    work.Add(item);
                    if (item.alreadyDone) continue;
                    item.backup = AssetDatabase.GenerateUniqueAssetPath(Folder + "/Backups/" + scene.name + "_before_" + run + ".unity");
                    if (!EditorSceneManager.SaveScene(scene, item.backup, true)) throw new IOException("백업 저장 실패: " + path);
                    FindVisitor(scene, out _, out _, out _);
                }
                var inside = work[0];
                Transform wing = All<Transform>(inside.scene).FirstOrDefault(t => t.name == "NEW_WING__LibraryGallery");
                if (wing == null) throw new InvalidOperationException("기존 NEW_WING__LibraryGallery 구조를 찾지 못했습니다.");
                if (!All<GalleryInteractionController>(inside.scene).Any() || !All<GalleryTarget>(inside.scene).Any(t => t.kind == GalleryTargetKind.Artwork))
                    throw new InvalidOperationException("먼저 기존 문·액자 E키 패키지를 전시실에 적용해 주세요.");
                float unit = Mathf.Max(Mathf.Abs(wing.lossyScale.x), Mathf.Abs(wing.lossyScale.z));
                if (work.All(w => w.alreadyDone))
                { EditorUtility.DisplayDialog("이미 적용됨", "두 씬에 꾸미기가 이미 적용되어 있습니다. 배치물을 중복 생성하지 않았습니다.", "확인"); return; }
                var art = new PolishArt(assets, font);
                foreach (var item in work.Where(w => !w.alreadyDone))
                {
                    SceneManager.SetActiveScene(item.scene); mutationStarted = true;
                    EditorUtility.DisplayProgressBar("달빛 갤러리 꾸미기", item.scene.name, item == inside ? .25f : .65f);
                    var root = art.Group(item == inside ? "GALLERY_POLISH__Interior" : "GALLERY_POLISH__Outside", null);
                    var receipt = root.AddComponent<GalleryPolishReceipt>(); receipt.sourceScene = item.path;
                    receipt.backupScene = item.backup; receipt.generatedAssetFolder = assets;
                    if (item == inside)
                    {
                        InteriorPolish.Build(item.scene, root.transform, wing, art, unit);
                        receipt.changes = "금빛 몰딩, 천장 장식, 서가, 작은 탁자, 식물, 작품 조명, 입구 안내와 정원 귀환 표지";
                    }
                    else
                    {
                        OutsidePolish.Build(item.scene, root.transform, art, unit);
                        receipt.changes = "달 모양 전시관 입구, 돌길, 버섯 화단, 토끼 안내원, 랜턴, 정원 울타리와 E키 입장";
                    }
                    FindVisitor(item.scene, out var mover, out var camera, out _);
                    ConfigureLighting(item.scene, root.transform, camera, art, item == inside, unit);
                    EditorSceneManager.MarkSceneDirty(item.scene);
                }
                AssetDatabase.SaveAssets();
                foreach (var item in work.Where(w => !w.alreadyDone))
                    if (!EditorSceneManager.SaveScene(item.scene)) throw new IOException("씬 저장 실패: " + item.path);
                EditorUtility.DisplayDialog("실내와 정원 꾸미기 적용", "실내 전시실과 Outside 정원을 저장했습니다.\n\nOutside에서 Play → 돌길 끝 전시관 문에 E\n토끼 안내원에 E → 관람 안내\n실내 액자와 문은 기존 E키 그대로 사용\n\n백업: Assets/GalleryWorldPolish/Backups\n\n천장을 숨기고 편집하려면 Interior / 05_Ceiling__HideWhileEditing을 끄세요.", "확인");
            }
            catch (Exception e)
            {
                if (mutationStarted)
                {
                    // Restore both backups through Unity's scene API; never edit scene YAML.
                    foreach (var item in work.Where(w => !w.alreadyDone && !string.IsNullOrEmpty(w.backup)))
                    {
                        try
                        {
                            if (item.scene.IsValid() && item.scene.isLoaded) EditorSceneManager.CloseScene(item.scene, true);
                            item.scene = EditorSceneManager.OpenScene(item.backup, OpenSceneMode.Additive);
                            if (!EditorSceneManager.SaveScene(item.scene, item.path)) throw new IOException("복원 저장 실패");
                        }
                        catch (Exception restoreError) { Debug.LogError("백업을 직접 열어 복원해 주세요: " + item.backup + "\n" + restoreError.Message); }
                    }
                }
                Debug.LogException(e);
                EditorUtility.DisplayDialog("적용 중단", e.Message + "\n\n변경 전 백업은 Assets/GalleryWorldPolish/Backups에 있습니다.", "확인");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                Scene restoreActive = SceneManager.GetSceneByPath(previous.path);
                if (restoreActive.IsValid() && restoreActive.isLoaded) SceneManager.SetActiveScene(restoreActive);
                else if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                foreach (var item in work.Where(w => !w.wasLoaded))
                    if (item.scene.IsValid() && item.scene.isLoaded && SceneManager.sceneCount > 1) EditorSceneManager.CloseScene(item.scene, true);
            }
        }

        internal static IEnumerable<T> All<T>(Scene scene) where T : Component
            => scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).Where(t => t != null);

        internal static void FindVisitor(Scene scene, out MonoBehaviour mover, out Camera camera, out CharacterController body)
        {
            var movers = All<MonoBehaviour>(scene).Where(c => c.GetType().Name == "FirstPersonMover" && c.gameObject.activeInHierarchy).ToArray();
            if (movers.Length != 1) throw new InvalidOperationException(scene.name + ": 활성 FirstPersonMover가 정확히 하나 필요합니다.");
            mover = movers[0]; var camTransform = new SerializedObject(mover).FindProperty("cam")?.objectReferenceValue as Transform;
            camera = camTransform != null ? camTransform.GetComponent<Camera>() : mover.GetComponentInChildren<Camera>(true);
            body = mover.GetComponent<CharacterController>();
            if (camera == null || body == null) throw new InvalidOperationException(scene.name + ": 플레이어 Camera/CharacterController를 확인해 주세요.");
        }

        internal static GalleryInteractionController EnsureVisitor(Scene scene, Transform root, Font font, float unit)
        {
            FindVisitor(scene, out var mover, out var camera, out _);
            var v = mover.GetComponent<GalleryInteractionController>();
            if (v == null) v = mover.gameObject.AddComponent<GalleryInteractionController>();
            var ui = v.reader != null ? v.reader : root.gameObject.AddComponent<GalleryReaderUI>();
            ui.koreanFont = font; ui.visitor = v; v.viewCamera = camera; v.reader = ui; v.movement = mover;
            v.playerInput = mover.GetComponents<Behaviour>().FirstOrDefault(c => c != null && c.GetType().Name == "PlayerInput");
            v.reach = unit * 3.8f;
            foreach (var old in mover.GetComponents<MonoBehaviour>().Where(c => c != null && c.GetType().Name == "PlayerInteractor").ToArray())
                Object.DestroyImmediate(old);
            foreach (var other in All<Camera>(scene).Where(c => c != camera && c.targetTexture == null && !c.transform.IsChildOf(mover.transform)))
            { other.enabled = false; var a = other.GetComponent<AudioListener>(); if (a != null) a.enabled = false; }
            camera.enabled = true;
            return v;
        }

        internal static void Readable(GameObject g, string title, string[] pages, Vector3 center, Vector3 size, string destination = null)
        {
            var target = g.AddComponent<GalleryTarget>(); target.title = title; target.pages = pages;
            target.kind = destination == null ? GalleryTargetKind.Readable : GalleryTargetKind.ScenePortal;
            target.destinationScene = destination;
            var c = g.AddComponent<BoxCollider>(); c.center = center; c.size = size; c.isTrigger = true;
        }

        private static void ConfigureLighting(Scene scene, Transform root, Camera camera, PolishArt art, bool inside, float unit)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = inside ? PolishArt.Hex("#505773") : PolishArt.Hex("#A1A4C9");
            RenderSettings.ambientEquatorColor = inside ? PolishArt.Hex("#443744") : PolishArt.Hex("#958C9D");
            RenderSettings.ambientGroundColor = inside ? PolishArt.Hex("#241D29") : PolishArt.Hex("#4E5F62");
            RenderSettings.ambientIntensity = inside ? .7f : 1;
            RenderSettings.fog = !inside; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = PolishArt.Sky; RenderSettings.fogStartDistance = unit * 15; RenderSettings.fogEndDistance = unit * 42;
            if (!inside)
            {
                var skyShader = Shader.Find("Skybox/Procedural");
                if (skyShader != null)
                {
                    var sky = new Material(skyShader) { name = "Moon garden dusk" };
                    sky.SetColor("_SkyTint", PolishArt.Hex("#9CA0D4")); sky.SetColor("_GroundColor", PolishArt.Hex("#566F75"));
                    sky.SetFloat("_AtmosphereThickness", .55f); sky.SetFloat("_Exposure", .75f); sky.SetFloat("_SunSize", .025f);
                    AssetDatabase.CreateAsset(sky, art.folder + "/GardenSky.mat"); RenderSettings.skybox = sky;
                }
                foreach (var old in All<Light>(scene).Where(l => !l.transform.IsChildOf(root))) old.enabled = false;
                var sun = art.Group("Warm dusk key", root, Vector3.zero).AddComponent<Light>(); sun.type = LightType.Directional;
                sun.color = PolishArt.Warm; sun.intensity = 1.1f; sun.shadows = LightShadows.Soft; sun.shadowStrength = .65f;
                sun.transform.rotation = Quaternion.Euler(38, -35, 0); RenderSettings.sun = sun;
            }
            var data = camera.GetComponent<UniversalAdditionalCameraData>();
            if (data == null) data = camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true; data.volumeLayerMask |= 1; camera.allowHDR = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, art.folder + (inside ? "/InteriorGrade.asset" : "/GardenGrade.asset"));
            var tone = profile.Add<Tonemapping>(true); tone.mode.value = TonemappingMode.Neutral;
            var bloom = profile.Add<Bloom>(true);
            bool hdr = ((UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline).supportsHDR;
            bloom.threshold.value = hdr ? 1.1f : .9f; bloom.intensity.value = hdr ? .22f : .11f; bloom.scatter.value = .5f;
            var vignette = profile.Add<Vignette>(true); vignette.intensity.value = inside ? .14f : .10f; vignette.smoothness.value = .5f;
            var color = profile.Add<ColorAdjustments>(true); color.contrast.value = inside ? 3 : 5;
            color.saturation.value = inside ? 0 : 5;
            foreach (var effect in profile.components) AssetDatabase.AddObjectToAsset(effect, profile);
            var volume = art.Group("Scene color and restrained bloom", root).AddComponent<Volume>();
            volume.isGlobal = true; volume.priority = 10; volume.weight = 1; volume.sharedProfile = profile;
            EditorUtility.SetDirty(profile);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = path.Substring(0, path.LastIndexOf('/')); EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(path.LastIndexOf('/') + 1));
        }
    }
}
