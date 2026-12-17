using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DarkGalleryUpgrade.Editor
{
    internal static class GalleryFrameRestore
    {
        internal sealed class Frame
        {
            internal MeshRenderer renderer;
            internal Material[] materials;
            internal Vector3 scale;
        }
        internal static List<Frame> Plan(Scene scene, string backupPath)
        {
            var changed = DarkGalleryInstaller.All<MeshRenderer>(scene).Where(r => r.sharedMaterials.Any(IsReplacement)).ToArray();
            var result = new List<Frame>();
            if (changed.Length == 0) return result;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backupPath) == null)
                throw new InvalidOperationException("원래 액자 복원에 필요한 V2 이전 백업이 없습니다: " + backupPath);
            Scene backup = EditorSceneManager.OpenPreviewScene(backupPath);
            try
            {
                var originals = DarkGalleryInstaller.All<MeshRenderer>(backup).ToArray();
                foreach (var current in changed)
                {
                    string id = LocalId(current), path = Hierarchy(current.transform);
                    var matches = originals.Where(r => id != null && LocalId(r) == id).ToArray();
                    if (matches.Length != 1) matches = originals.Where(r => Hierarchy(r.transform) == path).ToArray();
                    MeshRenderer source = matches.Length == 1 ? matches[0] : null;
                    // The added Nun frame did not exist in the pre-V2 scene; use its untouched prefab mesh.
                    if (source == null) source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(current);
                    if (source == null || source.sharedMaterials.Any(IsReplacement) || source.sharedMaterials.Length != current.sharedMaterials.Length)
                        throw new InvalidOperationException("원본 액자를 안전하게 찾지 못했습니다: " + path + "\n아무 액자도 추측해서 바꾸지 않았습니다.");
                    var materials = current.sharedMaterials;
                    var originalMaterials = source.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++) if (IsReplacement(materials[i]))
                    {
                        if (originalMaterials[i] == null || string.IsNullOrEmpty(AssetDatabase.GetAssetPath(originalMaterials[i])))
                            throw new InvalidOperationException("액자 원본 재질 연결이 없습니다: " + path);
                        materials[i] = originalMaterials[i];
                    }
                    result.Add(new Frame { renderer = current, materials = materials, scale = source.transform.localScale });
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(backup); }
            return result;
        }
        internal static void Apply(List<Frame> frames)
        {
            foreach (var frame in frames)
            {
                frame.renderer.sharedMaterials = frame.materials;
                frame.renderer.transform.localScale = frame.scale;
                // No change to frame placement, orientation, reader images, text, or visit IDs.
                EditorUtility.SetDirty(frame.renderer); EditorUtility.SetDirty(frame.renderer.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(frame.renderer);
                PrefabUtility.RecordPrefabInstancePropertyModifications(frame.renderer.transform);
            }
        }
        private static bool IsReplacement(Material material)
            => material != null && material.name.EndsWith(" Main Illustration", StringComparison.Ordinal)
               && AssetDatabase.GetAssetPath(material).StartsWith("Assets/DarkGalleryUpgrade/Generated/", StringComparison.Ordinal);
        private static string LocalId(UnityEngine.Object obj)
        {
            var id = GlobalObjectId.GetGlobalObjectIdSlow(obj);
            return id.targetObjectId == 0 ? null : id.targetObjectId.ToString() + ":" + id.targetPrefabId;
        }
        private static string Hierarchy(Transform transform)
        {
            var names = new List<string>();
            for (var t = transform; t != null; t = t.parent)
            {
                int sameNameBefore = 0;
                if (t.parent != null) for (int i = 0; i < t.GetSiblingIndex(); i++) if (t.parent.GetChild(i).name == t.name) sameNameBefore++;
                names.Add(t.name + "[" + sameNameBefore + "]");
            }
            names.Reverse(); return string.Join("/", names);
        }
    }
}
