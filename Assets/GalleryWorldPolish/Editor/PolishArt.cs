using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace GalleryWorldPolish.Editor
{
    internal sealed class PolishArt
    {
        public readonly string folder;
        public readonly Font font;
        public readonly Material wood, dark, gold, cream, sage, mint, lavender, rose, stone, grass, rug, glow, glass;
        public static Color Hex(string value) { ColorUtility.TryParseHtmlString(value, out var c); return c; }
        public static readonly Color Sky = Hex("#707FA8"), Dusk = Hex("#242B4B"), Warm = Hex("#FFE1AD"), Ink = Hex("#262638");
        private int meshIndex;
        private readonly Dictionary<string, Mesh> cached = new Dictionary<string, Mesh>();

        public PolishArt(string folder, Font font)
        {
            this.folder = folder; this.font = font;
            wood = Material("Walnut", "#3F2932", .08f, .28f);
            dark = Material("Obsidian", "#222331", .3f, .32f);
            gold = Material("Old_Gold", "#CDA66C", .65f, .45f);
            cream = Material("Porcelain", "#F4E6CC", 0, .32f);
            sage = Material("Sage", "#708F8D", 0, .25f);
            mint = Material("Mint", "#A9D1BA", 0, .28f);
            lavender = Material("Lavender", "#B5A3CF", 0, .32f);
            rose = Material("Dusty_Rose", "#D995A4", 0, .32f);
            stone = Material("Warm_Limestone", "#BFB5BC", 0, .22f);
            grass = Material("Garden_Moss", "#5A7E74", 0, .18f);
            rug = Material("Burgundy_Velvet", "#633144", 0, .12f);
            glow = Material("Lantern_Amber", "#FFE1AD", 0, .2f, 2.3f);
            glass = Material("Moonstone", "#B1D7D0", .2f, .65f, .45f);
        }

        private Material Material(string name, string hex, float metal, float smooth, float emission = 0)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("URP Lit shader is missing.");
            var m = new Material(shader) { name = "Gallery_" + name, enableInstancing = true };
            m.SetColor("_BaseColor", Hex(hex)); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth);
            if (emission > 0) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Hex(hex) * emission); }
            AssetDatabase.CreateAsset(m, folder + "/" + name + ".mat"); return m;
        }

        public GameObject Group(string name, Transform parent, Vector3 position = default, float yaw = 0)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false);
            g.transform.localPosition = position; g.transform.localRotation = Quaternion.Euler(0, yaw, 0); return g;
        }

        public GameObject Shape(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 size, Material mat, bool solid = false)
        {
            var g = GameObject.CreatePrimitive(type); g.name = name; g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = size;
            var collider = g.GetComponent<Collider>(); if (collider != null) Object.DestroyImmediate(collider);
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = mat;
            if (solid) { var c = g.AddComponent<BoxCollider>(); c.size = Vector3.one; }
            g.isStatic = true; return g;
        }

        public GameObject Box(string name, Transform p, Vector3 pos, Vector3 size, Material mat, bool solid = false)
            => Shape(name, PrimitiveType.Cube, p, pos, size, mat, solid);
        public GameObject Ball(string name, Transform p, Vector3 pos, Vector3 size, Material mat)
            => Shape(name, PrimitiveType.Sphere, p, pos, size, mat);
        public GameObject Disc(string name, Transform p, Vector3 pos, Vector3 size, Material mat)
            => Shape(name, PrimitiveType.Cylinder, p, pos, size, mat);

        public GameObject MeshObject(string name, Transform p, Vector3 pos, Mesh mesh, Material mat, string cacheKey = null)
        {
            if (cacheKey != null && cached.TryGetValue(cacheKey, out var existing)) { Object.DestroyImmediate(mesh); mesh = existing; }
            else
            {
                AssetDatabase.CreateAsset(mesh, folder + "/Mesh_" + (++meshIndex).ToString("000") + ".asset");
                if (cacheKey != null) cached.Add(cacheKey, mesh);
            }
            var g = Group(name, p, pos); g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = mat; g.isStatic = true; return g;
        }

        public GameObject Arch(string name, Transform p, Vector3 pos, float radius, float rise, float thickness, Material mat)
            => MeshObject(name, p, pos, PolishMesh.Arch(radius, rise, thickness, .14f), mat, $"arch_{radius}_{rise}_{thickness}");

        public GameObject Moon(Transform p, Vector3 pos, float scale)
        {
            var g = MeshObject("Crescent crest", p, pos, PolishMesh.Crescent(.65f, .55f, .23f, .09f), gold, "moon");
            g.transform.localScale = Vector3.one * scale; return g;
        }

        public void Line(string name, Transform p, Vector3 a, Vector3 b, float width, Material mat)
        {
            var g = Shape(name, PrimitiveType.Cylinder, p, (a + b) * .5f, new Vector3(width, (b - a).magnitude * .5f, width), mat);
            g.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
        }

        public void Ring(string name, Transform p, Vector3 pos, float radius, float width, Material mat)
        {
            var points = new List<Vector3>();
            for (int i = 0; i <= 48; i++) { float a = i * Mathf.PI * 2 / 48; points.Add(new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius)); }
            MeshObject(name, p, pos, PolishMesh.Tube(points, width), mat, $"ring_{radius}_{width}");
        }

        public Light Light(string name, Transform p, Vector3 pos, Color color, float range, float intensity, bool spot = false, Vector3? target = null)
        {
            var g = Group(name, p, pos); var l = g.AddComponent<Light>(); l.type = spot ? LightType.Spot : LightType.Point;
            l.color = color; l.range = range * Mathf.Max(p.lossyScale.x, p.lossyScale.y, p.lossyScale.z); l.intensity = intensity;
            l.shadows = LightShadows.None; l.renderMode = LightRenderMode.Auto;
            if (spot) { l.spotAngle = 85; l.innerSpotAngle = 48; }
            if (target.HasValue) g.transform.localRotation = Quaternion.LookRotation(target.Value - pos);
            return l;
        }

        public GameObject Plaque(Transform p, Vector3 pos, float yaw, Vector2 size, string text, bool darkPanel = true)
        {
            var g = Group("Sign__" + text.Split('\n')[0], p, pos, yaw);
            Box("Gold edge", g.transform, Vector3.zero, new Vector3(size.x + .09f, size.y + .09f, .075f), gold);
            Box("Inlaid panel", g.transform, new Vector3(0, 0, .045f), new Vector3(size.x, size.y, .04f), darkPanel ? dark : cream);
            var canvasGo = new GameObject("Lettering", typeof(RectTransform), typeof(Canvas));
            canvasGo.transform.SetParent(g.transform, false);
            canvasGo.transform.localPosition = new Vector3(0, 0, .071f);
            // uGUI fronts face local -Z. This sign's readable face is local +Z.
            canvasGo.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var rt = (RectTransform)canvasGo.transform; rt.sizeDelta = size * 240; rt.localScale = Vector3.one / 240;
            var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
            var tgo = new GameObject("Text", typeof(RectTransform), typeof(Text)); tgo.transform.SetParent(canvasGo.transform, false);
            var t = tgo.GetComponent<Text>(); t.font = font; t.text = text; t.color = darkPanel ? Warm : Ink;
            t.fontSize = 55; t.resizeTextForBestFit = true; t.resizeTextMinSize = 16; t.resizeTextMaxSize = 55;
            t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap;
            var tr = (RectTransform)t.transform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(18, 8); tr.offsetMax = new Vector2(-18, -8);
            return g;
        }

        public void Lantern(Transform p, Vector3 pos, float scale = 1, bool lit = true)
        {
            var g = Group("Amber garden lantern", p, pos); g.transform.localScale = Vector3.one * scale;
            Disc("Foot", g.transform, new Vector3(0, .06f, 0), new Vector3(.34f, .06f, .34f), dark);
            Line("Stem", g.transform, new Vector3(0, .1f, 0), new Vector3(0, 1.55f, 0), .065f, gold);
            Box("Lantern foot", g.transform, new Vector3(0, 1.5f, 0), new Vector3(.4f, .08f, .4f), dark);
            Ball("Warm glass", g.transform, new Vector3(0, 1.76f, 0), new Vector3(.26f, .42f, .26f), glow);
            for (int a = 0; a < 4; a++) { float t = a * Mathf.PI / 2 + Mathf.PI / 4; Line("Cage", g.transform, new Vector3(Mathf.Cos(t) * .22f, 1.54f, Mathf.Sin(t) * .22f), new Vector3(Mathf.Cos(t) * .22f, 1.97f, Mathf.Sin(t) * .22f), .025f, gold); }
            MeshObject("Roof", g.transform, new Vector3(0, 1.97f, 0), PolishMesh.Lathe(new[] { new Vector2(0, 0), new Vector2(.28f, 0), new Vector2(.2f, .1f), new Vector2(.06f, .23f), new Vector2(0, .27f) }), dark, "lanternRoof");
            if (lit) Light("Lantern fill", g.transform, new Vector3(0, 1.77f, 0), Warm, 2.9f, 2.0f);
        }

        public void Mushroom(Transform p, Vector3 pos, float scale, Material cap, float tilt = 0)
        {
            var g = Group("Storybook mushroom", p, pos); g.transform.localScale = Vector3.one * scale; g.transform.localEulerAngles = new Vector3(0, pos.x * 37, tilt);
            MeshObject("Tapered stem", g.transform, Vector3.zero, PolishMesh.Lathe(new[] {new Vector2(0, 0), new Vector2(.19f, .025f), new Vector2(.14f, .25f), new Vector2(.11f, .68f), new Vector2(.16f, .85f), new Vector2(0, .86f)}), cream, "mushStem");
            MeshObject("Curved cap", g.transform, new Vector3(0, .7f, 0), PolishMesh.Lathe(new[] {new Vector2(0, 0), new Vector2(.40f, .02f), new Vector2(.58f, .08f), new Vector2(.61f, .13f), new Vector2(.53f, .25f), new Vector2(.36f, .42f), new Vector2(.15f, .51f), new Vector2(0, .54f)}), cap, "mushCap");
            for (int i = 0; i < 6; i++)
            { float a = i * Mathf.PI * 2 / 6; var s = Ball("Cream cap spot", g.transform, new Vector3(Mathf.Cos(a) * .35f, 1.06f, Mathf.Sin(a) * .35f), new Vector3(.14f, .028f, .14f), cream); s.transform.localRotation = Quaternion.FromToRotation(Vector3.up, new Vector3(Mathf.Cos(a) * .65f, 1, Mathf.Sin(a) * .65f)); }
        }

        public void Plant(Transform p, Vector3 pos, float scale = 1)
        {
            var g = Group("Moon fern urn", p, pos); g.transform.localScale = Vector3.one * scale;
            MeshObject("Fluted urn", g.transform, Vector3.zero, PolishMesh.Lathe(new[] {new Vector2(0, 0), new Vector2(.3f, .02f), new Vector2(.28f, .13f), new Vector2(.38f, .48f), new Vector2(.43f, .58f), new Vector2(.36f, .63f), new Vector2(0, .6f)}, 16), stone, "plantUrn");
            Ring("Brass rim", g.transform, new Vector3(0, .57f, 0), .41f, .022f, gold);
            for (int i = 0; i < 9; i++)
            {
                float a = i * Mathf.PI * 2 / 9; Vector3 tip = new Vector3(Mathf.Cos(a) * .38f, .9f + .2f * (i % 3), Mathf.Sin(a) * .38f);
                Line("Leaf stalk", g.transform, new Vector3(0, .57f, 0), tip, .025f, sage);
                var leaf = Ball("Leaf", g.transform, tip, new Vector3(.22f, .6f, .1f), i % 3 == 0 ? mint : sage);
                leaf.transform.localRotation = Quaternion.Euler(Mathf.Sin(a) * 30, -a * Mathf.Rad2Deg, -Mathf.Cos(a) * 40);
            }
        }

        public void Books(Transform p, Vector3 pos, float width = .65f)
        {
            for (int i = 0; i < 3; i++)
            {
                var g = Group("Bound folio", p, pos + Vector3.up * i * .12f, i % 2 == 0 ? -7 : 9);
                Box("Pages", g.transform, Vector3.zero, new Vector3(width - .03f, .075f, width * .65f), cream);
                Box("Cover top", g.transform, new Vector3(0, .05f, 0), new Vector3(width, .022f, width * .7f), i == 0 ? sage : rug);
                Box("Cover bottom", g.transform, new Vector3(0, -.05f, 0), new Vector3(width, .022f, width * .7f), i == 0 ? sage : rug);
                Box("Gold spine", g.transform, new Vector3(-width / 2, 0, 0), new Vector3(.035f, .12f, width * .7f), gold);
            }
        }

        public void Bookcase(Transform p, Vector3 pos, float yaw)
        {
            var g = Group("Cabinet of folios", p, pos, yaw);
            Box("Back", g.transform, new Vector3(0, 1.15f, -.22f), new Vector3(1.4f, 2.3f, .1f), wood, true);
            for (int s = -1; s <= 1; s += 2) Box("Side", g.transform, new Vector3(s * .69f, 1.15f, 0), new Vector3(.11f, 2.3f, .55f), dark, true);
            for (int row = 0; row < 4; row++)
            {
                float y = .16f + row * .58f;
                Box("Shelf", g.transform, new Vector3(0, y, 0), new Vector3(1.5f, .09f, .56f), wood, true);
                Box("Gold shelf lip", g.transform, new Vector3(0, y, .285f), new Vector3(1.5f, .025f, .025f), gold);
                if (row == 3) continue;
                for (int n = 0; n < 8; n++)
                {
                    float h = .30f + .035f * ((n + row) % 4);
                    var b = Box("Archive volume", g.transform, new Vector3(-.52f + n * .145f, y + .06f + h / 2, .04f), new Vector3(.11f, h, .32f), (n + row) % 3 == 0 ? rug : (n % 2 == 0 ? sage : wood));
                    Box("Binding", b.transform, new Vector3(0, .3f, .51f), new Vector3(.85f, .035f / h, .025f), gold);
                }
            }
            Arch("Curved crown", g.transform, new Vector3(0, 2.17f, -.05f), .67f, .25f, .08f, gold);
            Moon(g.transform, new Vector3(0, 2.40f, .04f), .25f);
        }

        public void Chandelier(Transform p, Vector3 pos, float radius)
        {
            var g = Group("Moon chandelier", p, pos);
            Ring("Walnut hoop", g.transform, Vector3.zero, radius, .065f, dark);
            Ring("Gilt rim", g.transform, new Vector3(0, -.03f, 0), radius, .018f, gold);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3; Vector3 v = new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius);
                Line("Candle", g.transform, v, v + Vector3.up * .22f, .07f, cream);
                Ball("Candle glow", g.transform, v + Vector3.up * .28f, new Vector3(.07f, .14f, .07f), glow);
                if (i % 2 == 0) Line("Suspension", g.transform, v, new Vector3(0, .5f, 0), .02f, gold);
            }
            Light("Chandelier pool", g.transform, new Vector3(0, -.3f, 0), Warm, 5.2f, 2.7f);
        }
    }
}
