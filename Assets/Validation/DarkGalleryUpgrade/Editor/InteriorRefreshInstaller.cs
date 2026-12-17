using System;
using System.IO;
using System.Linq;
using ExistingGalleryFix;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DarkGalleryUpgrade.Editor
{
    public static class InteriorRefreshInstaller
    {
        private const string ScenePath = "Assets/Scene/mungahye.unity";
        private const string Folder = "Assets/DarkGalleryUpgrade";
        [MenuItem("Tools/Portfolio Gallery/Refresh Interior Only", priority = 110)]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            { EditorUtility.DisplayDialog("실내 전시관 수정", "Play와 스크립트 컴파일이 끝난 뒤 실행해 주세요.", "확인"); return; }
            Scene previous = SceneManager.GetActiveScene(); string previousPath = previous.path;
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool alreadyLoaded = scene.IsValid() && scene.isLoaded, mutated = false;
            string backup = null;
            try
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) throw new InvalidOperationException("mungahye 씬을 찾지 못했습니다.");
                if (!alreadyLoaded) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                SceneManager.SetActiveScene(scene);
                if (DarkGalleryInstaller.All<GalleryInteriorRefreshReceipt>(scene).Any(r => r.version >= 3))
                { EditorUtility.DisplayDialog("이미 적용됨", "실내 수정이 이미 적용되어 있습니다. 소품과 조명을 중복 생성하지 않았습니다.", "확인"); return; }
                var original = DarkGalleryInstaller.All<DarkGalleryReceipt>(scene).FirstOrDefault(r => r.name == "DARK_GALLERY__Interior");
                var wing = DarkGalleryInstaller.All<Transform>(scene).FirstOrDefault(t => t.name == "NEW_WING__LibraryGallery");
                var visitor = DarkGalleryInstaller.All<DarkGalleryVisitor>(scene).SingleOrDefault(v => v.gameObject.activeInHierarchy && v.enabled);
                if (original == null || wing == null || visitor == null || visitor.hud == null || visitor.hud.counter == null)
                    throw new InvalidOperationException("기존 DarkGalleryUpgrade V2가 적용된 실내 씬이 필요합니다. 기존 폴더에 이번 소스를 덮어 넣어 주세요.");
                var frames = GalleryFrameRestore.Plan(scene, original.backupScene);
                var artworks = DarkGalleryInstaller.All<GalleryTarget>(scene).Where(t => t.gameObject.activeInHierarchy && t.kind == GalleryTargetKind.Artwork).ToArray();
                var readerBefore = artworks.ToDictionary(t => t, t => EditorJsonUtility.ToJson(t));
                var recordsBefore = artworks.ToDictionary(t => t, t => EditorJsonUtility.ToJson(t.GetComponent<GalleryArtworkRecord>()));
                string run = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
                string generated = Folder + "/Generated/InteriorRefresh_" + run;
                EnsureFolder(Folder + "/Backups"); EnsureFolder(generated);
                backup = Folder + "/Backups/mungahye_before_interior_refresh_" + run + ".unity";
                if (!EditorSceneManager.SaveScene(scene, backup, true)) throw new IOException("실내 씬 백업 저장에 실패했습니다.");
                mutated = true;
                EditorUtility.DisplayProgressBar("실내 전시관 수정", "원래 액자 복원 · 소품과 조명 배치", .3f);
                GalleryFrameRestore.Apply(frames);
                var art = new DarkArt(generated, visitor.hud.counter.font);
                var root = art.Group("INTERIOR_REFRESH__V3", null);
                var receipt = root.AddComponent<GalleryInteriorRefreshReceipt>();
                receipt.backupScene = backup; receipt.generatedAssets = generated; receipt.restoredFrames = frames.Count;
                var kept = art.Group("Preserved supplemental illustrations", root.transform).transform;
                var oldExhibits = original.transform.Find("02_Individual_exhibits");
                if (oldExhibits != null)
                {
                    foreach (var extra in oldExhibits.GetComponentsInChildren<GalleryArtworkRecord>(true).Where(r => r.stableId.Contains(":illustration:")).ToArray())
                        extra.transform.SetParent(kept, true);
                    foreach (var label in oldExhibits.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Illustration label").ToArray())
                        label.SetParent(kept, true);
                    oldExhibits.gameObject.SetActive(false);
                }
                var oldShell = original.transform.Find("01_Architecture"); if (oldShell != null) oldShell.gameObject.SetActive(false);
                var area = root.AddComponent<GalleryExhibitionArea>(); area.coordinateSpace = wing;
                var summary = visitor.hud.transform.Find("Visit summary");
                if (summary != null) { visitor.hud.summaryPanel = summary.gameObject; summary.gameObject.SetActive(false); }
                visitor.hud.SetList(false);
                float unit = Mathf.Max(Mathf.Abs(wing.lossyScale.x), Mathf.Abs(wing.lossyScale.z));
                InteriorRefreshDesign.Build(scene, root.transform, wing, art, unit, artworks, visitor.bridge.viewCamera);
                receipt.interactiveProps = root.GetComponentsInChildren<GalleryExhibitControl>(true).Length;
                if (receipt.interactiveProps != 8) throw new InvalidOperationException("캐릭터별 상호작용 소품 8개를 확인하지 못했습니다.");
                foreach (var target in artworks)
                {
                    if (!target.gameObject.activeInHierarchy || readerBefore[target] != EditorJsonUtility.ToJson(target) || recordsBefore[target] != EditorJsonUtility.ToJson(target.GetComponent<GalleryArtworkRecord>()))
                        throw new InvalidOperationException("E 감상창 또는 관람 기록 변경이 감지되어 적용을 취소합니다: " + target.name);
                }
                EditorUtility.SetDirty(visitor.hud); EditorUtility.SetDirty(receipt);
                AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("실내 씬 저장에 실패했습니다.");
                Debug.Log("Interior Refresh V3: restored frames=" + frames.Count + ", interactive props=" + receipt.interactiveProps + ". Only " + ScenePath + " saved.");
                EditorUtility.DisplayDialog("실내 수정 완료", "원래 액자 이미지·비율을 복원했습니다.\n실내 기본 조명과 작품 조명, 캐릭터별 E 소품 8개를 배치했습니다.\n입장 전 관람 목록을 숨깁니다.\n\nOutside 디자인과 E 감상창, 관람 기록, 이동 속도는 유지됩니다.\nPlay에서 실제 밝기와 동선을 확인해 주세요.\n\n백업: " + backup, "확인");
            }
            catch (Exception error)
            {
                if (mutated && !string.IsNullOrEmpty(backup))
                {
                    try
                    {
                        if (scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
                        scene = EditorSceneManager.OpenScene(backup, OpenSceneMode.Additive);
                        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("복원 저장 실패");
                    }
                    catch (Exception restore) { Debug.LogError("백업을 직접 열어 복원해 주세요: " + backup + "\n" + restore.Message); }
                }
                Debug.LogException(error);
                EditorUtility.DisplayDialog("실내 수정 중단", error.Message + (backup == null ? "" : "\n\n변경 전 백업: " + backup), "확인");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                Scene restore = SceneManager.GetSceneByPath(previousPath);
                if (restore.IsValid() && restore.isLoaded) SceneManager.SetActiveScene(restore);
                else if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                if (!alreadyLoaded && scene.IsValid() && scene.isLoaded && SceneManager.sceneCount > 1) EditorSceneManager.CloseScene(scene, true);
            }
        }
        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int split = path.LastIndexOf('/'); EnsureFolder(path.Substring(0, split));
            AssetDatabase.CreateFolder(path.Substring(0, split), path.Substring(split + 1));
        }
    }
}
