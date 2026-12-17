using System;
using System.Collections.Generic;
using System.Linq;
using ExistingGalleryFix;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DarkGalleryUpgrade.Editor
{
    internal static class DarkScenes
    {
        internal static void Interior(Scene scene, Transform root, Transform wing, DarkArt a, float unit, GalleryTarget[] artworks)
        {
            var old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "GALLERY_POLISH__Interior");
            if (old != null) old.SetActive(false);
            var shell = a.Group("01_Architecture", root).transform;
            shell.SetPositionAndRotation(wing.position, wing.rotation); shell.localScale = wing.lossyScale;
            // Four separate ceiling planes keep the existing floor plan and wall openings.
            var ceiling = a.Group("Ceilings__HideWhileEditing", shell).transform;
            a.Box("Main hall ceiling", ceiling, new Vector3(0, 4.32f, -14.5f), new Vector3(22, .12f, 9), a.wood);
            a.Box("West room ceiling", ceiling, new Vector3(-6.5f, 4.32f, -6), new Vector3(9, .12f, 8), a.wood);
            a.Box("East room ceiling", ceiling, new Vector3(6.5f, 4.32f, -6), new Vector3(9, .12f, 8), a.wood);
            a.Box("Passage ceiling", ceiling, new Vector3(0, 4.32f, -5), new Vector3(4, .12f, 10), a.wood);
            foreach (float z in new[] { -10.18f, -14.45f, -18.8f })
                a.Box("Structural cross beam", ceiling, new Vector3(0, 4.15f, z), new Vector3(21.7f, .19f, .21f), a.iron);
            foreach (float x in new[] { -10.8f, -2.15f, 2.15f, 10.8f })
                a.Box("Longitudinal beam", ceiling, new Vector3(x, 4.17f, -6), new Vector3(.16f, .2f, 7.7f), a.iron);
            for (int side = -1; side <= 1; side += 2)
            {
                a.Box("Hall cornice", shell, new Vector3(side * 10.84f, 3.94f, -14.5f), new Vector3(.13f, .12f, 8.7f), a.iron);
                a.Box("Side gallery cornice", shell, new Vector3(side * 10.84f, 3.94f, -6), new Vector3(.13f, .12f, 7.6f), a.iron);
            }
            a.Box("Hall picture rail", shell, new Vector3(0, 3.94f, -18.82f), new Vector3(21.6f, .10f, .12f), a.brass);

            var exhibits = a.Group("02_Individual_exhibits", root).transform;
            foreach (var target in artworks) Exhibit(target, exhibits, wing, a, unit);
            var entry = a.Group("03_Entry_reading", root).transform;
            entry.localScale = Vector3.one * unit;
            Vector3 entryFeet = new Vector3(-2.4f, 0, .15f);
            a.Model(DarkArt.Dungeon + "Candlestick_Floor_01.fbx", "Entrance candle stand", entry, entryFeet, 1.65f);
            a.Light("Entrance reading light", entry, entryFeet + new Vector3(0, 1.7f, 0), DarkArt.Hex("#E3C8A0"), 3.2f, 1.2f);
            var book = DarkGalleryInstaller.All<GalleryTarget>(scene).FirstOrDefault(t => t.name == "Entry_GuideBook");
            if (book != null)
            {
                book.title = "전시 안내";
                book.pages = new[] { "원화 기록관\n\n캐릭터의 세계와 제작 과정을 담은 전시입니다.\n각 작품실은 인물의 설정에 맞춰 꾸몄습니다.\n마음에 드는 작품 앞에서 천천히 살펴보세요." };
            }
            var oldControls = DarkGalleryInstaller.All<Transform>(scene).FirstOrDefault(t => t.name == "Entry_WallControls");
            if (oldControls != null)
            {
                oldControls.gameObject.SetActive(false);
                var plaque = a.Sign("Wall controls", root, oldControls.position, oldControls.eulerAngles.y, new Vector2(unit * 2.9f, unit * 1.45f),
                    "관람 안내\nW A S D  이동   ·   마우스 둘러보기\nE  작품 / 문 / 책\nTab  관람 기록   ·   F1  도움말");
                plaque.transform.position = oldControls.position;
            }
            // The old world-polish root also owned its return portal. Recreate a small one.
            var exit = a.Sign("Return to courtyard", entry, new Vector3(1.6f, 1.45f, 2.5f), 180, new Vector2(1.5f, .48f), "바깥 뜰\nE  나가기");
            Readable(exit, "바깥 뜰로", new[] { "바깥 뜰로 돌아갑니다." }, new Vector3(0, 0, .12f), new Vector3(1.6f, .6f, .6f), "Outside");
            a.Light("Passage visibility", shell, new Vector3(0, 3.8f, -5), DarkArt.Hex("#C3C8D2"), 7, .65f, new Vector3(0, 0, -5));
        }

        private static void Exhibit(GalleryTarget target, Transform parent, Transform wing, DarkArt a, float unit)
        {
            var record = target.GetComponent<GalleryArtworkRecord>();
            Bounds bounds = VisualBounds(target);
            Vector3 point = bounds.center; Vector3 local = wing.InverseTransformPoint(point);
            Vector3 normalLocal;
            if (local.z < -16.8f) normalLocal = Vector3.forward;
            else if (local.z > 0) normalLocal = local.x < 0 ? Vector3.right : Vector3.left;
            else if (Mathf.Abs(local.x) > 9.5f) normalLocal = local.x < 0 ? Vector3.right : Vector3.left;
            else if (local.z > -3.4f) normalLocal = Vector3.back;
            else normalLocal = new Vector3(-Mathf.Sign(local.x), 0, 0);
            Vector3 normal = wing.TransformDirection(normalLocal).normalized;
            Vector3 tangent = Vector3.Cross(Vector3.up, normal);
            float halfWidth = Mathf.Abs(tangent.x) * bounds.extents.x + Mathf.Abs(tangent.z) * bounds.extents.z;
            halfWidth = Mathf.Clamp(halfWidth / unit, .9f, 3.5f);
            var g = a.Group(record.displayTitle + "__" + record.theme, parent).transform;
            g.SetPositionAndRotation(new Vector3(point.x, wing.position.y + .03f, point.z), Quaternion.LookRotation(normal));
            g.localScale = Vector3.one * unit;
            string[] models; float[] heights; Color accent;
            switch (record.theme)
            {
                case "Jiangshi":
                    models = new[] { DarkArt.Props + "prop_talisman_lantern.prefab", DarkArt.Props + "prop_ritual_chest.prefab" };
                    heights = new[] { 1.65f, .95f }; accent = DarkArt.Hex("#B4754B"); break;
                case "Priest":
                    models = new[] { DarkArt.Props + "prop_chain_pedestal.prefab", DarkArt.Dungeon + "Candlestick_Floor_02.fbx" };
                    heights = new[] { 1.5f, 2.1f }; accent = DarkArt.Hex("#B4A6BB"); break;
                case "Demon":
                    models = new[] { DarkArt.Props + "prop_lilith_gothic_altar.prefab", DarkArt.Props + "prop_demon_candles.prefab" };
                    heights = new[] { 1.5f, 1.1f }; accent = DarkArt.Hex("#BB6552"); break;
                case "Agent":
                    models = new[] { DarkArt.Props + "prop_file_cabinet.prefab", DarkArt.Props + "prop_agent_dossier_pinboard.prefab" };
                    heights = new[] { 1.7f, 1.8f }; accent = DarkArt.Hex("#ADBAA9"); break;
                case "Nun":
                    models = new[] { DarkArt.Props + "prop_gothic_banner.prefab", DarkArt.Dungeon + "Candlestick_Floor_01.fbx" };
                    heights = new[] { 1.8f, 1.7f }; accent = DarkArt.Hex("#B29DAD"); break;
                case "Rat":
                    models = new[] { DarkArt.Dungeon + "Scale_01.fbx", DarkArt.Dungeon + "Glass_Jar_02.fbx" };
                    heights = new[] { .95f, .8f }; accent = DarkArt.Hex("#82A8AD"); break;
                case "Maid":
                    models = new[] { DarkArt.Decor + "13_MaidTeaCart.prefab", DarkArt.Decor + "14_MaidHaloClock.prefab" };
                    heights = new[] { 1.0f, 1.7f }; accent = DarkArt.Hex("#AAA2BB"); break;
                default:
                    models = new[] { DarkArt.Props + "prop_shark_coral_display.prefab", DarkArt.Decor + "12_MarineSonar.prefab" };
                    heights = new[] { 1.25f, 1.15f }; accent = DarkArt.Hex("#79A7A2"); break;
            }
            int illustrationSide = record.theme == "Nun" ? -1 : 1;
            bool hasIllustration = record.theme == "Nun" || record.theme == "Rat" || record.theme == "Demon";
            Vector3 illustrationPosition = new Vector3(illustrationSide * (halfWidth + .65f), 1.85f, .12f);
            if (!InFloor(wing.InverseTransformPoint(g.TransformPoint(illustrationPosition))))
            { illustrationSide *= -1; illustrationPosition.x *= -1; }
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                if (hasIllustration && side == illustrationSide) continue;
                Vector3 pos = new Vector3(side * (halfWidth + .5f), .02f, .48f);
                if (!InFloor(wing.InverseTransformPoint(g.TransformPoint(pos)))) continue;
                if (record.theme == "Rat")
                {
                    a.Box("Laboratory bench", g, pos + new Vector3(0, .43f, 0), new Vector3(.7f, .86f, .6f), a.iron);
                    pos.y += .88f;
                }
                var prop = a.Model(models[i], "Context prop " + (i + 1), g, pos, heights[i], i == 0 ? 12 : -9);
                // Keep a narrow footprint and never let decor overlap the artwork's projected width.
                Bounds pb = DarkArt.BoundsOf(prop);
                float propWidth = Mathf.Abs(tangent.x) * pb.size.x + Mathf.Abs(tangent.z) * pb.size.z;
                if (propWidth > unit * .92f) prop.transform.localScale *= unit * .92f / propWidth;
                a.Light("Accent on side prop", g, pos + new Vector3(0, 2.7f, .85f), accent, 3.7f, .85f, pos + Vector3.up * .5f);
                if (record.theme == "Demon")
                    a.Vfx("Slow embers", g, pos + Vector3.up * .55f, new Vector3(.38f, .12f, .2f), new Color(1, .48f, .2f, .7f), 1.2f, 3.8f, .035f, .18f);
                else if (record.theme == "Jiangshi")
                    a.Vfx("Incense trace", g, pos + Vector3.up * .6f, new Vector3(.06f, .05f, .06f), new Color(.65f, .67f, .7f, .15f), .8f, 4, .28f, .11f);
                else if (record.theme == "Marine")
                    a.Vfx("Water motes", g, pos + Vector3.up * .4f, new Vector3(.5f, .12f, .4f), new Color(.5f, .78f, .78f, .32f), .8f, 4.5f, .045f, .12f);
                else
                    a.Vfx("Suspended dust", g, pos + Vector3.up * 1.3f, new Vector3(.65f, 1.2f, .4f), new Color(.78f, .8f, .84f, .3f), .8f, 5, .018f, .016f);
            }
            // Neutral light is reserved for the original art; colored accents point at props.
            float centerY = Mathf.Max(1.6f, (point.y - wing.position.y) / unit);
            a.Light("Neutral artwork light", g, new Vector3(0, centerY + 1.25f, 1.6f), DarkArt.Hex("#EEE9DF"), 5.3f, 1.45f, new Vector3(0, centerY, 0));
            a.Sign("Exhibit caption", g, new Vector3(0, .7f, .18f), 0, new Vector2(1.7f, .25f), record.displayTitle);
            if (hasIllustration) GalleryArtworkContent.Illustration(record, g, a, illustrationPosition);
            if (record.theme == "Priest" || record.theme == "Demon")
            {
                // Slim iron ribs frame the display, leaving the original image completely open.
                foreach (int side in new[] { -1, 1 })
                    a.Box("Iron wall rib", g, new Vector3(side * (halfWidth + .14f), 1.9f, -.06f), new Vector3(.055f, 3.5f, .065f), a.iron);
            }
        }
        private static bool InFloor(Vector3 p)
        {
            if (p.x < -10.5f || p.x > 10.5f || p.z < -18.5f || p.z > 6.3f) return false;
            if (p.z > -10 && p.z < 0 && Mathf.Abs(p.x) < 2.75f) return false;
            if (p.z > 0 && Mathf.Abs(p.x) > 5.1f) return false;
            return true;
        }
        private static Bounds VisualBounds(GalleryTarget t)
        {
            var rs = t.GetComponentsInChildren<Renderer>(true).Where(r => !(r is ParticleSystemRenderer)).ToArray();
            if (rs.Length > 0)
            { Bounds b = rs[0].bounds; foreach (var r in rs.Skip(1)) b.Encapsulate(r.bounds); return b; }
            var collider = t.GetComponent<Collider>();
            return collider != null ? collider.bounds : new Bounds(t.transform.position, Vector3.one * 12);
        }

        internal static void Outside(Scene scene, Transform root, DarkArt a, float unit)
        {
            DarkGalleryInstaller.FindVisitor(scene, out var mover, out _, out _);
            Transform oldGarden = DarkGalleryInstaller.All<Transform>(scene).FirstOrDefault(t => t.name == "Moonlit arrival garden");
            if (oldGarden == null) throw new InvalidOperationException("Outside의 기존 Moonlit arrival garden을 찾지 못했습니다.");
            Vector3 origin = oldGarden.position; Quaternion rotation = oldGarden.rotation;
            oldGarden.gameObject.SetActive(false);
            // Keep the old root alive: its GalleryReaderUI is still used by the door/book bridge.
            var grounds = a.Group("01_Ruined_courtyard", root).transform;
            grounds.SetPositionAndRotation(origin, rotation); grounds.localScale = Vector3.one * unit;
            float length = Mathf.Max(8, grounds.InverseTransformPoint(mover.transform.position).z);
            a.Box("Continuous walkable ground", grounds, new Vector3(0, -.22f, length * .5f), new Vector3(26, .44f, length + 12), a.stone, true);
            foreach (int side in new[] { -1, 1 })
                a.Box("Courtyard boundary wall", grounds, new Vector3(side * 12.5f, .6f, length * .5f), new Vector3(.6f, 1.2f, length + 11.2f), a.stone, true);
            a.Box("Far courtyard wall", grounds, new Vector3(0, .6f, length + 5.5f), new Vector3(25.5f, 1.2f, .6f), a.stone, true);
            a.Box("Rear boundary wall", grounds, new Vector3(0, .6f, -5.5f), new Vector3(25.5f, 1.2f, .6f), a.stone, true);
            int rows = Mathf.CeilToInt((length + 1.5f) / 1.15f);
            for (int row = 0; row < rows; row++)
                for (int lane = -1; lane <= 1; lane++)
                {
                    float shift = row % 2 == 0 ? .08f : -.06f;
                    var slab = a.Box("Worn approach slab", grounds, new Vector3(lane * .96f + shift, .035f, .6f + row * 1.15f), new Vector3(.93f, .07f, 1.11f), a.ash);
                    slab.transform.localRotation = Quaternion.Euler(0, (row * 7 + lane * 3) % 5 - 2, 0);
                }
            var gate = a.Group("02_Stone_archive_entrance", grounds).transform;
            a.Model(DarkArt.Props + "prop_gothic_arched_portal.prefab", "Gothic stone portal", gate, Vector3.zero, 5.4f);
            a.Box("Left gate pier", gate, new Vector3(-2.4f, 2.2f, -.25f), new Vector3(1.25f, 4.4f, 1.1f), a.stone, true);
            a.Box("Right gate pier", gate, new Vector3(2.4f, 2.45f, -.25f), new Vector3(1.25f, 4.9f, 1.1f), a.stone, true);
            for (int s = -1; s <= 1; s += 2)
            {
                a.Box("Pier footing", gate, new Vector3(s * 2.4f, .16f, -.12f), new Vector3(1.5f, .32f, 1.4f), a.ash, true);
                a.Box("Broken return wall", gate, new Vector3(s * 4.3f, 1.2f, -.7f), new Vector3(2.7f, 2.4f, .7f), a.stone, true);
                a.Model(DarkArt.Dungeon + "Candlestick_Floor_02.fbx", "Gate candle", gate, new Vector3(s * 1.9f, 0, 1.1f), 1.75f);
                a.Light("Gate candle light", gate, new Vector3(s * 1.9f, 1.8f, 1.1f), DarkArt.Hex("#DBAF78"), 4.4f, 1.6f);
                a.Vfx("Gate ember drift", gate, new Vector3(s * 1.9f, 1.75f, 1.1f), new Vector3(.16f, .08f, .16f), new Color(1, .56f, .27f, .6f), .7f, 2.5f, .025f, .12f);
            }
            var door = a.Model("Assets/MedievalTavernPack/Meshes/Architecture/Door_01.FBX", "Archive entrance door", gate, new Vector3(0, 0, -.12f), 3.5f, 180);
            var portal = door.AddComponent<GalleryTarget>(); portal.kind = GalleryTargetKind.ScenePortal; portal.title = "원화 전시실"; portal.destinationScene = "mungahye";
            var trigger = a.Group("Entrance interaction", gate, new Vector3(0, 1.6f, .3f));
            var linked = trigger.AddComponent<GalleryTarget>(); linked.kind = GalleryTargetKind.ScenePortal; linked.title = "원화 전시실"; linked.destinationScene = "mungahye";
            var tc = trigger.AddComponent<BoxCollider>(); tc.isTrigger = true; tc.size = new Vector3(2.6f, 3.2f, .7f);
            a.Sign("Gallery name", gate, new Vector3(0, 4.15f, .25f), 0, new Vector2(3.2f, .65f), "원화 기록관\nCHARACTER ARCHIVE");
            a.Light("Stone gate grazing light", gate, new Vector3(0, 4.8f, 3), DarkArt.Hex("#9EABBE"), 8, .8f, new Vector3(0, 2, 0));
            var relics = a.Group("03_Weathered_details", grounds).transform;
            // Uneven groups leave the promenade clear; no repeated ornamental garden beds.
            Tree(a, relics, new Vector3(-5.2f, 0, 4.1f), 1.05f, -17);
            Tree(a, relics, new Vector3(6.7f, 0, length - 1.5f), .8f, 48);
            Tree(a, relics, new Vector3(-7.3f, 0, length + 1), 1.2f, 110);
            for (int i = 0; i < 7; i++)
            {
                float side = i % 2 == 0 ? -1 : 1;
                var rubble = a.Box("Fallen masonry", relics, new Vector3(side * (3.5f + (i % 3) * .43f), .12f, 2.7f + i * .9f), new Vector3(.65f, .32f, .45f), a.stone);
                rubble.transform.localRotation = Quaternion.Euler(i * 4 % 13, i * 37, i * 3 % 11);
            }
            foreach (var p in new[] { new Vector3(-2.7f, 0, 4.3f), new Vector3(2.9f, 0, length - .4f) })
            {
                a.Model(DarkArt.Dungeon + "Lantern_02.fbx", "Path lantern", relics, p, .65f);
                a.Light("Low path light", relics, p + Vector3.up * .5f, DarkArt.Hex("#D0AB7A"), 4.6f, .9f);
            }
            a.Vfx("Low courtyard haze", grounds, new Vector3(-4.4f, .12f, length * .58f), new Vector3(3.5f, .2f, length * .8f), new Color(.35f, .42f, .5f, .12f), 1.2f, 11, 2.5f, .015f);
            a.Vfx("Gate dust", gate, new Vector3(0, 2.2f, 1.3f), new Vector3(3.6f, 2.6f, .8f), new Color(.75f, .76f, .8f, .25f), 1.8f, 6, .018f, .02f);
            var welcome = a.Group("04_Visitor_ledger", grounds).transform;
            a.Model(DarkArt.Dungeon + "Rostrum_Preset_01.fbx", "Visitor ledger lectern", welcome, new Vector3(-2.6f, 0, length - 1), 1.2f, 20);
            var guide = a.Sign("Arrival guide", welcome, new Vector3(-2.6f, 1.45f, length - 1), 20, new Vector2(1.3f, .5f), "전시 안내\nE  읽기");
            Readable(guide, "원화 기록관", new[] { "원화 기록관\n\n캐릭터의 세계와 제작 과정을 담은 전시입니다.\n앞쪽 석문을 지나 각 작품실을 둘러보세요." }, new Vector3(0, 0, .08f), new Vector3(1.5f, .7f, .5f));
            a.Light("Ledger reading light", welcome, new Vector3(-2.6f, 2.5f, length), DarkArt.Hex("#DFC6A0"), 3.7f, 1, new Vector3(-2.6f, .7f, length - 1));
        }

        private static void Tree(DarkArt a, Transform root, Vector3 position, float scale, float yaw)
        {
            var g = a.Group("Bare wind-bent tree", root, position, yaw).transform; g.localScale = Vector3.one * scale;
            a.Mesh("Bent trunk", g, Vector3.zero, DarkMesh.Tube(new[] { Vector3.zero, new Vector3(.13f, 1.1f, .07f), new Vector3(-.08f, 2.3f, .08f), new Vector3(.22f, 3.6f, .17f), new Vector3(.4f, 4.6f, .22f) }, .11f, 7), a.wood);
            var branches = new[] {
                new[] { new Vector3(.05f, 2.2f, .08f), new Vector3(-.65f, 2.7f, .2f), new Vector3(-1.15f, 3.45f, .35f), new Vector3(-1.75f, 3.7f, .46f) },
                new[] { new Vector3(.15f, 3.1f, .12f), new Vector3(.85f, 3.45f, -.2f), new Vector3(1.2f, 4.2f, -.43f) },
                new[] { new Vector3(-.35f, 2.6f, .15f), new Vector3(-.55f, 3.45f, -.38f), new Vector3(-.3f, 4.15f, -.58f) },
                new[] { new Vector3(.3f, 3.9f, .2f), new Vector3(-.18f, 4.5f, .3f), new Vector3(-.6f, 4.9f, .42f) } };
            for (int i = 0; i < branches.Length; i++) a.Mesh("Dry branch", g, Vector3.zero, DarkMesh.Tube(branches[i], .04f - i * .006f, 6), a.wood);
        }
        private static void Readable(GameObject go, string title, string[] pages, Vector3 center, Vector3 size, string destination = null)
        {
            var t = go.AddComponent<GalleryTarget>(); t.title = title; t.pages = pages; t.kind = destination == null ? GalleryTargetKind.Readable : GalleryTargetKind.ScenePortal; t.destinationScene = destination;
            var c = go.AddComponent<BoxCollider>(); c.isTrigger = true; c.center = center; c.size = size;
        }
    }
}
