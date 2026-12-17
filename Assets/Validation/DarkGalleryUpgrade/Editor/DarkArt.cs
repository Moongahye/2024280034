using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace DarkGalleryUpgrade.Editor
{
    internal sealed class DarkArt
    {
        internal readonly string folder;
        internal readonly TMPro.TMP_FontAsset font;
        internal readonly Material stone, iron, brass, wood, velvet, ash, particles;
        private int meshIndex;
        internal const string Props = "Assets/Character_Gallery_3D_Props_REFINED/Prefabs/";
        internal const string Dungeon = "Assets/Multistory Dungeons 2/Meshes/SRC_Props/";
        internal const string Decor = "Assets/GalleryDecorPack/Assets/GalleryDecor/Generated 1/Props/";
        internal DarkArt(string folder, TMPro.TMP_FontAsset font)
        {
            this.folder = folder; this.font = font;
            stone = Textured("Weathered limestone", "M_YFAM_BricksWeathered", "#697078", 2.5f);
            ash = Textured("Worn paving", "M_YFAM_TilesWorn", "#797B7A", 3);
            wood = Textured("Smoked walnut", "M_YFAM_WoodFlooring", "#75695D", 2);
            iron = Solid("Blackened iron", "#252B30", .65f, .24f);
            brass = Solid("Tarnished brass", "#88724A", .67f, .28f);
            velvet = Solid("Oxblood cloth", "#38212B", 0, .12f);
            particles = ParticleMaterial();
        }
        internal static Color Hex(string html) { ColorUtility.TryParseHtmlString(html, out var c); return c; }
        internal Material Solid(string name, string color, float metal, float smooth)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, enableInstancing = true };
            m.SetColor("_BaseColor", Hex(color)); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth);
            AssetDatabase.CreateAsset(m, AssetDatabase.GenerateUniqueAssetPath(folder + "/" + name + ".mat")); return m;
        }
        private Material Textured(string name, string source, string color, float tiling)
        {
            var old = AssetDatabase.LoadAssetAtPath<Material>("Assets/YughuesFreeArchitecturalMaterials/Materials/" + source + ".mat");
            if (old == null) throw new InvalidOperationException("기존 재질을 찾지 못했습니다: " + source);
            var m = Solid(name, color, 0, .2f);
            Texture albedo = old.HasProperty("_BaseMap") ? old.GetTexture("_BaseMap") : old.mainTexture;
            if (albedo != null) m.SetTexture("_BaseMap", albedo);
            if (old.HasProperty("_BumpMap") && old.GetTexture("_BumpMap") != null)
            { m.SetTexture("_BumpMap", old.GetTexture("_BumpMap")); m.SetFloat("_BumpScale", .55f); m.EnableKeyword("_NORMALMAP"); }
            m.SetTextureScale("_BaseMap", Vector2.one * tiling); EditorUtility.SetDirty(m); return m;
        }
        internal GameObject Group(string name, Transform parent, Vector3 pos = default, float yaw = 0)
        { var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localRotation = Quaternion.Euler(0, yaw, 0); return g; }
        internal GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material material, bool solid = false)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = name; g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid) Object.DestroyImmediate(g.GetComponent<Collider>()); g.isStatic = true; return g;
        }
        internal GameObject Mesh(string name, Transform parent, Vector3 pos, Mesh mesh, Material material)
        {
            AssetDatabase.CreateAsset(mesh, folder + "/Detail_" + (++meshIndex).ToString("000") + ".asset");
            var g = Group(name, parent, pos); g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = material; g.isStatic = true; return g;
        }
        internal static Bounds BoundsOf(GameObject g)
        {
            var renderers = g.GetComponentsInChildren<Renderer>(true).Where(r => !(r is ParticleSystemRenderer)).ToArray();
            if (renderers.Length == 0) return new Bounds(g.transform.position, Vector3.zero);
            var bounds = renderers[0].bounds; foreach (var r in renderers.Skip(1)) bounds.Encapsulate(r.bounds); return bounds;
        }
        internal GameObject Model(string path, string name, Transform parent, Vector3 feet, float height, float yaw = 0)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (source == null) throw new InvalidOperationException("기존 배치물 에셋을 찾지 못했습니다: " + path);
            var g = (GameObject)PrefabUtility.InstantiatePrefab(source, parent); g.name = name;
            g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            foreach (var c in g.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var l in g.GetComponentsInChildren<Light>(true)) l.enabled = false;
            foreach (var renderer in g.GetComponentsInChildren<Renderer>(true)) renderer.sharedMaterials = renderer.sharedMaterials.Select(Compatible).ToArray();
            var bounds = BoundsOf(g); if (bounds.size.y < .0001f) throw new InvalidOperationException("배치물 높이를 확인해 주세요: " + path);
            g.transform.localScale *= height * Mathf.Abs(parent.lossyScale.y) / bounds.size.y;
            bounds = BoundsOf(g); g.transform.position += parent.TransformPoint(feet) - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            return g;
        }
        internal Light Light(string name, Transform parent, Vector3 pos, Color color, float range, float intensity, Vector3? aim = null)
        {
            var l = Group(name, parent, pos).AddComponent<Light>(); l.type = aim.HasValue ? LightType.Spot : LightType.Point;
            l.color = color; l.range = range * Mathf.Max(parent.lossyScale.x, parent.lossyScale.y, parent.lossyScale.z);
            l.intensity = intensity; l.shadows = LightShadows.None; l.renderMode = LightRenderMode.Auto;
            if (aim.HasValue) { l.spotAngle = 66; l.innerSpotAngle = 32; l.transform.localRotation = Quaternion.LookRotation(aim.Value - pos); }
            return l;
        }
        internal void Vfx(string name, Transform parent, Vector3 pos, Vector3 area, Color color, float rate, float life, float size, float drift)
        {
            var g = Group(name, parent, pos); var ps = g.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.playOnAwake = true; main.duration = 12; main.startLifetime = new ParticleSystem.MinMaxCurve(life * .65f, life);
            main.startSpeed = 0; main.startSize = new ParticleSystem.MinMaxCurve(size * .5f, size); main.startColor = color;
            main.maxParticles = Mathf.CeilToInt(rate * life) + 8; main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy; main.cullingMode = ParticleSystemCullingMode.PauseAndCatchup;
            var emission = ps.emission; emission.enabled = true; emission.rateOverTime = rate;
            var shape = ps.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = area;
            var velocity = ps.velocityOverLifetime; velocity.enabled = true; velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = new ParticleSystem.MinMaxCurve(-.018f, .028f); velocity.y = new ParticleSystem.MinMaxCurve(drift * .5f, drift); velocity.z = new ParticleSystem.MinMaxCurve(-.015f, .024f);
            var over = ps.colorOverLifetime; over.enabled = true;
            var gradient = new Gradient(); gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.8f, .18f), new GradientAlphaKey(.65f, .65f), new GradientAlphaKey(0, 1) }); over.color = gradient;
            var sizeOver = ps.sizeOverLifetime; sizeOver.enabled = true; sizeOver.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .4f, 1, 1));
            var renderer = g.GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial = particles; renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false; renderer.maxParticleSize = .1f;
        }
        internal GameObject Sign(string name, Transform parent, Vector3 pos, float yaw, Vector2 size, string text)
        {
            var g = Group(name, parent, pos, yaw);
            Box("Metal backing", g.transform, Vector3.zero, new Vector3(size.x + .05f, size.y + .05f, .08f), brass);
            Box("Black enamel", g.transform, new Vector3(0, 0, .045f), new Vector3(size.x, size.y, .025f), iron);
            var label = Group("Lettering", g.transform, new Vector3(0, 0, .066f), 180).AddComponent<TMPro.TextMeshPro>();
            label.font = font; label.text = text; label.fontSize = 6; label.enableAutoSizing = true; label.fontSizeMin = 1; label.fontSizeMax = Mathf.Max(6, size.y * 8);
            label.color = Hex("#DDD4C2"); label.alignment = TMPro.TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta = new Vector2(size.x - .12f, size.y - .08f); return g;
        }

        private readonly Dictionary<Material, Material> compatibleMaterials = new Dictionary<Material, Material>();
        private Material Compatible(Material source)
        {
            if (source == null || source.shader == null) return source;
            string shaderName = source.shader.name;
            if (!(shaderName == "Standard" || shaderName.StartsWith("Legacy Shaders/", StringComparison.Ordinal))) return source;
            if (compatibleMaterials.TryGetValue(source, out var existing)) return existing;
            var result = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = source.name + " URP", enableInstancing = true };
            result.SetColor("_BaseColor", source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white);
            if (source.mainTexture != null) { result.SetTexture("_BaseMap", source.mainTexture); result.SetTextureScale("_BaseMap", source.mainTextureScale); result.SetTextureOffset("_BaseMap", source.mainTextureOffset); }
            result.SetFloat("_Metallic", source.HasProperty("_Metallic") ? source.GetFloat("_Metallic") : 0);
            result.SetFloat("_Smoothness", source.HasProperty("_Glossiness") ? source.GetFloat("_Glossiness") : .2f);
            if (source.HasProperty("_BumpMap") && source.GetTexture("_BumpMap") != null)
            { result.SetTexture("_BumpMap", source.GetTexture("_BumpMap")); result.EnableKeyword("_NORMALMAP"); }
            if (source.IsKeywordEnabled("_EMISSION") && source.HasProperty("_EmissionColor"))
            { result.EnableKeyword("_EMISSION"); result.SetColor("_EmissionColor", source.GetColor("_EmissionColor")); }
            float mode = source.HasProperty("_Mode") ? source.GetFloat("_Mode") : 0;
            if (mode == 1)
            { result.SetFloat("_AlphaClip", 1); result.SetFloat("_Cutoff", source.HasProperty("_Cutoff") ? source.GetFloat("_Cutoff") : .5f); result.EnableKeyword("_ALPHATEST_ON"); }
            if (mode >= 2)
            {
                result.SetFloat("_Surface", 1); result.SetFloat("_Blend", 0);
                result.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); result.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                result.SetFloat("_ZWrite", 0); result.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); result.SetOverrideTag("RenderType", "Transparent");
                result.renderQueue = (int)RenderQueue.Transparent;
            }
            AssetDatabase.CreateAsset(result, AssetDatabase.GenerateUniqueAssetPath(folder + "/PropMaterial_" + compatibleMaterials.Count.ToString("000") + ".mat"));
            compatibleMaterials.Add(source, result); return result;
        }

        private Material ParticleMaterial()
        {
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false) { name = "Soft atmospheric falloff", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[64 * 64];
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            { float d = new Vector2((x - 31.5f) / 31.5f, (y - 31.5f) / 31.5f).magnitude; pixels[y * 64 + x] = new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - d), 2)); }
            tex.SetPixels(pixels); tex.Apply(); AssetDatabase.CreateAsset(tex, folder + "/AtmosphereFalloff.asset");
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit"); if (shader == null) throw new InvalidOperationException("URP particle shader is missing.");
            var mat = new Material(shader) { name = "Subtle atmosphere", renderQueue = (int)RenderQueue.Transparent };
            mat.SetTexture("_BaseMap", tex); mat.SetColor("_BaseColor", Color.white); mat.SetFloat("_Surface", 1); mat.SetFloat("_Blend", 0);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); mat.SetFloat("_ZWrite", 0); mat.SetFloat("_Cull", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); mat.SetOverrideTag("RenderType", "Transparent");
            AssetDatabase.CreateAsset(mat, folder + "/Atmosphere.mat"); return mat;
        }
    }
}
