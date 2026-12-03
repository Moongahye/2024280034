// Build reusable prefabs from the supplied meter-scale FBX objects.
// Editor-only; does not alter existing scenes or project rendering settings.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;

namespace CharacterGallery
{
    public sealed class CharacterGalleryBuilder : EditorWindow
    {
        static readonly string[] Slugs = { "Jiangshi", "GothicPriest", "DarkDemon", "ContemporaryAgent", "FantasyNun", "MarineBeastkin", "AndroidRat", "AndroidMaid" };
        static readonly string[] Accents = { "#9F2945", "#655177", "#72283C", "#727B60", "#C8B98B", "#397F82", "#CA86B7", "#9A83C1" };

        [SerializeField] Texture2D customSheet;
        [SerializeField] Texture2D customIllustration;
        [SerializeField] Color customAccent = new Color(.62f, .16f, .27f);
        [SerializeField] float illustrationHeight = 1.72f;

        [MenuItem("Tools/Character Gallery/Build 8 Display Sets")]
        public static void BuildEight()
        {
            string root = FindRoot();
            ConfigureImports(root);
            string output = NewOutput(root);
            var gallery = new GameObject("CharacterGallery_All8");
            try
            {
                for (int i = 0; i < 8; i++)
                {
                    string num = (i + 1).ToString("00");
                    var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(root + "/Textures/Sheet_" + num + "_" + Slugs[i] + ".png");
                    if (!texture) throw new InvalidOperationException("Missing sheet " + num);
                    var materials = MakeMaterials(output, num, Hex(Accents[i]), texture);
                    var frame = LoadModel(root, "Frame_16x9", materials);
                    frame.transform.SetParent(gallery.transform, false);
                    frame.name = "Frame_" + num + "_" + Slugs[i];
                    AddFrameCollider(frame);
                    Save(frame, output + "/" + frame.name + ".prefab");
                    var standee = new GameObject("Standee_" + num + "_" + Slugs[i]);
                    standee.transform.SetParent(gallery.transform, false);
                    var foot = LoadModel(root, "Standee_Base", materials);
                    foot.name = "Base"; foot.transform.SetParent(standee.transform, false);
                    var artwork = LoadModel(root, "Standee_" + num + "_" + Slugs[i], materials);
                    artwork.name = "Illustration_Silhouette"; artwork.transform.SetParent(standee.transform, false);
                    AddBaseCollider(standee);
                    Save(standee, output + "/" + standee.name + ".prefab");
                    var pair = AssemblePair(frame, standee, "DisplaySet_" + num + "_" + Slugs[i]);
                    pair.transform.SetParent(gallery.transform, false);
                    Save(pair, output + "/" + pair.name + ".prefab");
                    pair.transform.localPosition = new Vector3((i % 4) * 4.2f, 0, (i / 4) * 3.6f);
                }
                var neutral = MakeMaterials(output, "Template", Hex(Accents[0]), null);
                var emptyFrame = LoadModel(root, "Frame_16x9", neutral);
                try { AddFrameCollider(emptyFrame); Save(emptyFrame, output + "/EmptyFrame_16x9.prefab"); }
                finally { DestroyImmediate(emptyFrame); }
                var emptyFoot = LoadModel(root, "Standee_Base", neutral);
                try { AddBaseCollider(emptyFoot); Save(emptyFoot, output + "/EmptyStandeeBase.prefab"); }
                finally { DestroyImmediate(emptyFoot); }
                var saved = Save(gallery, output + "/Gallery_All8.prefab");
                AssetDatabase.SaveAssets();
                Selection.activeObject = saved;
                EditorGUIUtility.PingObject(saved);
                Debug.Log("Character Gallery: 8 display sets + empty components created in " + output + ". Drag a DisplaySet prefab into your scene.");
            }
            finally { DestroyImmediate(gallery); }
        }

        [MenuItem("Tools/Character Gallery/Create Display With Your PNG")]
        static void OpenCustomWindow()
        {
            GetWindow<CharacterGalleryBuilder>("Character Gallery");
        }

        void OnGUI()
        {
            EditorGUILayout.LabelField("액자 + 등신대 만들기", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("시트는 16:9, 메인 일러스트는 투명 배경 PNG를 권장합니다. 새 프리팹을 만들며 현재 씬은 변경하지 않습니다.", MessageType.Info);
            customSheet = (Texture2D)EditorGUILayout.ObjectField("캐릭터 시트", customSheet, typeof(Texture2D), false);
            customIllustration = (Texture2D)EditorGUILayout.ObjectField("메인 일러스트 PNG", customIllustration, typeof(Texture2D), false);
            customAccent = EditorGUILayout.ColorField("포인트 색", customAccent);
            illustrationHeight = Mathf.Clamp(EditorGUILayout.FloatField("일러스트 높이 (m)", illustrationHeight), .25f, 4f);
            using (new EditorGUI.DisabledScope(!customSheet || !customIllustration))
                if (GUILayout.Button("새 프리팹 생성")) BuildCustom();
        }

        void BuildCustom()
        {
            string root = FindRoot();
            ConfigureImports(root);
            string output = NewOutput(root);
            var mats = MakeMaterials(output, "Custom", customAccent, customSheet);
            var frame = LoadModel(root, "Frame_16x9", mats);
            var standee = new GameObject("Standee_Custom");
            GameObject pair = null;
            try
            {
                AddFrameCollider(frame);
                var foot = LoadModel(root, "Standee_Base", mats);
                foot.transform.SetParent(standee.transform, false);
                // Full 0..1 UV plane for replacement PNGs; independent of source-sheet UVs.
                float w = illustrationHeight * customIllustration.width / customIllustration.height;
                var mesh = new Mesh { name = "CustomIllustrationPlane" };
                mesh.vertices = new[] { new Vector3(-w/2,0,0), new Vector3(w/2,0,0), new Vector3(w/2,illustrationHeight,0), new Vector3(-w/2,illustrationHeight,0) };
                mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
                mesh.triangles = new[] { 0,2,1,0,3,2 };
                mesh.RecalculateNormals(); mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, output + "/CustomIllustrationPlane.asset");
                var art = new GameObject("Illustration_PNG");
                art.transform.SetParent(standee.transform, false);
                art.transform.localPosition = new Vector3(0,.127f,-.007f);
                art.AddComponent<MeshFilter>().sharedMesh = mesh;
                art.AddComponent<MeshRenderer>().sharedMaterial = MakeArtworkMaterial(output, "Custom_PNG", customIllustration);
                AddBaseCollider(standee);
                pair = AssemblePair(frame, standee, "DisplaySet_Custom");
                var result = Save(pair, output + "/DisplaySet_Custom.prefab");
                AssetDatabase.SaveAssets(); Selection.activeObject = result; EditorGUIUtility.PingObject(result);
            }
            finally
            {
                if (pair) DestroyImmediate(pair);
                else { if (frame) DestroyImmediate(frame); if (standee) DestroyImmediate(standee); }
            }
        }

        static string FindRoot()
        {
            string script = AssetDatabase.FindAssets("CharacterGalleryBuilder t:MonoScript")
                .Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => p.EndsWith("/Editor/CharacterGalleryBuilder.cs", StringComparison.Ordinal));
            if (script == null) throw new InvalidOperationException("CharacterGalleryBuilder.cs must be inside CharacterGallery/Editor.");
            return script.Substring(0, script.Length - "/Editor/CharacterGalleryBuilder.cs".Length);
        }

        static string NewOutput(string root)
        {
            string path = AssetDatabase.GenerateUniqueAssetPath(root + "/Generated");
            AssetDatabase.CreateFolder(root, Path.GetFileName(path));
            AssetDatabase.CreateFolder(path, "Materials");
            return path;
        }

        static void ConfigureImports(string root)
        {
            foreach (string p in Directory.GetFiles(root + "/Models", "*.fbx"))
            {
                var mi = AssetImporter.GetAtPath(p.Replace('\\','/')) as ModelImporter;
                if (mi == null) continue;
                mi.globalScale = 1; mi.useFileScale = true; mi.importAnimation = false;
                mi.importCameras = false; mi.importLights = false;
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                mi.SaveAndReimport();
            }
            foreach (string p in Directory.GetFiles(root + "/Textures", "*.png"))
            {
                var ti = AssetImporter.GetAtPath(p.Replace('\\','/')) as TextureImporter;
                if (ti == null) continue;
                ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true;
                ti.maxTextureSize = 2048; ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.mipmapEnabled = true; ti.filterMode = FilterMode.Trilinear; ti.anisoLevel = 4;
                ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport();
            }
        }

        static GameObject LoadModel(string root, string name, Dictionary<string,Material> mats)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(root + "/Models/" + name + ".fbx");
            if (!asset) throw new InvalidOperationException("Missing FBX: " + name);
            var obj = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            try
            {
                PrefabUtility.UnpackPrefabInstance(obj, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                var all = obj.GetComponentsInChildren<Transform>(true);
                Func<string,Transform> marker = n => all.FirstOrDefault(t => t.name == n);
                var origin = marker("CG_ORIGIN"); var front = marker("CG_FRONT");
                var up = marker("CG_UP"); var unit = marker("CG_UNIT");
                if (!origin || !front || !up || !unit) throw new InvalidOperationException("Missing orientation markers in " + name);
                Vector3 o = origin.position;
                Vector3 f = front.position - o, u = up.position - o;
                float meter = Vector3.Distance(unit.position, o);
                if (meter < .00001f) throw new InvalidOperationException("Invalid FBX unit marker.");
                Quaternion correction = Quaternion.Inverse(Quaternion.LookRotation(-f.normalized,u.normalized));
                obj.transform.position -= o;
                obj.transform.rotation = correction * obj.transform.rotation;
                obj.transform.localScale /= meter;
                foreach (var t in all.Where(t => t.name.StartsWith("CG_", StringComparison.Ordinal)).ToArray())
                    if (t) DestroyImmediate(t.gameObject);
                foreach (var renderer in obj.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mm = renderer.sharedMaterials;
                    for (int i=0; i<mm.Length; i++)
                    {
                        string key = mm[i] ? mm[i].name : "CG_Graphite";
                        if (key.StartsWith("CG_Artwork")) key = "CG_Artwork";
                        else if (key.StartsWith("CG_Accent")) key = "CG_Accent";
                        if (mats.TryGetValue(key,out var m)) mm[i] = m;
                    }
                    renderer.sharedMaterials = mm;
                    if (renderer.name.StartsWith("Sheet_")) renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
                return obj;
            }
            catch { DestroyImmediate(obj); throw; }
        }

        static Dictionary<string,Material> MakeMaterials(string output, string suffix, Color accent, Texture2D art)
        {
            var m = new Dictionary<string,Material>();
            m["CG_Graphite"] = Solid(output,"Graphite_"+suffix,Hex("#25282C"),.65f,.68f);
            m["CG_Brass"] = Solid(output,"Brass_"+suffix,Hex("#C3A775"),.78f,.7f);
            m["CG_Accent"] = Solid(output,"Accent_"+suffix,accent,.4f,.65f);
            m["CG_Ivory"] = Solid(output,"Ivory_"+suffix,Hex("#F2EDE4"),0,.25f);
            m["CG_Rubber"] = Solid(output,"Rubber_"+suffix,Hex("#111318"),0,.2f);
            m["CG_PanelEdge"] = Solid(output,"PanelEdge_"+suffix,Hex("#D6E4E6"),.15f,.77f);
            m["CG_PrintBack"] = Solid(output,"PrintBack_"+suffix,Hex("#31363D"),.3f,.4f);
            m["CG_SlotMetal"] = Solid(output,"SlotMetal_"+suffix,Hex("#777F86"),.75f,.75f);
            m["CG_Artwork"] = art ? MakeArtworkMaterial(output,"Artwork_"+suffix,art) : m["CG_Ivory"];
            return m;
        }

        static Material Solid(string output,string name,Color color,float metal,float smooth)
        {
            Shader shader = GraphicsSettings.currentRenderPipeline == null
                ? Shader.Find("Standard") : Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("Use Built-in or URP, or assign materials manually for your render pipeline.");
            var m = new Material(shader) { name = name, color = color };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor",color);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic",metal);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness",smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness",smooth);
            AssetDatabase.CreateAsset(m,output+"/Materials/"+name+".mat");
            return m;
        }

        static Material MakeArtworkMaterial(string output,string name,Texture2D texture)
        {
            var shader = Shader.Find("CharacterGallery/Artwork");
            if (!shader) throw new InvalidOperationException("CharacterGallery Artwork.shader is missing or has not compiled yet.");
            var m = new Material(shader) { name = name, mainTexture = texture, color = Color.white };
            AssetDatabase.CreateAsset(m,output+"/Materials/"+name+".mat");
            return m;
        }

        static Color Hex(string html) { ColorUtility.TryParseHtmlString(html,out var c); return c; }
        static void AddFrameCollider(GameObject g)
        {
            var c=g.AddComponent<BoxCollider>(); c.center=Vector3.zero; c.size=new Vector3(2,1.2125f,.12f);
        }
        static void AddBaseCollider(GameObject g)
        {
            var c=g.AddComponent<BoxCollider>(); c.center=new Vector3(0,.073f,0); c.size=new Vector3(.88f,.146f,.53f);
        }
        static GameObject AssemblePair(GameObject frame,GameObject standee,string name)
        {
            var pair=new GameObject(name);
            frame.transform.SetParent(pair.transform,false); frame.transform.localPosition=new Vector3(-.85f,1.64f,0);
            standee.transform.SetParent(pair.transform,false); standee.transform.localPosition=new Vector3(1.05f,0,-.17f);
            return pair;
        }
        static GameObject Save(GameObject obj,string path)
        {
            var result = PrefabUtility.SaveAsPrefabAsset(obj,path,out bool success);
            if (!success) throw new IOException("Prefab could not be saved: "+path);
            return result;
        }
    }
}
