using System.Collections.Generic;
using System.Linq;
using ExistingGalleryFix;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GalleryWorldPolish.Editor
{
    internal static class InteriorPolish
    {
        internal static void Build(Scene scene, Transform root, Transform wing, PolishArt art, float unit)
        {
            var local = art.Group("Existing wing coordinates", root).transform;
            local.SetPositionAndRotation(wing.position, wing.rotation); local.localScale = wing.lossyScale;
            var architecture = art.Group("01_Architecture", local).transform;
            var props = art.Group("02_Furniture_and_Plants", local).transform;
            var lights = art.Group("03_Art_Lighting", local).transform;
            var signs = art.Group("04_Wayfinding", local).transform;
            var ceiling = art.Group("05_Ceiling__HideWhileEditing", local).transform;

            // New fittings follow the existing wing transform; no original artwork/door is moved.
            foreach (float z in new[] { -1.0f, -3.7f, -8.4f, -10.1f })
            {
                art.Arch("Hall vault rib", architecture, new Vector3(0, 3.58f, z), 1.86f, .48f, .065f, art.gold);
                for (int side = -1; side <= 1; side += 2)
                    art.Box("Rib corbel", architecture, new Vector3(side * 1.87f, 3.50f, z), new Vector3(.18f, .26f, .22f), art.dark);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                var doorway = art.Group("Side gallery arch", architecture, new Vector3(side * 1.80f, 0, -6), side < 0 ? 90 : -90).transform;
                art.Arch("Gilt arch above existing door", doorway, new Vector3(0, 3.36f, 0), 1.45f, .52f, .07f, art.gold);
                art.Moon(doorway, new Vector3(0, 4.02f, 0), .22f);
                art.Plaque(signs, new Vector3(side * 1.76f, 3.24f, -6), side < 0 ? 90 : -90, new Vector2(1.6f, .32f), side < 0 ? "I · 그림자의 기록" : "II · 새로운 세계");
                art.Disc("Reading rug border", props, new Vector3(side * 6.5f, .023f, -6.6f), new Vector3(3.2f, .009f, 1.85f), art.gold);
                art.Disc("Reading rug", props, new Vector3(side * 6.5f, .045f, -6.6f), new Vector3(3.10f, .009f, 1.75f), art.rug);
                art.Chandelier(lights, new Vector3(side * 6.5f, 3.65f, -6.2f), .65f);
                art.Chandelier(lights, new Vector3(side * 6.0f, 3.68f, -14.3f), .85f);

                PlaceIfClear(scene, art, props, new Vector3(side * 9.65f, 0, -9.22f), new Vector3(1.6f, 2.65f, .8f), unit,
                    p => art.Bookcase(props, p, 0));
                PlaceIfClear(scene, art, props, new Vector3(side * 9.4f, 0, -10.65f), new Vector3(1.6f, 2.65f, .8f), unit,
                    p => art.Bookcase(props, p, 180));
                foreach (float z in new[] { -3.15f, -11.7f, -17.7f })
                    PlaceIfClear(scene, art, props, new Vector3(side * 10.1f, 0, z), new Vector3(1.1f, 1.6f, 1.1f), unit,
                        p => art.Plant(props, p, 1));
                PlaceIfClear(scene, art, props, new Vector3(side * 8.8f, 0, -7.25f), new Vector3(.95f, 1.6f, .95f), unit,
                    p => SideTable(art, props, p));

                // A low wall dado stays below the artwork and follows the outer wall only.
                foreach (float z in new[] { -3.2f, -5.15f, -7.1f, -8.95f, -11.3f, -13.35f, -15.4f, -17.45f })
                {
                    var panel = art.Group("Walnut dado panel", architecture, new Vector3(side * 10.83f, .57f, z), side < 0 ? 90 : -90).transform;
                    art.Box("Recessed wood", panel, Vector3.zero, new Vector3(1.65f, .80f, .05f), art.wood);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        art.Box("Vertical brass beading", panel, new Vector3(s * .75f, 0, .035f), new Vector3(.018f, .69f, .02f), art.gold);
                        art.Box("Horizontal brass beading", panel, new Vector3(0, s * .34f, .035f), new Vector3(1.5f, .018f, .02f), art.gold);
                    }
                }
            }
            // The walking route is level and collision-free; rug detail is visual only.
            for (float z = -1.5f; z > -10; z -= 1.4f)
            {
                var star = art.Box("Runner gold diamond", architecture, new Vector3(0, .061f, z), new Vector3(.11f, .006f, .11f), art.gold);
                star.transform.localRotation = Quaternion.Euler(0, 45, 0);
            }
            art.Plaque(signs, new Vector3(0, 3.7f, -10.14f), 180, new Vector2(2.75f, .4f), "III · 캐릭터 아카이브");
            Ceiling(art, ceiling, new Vector3(0, 4.34f, -14.5f), new Vector2(21.6f, 8.6f));
            Ceiling(art, ceiling, new Vector3(-6.5f, 4.34f, -6), new Vector2(8.6f, 7.6f));
            Ceiling(art, ceiling, new Vector3(6.5f, 4.34f, -6), new Vector2(8.6f, 7.6f));
            art.Box("Hall canopy", ceiling, new Vector3(0, 4.33f, -5), new Vector3(3.8f, .12f, 9.9f), art.dark);
            AddPictureLights(scene, root, wing, art, unit);
            AddEntry(scene, root, art, unit);
        }

        private static void Ceiling(PolishArt a, Transform p, Vector3 center, Vector2 size)
        {
            var g = a.Group("Recessed walnut ceiling", p, center).transform;
            a.Box("Ceiling plane", g, Vector3.zero, new Vector3(size.x, .12f, size.y), a.dark);
            int nx = Mathf.Max(2, Mathf.CeilToInt(size.x / 3)); int nz = Mathf.Max(2, Mathf.CeilToInt(size.y / 3));
            for (int x = 0; x <= nx; x++)
                a.Box("Coffer rail", g, new Vector3(Mathf.Lerp(-size.x / 2, size.x / 2, (float)x / nx), -.09f, 0), new Vector3(.09f, .10f, size.y), a.wood);
            for (int z = 0; z <= nz; z++)
                a.Box("Coffer cross rail", g, new Vector3(0, -.09f, Mathf.Lerp(-size.y / 2, size.y / 2, (float)z / nz)), new Vector3(size.x, .10f, .09f), a.wood);
        }

        private static void SideTable(PolishArt a, Transform p, Vector3 pos)
        {
            var g = a.Group("Reading side table", p, pos).transform;
            a.Disc("Turned foot", g, new Vector3(0, .06f, 0), new Vector3(.48f, .06f, .48f), a.dark);
            a.Line("Column", g, new Vector3(0, .1f, 0), new Vector3(0, .78f, 0), .11f, a.wood);
            a.Disc("Gold lip", g, new Vector3(0, .77f, 0), new Vector3(.8f, .045f, .8f), a.gold);
            a.Disc("Walnut top", g, new Vector3(0, .82f, 0), new Vector3(.76f, .025f, .76f), a.wood);
            var c = g.gameObject.AddComponent<BoxCollider>(); c.center = new Vector3(0, .43f, 0); c.size = new Vector3(.8f, .86f, .8f);
            a.Books(g, new Vector3(0, .90f, 0), .45f);
        }

        private static void PlaceIfClear(Scene scene, PolishArt a, Transform local, Vector3 basePosition, Vector3 size, float unit, System.Action<Vector3> build)
        {
            // Reserve the actual frame bounds and the space directly in front of each image.
            Vector3 c = local.TransformPoint(basePosition + Vector3.up * size.y / 2);
            Vector3 worldSize = Vector3.Scale(size, local.lossyScale);
            Bounds proposed = new Bounds(c, worldSize);
            foreach (var t in GalleryWorldPolishInstaller.All<GalleryTarget>(scene).Where(t => t.kind == GalleryTargetKind.Artwork))
            {
                foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                {
                    var b = r.bounds; b.Expand(new Vector3(unit * .6f, 0, unit * .6f));
                    if (proposed.Intersects(b)) return;
                }
            }
            foreach (var t in GalleryWorldPolishInstaller.All<Transform>(scene).Where(t => !t.IsChildOf(local) &&
                (t.name.Contains("Bench") || t.name.Contains("Planter") || t.name.Contains("TeaCart") || t.name.StartsWith("DisplaySet_"))))
                foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                    if (proposed.Intersects(r.bounds)) return;
            build(basePosition);
        }

        private static void AddPictureLights(Scene scene, Transform parent, Transform wing, PolishArt a, float unit)
        {
            var targets = GalleryWorldPolishInstaller.All<GalleryTarget>(scene).Where(t => t.kind == GalleryTargetKind.Artwork).ToArray();
            foreach (var target in targets)
            {
                var renderers = target.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).ToArray();
                if (renderers.Length == 0) continue;
                Bounds b = renderers[0].bounds; foreach (var r in renderers.Skip(1)) b.Encapsulate(r.bounds);
                if (b.size.y < unit * .2f || b.size.y > unit * 4.5f) continue;
                Vector3 lp = wing.InverseTransformPoint(b.center);
                Vector3 room = lp.z < -10 ? new Vector3(0, 2, -14.5f) :
                    lp.x < -2 ? new Vector3(-6.5f, 2, -6) : lp.x > 2 ? new Vector3(6.5f, 2, -6) : new Vector3(0, 2, 3);
                Vector3 towardRoom = wing.TransformPoint(room) - b.center; towardRoom.y = 0;
                if (towardRoom.sqrMagnitude < 1) towardRoom = -target.transform.forward;
                towardRoom.Normalize();
                var g = a.Group("Picture lamp__" + target.name, parent).transform;
                g.position = new Vector3(b.center.x, b.max.y + unit * .15f, b.center.z) + towardRoom * unit * .3f;
                g.rotation = Quaternion.LookRotation(towardRoom); g.localScale = Vector3.one * unit;
                float width = Mathf.Clamp(Mathf.Max(b.size.x, b.size.z) / unit * .6f, .55f, 1.5f);
                a.Box("Black shade", g, Vector3.zero, new Vector3(width, .10f, .16f), a.dark);
                a.Box("Brass lip", g, new Vector3(0, -.05f, 0), new Vector3(width, .018f, .18f), a.gold);
                a.Line("Bracket", g, new Vector3(0, .02f, 0), new Vector3(0, .02f, -.28f), .035f, a.gold);
                a.Light("Artwork wash", g, new Vector3(0, -.10f, .08f), PolishArt.Hex("#FFF0D6"), 4.7f, 2.2f, true, g.InverseTransformPoint(b.center));
            }
        }

        private static void AddEntry(Scene scene, Transform root, PolishArt a, float unit)
        {
            var book = GalleryWorldPolishInstaller.All<Transform>(scene).FirstOrDefault(t => t.name == "Entry_GuideBook");
            if (book != null)
            {
                var g = a.Group("Entry reading nook", root).transform; g.position = book.position; g.localScale = Vector3.one * unit;
                a.Disc("Book nook rug border", g, new Vector3(0, .021f, 0), new Vector3(2.6f, .008f, 1.9f), a.gold);
                a.Disc("Book nook rug", g, new Vector3(0, .041f, 0), new Vector3(2.52f, .008f, 1.82f), a.rug);
                a.Lantern(g, new Vector3(-.95f, 0, .15f), .85f);
            }
            var entry = GalleryWorldPolishInstaller.All<GalleryDoor>(scene).FirstOrDefault(d => d.name == "Door_EntryPassage");
            if (entry != null)
            {
                var g = a.Group("Return to moon garden", root).transform; g.position = entry.transform.position; g.localScale = Vector3.one * unit;
                var sign = a.Plaque(g, new Vector3(1.72f, 1.85f, -.20f), 180, new Vector2(.95f, .70f), "달빛 정원\n[E] 밖으로");
                GalleryWorldPolishInstaller.Readable(sign, "달빛 정원으로 나가기", new string[0], new Vector3(0, 0, .10f), new Vector3(1.08f, .85f, .20f), "Outside");
            }
        }
    }
}
