using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DarkGalleryUpgrade;
using DarkGalleryUpgrade.Editor;
using ExistingGalleryFix;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

namespace GalleryMaterialRecovery
{
    public static class GalleryMaterialRepair
    {
        internal const string MarkerGuid = "9de6d4a920d646a0aa93322c535dde91";
        private const string InsidePath = "Assets/Scene/mungahye.unity", OutsidePath = "Assets/Scene/Outside.unity";
        private const string InsideRoot = "GALLERY_MATERIAL_RECOVERY__Inside", OutsideRoot = "GALLERY_MATERIAL_RECOVERY__Outside";
        private sealed class Work { internal Scene scene; internal string path, backup; internal bool loaded; }
        [MenuItem("Tools/Portfolio Gallery/Repair Missing Materials (Inside + Outside)", priority = 100)]
        public static void Apply() => Run(true);
        public static void Run(bool showDialog)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) throw new InvalidOperationException("Play와 컴파일을 종료한 뒤 실행해 주세요.");
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset)) throw new InvalidOperationException("이 복구 소스는 현재 프로젝트의 URP 설정에서 실행해야 합니다.");
            string marker = AssetDatabase.GUIDToAssetPath(MarkerGuid);
            if (string.IsNullOrEmpty(marker)) throw new InvalidOperationException("GalleryMaterialRecovery 폴더 전체를 Assets 안에 넣어 주세요.");
            string folder = Path.GetDirectoryName(marker).Replace('\\', '/');
            string run = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff"), generated = folder + "/Generated/Recovery_" + run;
            Scene previous = SceneManager.GetActiveScene(); string previousPath = previous.path;
            var work = new List<Work>(); bool mutated = false;
            try
            {
                foreach (string path in new[] { InsidePath, OutsidePath })
                {
                    var scene = SceneManager.GetSceneByPath(path); bool loaded = scene.IsValid() && scene.isLoaded;
                    if (!loaded) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                    work.Add(new Work { scene = scene, path = path, loaded = loaded });
                    var visitor = Visitor(scene);
                    if (visitor.bridge == null || visitor.bridge.reader == null) throw new InvalidOperationException(scene.name + "의 기존 E 감상창 연결이 필요합니다.");
                }
                if (Root(work[0].scene, InsideRoot) != null && Root(work[1].scene, OutsideRoot) != null)
                {
                    foreach (var w in work) Validate(w.scene);
                    if (showDialog) EditorUtility.DisplayDialog("복구 적용됨", "두 씬의 복구가 이미 적용되어 있습니다. 중복 생성하지 않았습니다.", "확인"); return;
                }
                if (Root(work[0].scene, InsideRoot) != null || Root(work[1].scene, OutsideRoot) != null)
                    throw new InvalidOperationException("한 씬만 복구된 상태입니다. Recovery 폴더의 Backups에서 두 씬을 함께 확인해 주세요.");
                Scene inside = work[0].scene;
                var wing = DarkGalleryInstaller.All<Transform>(inside).FirstOrDefault(t => t.name == "NEW_WING__LibraryGallery");
                if (wing == null) throw new InvalidOperationException("기존 실내 전시 구역을 찾지 못했습니다.");
                var records = DarkGalleryInstaller.All<GalleryArtworkRecord>(inside).Where(r => r.gameObject.activeInHierarchy).ToArray();
                if (records.Length != 13 || records.Select(r => r.stableId).Distinct().Count() != records.Length)
                    throw new InvalidOperationException("기존 전시 작품 13개의 기록 연결을 확인해 주세요.");
                foreach (var record in records)
                {
                    var target = record.GetComponent<GalleryTarget>();
                    if (target == null || target.images == null || !target.images.Any(i => i != null))
                        throw new InvalidOperationException("원화 파일이 아직 로드되지 않았습니다: " + record.displayTitle + "\n복구 폴더의 Artwork까지 넣고 Import가 끝날 때까지 기다려 주세요.");
                }
                EnsureFolder(folder + "/Backups"); EnsureFolder(generated);
                foreach (var w in work)
                {
                    w.backup = folder + "/Backups/" + w.scene.name + "_before_recovery_" + run + ".unity";
                    if (!EditorSceneManager.SaveScene(w.scene, w.backup, true)) throw new IOException("씬 백업 실패: " + w.path);
                }
                mutated = true; SceneManager.SetActiveScene(inside);
                var readerState = records.ToDictionary(r => r, r => EditorJsonUtility.ToJson(r.GetComponent<GalleryTarget>()));
                var catalog = ScriptableObject.CreateInstance<GalleryVisitCatalog>();
                catalog.storageKey = "PortfolioGallery.Visited." + AssetDatabase.AssetPathToGUID(InsidePath);
                catalog.entries = records.Select(r => new VisitEntry { id = r.stableId, title = r.displayTitle, theme = r.theme })
                    .OrderBy(e => ThemeOrder(e.theme)).ThenBy(e => e.title, StringComparer.Ordinal).ToArray();
                AssetDatabase.CreateAsset(catalog, generated + "/VisitCatalog.asset");
                var font = CreateFont(generated);
                var art = new DarkArt(generated, font); var materials = new RecoveryMaterials(generated);
                var recoveredInside = art.Group(InsideRoot, null);
                var oldReceipt = DarkGalleryInstaller.All<DarkGalleryReceipt>(inside).FirstOrDefault(r => r.sourceScene == InsidePath);
                int frameCount = RecoveryFrames.Restore(inside, materials, oldReceipt != null ? oldReceipt.backupScene : "");
                if (frameCount < 8) throw new InvalidOperationException("원래 캐릭터 액자 8개 이상의 재질을 복구하지 못했습니다. 원본 액자 백업을 확인해 주세요.");
                RecoveryFrames.Supplemental(inside, art);
                BindHUD(inside, recoveredInside.transform, catalog, font);
                if (!DarkGalleryInstaller.All<GalleryExhibitionArea>(inside).Any(a => a.gameObject.activeInHierarchy))
                    recoveredInside.AddComponent<GalleryExhibitionArea>().coordinateSpace = wing;
                RecoverVisibleAssets(inside, art, materials);
                foreach (var record in records)
                    if (readerState[record] != EditorJsonUtility.ToJson(record.GetComponent<GalleryTarget>()))
                        throw new InvalidOperationException("E 감상창 내용이 달라져 복구를 중단합니다: " + record.displayTitle);
                float unit = Mathf.Max(Mathf.Abs(wing.lossyScale.x), Mathf.Abs(wing.lossyScale.z));
                Scene outside = work[1].scene; SceneManager.SetActiveScene(outside);
                var oldOutside = Root(outside, "DARK_GALLERY__Outside");
                if (oldOutside == null) throw new InvalidOperationException("복구할 기존 Outside 배치를 찾지 못했습니다.");
                oldOutside.SetActive(false);
                var recoveredOutside = art.Group(OutsideRoot, null);
                // The same approved V2 courtyard recipe recreates its deleted materials and procedural meshes.
                DarkScenes.Outside(outside, recoveredOutside.transform, art, unit);
                BindHUD(outside, recoveredOutside.transform, catalog, font);
                OutsideLighting(outside, recoveredOutside.transform, art, Visitor(outside).bridge.viewCamera, unit);
                RecoverVisibleAssets(outside, art, materials);
                foreach (var w in work) { Validate(w.scene); EditorSceneManager.MarkSceneDirty(w.scene); }
                AssetDatabase.SaveAssets();
                foreach (var w in work) if (!EditorSceneManager.SaveScene(w.scene, w.path)) throw new IOException("씬 저장 실패: " + w.path);
                if (showDialog) EditorUtility.DisplayDialog("재질 복구 완료", "실내 액자·추가 일러스트·소품 재질과 관람 UI를 복구했습니다.\nOutside는 기존 배치 코드로 재질과 메시를 다시 생성했습니다.\n\n액자 원본 그림, E 감상창 내용, 관람 기록과 이동 속도를 유지합니다.\n변경 전 씬: " + folder + "/Backups", "확인");
            }
            catch (Exception error)
            {
                if (mutated) foreach (var w in work.Where(w => !string.IsNullOrEmpty(w.backup)))
                {
                    try
                    {
                        if (w.scene.IsValid() && w.scene.isLoaded) EditorSceneManager.CloseScene(w.scene, true);
                        w.scene = EditorSceneManager.OpenScene(w.backup, OpenSceneMode.Additive);
                        if (!EditorSceneManager.SaveScene(w.scene, w.path)) throw new IOException("복원 저장 실패");
                    }
                    catch (Exception restore) { Debug.LogError("복구 전 백업을 직접 확인해 주세요: " + w.backup + "\n" + restore.Message); }
                }
                if (!showDialog) throw;
                Debug.LogException(error); EditorUtility.DisplayDialog("복구 중단", error.Message + "\n\n원본 씬 백업: " + folder + "/Backups", "확인");
            }
            finally
            {
                var restore = SceneManager.GetSceneByPath(previousPath);
                if (restore.IsValid() && restore.isLoaded) SceneManager.SetActiveScene(restore);
                else if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                foreach (var w in work.Where(w => !w.loaded)) if (w.scene.IsValid() && w.scene.isLoaded && SceneManager.sceneCount > 1) EditorSceneManager.CloseScene(w.scene, true);
            }
        }
        private static GameObject Root(Scene scene, string name) => scene.GetRootGameObjects().FirstOrDefault(g => g.name == name && g.activeSelf);
        internal static DarkGalleryVisitor Visitor(Scene scene)
        {
            var visitor = DarkGalleryInstaller.All<DarkGalleryVisitor>(scene).SingleOrDefault(v => v.enabled && v.gameObject.activeInHierarchy);
            if (visitor == null) throw new InvalidOperationException(scene.name + "의 기존 관람 컨트롤러를 찾지 못했습니다."); return visitor;
        }
        private static void BindHUD(Scene scene, Transform root, GalleryVisitCatalog catalog, TMP_FontAsset font)
        {
            var visitor = Visitor(scene);
            if (visitor.hud != null) visitor.hud.gameObject.SetActive(false);
            visitor.hud = GalleryHUDBuilder.Build(root, catalog, font);
            visitor.hud.summaryPanel = visitor.hud.transform.Find("Visit summary").gameObject;
            visitor.hud.SetExhibitionVisible(false); visitor.hud.SetList(false); EditorUtility.SetDirty(visitor);
        }
        private static TMP_FontAsset CreateFont(string folder)
        {
            var source = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/NEXONLv1GothicRegular.ttf");
            if (source == null) throw new InvalidOperationException("기존 한국어 글꼴 파일이 없습니다.");
            var font = TMP_FontAsset.CreateFontAsset(source, 48, 6, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
            font.name = "Recovered gallery Korean UI"; font.isMultiAtlasTexturesEnabled = true;
            font.TryAddCharacters("원화기록관람미완료전시작품안내마우스이동읽기닫기일러스트합수녀악실험쥐동양풍강시고딕판타지사제다크현대전투요원중세해도인설정과안드로이드메이드부적등성물함봉헌배장치트롤리바깥뜰0123456789EWASDTabF1Esc ·/[]←→");
            AssetDatabase.CreateAsset(font, folder + "/KoreanUI.asset");
            font.material.hideFlags = HideFlags.None; AssetDatabase.AddObjectToAsset(font.material, font);
            foreach (var atlas in font.atlasTextures) { atlas.hideFlags = HideFlags.None; AssetDatabase.AddObjectToAsset(atlas, font); }
            EditorUtility.SetDirty(font); return font;
        }
        private static void RecoverVisibleAssets(Scene scene, DarkArt art, RecoveryMaterials materials)
        {
            foreach (var text in DarkGalleryInstaller.All<TMP_Text>(scene).Where(t => t.gameObject.activeInHierarchy))
                if (text.font == null || text.fontSharedMaterial == null) { text.font = art.font; text.fontSharedMaterial = art.font.material; EditorUtility.SetDirty(text); }
            foreach (var filter in DarkGalleryInstaller.All<MeshFilter>(scene).Where(f => f.gameObject.activeInHierarchy && f.sharedMesh == null))
            {
                var source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(filter);
                if (source != null) { filter.sharedMesh = source.sharedMesh; EditorUtility.SetDirty(filter); }
            }
            foreach (var renderer in DarkGalleryInstaller.All<Renderer>(scene).Where(r => r.enabled && r.gameObject.activeInHierarchy))
            {
                if (renderer.GetComponent<TMP_Text>() != null) continue;
                var source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(renderer);
                var values = renderer.sharedMaterials; bool changed = false;
                for (int i = 0; i < values.Length; i++)
                {
                    var before = values[i];
                    if (before == null && source != null && source.sharedMaterials.Length > i) values[i] = source.sharedMaterials[i];
                    if (values[i] == null)
                    {
                        switch (renderer.name)
                        {
                            case "Metal backing": case "Frame stile": case "Frame rail": values[i] = art.brass; break;
                            case "Black enamel": case "Frame backing": values[i] = art.iron; break;
                        }
                        if (renderer is ParticleSystemRenderer) values[i] = art.particles;
                    }
                    values[i] = materials.Compatible(values[i]); changed |= values[i] != before;
                }
                if (changed) { renderer.sharedMaterials = values; EditorUtility.SetDirty(renderer); PrefabUtility.RecordPrefabInstancePropertyModifications(renderer); }
            }
        }
        internal static void Validate(Scene scene)
        {
            var failures = new List<string>();
            foreach (var renderer in DarkGalleryInstaller.All<Renderer>(scene).Where(r => r.enabled && r.gameObject.activeInHierarchy))
            {
                if (renderer.GetComponent<TMP_Text>() != null) continue;
                if (renderer is ParticleSystemRenderer particle && particle.renderMode == ParticleSystemRenderMode.None) continue;
                var materials = renderer.sharedMaterials;
                if (materials.Length == 0 || materials.Any(m => m == null || m.shader == null || m.shader.name == "Hidden/InternalErrorShader" || !m.shader.isSupported))
                    failures.Add("재질: " + renderer.name);
                var filter = renderer.GetComponent<MeshFilter>(); if (filter != null && filter.sharedMesh == null) failures.Add("메시: " + renderer.name);
            }
            var visitor = Visitor(scene);
            if (visitor.hud == null || visitor.hud.catalog == null || visitor.hud.counter.font == null) failures.Add("관람 UI");
            if (failures.Count > 0) throw new InvalidOperationException(scene.name + "에 복구하지 못한 연결이 있습니다:\n" + string.Join("\n", failures.Take(12)));
        }
        private static int ThemeOrder(string theme)
        { switch (theme) { case "Jiangshi": return 0; case "Priest": return 1; case "Demon": return 2; case "Agent": return 3; case "Nun": return 4; case "Marine": return 5; case "Maid": return 6; default: return 7; } }
        private static void EnsureFolder(string path)
        { if (AssetDatabase.IsValidFolder(path)) return; int i = path.LastIndexOf('/'); EnsureFolder(path.Substring(0, i)); AssetDatabase.CreateFolder(path.Substring(0, i), path.Substring(i + 1)); }
        private static void OutsideLighting(Scene scene, Transform root, DarkArt art, Camera camera, float unit)
        {
            foreach (var volume in DarkGalleryInstaller.All<Volume>(scene).Where(v => v.isGlobal && !v.transform.IsChildOf(root))) volume.enabled = false;
            foreach (var light in DarkGalleryInstaller.All<Light>(scene).Where(l => !l.transform.IsChildOf(root))) light.enabled = false;
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = DarkArt.Hex("#354052");
            RenderSettings.ambientEquatorColor = DarkArt.Hex("#222C38"); RenderSettings.ambientGroundColor = DarkArt.Hex("#171A20"); RenderSettings.ambientIntensity = 1;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = DarkArt.Hex("#151E29");
            RenderSettings.fogStartDistance = unit * 12; RenderSettings.fogEndDistance = unit * 30;
            RenderSettings.skybox = null; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = DarkArt.Hex("#101722");
            var moon = art.Group("Cold moonlight", root).AddComponent<Light>(); moon.type = LightType.Directional; moon.color = DarkArt.Hex("#A6B9D5"); moon.intensity = .38f;
            moon.transform.rotation = Quaternion.Euler(32, -31, 0); moon.shadows = LightShadows.Soft; moon.shadowStrength = .65f; RenderSettings.sun = moon;
            var data = camera.GetComponent<UniversalAdditionalCameraData>() ?? camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true; data.volumeLayerMask |= 1; camera.allowHDR = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, art.folder + "/RecoveredOutsideGrade.asset");
            profile.Add<Tonemapping>(true).mode.value = TonemappingMode.Neutral;
            var bloom = profile.Add<Bloom>(true); bloom.threshold.value = 1.3f; bloom.intensity.value = .13f; bloom.scatter.value = .42f;
            var color = profile.Add<ColorAdjustments>(true); color.contrast.value = 7; color.saturation.value = -8;
            var vignette = profile.Add<Vignette>(true); vignette.intensity.value = .14f; vignette.smoothness.value = .55f;
            foreach (var effect in profile.components) AssetDatabase.AddObjectToAsset(effect, profile);
            var volumeNew = art.Group("Scene grading", root).AddComponent<Volume>(); volumeNew.isGlobal = true; volumeNew.priority = 30; volumeNew.sharedProfile = profile;
            EditorUtility.SetDirty(profile);
        }
    }
}
