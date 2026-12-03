using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace GalleryDecor
{
    // Editor-only factory. All temporary objects live in a preview scene.
    public static class GalleryDecorBuilder
    {
        [Serializable] public class MaterialSpec
        { public string name, color; public float metallic, smoothness, alpha = 1, emission; }
        [Serializable] public class LightSpec
        { public Vector3 position, direction; public string color; public float intensity, range; public bool spot; }
        [Serializable] public class AssetSpec
        { public string id, label, group, pivot; public Vector3 size; public LightSpec[] lights; }
        [Serializable] public class Placement
        { public string group, asset; public Vector3 position; public float yaw; }
        [Serializable] public class Manifest
        { public MaterialSpec[] materials; public AssetSpec[] assets; public Placement[] placements; }

        [MenuItem("Tools/Gallery Decor/Build Props and Room Sets")]
        public static void BuildWithLights() { Build(true); }
        [MenuItem("Tools/Gallery Decor/Build Without Real Lights")]
        public static void BuildWithoutLights() { Build(false); }

        static void Build(bool addLights)
        {
            string root = FindRoot();
            var textAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(root + "/Config/GalleryDecor.json");
            if (!textAsset) throw new InvalidOperationException("GalleryDecor.json is missing.");
            var manifest = JsonUtility.FromJson<Manifest>(textAsset.text);
            if (manifest.assets == null || manifest.assets.Length != 14)
                throw new InvalidOperationException("Expected all 14 prop definitions.");
            var pipeline = GraphicsSettings.currentRenderPipeline;
            bool urp = pipeline != null && pipeline.GetType().Name.Contains("Universal");
            if (pipeline != null && !urp)
                throw new InvalidOperationException("Automatic setup targets Built-in and URP. For HDRP, import the FBX files and assign HDRP materials manually.");
            Shader shader = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard");
            if (!shader) throw new InvalidOperationException("Required Lit shader was not found.");

            string output = AssetDatabase.GenerateUniqueAssetPath(root + "/Generated");
            AssetDatabase.CreateFolder(root, Path.GetFileName(output));
            foreach (string sub in new[] { "Materials", "Props", "RoomSets" }) AssetDatabase.CreateFolder(output, sub);
            var materials = CreateMaterials(manifest, shader, urp, output);
            Scene preview = EditorSceneManager.NewPreviewScene();
            var prefabs = new Dictionary<string, GameObject>();
            try
            {
                foreach (var spec in manifest.assets)
                {
                    string path = root + "/Models/" + spec.id + ".fbx";
                    var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                    if (importer == null) throw new FileNotFoundException(path);
                    importer.importCameras = false; importer.importLights = false; importer.importAnimation = false;
                    importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                    importer.globalScale = 1; importer.useFileScale = true; importer.SaveAndReimport();
                    var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (!source) throw new InvalidOperationException("Model import failed: " + spec.id);
                    var raw = (GameObject)PrefabUtility.InstantiatePrefab(source, preview);
                    PrefabUtility.UnpackPrefabInstance(raw, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    NormalizeModel(raw);
                    var item = NewObject(spec.id, preview);
                    raw.name = "Geometry"; raw.transform.SetParent(item.transform, true);
                    try
                    {
                        foreach (var renderer in item.GetComponentsInChildren<MeshRenderer>(true))
                        {
                            var slots = renderer.sharedMaterials;
                            for (int i = 0; i < slots.Length; i++)
                            {
                                string key = slots[i] ? slots[i].name.Replace(" (Instance)", "") : "";
                                if (!materials.TryGetValue(key, out var replacement))
                                    throw new InvalidOperationException("Unknown material slot: " + key + " in " + spec.id);
                                slots[i] = replacement;
                            }
                            renderer.sharedMaterials = slots;
                        }
                        AddColliders(item, spec.id);
                        if (addLights && spec.lights != null)
                        {
                            foreach (var ls in spec.lights)
                            {
                                var lamp = NewObject(ls.spot ? "ExhibitSpotlight" : "DecorLight", preview);
                                lamp.transform.SetParent(item.transform, false); lamp.transform.localPosition = ls.position;
                                if (ls.spot) lamp.transform.localRotation = Quaternion.LookRotation(ls.direction.normalized);
                                var light = lamp.AddComponent<Light>(); light.type = ls.spot ? LightType.Spot : LightType.Point;
                                light.color = ParseColor(ls.color); light.intensity = ls.intensity; light.range = ls.range;
                                light.spotAngle = 65; light.shadows = LightShadows.None;
                                light.lightmapBakeType = LightmapBakeType.Realtime;
                            }
                        }
                        prefabs.Add(spec.id, Save(item, output + "/Props/" + spec.id + ".prefab"));
                    }
                    finally { UnityEngine.Object.DestroyImmediate(item); }
                }

                var groups = new Dictionary<string, GameObject>();
                foreach (string groupName in manifest.placements.Select(p => p.group).Distinct())
                {
                    var group = NewObject(groupName + "_Decor", preview);
                    try
                    {
                        foreach (var p in manifest.placements.Where(p => p.group == groupName))
                        {
                            var obj = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[p.asset], preview);
                            obj.transform.SetParent(group.transform, false);
                            obj.transform.localPosition = p.position;
                            obj.transform.localRotation = Quaternion.Euler(0, p.yaw, 0);
                        }
                        groups.Add(groupName, Save(group, output + "/RoomSets/" + groupName + "_Decor.prefab"));
                    }
                    finally { UnityEngine.Object.DestroyImmediate(group); }
                }
                var layout = NewObject("ReferenceLayout_DecorationOnly", preview);
                try
                {
                    var offsets = new Dictionary<string, Vector3>
                    {
                        { "Entrance", new Vector3(0,0,-3.45f) }, { "MainGallery", new Vector3(0,0,6.05f) },
                        { "Corridor", Vector3.zero }, { "Marine06", new Vector3(-3.2f,0,-.15f) },
                        { "Maid08", new Vector3(3.2f,0,-.15f) }
                    };
                    foreach (var kv in groups)
                    {
                        var group = (GameObject)PrefabUtility.InstantiatePrefab(kv.Value, preview);
                        group.transform.SetParent(layout.transform, false); group.transform.localPosition = offsets[kv.Key];
                    }
                    var result = Save(layout, output + "/ReferenceLayout_DecorationOnly.prefab");
                    AssetDatabase.SaveAssets(); Selection.activeObject = result; EditorGUIUtility.PingObject(result);
                }
                finally { UnityEngine.Object.DestroyImmediate(layout); }
                Debug.Log("Gallery Decor: 14 prop prefabs and 5 room groups created in " + output + ". Reference layout is approximate; align the room groups to your scene.");
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
        }

        static Dictionary<string, Material> CreateMaterials(Manifest manifest, Shader shader, bool urp, string output)
        {
            var result = new Dictionary<string, Material>();
            foreach (var spec in manifest.materials)
            {
                Color c = ParseColor(spec.color); c.a = spec.alpha;
                var m = new Material(shader) { name = spec.name, color = c };
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                m.SetFloat("_Metallic", spec.metallic);
                m.SetFloat(urp ? "_Smoothness" : "_Glossiness", spec.smoothness);
                if (spec.emission > 0)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", ParseColor(spec.color) * spec.emission);
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                }
                if (spec.alpha < .999f)
                {
                    m.SetOverrideTag("RenderType", "Transparent");
                    m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                    m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                    m.SetInt("_ZWrite", 0); m.renderQueue = (int)RenderQueue.Transparent;
                    if (urp)
                    {
                        m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0);
                        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                        m.SetShaderPassEnabled("ShadowCaster", false);
                    }
                    else
                    {
                        m.SetFloat("_Mode", 2); m.EnableKeyword("_ALPHABLEND_ON");
                        m.DisableKeyword("_ALPHATEST_ON"); m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    }
                }
                AssetDatabase.CreateAsset(m, output + "/Materials/" + spec.name + ".mat");
                result.Add(spec.name, m);
            }
            return result;
        }

        static void NormalizeModel(GameObject obj)
        {
            var transforms = obj.GetComponentsInChildren<Transform>(true);
            Func<string,Transform> find = name => transforms.FirstOrDefault(t => t.name == name);
            var origin=find("GD_ORIGIN"); var front=find("GD_FRONT"); var up=find("GD_UP"); var unit=find("GD_UNIT");
            if (!origin || !front || !up || !unit) throw new InvalidOperationException("Missing FBX orientation markers.");
            Vector3 o=origin.position, f=front.position-o, u=up.position-o;
            float meter=Vector3.Distance(unit.position,o);
            if (meter < .00001f) throw new InvalidOperationException("Invalid unit marker.");
            var correction=Quaternion.Inverse(Quaternion.LookRotation(-f.normalized,u.normalized));
            obj.transform.position-=o; obj.transform.rotation=correction*obj.transform.rotation; obj.transform.localScale/=meter;
            foreach (var t in new[]{origin,front,up,unit}) UnityEngine.Object.DestroyImmediate(t.gameObject);
        }

        static void AddColliders(GameObject obj, string id)
        {
            if (id == "09_DoorSurround")
            {
                foreach (float x in new[]{-.73f,.73f})
                {
                    var c=obj.AddComponent<BoxCollider>(); c.center=new Vector3(x,1.23f,0); c.size=new Vector3(.22f,2.46f,.22f);
                }
                var h=obj.AddComponent<BoxCollider>(); h.center=new Vector3(0,2.55f,0); h.size=new Vector3(1.68f,.18f,.22f);
                return;
            }
            var renderers=obj.GetComponentsInChildren<Renderer>();
            if (renderers.Length==0) return;
            Bounds bounds=renderers[0].bounds;
            foreach(var r in renderers.Skip(1)) bounds.Encapsulate(r.bounds);
            var box=obj.AddComponent<BoxCollider>(); box.center=obj.transform.InverseTransformPoint(bounds.center); box.size=bounds.size;
        }
        static GameObject NewObject(string name,Scene scene)
        { var obj=new GameObject(name); SceneManager.MoveGameObjectToScene(obj,scene); return obj; }
        static Color ParseColor(string value)
        { if (!ColorUtility.TryParseHtmlString(value,out var c)) throw new FormatException(value); return c; }
        static GameObject Save(GameObject obj,string path)
        {
            var asset=PrefabUtility.SaveAsPrefabAsset(obj,path,out bool success);
            if(!success) throw new IOException("Could not save "+path); return asset;
        }
        static string FindRoot()
        {
            string path=AssetDatabase.FindAssets("GalleryDecorBuilder t:MonoScript").Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p=>p.EndsWith("/Editor/GalleryDecorBuilder.cs",StringComparison.Ordinal));
            if(path==null)throw new InvalidOperationException("Place the Editor folder inside GalleryDecor.");
            return path.Substring(0,path.Length-"/Editor/GalleryDecorBuilder.cs".Length);
        }
    }
}
