using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ExistingGalleryFix;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

namespace DarkGalleryUpgrade.Editor
{
    public static class DarkGalleryInstaller
    {
        internal const string Folder = "Assets/DarkGalleryUpgrade";
        private static readonly string[] Paths = { "Assets/Scene/mungahye.unity", "Assets/Scene/Outside.unity" };
        private sealed class WorkScene { public Scene scene; public string path, backup; public bool loaded; }

        // V3 exposes the interior-only menu; keep this implementation for source compatibility.
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            { EditorUtility.DisplayDialog("다크 판타지 전시", "Play를 종료한 뒤 실행해 주세요.", "확인"); return; }
            var work = new List<WorkScene>(); Scene previous = SceneManager.GetActiveScene(); string previousPath = previous.path;
            bool mutation = false; string run = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            string generated = Folder + "/Generated/Run_" + run;
            try
            {
                PreflightAssets();
                foreach (string path in Paths)
                {
                    Scene s = SceneManager.GetSceneByPath(path); bool loaded = s.IsValid() && s.isLoaded;
                    if (!loaded) s = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                    work.Add(new WorkScene { scene = s, path = path, loaded = loaded });
                    FindVisitor(s, out var mover, out _, out _);
                    var old = mover.GetComponent<GalleryInteractionController>();
                    if (old == null || old.reader == null) throw new InvalidOperationException(s.name + "에 기존 E키 상호작용 패키지가 먼저 적용되어 있어야 합니다.");
                }
                int applied = work.Count(w => All<DarkGalleryReceipt>(w.scene).Any(r => r.version >= 2));
                if (applied == 2) { EditorUtility.DisplayDialog("이미 적용됨", "두 씬에 이미 적용되어 있습니다. 배치물과 UI를 중복 생성하지 않았습니다.", "확인"); return; }
                if (applied != 0) throw new InvalidOperationException("한 씬에만 이전 적용 기록이 있습니다. Backups의 두 씬을 확인한 뒤 함께 복원해 주세요.");
                Transform wing = All<Transform>(work[0].scene).FirstOrDefault(t => t.name == "NEW_WING__LibraryGallery");
                if (wing == null) throw new InvalidOperationException("기존 전시실 NEW_WING__LibraryGallery를 찾지 못했습니다.");
                var targets = All<GalleryTarget>(work[0].scene).Where(t => t.gameObject.activeInHierarchy && t.kind == GalleryTargetKind.Artwork).ToArray();
                if (targets.Length == 0 || targets.Any(t => t.images == null || !t.images.Any(i => i != null)))
                    throw new InvalidOperationException("작품 대상과 원화 텍스처 연결을 먼저 확인해 주세요.");
                if (targets.Length > 14) throw new InvalidOperationException("현재 목록은 작품 14개까지 지원합니다. 먼저 관람 목록 크기를 확장해 주세요.");
                float unit = Mathf.Max(Mathf.Abs(wing.lossyScale.x), Mathf.Abs(wing.lossyScale.z));
                EnsureFolder(Folder + "/Backups"); EnsureFolder(generated);
                foreach (var item in work)
                {
                    item.backup = AssetDatabase.GenerateUniqueAssetPath(Folder + "/Backups/" + item.scene.name + "_before_" + run + ".unity");
                    if (!EditorSceneManager.SaveScene(item.scene, item.backup, true)) throw new IOException("씬 백업에 실패했습니다: " + item.path);
                }
                SceneManager.SetActiveScene(work[0].scene); mutation = true;
                GalleryArtworkContent.EnsureNun(work[0].scene, wing, unit);
                targets = All<GalleryTarget>(work[0].scene).Where(t => t.gameObject.activeInHierarchy && t.kind == GalleryTargetKind.Artwork).ToArray();
                var catalog = ScriptableObject.CreateInstance<GalleryVisitCatalog>();
                catalog.name = "Artwork visit catalog"; catalog.storageKey = "PortfolioGallery.Visited." + AssetDatabase.AssetPathToGUID(Paths[0]);
                var entries = new List<VisitEntry>();
                foreach (var t in targets)
                {
                    var info = Describe(t);
                    var record = t.GetComponent<GalleryArtworkRecord>() ?? t.gameObject.AddComponent<GalleryArtworkRecord>();
                    if (string.IsNullOrEmpty(record.stableId)) record.stableId = GlobalObjectId.GetGlobalObjectIdSlow(t).ToString(); record.displayTitle = info.title; record.theme = info.theme;
                    t.title = info.title; GalleryArtworkContent.Fill(t, info.theme); record.displayTitle = t.title;
                    entries.Add(new VisitEntry { id = record.stableId, title = info.title, theme = info.theme });
                }
                catalog.entries = entries.OrderBy(e => ThemeOrder(e.theme)).ThenBy(e => e.title, StringComparer.Ordinal).ThenBy(e => e.id, StringComparer.Ordinal).ToArray();
                if (catalog.entries.Select(e => e.id).Distinct().Count() != targets.Length) throw new InvalidOperationException("작품 ID가 중복되었습니다. 씬을 저장한 뒤 다시 실행해 주세요.");
                AssetDatabase.CreateAsset(catalog, generated + "/VisitCatalog.asset");
                TMP_FontAsset font = CreateFont(generated, catalog);
                var art = new DarkArt(generated, font);
                // Main illustrations belong to the E reader; physical frames retain their original sheets.
                for (int index = 0; index < work.Count; index++)
                {
                    var item = work[index]; SceneManager.SetActiveScene(item.scene);
                    EditorUtility.DisplayProgressBar("다크 판타지 전시", item.scene.name, index == 0 ? .3f : .7f);
                    var root = art.Group(index == 0 ? "DARK_GALLERY__Interior" : "DARK_GALLERY__Outside", null);
                    var receipt = root.AddComponent<DarkGalleryReceipt>(); receipt.sourceScene = item.path; receipt.backupScene = item.backup; receipt.generatedAssets = generated;
                    if (index == 0)
                    {
                        var nunRoot = All<GalleryArtworkRecord>(item.scene).FirstOrDefault(r => r.name == "DARK_GALLERY__05_FantasyNun");
                        if (nunRoot != null) nunRoot.transform.SetParent(root.transform, true);
                        DarkScenes.Interior(item.scene, root.transform, wing, art, unit, targets);
                        catalog.entries = All<GalleryArtworkRecord>(item.scene).Where(r => r.gameObject.activeInHierarchy).Select(r => new VisitEntry { id = r.stableId, title = r.displayTitle, theme = r.theme }).OrderBy(e => ThemeOrder(e.theme)).ThenBy(e => e.title, StringComparer.Ordinal).ToArray();
                        EditorUtility.SetDirty(catalog);
                    }
                    else DarkScenes.Outside(item.scene, root.transform, art, unit);
                    FindVisitor(item.scene, out var mover, out var camera, out _);
                    var movementData = new SerializedObject(mover);
                    var speed = movementData.FindProperty("moveSpeed");
                    if (speed != null) { speed.floatValue *= 1.25f; movementData.ApplyModifiedPropertiesWithoutUndo(); }
                    var bridge = mover.GetComponent<GalleryInteractionController>(); bridge.enabled = false;
                    var visitor = mover.GetComponent<DarkGalleryVisitor>() ?? mover.gameObject.AddComponent<DarkGalleryVisitor>();
                    visitor.bridge = bridge; visitor.hud = GalleryHUDBuilder.Build(root.transform, catalog, font);
                    bridge.reader.visitor = bridge;
                    Lighting(item.scene, root.transform, camera, art, index == 0, unit, generated);
                    ValidateScene(item.scene, catalog);
                    EditorSceneManager.MarkSceneDirty(item.scene);
                }
                AssetDatabase.SaveAssets();
                foreach (var item in work) if (!EditorSceneManager.SaveScene(item.scene)) throw new IOException("씬 저장에 실패했습니다: " + item.path);
                Debug.Log("Dark Gallery V2 installed. Artwork count: " + catalog.entries.Length + ". Backups: " + Folder + "/Backups");
                EditorUtility.DisplayDialog("다크 판타지 전시 적용 완료",
                    "실내와 Outside 씬을 저장했습니다.\n\nE: 작품·문·안내책\nTab: 관람 기록\n위쪽 금색 번호: 관람 완료\n아래 상시 안내는 표시하지 않습니다.\n\n백업: Assets/DarkGalleryUpgrade/Backups\nPlay에서 조명과 문 주변 동선을 확인해 주세요.", "확인");
            }
            catch (Exception e)
            {
                if (mutation)
                    foreach (var item in work.Where(w => !string.IsNullOrEmpty(w.backup)))
                    {
                        try
                        {
                            if (item.scene.IsValid() && item.scene.isLoaded) EditorSceneManager.CloseScene(item.scene, true);
                            item.scene = EditorSceneManager.OpenScene(item.backup, OpenSceneMode.Additive);
                            if (!EditorSceneManager.SaveScene(item.scene, item.path)) throw new IOException("복원 저장 실패");
                        }
                        catch (Exception restore) { Debug.LogError("백업 씬을 직접 확인해 주세요: " + item.backup + "\n" + restore.Message); }
                    }
                Debug.LogException(e);
                EditorUtility.DisplayDialog("적용 중단", e.Message + "\n\n변경 전 씬은 Assets/DarkGalleryUpgrade/Backups에 보관됩니다.", "확인");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                Scene restore = SceneManager.GetSceneByPath(previousPath);
                if (restore.IsValid() && restore.isLoaded) SceneManager.SetActiveScene(restore);
                else if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                foreach (var item in work.Where(w => !w.loaded))
                    if (item.scene.IsValid() && item.scene.isLoaded && SceneManager.sceneCount > 1) EditorSceneManager.CloseScene(item.scene, true);
            }
        }

        private static void PreflightAssets()
        {
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset)) throw new InvalidOperationException("이 프로젝트의 URP 렌더 파이프라인이 필요합니다.");
            foreach (string path in Paths)
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) throw new InvalidOperationException("기존 씬이 없습니다: " + path);
                if (!EditorBuildSettings.scenes.Any(s => s.enabled && s.path == path)) throw new InvalidOperationException("Build Settings에서 이 씬을 활성화해 주세요: " + path);
            }
            string[] models = {
                DarkArt.Props+"prop_gothic_arched_portal.prefab", DarkArt.Props+"prop_talisman_lantern.prefab",
                DarkArt.Props+"prop_ritual_chest.prefab", DarkArt.Props+"prop_chain_pedestal.prefab",
                DarkArt.Props+"prop_lilith_gothic_altar.prefab", DarkArt.Props+"prop_demon_candles.prefab",
                DarkArt.Props+"prop_file_cabinet.prefab", DarkArt.Props+"prop_agent_dossier_pinboard.prefab",
                DarkArt.Props+"prop_shark_coral_display.prefab", DarkArt.Props+"prop_gothic_banner.prefab",
                DarkArt.Dungeon+"Candlestick_Floor_01.fbx", DarkArt.Dungeon+"Candlestick_Floor_02.fbx",
                DarkArt.Dungeon+"Scale_01.fbx", DarkArt.Dungeon+"Glass_Jar_02.fbx",
                DarkArt.Dungeon+"Lantern_02.fbx", DarkArt.Dungeon+"Rostrum_Preset_01.fbx",
                DarkArt.Decor+"12_MarineSonar.prefab", DarkArt.Decor+"13_MaidTeaCart.prefab", DarkArt.Decor+"14_MaidHaloClock.prefab",
                "Assets/MedievalTavernPack/Meshes/Architecture/Door_01.FBX" };
            foreach (string path in models)
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) throw new InvalidOperationException("필요한 기존 배치물이 없습니다: " + path);
        }
        private static TMP_FontAsset CreateFont(string folder, GalleryVisitCatalog catalog)
        {
            var source = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/NEXONLv1GothicRegular.ttf");
            if (source == null) throw new InvalidOperationException("프로젝트의 NEXONLv1GothicRegular.ttf가 필요합니다.");
            var font = TMP_FontAsset.CreateFontAsset(source, 48, 6, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
            font.name = "Gallery Korean UI"; font.isMultiAtlasTexturesEnabled = true;
            string chars = "관람미완료기록작품을열면됩니다금색은목록닫기일시정지클릭또는계속이동안내읽전원화숫자페이지마우스둘러보기바깥뜰나가실CHARACTER ARCHIVETabF1EscEWASD0123456789 ·/[]←→";
            chars += string.Join("", catalog.entries.Select(e => e.title));
            if (!font.TryAddCharacters(chars, out string missing)) throw new InvalidOperationException("UI 폰트에 없는 문자가 있습니다: " + missing);
            AssetDatabase.CreateAsset(font, folder + "/KoreanUI.asset");
            font.material.hideFlags = HideFlags.None; AssetDatabase.AddObjectToAsset(font.material, font);
            foreach (var atlas in font.atlasTextures) { atlas.hideFlags = HideFlags.None; AssetDatabase.AddObjectToAsset(atlas, font); }
            EditorUtility.SetDirty(font); return font;
        }
        private static VisitEntry Describe(GalleryTarget target)
        {
            var existing = target.GetComponent<GalleryArtworkRecord>();
            if (existing != null && !string.IsNullOrEmpty(existing.theme)) return new VisitEntry { title = existing.displayTitle, theme = existing.theme };
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(target.images.First(i => i != null)));
            switch (guid)
            {
                case "c68d914eba286334ab9d4664dd61030c": return new VisitEntry { title = "01 · 동양풍 강시", theme = "Jiangshi" };
                case "a641e13c3e5a0f8458cb27545adc30a6": return new VisitEntry { title = "02 · 고딕 판타지 사제", theme = "Priest" };
                case "0b34b51988598a4418f53b239e4cb74c": return new VisitEntry { title = "03 · 다크 판타지 악마", theme = "Demon" };
                case "c745844df035c1b45a11060c451f605e": return new VisitEntry { title = "04 · 현대풍 전투요원", theme = "Agent" };
                case "75a7dedd75b91b944b188e98db363368": return new VisitEntry { title = "06 · 해양도시 수인", theme = "Marine" };
                case "b57109f256568be45b74d837c3eb0d96": return new VisitEntry { title = "06 · 해양도시 수인 설정", theme = "Marine" };
                case "ab034fe707f24d449958331cedfb92fa": return new VisitEntry { title = "06 · 해양도시 수인 제작 과정", theme = "Marine" };
                case "7d2700d2b7ba2fe48854cd6276f28892": return new VisitEntry { title = "08 · 안드로이드 실험 쥐", theme = "Rat" };
                case "b11ef7eac4693cd46b0e5e17fac0222a": return new VisitEntry { title = "07 · 안드로이드 메이드", theme = "Maid" };
                default: return new VisitEntry { title = string.IsNullOrEmpty(target.title) ? target.name : target.title, theme = "Archive" };
            }
        }
        private static int ThemeOrder(string theme)
        { switch (theme) { case "Jiangshi": return 0; case "Priest": return 1; case "Demon": return 2; case "Agent": return 3; case "Nun": return 4; case "Marine": return 5; case "Maid": return 6; case "Rat": return 7; default: return 7; } }

        private static void Lighting(Scene scene, Transform root, Camera camera, DarkArt art, bool inside, float unit, string generated)
        {
            foreach (var v in All<Volume>(scene).Where(v => v.isGlobal && !v.transform.IsChildOf(root))) v.enabled = false;
            foreach (var l in All<Light>(scene).Where(l => !l.transform.IsChildOf(root)))
                if (!inside || l.type == LightType.Directional) l.enabled = false;
                else if (l.gameObject.activeInHierarchy) l.intensity = Mathf.Min(l.intensity, .8f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = DarkArt.Hex(inside ? "#3E4653" : "#354052");
            RenderSettings.ambientEquatorColor = DarkArt.Hex(inside ? "#292B35" : "#222C38");
            RenderSettings.ambientGroundColor = DarkArt.Hex("#171A20"); RenderSettings.ambientIntensity = 1;
            RenderSettings.fog = !inside; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = DarkArt.Hex("#151E29");
            RenderSettings.fogStartDistance = unit * 12; RenderSettings.fogEndDistance = unit * 30;
            if (!inside)
            {
                RenderSettings.skybox = null; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = DarkArt.Hex("#101722");
                var moon = art.Group("Cold moonlight", root).AddComponent<Light>(); moon.type = LightType.Directional; moon.color = DarkArt.Hex("#A6B9D5"); moon.intensity = .38f;
                moon.transform.rotation = Quaternion.Euler(32, -31, 0); moon.shadows = LightShadows.Soft; moon.shadowStrength = .65f; RenderSettings.sun = moon;
            }
            var data = camera.GetComponent<UniversalAdditionalCameraData>() ?? camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true; data.volumeLayerMask |= 1; camera.allowHDR = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, generated + (inside ? "/InteriorGrade.asset" : "/OutsideGrade.asset"));
            var tone = profile.Add<Tonemapping>(true); tone.mode.value = TonemappingMode.Neutral;
            var bloom = profile.Add<Bloom>(true); bloom.threshold.value = 1.3f; bloom.intensity.value = .13f; bloom.scatter.value = .42f;
            var color = profile.Add<ColorAdjustments>(true); color.contrast.value = 7; color.saturation.value = -8;
            var vignette = profile.Add<Vignette>(true); vignette.intensity.value = .14f; vignette.smoothness.value = .55f;
            foreach (var effect in profile.components) AssetDatabase.AddObjectToAsset(effect, profile);
            var volume = art.Group("Scene grading", root).AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 30; volume.sharedProfile = profile;
            EditorUtility.SetDirty(profile);
        }
        internal static IEnumerable<T> All<T>(Scene scene) where T : Component
            => scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).Where(c => c != null);
        internal static void FindVisitor(Scene scene, out MonoBehaviour mover, out Camera camera, out CharacterController body)
        {
            var movers = All<MonoBehaviour>(scene).Where(c => c.GetType().Name == "FirstPersonMover" && c.gameObject.activeInHierarchy).ToArray();
            if (movers.Length != 1) throw new InvalidOperationException(scene.name + ": 활성 FirstPersonMover가 정확히 하나 필요합니다.");
            mover = movers[0]; var ct = new SerializedObject(mover).FindProperty("cam")?.objectReferenceValue as Transform;
            camera = ct != null ? ct.GetComponent<Camera>() : mover.GetComponentInChildren<Camera>(true); body = mover.GetComponent<CharacterController>();
            if (camera == null || body == null) throw new InvalidOperationException(scene.name + ": 플레이어 카메라/캐릭터 컨트롤러를 확인해 주세요.");
        }
        private static void ValidateScene(Scene scene, GalleryVisitCatalog catalog)
        {
            var visitors = All<DarkGalleryVisitor>(scene).Where(v => v.gameObject.activeInHierarchy && v.enabled).ToArray();
            if (visitors.Length != 1) throw new InvalidOperationException("새 상호작용 컨트롤러가 하나여야 합니다.");
            var visitor = visitors[0];
            if (visitor.bridge.enabled || !visitor.bridge.reader.gameObject.activeInHierarchy) throw new InvalidOperationException("기존 읽기 창 연결에 문제가 있습니다.");
            var hud = visitor.hud; int n = catalog.entries.Length;
            if (hud == null || hud.catalog != catalog || hud.rowNames.Length != n || hud.cellFills.Length != n || hud.closeButton == null)
                throw new InvalidOperationException("관람 UI 연결 검사에 실패했습니다.");
            foreach (var t in All<GalleryTarget>(scene).Where(t => t.kind == GalleryTargetKind.Artwork && t.gameObject.activeInHierarchy))
                if (t.GetComponent<GalleryArtworkRecord>() == null) throw new InvalidOperationException("관람 ID가 없는 액자가 있습니다: " + t.name);
        }
        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = path.Substring(0, path.LastIndexOf('/')); EnsureFolder(parent); AssetDatabase.CreateFolder(parent, path.Substring(path.LastIndexOf('/') + 1));
        }
    }
}
