using System;
using System.Collections.Generic;
using System.Linq;
using ExistingGalleryFix;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GalleryWorldPolish.Editor
{
    internal static class OutsidePolish
    {
        internal static void Build(Scene scene, Transform root, PolishArt a, float unit)
        {
            GalleryWorldPolishInstaller.FindVisitor(scene, out var mover, out var camera, out var body);
            var oldZone = GalleryWorldPolishInstaller.All<MonoBehaviour>(scene).FirstOrDefault(c => c.GetType().Name == "SceneZone" &&
                new SerializedObject(c).FindProperty("sceneName")?.stringValue == "mungahye");
            var oldPortal = GalleryWorldPolishInstaller.All<GalleryTarget>(scene).FirstOrDefault(t => t.kind == GalleryTargetKind.ScenePortal && t.destinationScene == "mungahye");
            Transform entrance = oldZone != null ? oldZone.transform : oldPortal != null ? oldPortal.transform : null;
            if (entrance == null) throw new InvalidOperationException("Outside의 기존 mungahye 입장 지점을 찾지 못했습니다.");
            Vector3 origin = entrance.position; origin.y = 0;
            var originalFloor = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "floor");
            if (originalFloor != null)
            {
                var floorCollider = originalFloor.GetComponent<Collider>();
                origin.y = floorCollider != null ? floorCollider.bounds.max.y : originalFloor.transform.position.y;
            }
            Vector3 outwards = mover.transform.position - origin; outwards.y = 0;
            if (outwards.magnitude < unit * 4) throw new InvalidOperationException("기존 입장 지점과 시작 위치 사이에 정원을 만들 공간이 부족합니다.");
            float length = outwards.magnitude / unit;
            // Keep spawn and destination horizontal coordinates. The garden replaces only named
            // blockout objects; old assets remain in the project and in the scene backup.
            foreach (var obj in scene.GetRootGameObjects())
            {
                string n = obj.name;
                if (n == "walls" || n == "floor" || n.StartsWith("Window_02", StringComparison.Ordinal) ||
                    n == "Books_33" || n == "Books_Preset_02" || n == "Biped_Humanoid" ||
                    n == "Text (TMP)" || n == "Text (TMP) (1)") obj.SetActive(false);
            }
            entrance.gameObject.SetActive(false);
            var garden = a.Group("Moonlit arrival garden", root).transform;
            garden.SetPositionAndRotation(origin, Quaternion.LookRotation(outwards)); garden.localScale = Vector3.one * unit;
            var landscape = a.Group("01_Garden_and_Path", garden).transform;
            var gateway = a.Group("02_Moon_Gallery_Entrance", garden).transform;
            var planting = a.Group("03_Mushroom_Gardens", garden).transform;
            var visitors = a.Group("04_Rabbit_and_Welcome", garden).transform;
            var lighting = a.Group("05_Lanterns_and_Guiding_Lights", garden).transform;

            float back = length + 4;
            a.Box("Continuous garden ground", landscape, new Vector3(0, -.25f, (back - 4) / 2), new Vector3(26, .5f, back + 4), a.grass, true);
            a.Box("Dark earth foundation", landscape, new Vector3(0, -.6f, (back - 4) / 2), new Vector3(26.3f, .28f, back + 4.3f), a.dark);
            int stones = Mathf.CeilToInt((length + 1.5f) / .65f);
            for (int i = 0; i < stones; i++)
            {
                float z = .55f + i * .65f; float x = Mathf.Sin(z * .7f) * .26f;
                for (int lane = -1; lane <= 1; lane++)
                {
                    var stone = a.Disc("Soft edged paving", landscape, new Vector3(x + lane * .91f, .027f, z + (lane % 2) * .08f), new Vector3(.96f, .026f, .69f), (i + lane) % 3 == 0 ? a.cream : a.stone);
                    stone.transform.localRotation = Quaternion.Euler(0, (i * 11 + lane * 13) % 15, 0);
                }
            }
            a.Disc("Entrance apron border", landscape, new Vector3(0, .018f, .55f), new Vector3(6.4f, .018f, 3.1f), a.gold);
            a.Disc("Entrance apron", landscape, new Vector3(0, .055f, .55f), new Vector3(6.22f, .018f, 2.95f), a.stone);
            Entrance(a, gateway);

            var random = new System.Random(20261216);
            for (int side = -1; side <= 1; side += 2)
            {
                // Garden beds sit outside a clear three-unit promenade.
                for (int bed = 0; bed < 3; bed++)
                {
                    float z = 2 + bed * (length - 1.5f) / 3;
                    Vector3 p = new Vector3(side * (3.8f + (bed % 2) * .45f), 0, z);
                    a.Ball("Rounded moss bed", planting, p + new Vector3(0, -.08f, 0), new Vector3(3.2f, .45f, 2.1f), a.sage);
                    for (int m = 0; m < 4; m++)
                    {
                        Vector3 v = p + new Vector3((float)random.NextDouble() * 1.6f - .8f, 0, (float)random.NextDouble() * 1.2f - .6f);
                        a.Mushroom(planting, v, .5f + (float)random.NextDouble() * .65f, m % 2 == 0 ? a.rose : a.lavender, side * (m - 1) * 5);
                        Flower(a, planting, v + new Vector3(.45f, 0, .35f), m % 2 == 0 ? a.cream : a.mint);
                    }
                    a.Lantern(lighting, new Vector3(side * 2.0f, 0, z + .65f), 1, bed != 1);
                    // Floating fireflies mark the path without adding particle dependencies.
                    for (int n = 0; n < 2; n++)
                    {
                        var f = a.Ball("Guiding firefly", lighting, new Vector3(side * (1.7f + n * .5f), 1.1f + n * .48f, z + .4f), Vector3.one * .055f, a.glow);
                        f.isStatic = false; var motion = f.AddComponent<GalleryGentleMotion>(); motion.bob = .11f; motion.tilt = 0; motion.phase = bed + n * 2;
                    }
                }
                for (int n = 0; n < 4; n++)
                    Tree(a, planting, new Vector3(side * (7.2f + (n % 2) * 2), 0, -.6f + n * (length + 2) / 3), 1.0f + n % 2 * .22f, n % 2 == 0 ? a.lavender : a.mint);
                Fence(a, landscape, new Vector3(side * 11.8f, 0, -2.8f), new Vector3(side * 11.8f, 0, back - .2f));
                a.Plant(gateway, new Vector3(side * 3, 0, .6f), 1.3f);
                a.Lantern(lighting, new Vector3(side * 2.9f, 0, .3f), 1.4f);
            }
            Fence(a, landscape, new Vector3(-11.8f, 0, back - .2f), new Vector3(11.8f, 0, back - .2f));
            // Invisible boundary is backed by visible fence/hedge, never placed in the path.
            a.Box("Back garden hedge", landscape, new Vector3(0, .75f, back), new Vector3(24, 1.5f, .55f), a.sage, true);
            a.Box("Left boundary hedge", landscape, new Vector3(-12.2f, .65f, (back - 3) / 2), new Vector3(.6f, 1.3f, back + 3), a.sage, true);
            a.Box("Right boundary hedge", landscape, new Vector3(12.2f, .65f, (back - 3) / 2), new Vector3(.6f, 1.3f, back + 3), a.sage, true);
            a.Box("Behind entrance boundary", landscape, new Vector3(0, 1, -3.5f), new Vector3(26, 2, .5f), a.sage, true);
            Bunny(a, visitors, new Vector3(-3.05f, 0, length - 1.2f));
            var welcome = a.Plaque(visitors, new Vector3(3.05f, 1.65f, length - 1.1f), -12, new Vector2(2.3f, 1.2f), "달빛 원화 정원\nWASD 이동 · 마우스 시점\nE 관람 / 입장 · F1 도움말");
            a.Line("Welcome sign post", welcome.transform, new Vector3(0, -.5f, 0), new Vector3(0, -1.65f, 0), .11f, a.gold);
            GalleryWorldPolishInstaller.Readable(welcome, "관람 안내", WelcomePages(), new Vector3(0, 0, .12f), new Vector3(2.4f, 1.3f, .2f));
            Bench(a, visitors, new Vector3(6.3f, 0, length * .52f), -75);
            GalleryWorldPolishInstaller.EnsureVisitor(scene, root, a.font, unit);
            // Correct only vertical ground penetration caused by the old scaled controller.
            float foot = body.transform.TransformPoint(body.center).y - body.height * Mathf.Abs(body.transform.lossyScale.y) / 2;
            if (foot < origin.y + .08f * unit)
            {
                bool enabled = body.enabled; body.enabled = false;
                mover.transform.position += Vector3.up * (origin.y + .08f * unit - foot); body.enabled = enabled;
            }
        }

        private static void Entrance(PolishArt a, Transform p)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                a.Box("Stone gate pier", p, new Vector3(s * 2.4f, 1.9f, 0), new Vector3(.65f, 3.8f, .85f), a.stone, true);
                a.Box("Pier plinth", p, new Vector3(s * 2.4f, .16f, 0), new Vector3(.9f, .32f, 1.05f), a.cream, true);
                a.Box("Pier cap", p, new Vector3(s * 2.4f, 3.68f, 0), new Vector3(.83f, .18f, 1), a.gold);
                a.Box("Gallery side wall", p, new Vector3(s * 5.5f, 2, -.9f), new Vector3(5.8f, 4, .65f), a.stone, true);
                a.Box("Sage panel", p, new Vector3(s * 5.5f, 1.9f, -.54f), new Vector3(4.9f, 3.1f, .06f), a.sage);
                a.Arch("Side window gilt arch", p, new Vector3(s * 5.5f, 2.2f, -.45f), .65f, .75f, .06f, a.gold);
                a.Box("Warm window", p, new Vector3(s * 5.5f, 1.7f, -.44f), new Vector3(1.3f, 1.1f, .05f), a.glass);
                a.Line("Window mullion", p, new Vector3(s * 5.5f, 1.15f, -.36f), new Vector3(s * 5.5f, 2.9f, -.36f), .045f, a.gold);
            }
            a.Arch("Rounded stone portal", p, new Vector3(0, 3.65f, 0), 2.08f, 1.8f, .45f, a.cream);
            a.Arch("Inner gold reveal", p, new Vector3(0, 3.65f, .13f), 2.04f, 1.77f, .075f, a.gold);
            a.Moon(p, new Vector3(0, 5.86f, .15f), .9f);
            var door = a.Group("ENTER_GALLERY__E", p).transform;
            a.MeshObject("Moonstone arched entry door", door, new Vector3(0, 0, -.13f), PolishMesh.ArchedPanel(2.05f, 3.65f, 1.77f, .22f), a.sage);
            var doorCollision = door.gameObject.AddComponent<BoxCollider>();
            doorCollision.center = new Vector3(0, 2.4f, -.13f); doorCollision.size = new Vector3(4.1f, 4.8f, .22f);
            for (int s = -1; s <= 1; s += 2)
            {
                a.Box("Recessed door panel", door, new Vector3(s * 1.02f, 1.9f, .005f), new Vector3(1.7f, 3.45f, .04f), a.dark);
                a.Box("Inlaid sage panel", door, new Vector3(s * 1.02f, 1.9f, .035f), new Vector3(1.53f, 3.28f, .035f), a.sage);
                a.Line("Gold handle", door, new Vector3(s * .22f, 1.9f, .18f), new Vector3(s * .22f, 2.4f, .18f), .055f, a.gold);
                a.Moon(door, new Vector3(s * 1.02f, 2.85f, .12f), .5f);
            }
            a.Plaque(p, new Vector3(0, 4.37f, .19f), 0, new Vector2(2.9f, .52f), "MOONLIGHT  ARCHIVE");
            a.Plaque(door, new Vector3(0, 1.2f, .19f), 0, new Vector2(1.5f, .4f), "[E] 전시관 입장");
            GalleryWorldPolishInstaller.Readable(door.gameObject, "전시관으로 들어가기", new string[0], new Vector3(0, 2.4f, .32f), new Vector3(4.1f, 4.8f, .3f), "mungahye");
            a.Light("Entrance warm invitation", p, new Vector3(0, 4.0f, 1.2f), PolishArt.Warm, 5, 2.6f);
        }

        private static string[] WelcomePages() => new[] {
            "달빛 원화 정원에 오신 것을 환영합니다.\n\n등불을 따라 돌길 끝의 달 모양 문으로 가 주세요. 문을 바라보고 E를 누르면 전시관으로 들어갑니다.",
            "W A S D  이동\n마우스  시점 돌리기\nE  문 열기 · 작품 보기 · 안내 읽기\n← / →  작품과 안내 페이지 넘기기\nE / Esc  설명 닫기\nF1  조작 도움말\n\n작품 가까이에서 액자를 바라보면 안내가 표시됩니다."
        };

        private static void Bunny(PolishArt a, Transform p, Vector3 pos)
        {
            var anchor = a.Group("Rabbit curator__E", p, pos, 10).transform;
            a.Disc("Curator platform", anchor, new Vector3(0, .06f, 0), new Vector3(1.8f, .06f, 1.4f), a.stone);
            var g = a.Group("Breathing rabbit", anchor, new Vector3(0, .13f, 0)).transform;
            a.Ball("Round body", g, new Vector3(0, .58f, 0), new Vector3(.9f, 1.04f, .72f), a.cream);
            a.Ball("Soft belly", g, new Vector3(0, .52f, .27f), new Vector3(.57f, .62f, .21f), a.mint);
            a.Ball("Cheerful head", g, new Vector3(0, 1.35f, .07f), new Vector3(1.02f, .90f, .85f), a.cream);
            for (int s = -1; s <= 1; s += 2)
            {
                var ear = a.Group("Long rabbit ear", g, new Vector3(s * .29f, 1.9f, .01f)).transform;
                ear.localRotation = Quaternion.Euler(s == 1 ? -7 : 12, 0, s * -13);
                a.Ball("Ear silhouette", ear, new Vector3(0, .23f, 0), new Vector3(.29f, 1.04f, .24f), a.cream);
                a.Ball("Rose ear inset", ear, new Vector3(0, .24f, .105f), new Vector3(.13f, .72f, .06f), a.rose);
                a.Ball("Bright eye", g, new Vector3(s * .20f, 1.41f, .456f), new Vector3(.065f, .095f, .045f), a.dark);
                a.Ball("Eye glint", g, new Vector3(s * .20f - .012f, 1.43f, .478f), Vector3.one * .018f, a.cream);
                a.Ball("Rosy cheek", g, new Vector3(s * .33f, 1.25f, .425f), new Vector3(.16f, .075f, .03f), a.rose);
                a.Ball("Velvet paw", g, new Vector3(s * .29f, .10f, .27f), new Vector3(.37f, .22f, .42f), a.cream);
                var arm = a.Ball("Book holding arm", g, new Vector3(s * .4f, .75f, .29f), new Vector3(.23f, .49f, .25f), a.cream);
                arm.transform.localEulerAngles = new Vector3(-20, 0, s * 16);
            }
            a.Ball("Little nose", g, new Vector3(0, 1.25f, .498f), new Vector3(.075f, .05f, .035f), a.rose);
            a.Line("Smile left", g, new Vector3(0, 1.21f, .493f), new Vector3(-.065f, 1.18f, .479f), .016f, a.dark);
            a.Line("Smile right", g, new Vector3(0, 1.21f, .493f), new Vector3(.065f, 1.18f, .479f), .016f, a.dark);
            a.Ball("Cotton tail", g, new Vector3(.43f, .40f, -.24f), Vector3.one * .32f, a.cream);
            a.Ball("Scarf", g, new Vector3(0, 1.0f, .04f), new Vector3(.75f, .18f, .65f), a.lavender);
            a.Box("Scarf end", g, new Vector3(.26f, .82f, .35f), new Vector3(.17f, .32f, .07f), a.lavender);
            a.Box("Curator book", g, new Vector3(0, .72f, .43f), new Vector3(.52f, .42f, .10f), a.rug);
            a.Moon(g, new Vector3(0, .73f, .5f), .17f);
            foreach (var t in g.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = false;
            var idle = g.gameObject.AddComponent<GalleryGentleMotion>(); idle.bob = .022f; idle.tilt = 1.5f;
            a.Plaque(anchor, new Vector3(0, .33f, .72f), 0, new Vector2(1.30f, .34f), "토끼 안내원 · E");
            GalleryWorldPolishInstaller.Readable(anchor.gameObject, "토끼 안내원과 이야기", WelcomePages(), new Vector3(0, 1.4f, .3f), new Vector3(1.3f, 2.8f, 1));
        }

        private static void Flower(PolishArt a, Transform p, Vector3 pos, Material petals)
        {
            var g = a.Group("Star flower", p, pos).transform;
            a.Line("Stem", g, Vector3.zero, new Vector3(.05f, .40f, 0), .023f, a.sage);
            for (int i = 0; i < 5; i++) { float r = i * Mathf.PI * 2 / 5; var b = a.Ball("Petal", g, new Vector3(.05f + Mathf.Cos(r) * .09f, .41f, Mathf.Sin(r) * .09f), new Vector3(.12f, .06f, .12f), petals); }
            a.Ball("Gold heart", g, new Vector3(.05f, .46f, 0), Vector3.one * .065f, a.gold);
        }

        private static void Tree(PolishArt a, Transform p, Vector3 pos, float scale, Material leaves)
        {
            var g = a.Group("Cloud willow", p, pos, pos.x * 5).transform; g.localScale = Vector3.one * scale;
            a.Line("Curving trunk lower", g, new Vector3(0, 0, 0), new Vector3(.15f, 1.7f, 0), .24f, a.wood);
            a.Line("Curving trunk upper", g, new Vector3(.15f, 1.7f, 0), new Vector3(-.12f, 3.0f, .05f), .16f, a.wood);
            a.Line("Branch", g, new Vector3(.1f, 1.8f, 0), new Vector3(.8f, 2.65f, .2f), .12f, a.wood);
            a.Ball("Cloud crown", g, new Vector3(-.12f, 3, 0), new Vector3(2.05f, 1.75f, 1.75f), leaves);
            a.Ball("Cloud crown side", g, new Vector3(.86f, 2.72f, .1f), new Vector3(1.45f, 1.3f, 1.35f), leaves);
            a.Ball("Cloud crown lower", g, new Vector3(-.82f, 2.65f, -.12f), new Vector3(1.35f, 1.35f, 1.3f), leaves);
            var c = g.gameObject.AddComponent<BoxCollider>(); c.center = new Vector3(0, 1.3f, 0); c.size = new Vector3(.35f, 2.6f, .35f);
        }

        private static void Fence(PolishArt a, Transform p, Vector3 from, Vector3 to)
        {
            float length = Vector3.Distance(from, to); int bays = Mathf.CeilToInt(length / 1.65f);
            for (int i = 0; i <= bays; i++)
            {
                Vector3 pos = Vector3.Lerp(from, to, (float)i / bays);
                a.Line("Ivory fence post", p, pos, pos + Vector3.up * 1.15f, .10f, a.cream);
                a.Ball("Gold finial", p, pos + Vector3.up * 1.22f, Vector3.one * .18f, a.gold);
                if (i < bays)
                {
                    Vector3 end = Vector3.Lerp(from, to, (float)(i + 1) / bays);
                    a.Line("Fence lower rail", p, pos + Vector3.up * .3f, end + Vector3.up * .3f, .055f, a.sage);
                    a.Line("Fence upper rail", p, pos + Vector3.up * .83f, end + Vector3.up * .83f, .055f, a.sage);
                }
            }
        }

        private static void Bench(PolishArt a, Transform p, Vector3 pos, float yaw)
        {
            var g = a.Group("Garden reading bench", p, pos, yaw).transform;
            a.Box("Sage seat", g, new Vector3(0, .48f, 0), new Vector3(2.0f, .13f, .65f), a.sage, true);
            for (int s = -1; s <= 1; s += 2)
            {
                a.Box("Ivory leg", g, new Vector3(s * .78f, .25f, 0), new Vector3(.13f, .5f, .57f), a.cream, true);
                a.Line("Back upright", g, new Vector3(s * .78f, .4f, -.28f), new Vector3(s * .78f, 1.25f, -.35f), .09f, a.cream);
            }
            a.Box("Curved back support", g, new Vector3(0, .98f, -.32f), new Vector3(1.85f, .4f, .10f), a.sage);
            a.Arch("Gold back arch", g, new Vector3(0, 1.16f, -.32f), .83f, .22f, .04f, a.gold);
            a.Books(g, new Vector3(.55f, .62f, 0), .45f);
        }
    }
}
