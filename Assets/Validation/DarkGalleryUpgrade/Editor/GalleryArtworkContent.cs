using System;
using System.Linq;
using ExistingGalleryFix;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DarkGalleryUpgrade.Editor
{
    internal static class GalleryArtworkContent
    {
        private const string ArtFolder = "Assets/DarkGalleryUpgrade/Artwork/";
        internal static void EnsureNun(Scene scene, Transform wing, float unit)
        {
            if (DarkGalleryInstaller.All<GalleryTarget>(scene).Any(t => t.images != null && t.images.Any(x => x != null && AssetDatabase.GetAssetPath(x).Contains("FantasyNun")))) return;
            string prefabPath = "Assets/CharacterGallery/Assets/CharacterGallery/Generated/Frame_05_FantasyNun.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) throw new InvalidOperationException("기존 5번 수녀 액자가 없습니다: " + prefabPath);
            var root = new GameObject("DARK_GALLERY__05_FantasyNun");
            root.transform.position = wing.TransformPoint(new Vector3(6.5f, 0, -2.23f));
            root.transform.rotation = wing.rotation * Quaternion.Euler(0, 180, 0);
            root.transform.localScale = Vector3.one * unit;
            var frame = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
            frame.transform.localPosition = Vector3.zero;
            frame.transform.localRotation = Quaternion.Euler(0, 180, 0);
            foreach (var c in frame.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            Bounds bounds = DarkArt.BoundsOf(frame);
            frame.transform.localScale *= 2.7f * unit / bounds.size.y;
            bounds = DarkArt.BoundsOf(frame);
            Vector3 feet = root.transform.TransformPoint(new Vector3(0, .78f, 0));
            frame.transform.position += feet - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            bounds = DarkArt.BoundsOf(frame);
            var target = root.AddComponent<GalleryTarget>(); target.kind = GalleryTargetKind.Artwork;
            target.images = new Texture[] { AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CharacterGallery/Assets/CharacterGallery/Textures/Sheet_05_FantasyNun.png") };
            var hit = new GameObject("InteractionHitbox"); hit.transform.SetParent(root.transform, false); hit.transform.position = bounds.center;
            var cbox = hit.AddComponent<BoxCollider>(); cbox.isTrigger = true;
            cbox.size = new Vector3(bounds.size.x / unit, bounds.size.y / unit, .18f);
            var record = root.AddComponent<GalleryArtworkRecord>();
            record.stableId = AssetDatabase.AssetPathToGUID(scene.path) + ":character:05";
            record.displayTitle = "05 · 중세 판타지 수녀"; record.theme = "Nun";
        }
        internal static void Fill(GalleryTarget target, string theme)
        {
            string originalGuid = target.images != null && target.images.Length > 0 && target.images[0] != null
                ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(target.images[0])) : "";
            // This frame deliberately remains the original work-in-progress sheet.
            if (originalGuid == "ab034fe707f24d449958331cedfb92fa")
            {
                target.title = "06 · 해양도시 수인 제작 과정";
                target.description = "상어 후드와 돌고래 꼬리를 살린 해양 캐릭터의 제작 과정입니다.";
                target.pages = new[] { target.description }; return;
            }
            string image, description;
            switch (theme)
            {
                case "Jiangshi":
                    image = "Main_01_Jiangshi.jpg";
                    description = "동양풍 강시\n\n붉은 소매와 전통 장식으로 선명한 실루엣을 구성했습니다.\n\n넓은 소매와 긴 자락, 부적과 술 매듭을 사용했습니다. 붉은 비단과 검은 의상에 금색 선을 더했습니다."; break;
                case "Priest":
                    image = "Main_02_Priest.jpg";
                    description = "고딕 판타지 사제\n\n어두운 색조와 겹겹의 의상으로 고딕 분위기를 강조했습니다.\n\n케이프와 소매가 겹쳐지는 실루엣에 십자가, 체인, 스트랩을 배치했습니다. 짙은 보라와 밝은 안감이 대비됩니다."; break;
                case "Demon":
                    image = "Main_03_Demon.jpg";
                    description = "다크 판타지 악마\n\n뿔과 날개, 긴 낫을 중심으로 역동적인 인상을 구성했습니다.\n\n큰 날개와 곡선형 뿔에 레이스와 장신구를 더하고, 긴 자루와 휘어진 날의 낫을 사용했습니다."; break;
                case "Agent":
                    image = "Main_04_Agent.jpg";
                    description = "현대풍 전투요원\n\n롱 코트와 사원증, 절제된 붉은 디테일로 차분한 분위기를 구성했습니다.\n\n비대칭 자세와 롱 코트가 실루엣을 이루며, 사원증과 벨트, 스트랩을 배치했습니다. 차콜 의상에 붉은 선이 대비됩니다."; break;
                case "Nun":
                    image = "Main_05_Nun.jpg";
                    description = "중세 판타지 수녀\n\n총과 붉은 이펙트를 더해 단정함과 화려함을 함께 표현했습니다.\n\n발밑까지 흐르는 드레스와 베일, 허리 벨트를 사용했습니다. 권총에는 총알 대신 액체를 사용하는 설정을 담았습니다."; break;
                case "Marine":
                    image = "Main_06_Marine.png";
                    description = "해양도시 수인\n\n상어 형태의 바주카포와 후드, 돌고래 꼬리를 살린 해양 캐릭터입니다.\n\n이빨 모티브와 초록색 포인트를 사용하고, 네오프렌과 방수 지퍼를 의상에 참고했습니다."; break;
                case "Maid":
                    image = "Main_07_Maid.jpg";
                    description = "안드로이드 메이드\n\n로봇 재질의 몸체와 인간의 외형을 혼합하고, 메이드 복식으로 분위기를 구성했습니다.\n\n다양한 프릴과 머리의 링, 리본을 사용했습니다. 빗자루는 로봇 청소기 형태로 디자인했습니다."; break;
                case "Rat":
                    image = "Main_08_Rat.jpg";
                    description = "안드로이드 실험 쥐\n\n로봇 재질의 몸체와 인간의 외형을 혼합했습니다.\n\n구속복과 롤빵머리, 프릴을 사용하고 머리핀과 장식에 링거 모티브를 담았습니다. 리본과 망사 다리로 세부 형태를 구성했습니다."; break;
                default: return;
            }
            var texture = Load(image);
            target.images = new Texture[] { texture }; target.imageUVs = new[] { new Rect(0, 0, 1, 1) };
            target.description = description; target.pages = new[] { description };
        }
        internal static bool Illustration(GalleryArtworkRecord main, Transform exhibit, DarkArt a, Vector3 position)
        {
            string file, title, label;
            switch (main.theme)
            {
                case "Nun": file = "Illustration_05.jpg"; title = "05 · 수녀 일러스트"; label = "일러스트"; break;
                case "Rat": file = "Illustration_08_Collaboration.jpg"; title = "08 · 실험 쥐 합작"; label = "합작 일러스트"; break;
                case "Demon": file = "Illustration_03_Collaboration.jpg"; title = "03 · 악마 합작"; label = "합작 일러스트"; break;
                default: return false;
            }
            var texture = Load(file);
            float aspect = (float)texture.width / texture.height;
            float width = 1.1f, height = width / aspect;
            if (height > 1.05f) { height = 1.05f; width = height * aspect; }
            var root = a.Group(title, exhibit, position);
            a.Box("Frame backing", root.transform, Vector3.zero, new Vector3(width + .07f, height + .07f, .055f), a.iron);
            foreach (int side in new[] { -1, 1 })
            {
                a.Box("Frame stile", root.transform, new Vector3(side * (width / 2 + .015f), 0, .035f), new Vector3(.028f, height + .05f, .025f), a.brass);
                a.Box("Frame rail", root.transform, new Vector3(0, side * (height / 2 + .015f), .035f), new Vector3(width + .05f, .028f, .025f), a.brass);
            }
            var picture = GameObject.CreatePrimitive(PrimitiveType.Quad); picture.name = "Original illustration";
            picture.transform.SetParent(root.transform, false); picture.transform.localPosition = new Vector3(0, 0, .05f);
            picture.transform.localRotation = Quaternion.Euler(0, 180, 0); picture.transform.localScale = new Vector3(width, height, 1);
            Object.DestroyImmediate(picture.GetComponent<Collider>());
            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = title };
            mat.SetTexture("_BaseMap", texture); mat.SetColor("_BaseColor", Color.white);
            AssetDatabase.CreateAsset(mat, AssetDatabase.GenerateUniqueAssetPath(a.folder + "/Illustration_" + main.theme + ".mat"));
            picture.GetComponent<Renderer>().sharedMaterial = mat;
            var target = root.AddComponent<GalleryTarget>(); target.kind = GalleryTargetKind.Artwork;
            target.title = title; target.description = label; target.pages = new[] { label }; target.images = new Texture[] { texture }; target.imageUVs = new[] { new Rect(0, 0, 1, 1) };
            var collider = root.AddComponent<BoxCollider>(); collider.isTrigger = true; collider.center = new Vector3(0, 0, .05f); collider.size = new Vector3(width + .13f, height + .13f, .18f);
            var record = root.AddComponent<GalleryArtworkRecord>(); record.stableId = AssetDatabase.AssetPathToGUID(exhibit.gameObject.scene.path) + ":illustration:" + main.theme;
            record.displayTitle = title; record.theme = main.theme;
            a.Sign("Illustration label", exhibit, position + new Vector3(0, -height / 2 - .13f, .01f), 0, new Vector2(1.4f, .18f), label);
            return true;
        }
        private static Texture2D Load(string file)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtFolder + file);
            if (texture == null) throw new InvalidOperationException("원본 일러스트 파일이 없습니다: " + ArtFolder + file);
            return texture;
        }
    }
}
