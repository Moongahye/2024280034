using System;
using System.Collections.Generic;
using System.Linq;
using DarkGalleryUpgrade;
using DarkGalleryUpgrade.Editor;
using ExistingGalleryFix;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GalleryMaterialRecovery
{
    internal static class RecoveryFrames
    {
        internal static int Restore(Scene scene, RecoveryMaterials materials, string knownBackup)
        {
            string backupPath = AssetDatabase.LoadAssetAtPath<SceneAsset>(knownBackup) != null ? knownBackup :
                AssetDatabase.FindAssets("t:Scene", new[] { "Assets/GalleryWorldPolish/Backups", "Assets/GalleryInteractionFix/Backups" }.Where(AssetDatabase.IsValidFolder).ToArray())
                .Select(AssetDatabase.GUIDToAssetPath).Where(p => p.Contains("mungahye_before_")).OrderBy(p => p, StringComparer.Ordinal).FirstOrDefault();
            Scene preview = default; MeshRenderer[] original = new MeshRenderer[0]; int restored = 0;
            try
            {
                if (!string.IsNullOrEmpty(backupPath)) { preview = EditorSceneManager.OpenPreviewScene(backupPath); original = DarkGalleryInstaller.All<MeshRenderer>(preview).ToArray(); }
                foreach (var record in DarkGalleryInstaller.All<GalleryArtworkRecord>(scene).Where(r => r.gameObject.activeInHierarchy && !r.stableId.Contains(":illustration:")))
                {
                    foreach (var renderer in record.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        string id = Id(renderer), hierarchy = Path(renderer.transform);
                        var matches = original.Where(r => id != null && Id(r) == id).ToArray();
                        if (matches.Length != 1) matches = original.Where(r => Path(r.transform) == hierarchy).ToArray();
                        var source = matches.Length == 1 ? matches[0] : PrefabUtility.GetCorrespondingObjectFromOriginalSource(renderer);
                        if (source == null) continue;
                        bool artwork = source.sharedMaterials.Any(RecoveryMaterials.Artwork);
                        bool missing = renderer.sharedMaterials.Length == 0 || renderer.sharedMaterials.Any(m => m == null);
                        if (!artwork && !missing) continue;
                        if (source.sharedMaterials.Any(m => m == null)) throw new InvalidOperationException("액자의 원본 재질도 누락되어 있습니다: " + hierarchy);
                        renderer.sharedMaterials = source.sharedMaterials.Select(materials.Compatible).ToArray();
                        if (artwork) { renderer.transform.localScale = source.transform.localScale; restored++; }
                        EditorUtility.SetDirty(renderer); EditorUtility.SetDirty(renderer.transform);
                        PrefabUtility.RecordPrefabInstancePropertyModifications(renderer); PrefabUtility.RecordPrefabInstancePropertyModifications(renderer.transform);
                    }
                }
            }
            finally { if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview); }
            return restored;
        }
        internal static void Supplemental(Scene scene, DarkArt art)
        {
            foreach (var record in DarkGalleryInstaller.All<GalleryArtworkRecord>(scene).Where(r => r.gameObject.activeInHierarchy && r.stableId.Contains(":illustration:")))
            {
                var target = record.GetComponent<GalleryTarget>();
                if (target == null || target.images == null || target.images.Length == 0 || target.images[0] == null)
                    throw new InvalidOperationException("추가 일러스트 파일이 복구되지 않았습니다: " + record.displayTitle);
                var picture = record.transform.Find("Original illustration");
                if (picture == null) throw new InvalidOperationException("추가 일러스트 표시판을 찾지 못했습니다: " + record.displayTitle);
                var material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = record.displayTitle + " Recovered" };
                material.SetTexture("_BaseMap", target.images[0]); material.SetColor("_BaseColor", Color.white); material.SetFloat("_Cull", 0);
                AssetDatabase.CreateAsset(material, AssetDatabase.GenerateUniqueAssetPath(art.folder + "/Illustration_" + record.theme + ".mat"));
                picture.GetComponent<MeshRenderer>().sharedMaterial = material;
            }
        }
        private static string Id(UnityEngine.Object obj)
        { var id = GlobalObjectId.GetGlobalObjectIdSlow(obj); return id.targetObjectId == 0 ? null : id.targetObjectId + ":" + id.targetPrefabId; }
        private static string Path(Transform value)
        {
            var names = new List<string>();
            for (var t = value; t != null; t = t.parent)
            { int n = 0; if (t.parent != null) for (int i = 0; i < t.GetSiblingIndex(); i++) if (t.parent.GetChild(i).name == t.name) n++; names.Add(t.name + "[" + n + "]"); }
            names.Reverse(); return string.Join("/", names);
        }
    }
}
