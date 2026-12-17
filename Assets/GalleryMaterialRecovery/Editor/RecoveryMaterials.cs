using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace GalleryMaterialRecovery
{
    internal sealed class RecoveryMaterials
    {
        private readonly string folder;
        private readonly Dictionary<Material, Material> converted = new Dictionary<Material, Material>();
        internal RecoveryMaterials(string folder) { this.folder = folder; }
        internal static bool Artwork(Material source)
        {
            if (source == null) return false;
            string shader = source.shader != null ? source.shader.name : "";
            return shader == "CharacterGallery/Artwork" || source.name.StartsWith("Artwork_", StringComparison.Ordinal);
        }
        internal Material Compatible(Material source)
        {
            if (source == null) return null;
            if (converted.TryGetValue(source, out var cached)) return cached;
            string shader = source.shader != null ? source.shader.name : "";
            bool art = Artwork(source), unlit = art || shader.StartsWith("Unlit/", StringComparison.Ordinal);
            bool supportedLegacy = shader == "Standard" || shader == "Standard (Specular setup)" || shader.StartsWith("Legacy Shaders/", StringComparison.Ordinal);
            if (!unlit && !supportedLegacy) return source;
            Shader target = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            if (target == null) throw new InvalidOperationException("URP 기본 셰이더를 찾지 못했습니다.");
            var result = new Material(target) { name = source.name + " Recovered URP", enableInstancing = true };
            string map = source.HasProperty("_BaseMap") && source.GetTexture("_BaseMap") != null ? "_BaseMap" : "_MainTex";
            if (source.HasProperty(map))
            { result.SetTexture("_BaseMap", source.GetTexture(map)); result.SetTextureScale("_BaseMap", source.GetTextureScale(map)); result.SetTextureOffset("_BaseMap", source.GetTextureOffset(map)); }
            result.SetColor("_BaseColor", source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white);
            float mode = source.HasProperty("_Mode") ? source.GetFloat("_Mode") : 0;
            bool cutout = art || mode == 1 || shader.Contains("Cutout") || shader.Contains("Cutoff");
            bool transparent = !cutout && (mode >= 2 || shader.Contains("Transparent"));
            result.SetFloat("_Cull", art ? 0 : source.HasProperty("_Cull") ? source.GetFloat("_Cull") : 2);
            if (cutout)
            {
                result.SetFloat("_AlphaClip", 1); result.SetFloat("_Cutoff", source.HasProperty("_Cutoff") ? source.GetFloat("_Cutoff") : .25f);
                result.EnableKeyword("_ALPHATEST_ON"); result.SetOverrideTag("RenderType", "TransparentCutout"); result.renderQueue = (int)RenderQueue.AlphaTest;
            }
            if (transparent)
            {
                result.SetFloat("_Surface", 1); result.SetFloat("_Blend", 0); result.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                result.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); result.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                result.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); result.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                result.SetFloat("_ZWrite", 0); result.SetOverrideTag("RenderType", "Transparent"); result.renderQueue = (int)RenderQueue.Transparent;
                result.SetShaderPassEnabled("ShadowCaster", false);
            }
            if (!unlit)
            {
                result.SetFloat("_Metallic", source.HasProperty("_Metallic") ? source.GetFloat("_Metallic") : 0);
                result.SetFloat("_Smoothness", source.HasProperty("_Glossiness") ? source.GetFloat("_Glossiness") : .2f);
                CopyMap(source, result, "_BumpMap", "_NORMALMAP"); CopyMap(source, result, "_MetallicGlossMap", "_METALLICSPECGLOSSMAP");
                CopyMap(source, result, "_OcclusionMap", "_OCCLUSIONMAP"); CopyMap(source, result, "_EmissionMap", null);
                if (source.HasProperty("_BumpScale")) result.SetFloat("_BumpScale", source.GetFloat("_BumpScale"));
                if (source.IsKeywordEnabled("_EMISSION") && source.HasProperty("_EmissionColor"))
                { result.EnableKeyword("_EMISSION"); result.SetColor("_EmissionColor", source.GetColor("_EmissionColor")); }
            }
            AssetDatabase.CreateAsset(result, folder + "/RecoveredMaterial_" + converted.Count.ToString("000") + ".mat"); converted.Add(source, result); return result;
        }
        private static void CopyMap(Material from, Material to, string property, string keyword)
        {
            if (!from.HasProperty(property) || from.GetTexture(property) == null || !to.HasProperty(property)) return;
            to.SetTexture(property, from.GetTexture(property)); to.SetTextureScale(property, from.GetTextureScale(property)); to.SetTextureOffset(property, from.GetTextureOffset(property));
            if (keyword != null) to.EnableKeyword(keyword);
        }
    }
}
