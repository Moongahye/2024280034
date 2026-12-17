using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace NocturneGallery.Editor
{
    public static class NocturneGalleryBuilder
    {
        private const string RootPath = "Assets/NocturneGallery";
        private static string output;
        private static Transform architecture, entrance, gallery, lights, furnishings;
        private static Material stone, cutStone, dark, wood, gold, brightGold, velvet, paper,
            moonGlass, flame, pictureMaterial, floorA, floorB;
        private static Font worldFont;
        private static int meshNumber;

        [MenuItem("Tools/Nocturne Gallery/Create Exhibition Scene", priority = 10)]
        public static void CreateExhibition()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Nocturne Gallery", "Stop Play Mode before creating a scene.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var previousSetup = EditorSceneManager.GetSceneManagerSetup();
            string resultPath = null;
            try
            {
                EnsureFolder(RootPath + "/Generated");
                output = AssetDatabase.GenerateUniqueAssetPath(RootPath + "/Generated/Nocturne_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
                EnsureFolder(output); EnsureFolder(output + "/Materials"); EnsureFolder(output + "/Meshes");
                EditorUtility.DisplayProgressBar("Nocturne", "Building the vestibule and gallery...", .1f);
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                scene.name = "NocturneGallery";
                meshNumber = 0;
                CreateMaterials();
                worldFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                architecture = Group("00 Architecture"); entrance = Group("01 Entrance - Vestibule");
                gallery = Group("02 Exhibition - Framed Artworks"); lights = Group("03 Lighting");
                furnishings = Group("04 Furniture and Details");
                BuildArchitecture();
                EditorUtility.DisplayProgressBar("Nocturne", "Hanging artworks and lighting the hall...", .45f);
                BuildEntrance(); BuildExhibition(); BuildFurniture(); BuildLighting(); BuildVisitor();
                resultPath = output + "/NocturneGallery.unity";
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene, resultPath))
                    throw new IOException("Unity could not save " + resultPath);
                AssetDatabase.SaveAssets();
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(resultPath);
                if (SceneView.lastActiveSceneView != null)
                    SceneView.lastActiveSceneView.LookAt(new Vector3(0, 1.8f, 6), Quaternion.Euler(18, 18, 0), 15);
            }
            catch (Exception exception)
            {
                EditorSceneManager.RestoreSceneManagerSetup(previousSetup);
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("Nocturne Gallery", "Scene creation failed. Your previous scene setup was restored.\n" + exception.Message, "OK");
                return;
            }
            finally { EditorUtility.ClearProgressBar(); }
            EditorUtility.DisplayDialog("Nocturne Gallery", "전시공간을 만들었습니다.\n\n입장 로비 + 석조 아치 + 원화 액자 10개 + 감상 벤치\n\nPlay 버튼 → 화면 클릭 → WASD 이동 / E 작품 감상\n\n저장 위치:\n" + resultPath, "확인");
        }

        private static void BuildArchitecture()
        {
            Box("Vestibule floor", entrance, new Vector3(0, -.2f, -3.85f), new Vector3(9.9f, .4f, 7.7f), dark, true);
            Box("Gallery floor", architecture, new Vector3(0, -.2f, 9), new Vector3(14.4f, .4f, 18.3f), dark, true);
            for (int x = 0; x < 7; x++) for (int z = 0; z < 9; z++)
                Box("Inlaid stone tile", architecture, new Vector3(-6 + x * 2, .007f, 1 + z * 2),
                    new Vector3(1.98f, .014f, 1.98f), (x + z) % 2 == 0 ? floorA : floorB);
            for (int x = 0; x < 5; x++) for (int z = 0; z < 4; z++)
                Box("Vestibule tile", entrance, new Vector3(-3.92f + x * 1.96f, .007f, -6.72f + z * 1.92f),
                    new Vector3(1.94f, .014f, 1.90f), (x + z) % 2 == 0 ? floorB : floorA);
            Box("Gallery west wall", architecture, new Vector3(-7.15f, 2.9f, 9), new Vector3(.3f, 5.8f, 18.6f), stone, true);
            Box("Gallery east wall", architecture, new Vector3(7.15f, 2.9f, 9), new Vector3(.3f, 5.8f, 18.6f), stone, true);
            Box("Gallery end wall", architecture, new Vector3(0, 2.9f, 18.15f), new Vector3(14.6f, 5.8f, .3f), stone, true);
            Box("Entry west wall", entrance, new Vector3(-5, 2.9f, -3.85f), new Vector3(.3f, 5.8f, 8), stone, true);
            Box("Entry east wall", entrance, new Vector3(5, 2.9f, -3.85f), new Vector3(.3f, 5.8f, 8), stone, true);
            Box("Entry rear wall", entrance, new Vector3(0, 2.9f, -7.85f), new Vector3(10.3f, 5.8f, .3f), stone, true);
            for (int side = -1; side <= 1; side += 2)
            {
                Box("Room divider", architecture, new Vector3(side * 4.75f, 2.9f, 0), new Vector3(4.5f, 5.8f, .48f), stone, true);
                Box("Gallery wainscot", architecture, new Vector3(side * 6.94f, .58f, 9), new Vector3(.1f, 1.16f, 18), wood);
                Box("Gallery skirting", architecture, new Vector3(side * 6.87f, .1f, 9), new Vector3(.17f, .2f, 18), cutStone);
                Box("Brass dado", architecture, new Vector3(side * 6.85f, 1.2f, 9), new Vector3(.14f, .035f, 18), gold);
                Box("Entry skirting", entrance, new Vector3(side * 4.8f, .12f, -3.8f), new Vector3(.13f, .24f, 7.6f), cutStone);
                for (int z = 0; z <= 4; z++) Pillar(new Vector3(side * 6.78f, 0, .4f + z * 4.3f), 5.8f, architecture);
            }
            Box("End skirting", architecture, new Vector3(0, .12f, 17.91f), new Vector3(14, .24f, .16f), cutStone);
            Box("End dado", architecture, new Vector3(0, 1.2f, 17.9f), new Vector3(14, .035f, .16f), gold);
            Arch("Threshold arch", architecture, Vector3.zero, 2.45f, 3.1f, .34f, .65f, cutStone, true);
            Arch("Gold threshold inlay", architecture, new Vector3(0, 0, -.36f), 2.30f, 3.1f, .035f, .035f, gold, false);
            ArchInfill(architecture, 2.45f, 3.1f, 5.8f, 0, stone);
            Vault("Gallery barrel vault", architecture, 7.3f, 5.8f, 2.65f, 0, 18.3f);
            Vault("Vestibule vault", entrance, 5.2f, 5.8f, 1.6f, -8, 0);
            VaultEnd("Gallery end gable", architecture, 7.3f, 5.8f, 2.65f, 18.15f);
            VaultEnd("Gallery threshold gable", architecture, 7.3f, 5.8f, 2.65f, 0);
            VaultEnd("Vestibule rear gable", entrance, 5.2f, 5.8f, 1.6f, -7.85f);
            for (int z = 0; z <= 3; z++) VaultRib(architecture, 7.15f, 5.8f, 2.65f, z * 6, cutStone);
            Box("Velvet entry runner", entrance, new Vector3(0, .026f, -3.7f), new Vector3(2.7f, .022f, 6.7f), velvet);
            Box("Main hall runner", furnishings, new Vector3(0, .025f, 8.65f), new Vector3(3.1f, .022f, 17.3f), velvet);
            foreach (var x in new[] { -1.52f, 1.52f })
                Box("Carpet gold selvedge", furnishings, new Vector3(x, .04f, 8.65f), new Vector3(.027f, .012f, 17.3f), gold);
            foreach (var x in new[] { -1.31f, 1.31f })
                Box("Entry runner selvedge", entrance, new Vector3(x, .041f, -3.7f), new Vector3(.027f, .012f, 6.7f), gold);
        }

        private static void BuildEntrance()
        {
            var desk = Group("Reception desk", entrance);
            Box("Carved desk", desk, new Vector3(-3.05f, .51f, -3.8f), new Vector3(2.1f, 1.02f, 1.15f), wood, true);
            Box("Stone desk top", desk, new Vector3(-3.05f, 1.07f, -3.8f), new Vector3(2.24f, .12f, 1.27f), cutStone);
            Box("Desk brass edge", desk, new Vector3(-3.05f, .94f, -4.39f), new Vector3(2.05f, .045f, .03f), gold);
            Text("Reception label", desk, "THE ARCHIVE", new Vector3(-3.05f, .61f, -4.4f), 0, .08f, GalleryPalette.BrassBright);
            var book = Box("Open catalogue", desk, new Vector3(-3.1f, 1.18f, -3.85f), new Vector3(.58f, .07f, .42f), paper);
            book.transform.rotation = Quaternion.Euler(0, -14, 0);
            Candle(new Vector3(-3.88f, 1.16f, -3.8f), desk, .32f);
            var welcome = Group("Welcome panel", entrance);
            welcome.localPosition = new Vector3(3.35f, 2.35f, -1.85f);
            welcome.localRotation = Quaternion.Euler(0, -18, 0);
            Box("Welcome backing", welcome, Vector3.zero, new Vector3(2.1f, 2.5f, .1f), dark);
            Border(welcome, 2.04f, 2.44f, .035f, -.07f, gold);
            Text("Exhibition title", welcome, "N O C T U R N E", new Vector3(0, .66f, -.08f), 0, .09f, GalleryPalette.BrassBright);
            Text("Exhibition subtitle", welcome, "CONCEPT ART\nPORTFOLIO", new Vector3(0, .18f, -.08f), 0, .085f, GalleryPalette.Paper);
            Text("Wayfinding", welcome, "01  THE VESTIBULE\n\n02  THE GALLERY\n\nCHARACTERS / WORLDS / PROCESS", new Vector3(0, -.60f, -.08f), 0, .041f, GalleryPalette.BrassBright);
            Box("Welcome plinth", welcome, new Vector3(0, -1.97f, 0), new Vector3(.75f, 1.4f, .45f), cutStone, true);
            Text("Threshold title", entrance, "T H E   G A L L E R Y", new Vector3(0, 5.68f, -.39f), 0, .12f, GalleryPalette.BrassBright);
            Text("Threshold caption", entrance, "ORIGINAL WORLDS  /  SELECTED WORKS", new Vector3(0, 5.35f, -.45f), 0, .038f, GalleryPalette.Paper);
            Box("Entrance door surround", entrance, new Vector3(0, 1.8f, -7.66f), new Vector3(2.9f, 3.6f, .15f), cutStone);
            Box("Closed entry door", entrance, new Vector3(0, 1.68f, -7.54f), new Vector3(2.55f, 3.36f, .14f), wood);
            for (int i = -1; i <= 1; i += 2)
            {
                Box("Door vertical trim", entrance, new Vector3(i * 1.05f, 1.7f, -7.45f), new Vector3(.05f, 2.9f, .04f), gold);
                Sphere("Door handle", entrance, new Vector3(i * .18f, 1.4f, -7.4f), new Vector3(.07f, .2f, .07f), brightGold);
                Sconce(new Vector3(i * 2.05f, 2.55f, -.55f), 0);
            }
        }

        private static void BuildExhibition()
        {
            string[] stems = { "01_Red", "02_Thorn", "03_Wing", "04_Agent", "05_Shark" };
            string[] titles = { "Red", "Thorn", "Wing", "Agent", "Shark" };
            for (int i = 0; i < 5; i++)
            {
                Texture2D portrait = FindArtwork(stems[i] + "_Cutout.png");
                Texture2D sheet = FindArtwork(stems[i] + (i == 4 ? "_ProcessSheet.jpg" : "_FullSheet.jpg"));
                Vector3 left = i < 4 ? new Vector3(-6.77f, 2.77f, 2.65f + i * 4.25f) : new Vector3(-3.2f, 2.8f, 17.82f);
                Vector3 right = i < 4 ? new Vector3(6.77f, 2.77f, 2.65f + i * 4.25f) : new Vector3(3.2f, 2.8f, 17.82f);
                Frame((i + 1).ToString("00"), titles[i], "Character illustration / Original portfolio", portrait,
                    left, i < 4 ? -90 : 0, new Vector2(2.35f, 2.85f));
                Frame((i + 6).ToString("00"), titles[i] + " - Design study", "Character design / Expressions / Process", sheet,
                    right, i < 4 ? 90 : 0, new Vector2(3.15f, 2.15f));
            }
            Text("Exhibition end title", gallery, "T H E   C O L L E C T I O N", new Vector3(0, 4.9f, 17.85f), 0, .14f, GalleryPalette.BrassBright);
            Text("Exhibition end subtitle", gallery, "CHARACTER  /  NARRATIVE  /  IMAGINATION", new Vector3(0, 4.52f, 17.84f), 0, .044f, GalleryPalette.Paper);
        }

        private static void Frame(string number, string title, string description, Texture2D texture,
            Vector3 position, float yaw, Vector2 opening)
        {
            var root = Group("Artwork " + number + " - " + title, gallery);
            root.localPosition = position; root.localRotation = Quaternion.Euler(0, yaw, 0);
            var art = root.gameObject.AddComponent<GalleryArtwork>();
            art.opening = opening; art.title = title; art.description = description;
            art.catalogueNumber = number; art.artwork = texture;
            Box("Shadow box", root, Vector3.zero, new Vector3(opening.x + .42f, opening.y + .42f, .15f), dark, true);
            Box("Velvet mount", root, new Vector3(0, 0, -.086f), new Vector3(opening.x + .12f, opening.y + .12f, .025f), paper);
            Border(root, opening.x + .30f, opening.y + .30f, .12f, -.10f, gold);
            Border(root, opening.x + .41f, opening.y + .41f, .026f, -.14f, brightGold);
            Border(root, opening.x + .065f, opening.y + .065f, .025f, -.151f, brightGold);
            foreach (int x in new[] { -1, 1 }) foreach (int y in new[] { -1, 1 })
            {
                var corner = Box("Gilded corner", root, new Vector3(x * (opening.x + .30f) / 2, y * (opening.y + .30f) / 2, -.18f), new Vector3(.18f, .18f, .075f), brightGold);
                corner.transform.localRotation = Quaternion.Euler(0, 0, 45);
            }
            var crest = Box("Frame crest", root, new Vector3(0, (opening.y + .55f) / 2, -.07f), new Vector3(.16f, .16f, .08f), brightGold);
            crest.transform.localRotation = Quaternion.Euler(0, 0, 45);
            var picture = GameObject.CreatePrimitive(PrimitiveType.Quad);
            picture.name = "Artwork - original aspect ratio";
            picture.transform.SetParent(root, false); picture.transform.localPosition = new Vector3(0, 0, -.171f);
            Object.DestroyImmediate(picture.GetComponent<Collider>());
            art.picture = picture.GetComponent<Renderer>(); art.picture.sharedMaterial = pictureMaterial;
            art.picture.shadowCastingMode = ShadowCastingMode.Off;
            art.placeholder = Text("Empty artwork slot", root, "ARTWORK", new Vector3(0, 0, -.18f), 0, .09f, GalleryPalette.Ink);
            Box("Catalogue plate", root, new Vector3(0, -opening.y / 2 - .52f, -.015f), new Vector3(opening.x, .3f, .065f), dark);
            art.caption = Text("Artwork caption", root, "", new Vector3(0, -opening.y / 2 - .52f, -.056f), 0, .047f, GalleryPalette.BrassBright);
            art.Apply();
            var aim = position + Vector3.up * .15f;
            var lampPosition = root.TransformPoint(new Vector3(0, opening.y / 2 + .55f, -1.25f));
            Spot("Artwork wash " + number, lampPosition, aim, GalleryPalette.Candle, 4.5f, 5.4f, 58, false);
        }

        private static void BuildFurniture()
        {
            foreach (var z in new[] { 6.3f, 12.5f })
            {
                var bench = Group("Velvet viewing bench", furnishings);
                bench.localPosition = new Vector3(0, 0, z);
                Box("Bench seat", bench, new Vector3(0, .48f, 0), new Vector3(2.4f, .20f, .8f), velvet, true);
                Box("Bench gold rim", bench, new Vector3(0, .36f, 0), new Vector3(2.43f, .05f, .83f), gold);
                foreach (var x in new[] { -.97f, .97f }) foreach (var y in new[] { -.26f, .26f })
                    Box("Bench foot", bench, new Vector3(x, .17f, y), new Vector3(.13f, .34f, .13f), wood, true);
            }
            foreach (var x in new[] { -5.65f, 5.65f })
            {
                var stand = Group("Archive pedestal", furnishings);
                stand.localPosition = new Vector3(x, 0, .9f);
                Box("Plinth base", stand, new Vector3(0, .12f, 0), new Vector3(.7f, .24f, .7f), cutStone, true);
                Box("Plinth shaft", stand, new Vector3(0, .65f, 0), new Vector3(.46f, .95f, .46f), stone, true);
                Box("Plinth cap", stand, new Vector3(0, 1.18f, 0), new Vector3(.7f, .14f, .7f), gold);
                var crystal = Sphere("Moonstone", stand, new Vector3(0, 1.62f, 0), new Vector3(.34f, .64f, .34f), moonGlass);
                crystal.transform.localRotation = Quaternion.Euler(8, 20, 12);
            }
            foreach (var z in new[] { 4.65f, 8.9f, 13.15f })
            {
                Sconce(new Vector3(-6.58f, 3.6f, z), -90);
                Sconce(new Vector3(6.58f, 3.6f, z), 90);
            }
            Chandelier(new Vector3(0, 4.9f, 6.3f));
            Chandelier(new Vector3(0, 4.9f, 12.5f));
            Chandelier(new Vector3(0, 4.6f, -3.3f));
        }

        private static void BuildLighting()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = GalleryPalette.Moon * .32f;
            RenderSettings.ambientEquatorColor = GalleryPalette.StoneLight * .64f;
            RenderSettings.ambientGroundColor = GalleryPalette.Wood * .35f;
            RenderSettings.ambientIntensity = 1;
            RenderSettings.fog = false;
            var sun = new GameObject("Moonlight", typeof(Light)); sun.transform.SetParent(lights);
            sun.transform.rotation = Quaternion.Euler(46, -32, 0);
            var light = sun.GetComponent<Light>(); light.type = LightType.Directional;
            light.color = GalleryPalette.Moon; light.intensity = .62f; light.shadows = LightShadows.Soft;
            RenderSettings.sun = light;
            Spot("Entry ambient pool", new Vector3(0, 5.6f, -3.3f), new Vector3(0, 0, -3.3f), GalleryPalette.Candle, 4.3f, 10, 110, false);
            for (int i = 0; i < 3; i++)
                Spot("Moonlit nave pool", new Vector3(0, 6.5f, 2.8f + i * 6), new Vector3(0, 0, 2.8f + i * 6), GalleryPalette.Moon, 3, 12, 112, false);
            foreach (int side in new[] { -1, 1 })
            {
                var window = Group("High moon window", architecture);
                window.localPosition = new Vector3(side * 4.8f, 4.7f, -4.2f);
                window.localRotation = Quaternion.Euler(0, side < 0 ? -90 : 90, 0);
                Box("Luminous window", window, Vector3.zero, new Vector3(1.45f, 1.9f, .07f), moonGlass);
                Border(window, 1.5f, 1.95f, .09f, -.06f, cutStone);
                Box("Window mullion", window, new Vector3(0, 0, -.08f), new Vector3(.06f, 1.9f, .05f), dark);
                Box("Window transom", window, new Vector3(0, .25f, -.08f), new Vector3(1.45f, .06f, .05f), dark);
            }
        }

        private static void BuildVisitor()
        {
            var visitor = new GameObject("05 Visitor - WASD and artwork inspection");
            visitor.transform.position = new Vector3(0, .05f, -5.7f);
            var controller = visitor.AddComponent<CharacterController>();
            controller.height = 1.75f; controller.radius = .25f; controller.center = new Vector3(0, .88f, 0);
            controller.stepOffset = .18f; controller.skinWidth = .025f; controller.minMoveDistance = 0;
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera"; cameraObject.transform.SetParent(visitor.transform, false);
            cameraObject.transform.localPosition = new Vector3(0, 1.65f, 0);
            var camera = cameraObject.GetComponent<Camera>(); camera.fieldOfView = 64;
            camera.nearClipPlane = .04f; camera.farClipPlane = 80;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = GalleryPalette.Shadow;
            camera.allowHDR = true; camera.allowMSAA = true;
            var navigation = visitor.AddComponent<GalleryVisitor>();
            navigation.viewCamera = camera; navigation.hud = visitor.AddComponent<GalleryHud>();
        }

        private static Texture2D FindArtwork(string filename)
        {
            foreach (string folder in new[] { RootPath + "/Artworks/", "Assets/CharacterPortfolioKit/Textures/" })
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + filename);
                if (texture != null) return texture;
            }
            return null;
        }

        private static void CreateMaterials()
        {
            bool urp = GraphicsSettings.currentRenderPipeline != null &&
                GraphicsSettings.currentRenderPipeline.GetType().Name.Contains("Universal");
            if (GraphicsSettings.currentRenderPipeline != null && !urp)
                throw new NotSupportedException("This gallery supports URP and Built-in rendering. The current project uses a different render pipeline.");
            Shader lit = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard");
            Shader unlit = Shader.Find(urp ? "Universal Render Pipeline/Unlit" : "Unlit/Texture");
            if (lit == null || unlit == null) throw new InvalidOperationException("The project is missing its render-pipeline shaders.");
            stone = Material("Stone - midnight plum", lit, GalleryPalette.Stone, .1f, 0);
            cutStone = Material("Carved stone", lit, GalleryPalette.StoneLight, .13f, 0);
            dark = Material("Obsidian", lit, GalleryPalette.Shadow, .2f, 0);
            wood = Material("Dark walnut", lit, GalleryPalette.Wood, .22f, 0);
            gold = Material("Antique brass", lit, GalleryPalette.Brass, .42f, .55f);
            brightGold = Material("Polished frame edge", lit, GalleryPalette.BrassBright, .52f, .45f);
            velvet = Material("Wine velvet", lit, GalleryPalette.Velvet, .05f, 0);
            paper = Material("Warm ivory mount", lit, GalleryPalette.Paper, .05f, 0);
            floorA = Material("Slate A", lit, GalleryPalette.Hex("36313F"), .3f, .04f);
            floorB = Material("Slate B", lit, GalleryPalette.Hex("302C39"), .3f, .04f);
            moonGlass = Material("Moon glass", lit, GalleryPalette.Moon, .2f, .05f);
            moonGlass.EnableKeyword("_EMISSION"); moonGlass.SetColor("_EmissionColor", GalleryPalette.Moon * .9f);
            flame = Material("Candlelight", lit, GalleryPalette.Candle, .1f, 0);
            flame.EnableKeyword("_EMISSION"); flame.SetColor("_EmissionColor", GalleryPalette.Candle * 2.6f);
            pictureMaterial = Material("Original artwork - unlit", unlit, GalleryPalette.White, 0, 0);
        }

        private static Material Material(string name, Shader shader, Color color, float smoothness, float metallic)
        {
            var material = new Material(shader) { name = name };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            AssetDatabase.CreateAsset(material, output + "/Materials/" + name + ".mat");
            return material;
        }
        private static Transform Group(string name, Transform parent = null)
        {
            var obj = new GameObject(name); if (parent != null) obj.transform.SetParent(parent, false);
            return obj.transform;
        }
        private static GameObject Box(string name, Transform parent, Vector3 position, Vector3 size, Material mat, bool collider = false)
        { return Shape(name, PrimitiveType.Cube, parent, position, size, mat, collider); }
        private static GameObject Sphere(string name, Transform parent, Vector3 position, Vector3 size, Material mat)
        { return Shape(name, PrimitiveType.Sphere, parent, position, size, mat, false); }
        private static GameObject Shape(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 size, Material mat, bool collider)
        {
            var obj = GameObject.CreatePrimitive(type); obj.name = name; obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position; obj.transform.localScale = size;
            obj.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(obj.GetComponent<Collider>());
            return obj;
        }
        private static TextMesh Text(string name, Transform parent, string value, Vector3 position, float yaw, float size, Color color)
        {
            var obj = new GameObject(name); obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position; obj.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            var text = obj.AddComponent<TextMesh>(); text.font = worldFont; text.fontSize = 96;
            text.characterSize = size; text.anchor = TextAnchor.MiddleCenter; text.alignment = TextAlignment.Center;
            text.color = color; text.text = value;
            obj.GetComponent<Renderer>().sharedMaterial = worldFont.material;
            obj.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return text;
        }
        private static void Border(Transform root, float width, float height, float thickness, float depth, Material material)
        {
            foreach (int side in new[] { -1, 1 })
            {
                Box("Frame moulding", root, new Vector3(side * width / 2, 0, depth), new Vector3(thickness, height + thickness, .085f), material);
                Box("Frame moulding", root, new Vector3(0, side * height / 2, depth), new Vector3(width + thickness, thickness, .085f), material);
            }
        }
        private static void Pillar(Vector3 position, float height, Transform parent)
        {
            var root = Group("Stone pier", parent); root.localPosition = position;
            Box("Pier shaft", root, new Vector3(0, height / 2, 0), new Vector3(.42f, height, .5f), cutStone, true);
            Box("Pier base", root, new Vector3(0, .19f, 0), new Vector3(.65f, .38f, .7f), dark, true);
            Box("Pier capital", root, new Vector3(0, height - .18f, 0), new Vector3(.68f, .36f, .75f), cutStone);
            Box("Pier gold band", root, new Vector3(0, height - .39f, 0), new Vector3(.48f, .045f, .56f), gold);
        }
        private static void Arch(string name, Transform parent, Vector3 origin, float radius, float spring, float thickness, float depth, Material mat, bool collider)
        {
            var root = Group(name, parent); root.localPosition = origin;
            foreach (int side in new[] { -1, 1 })
                Box("Arch jamb", root, new Vector3(side * radius, spring / 2, 0), new Vector3(thickness, spring, depth), mat, collider);
            const int segments = 24;
            for (int i = 0; i < segments; i++)
            {
                float a = (i + .5f) * Mathf.PI / segments;
                var piece = Box("Arch voussoir", root, new Vector3(Mathf.Cos(a) * radius, spring + Mathf.Sin(a) * radius, 0),
                    new Vector3(Mathf.PI * radius / segments + .018f, thickness, depth), mat, collider);
                piece.transform.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg + 90);
            }
        }
        private static void ArchInfill(Transform parent, float radius, float spring, float top, float z, Material mat)
        {
            var vertices = new List<Vector3>(); var triangles = new List<int>();
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI / 24, b = (i + 1) * Mathf.PI / 24;
                float x1 = radius * Mathf.Cos(a), x2 = radius * Mathf.Cos(b);
                AddQuad(vertices, triangles, new Vector3(x1, spring + radius * Mathf.Sin(a), z),
                    new Vector3(x2, spring + radius * Mathf.Sin(b), z), new Vector3(x2, top, z), new Vector3(x1, top, z), true);
            }
            MeshObject("Masonry above arch", parent, vertices, triangles, mat);
        }
        private static void Vault(string name, Transform parent, float width, float spring, float rise, float start, float end)
        {
            var vertices = new List<Vector3>(); var triangles = new List<int>();
            for (int i = 0; i < 32; i++)
            {
                float a = i * Mathf.PI / 32, b = (i + 1) * Mathf.PI / 32;
                var p = new Vector3(Mathf.Cos(a) * width, spring + Mathf.Sin(a) * rise, start);
                var q = new Vector3(Mathf.Cos(b) * width, spring + Mathf.Sin(b) * rise, start);
                AddQuad(vertices, triangles, p, q, q + Vector3.forward * (end - start), p + Vector3.forward * (end - start), true);
            }
            MeshObject(name, parent, vertices, triangles, stone);
        }
        private static void VaultRib(Transform parent, float width, float spring, float rise, float z, Material mat)
        {
            for (int i = 0; i < 28; i++)
            {
                float a = i * Mathf.PI / 28, b = (i + 1) * Mathf.PI / 28;
                var p = new Vector3(Mathf.Cos(a) * width, spring + Mathf.Sin(a) * rise, z);
                var q = new Vector3(Mathf.Cos(b) * width, spring + Mathf.Sin(b) * rise, z);
                Beam("Vault rib", parent, p, q, .11f, mat);
            }
        }
        private static void VaultEnd(string name, Transform parent, float width, float spring, float rise, float z)
        {
            var vertices = new List<Vector3>(); var triangles = new List<int>();
            for (int i = 0; i < 32; i++)
            {
                float a = i * Mathf.PI / 32, b = (i + 1) * Mathf.PI / 32;
                AddQuad(vertices, triangles, new Vector3(Mathf.Cos(a) * width, spring, z),
                    new Vector3(Mathf.Cos(b) * width, spring, z),
                    new Vector3(Mathf.Cos(b) * width, spring + Mathf.Sin(b) * rise, z),
                    new Vector3(Mathf.Cos(a) * width, spring + Mathf.Sin(a) * rise, z), true);
            }
            MeshObject(name, parent, vertices, triangles, stone);
        }
        private static void AddQuad(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool twoSided)
        {
            int index = v.Count; v.AddRange(new[] { a, b, c, d });
            t.AddRange(new[] { index, index + 1, index + 2, index, index + 2, index + 3 });
            if (twoSided)
            {
                index = v.Count; v.AddRange(new[] { d, c, b, a });
                t.AddRange(new[] { index, index + 1, index + 2, index, index + 2, index + 3 });
            }
        }
        private static void MeshObject(string name, Transform parent, List<Vector3> vertices, List<int> triangles, Material mat)
        {
            var mesh = new Mesh { name = name }; mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, output + "/Meshes/" + (++meshNumber).ToString("00") + "_" + name + ".asset");
            var obj = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(parent, false); obj.GetComponent<MeshFilter>().sharedMesh = mesh;
            obj.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }
        private static void Beam(string name, Transform parent, Vector3 from, Vector3 to, float radius, Material mat)
        {
            var obj = Shape(name, PrimitiveType.Cylinder, parent, (from + to) / 2,
                new Vector3(radius, Vector3.Distance(from, to) / 2, radius), mat, false);
            obj.transform.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
        }
        private static void Candle(Vector3 position, Transform parent, float height)
        {
            Shape("Wax candle", PrimitiveType.Cylinder, parent, position + Vector3.up * height / 2,
                new Vector3(.065f, height / 2, .065f), paper, false);
            Sphere("Candle flame", parent, position + Vector3.up * (height + .045f), new Vector3(.04f, .105f, .04f), flame);
        }
        private static void Sconce(Vector3 position, float yaw)
        {
            var root = Group("Candle wall sconce", lights); root.localPosition = position;
            root.localRotation = Quaternion.Euler(0, yaw, 0);
            Box("Sconce backplate", root, Vector3.zero, new Vector3(.18f, .65f, .08f), gold);
            Box("Sconce arm", root, new Vector3(0, -.12f, -.2f), new Vector3(.06f, .06f, .45f), gold);
            Candle(new Vector3(0, -.1f, -.4f), root, .33f);
            var obj = new GameObject("Candle pool", typeof(Light)); obj.transform.SetParent(root, false);
            obj.transform.localPosition = new Vector3(0, .3f, -.65f);
            var light = obj.GetComponent<Light>(); light.type = LightType.Point; light.color = GalleryPalette.Candle;
            light.intensity = 1.4f; light.range = 3.4f; light.shadows = LightShadows.None;
        }
        private static void Chandelier(Vector3 position)
        {
            var root = Group("Suspended brass chandelier", lights); root.localPosition = position;
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2 / 12, b = (i + 1) * Mathf.PI * 2 / 12;
                var p = new Vector3(Mathf.Cos(a) * 1.02f, 0, Mathf.Sin(a) * 1.02f);
                var q = new Vector3(Mathf.Cos(b) * 1.02f, 0, Mathf.Sin(b) * 1.02f);
                Beam("Chandelier ring", root, p, q, .07f, gold);
                if (i % 2 == 0) Candle(p, root, .28f);
                if (i % 4 == 0) Beam("Chandelier chain", root, p, new Vector3(0, 1.3f, 0), .025f, dark);
            }
            Beam("Suspension", root, new Vector3(0, 1.3f, 0), new Vector3(0, position.z < 0 ? 2.8f : 3.55f, 0), .035f, dark);
        }
        private static void Spot(string name, Vector3 position, Vector3 target, Color color, float intensity, float range, float angle, bool shadow)
        {
            var obj = new GameObject(name, typeof(Light)); obj.transform.SetParent(lights, false);
            obj.transform.position = position; obj.transform.rotation = Quaternion.LookRotation(target - position);
            var light = obj.GetComponent<Light>(); light.type = LightType.Spot; light.color = color;
            light.intensity = intensity; light.range = range; light.spotAngle = angle;
            light.innerSpotAngle = angle * .65f; light.shadows = shadow ? LightShadows.Soft : LightShadows.None;
        }
        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
