using System.Collections.Generic;
using UnityEngine;

namespace GalleryWorldPolish.Editor
{
    // All meshes are authored through Unity's Mesh API and saved as assets by the installer.
    internal static class PolishMesh
    {
        public static Mesh ArchedPanel(float radius, float spring, float rise, float depth)
        {
            var outline = new List<Vector2> { new Vector2(-radius, 0), new Vector2(radius, 0) };
            for (int i = 0; i <= 40; i++)
            { float t = Mathf.PI * i / 40; outline.Add(new Vector2(Mathf.Cos(t) * radius, spring + Mathf.Sin(t) * rise)); }
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
            Vector3 center = new Vector3(0, spring / 2, -depth / 2); Vector3 z = Vector3.forward * depth;
            for (int i = 0; i < outline.Count; i++)
            {
                Vector2 ap = outline[i], bp = outline[(i + 1) % outline.Count];
                Vector3 a = new Vector3(ap.x, ap.y, -depth / 2), b = new Vector3(bp.x, bp.y, -depth / 2);
                int n = v.Count; v.Add(center); v.Add(a); v.Add(b); uv.Add(Vector2.zero); uv.Add(ap); uv.Add(bp);
                tr.Add(n); tr.Add(n + 2); tr.Add(n + 1);
                n = v.Count; v.Add(center + z); v.Add(a + z); v.Add(b + z); uv.Add(Vector2.zero); uv.Add(ap); uv.Add(bp);
                tr.Add(n); tr.Add(n + 1); tr.Add(n + 2);
                Quad(v, tr, uv, a, b, b + z, a + z);
            }
            return Finish(v, tr, uv, "Arched door panel");
        }

        public static Mesh Lathe(Vector2[] profile, int sides = 32)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
            for (int j = 0; j < profile.Length; j++)
                for (int i = 0; i <= sides; i++)
                {
                    float a = i * Mathf.PI * 2 / sides;
                    v.Add(new Vector3(Mathf.Cos(a) * profile[j].x, profile[j].y, Mathf.Sin(a) * profile[j].x));
                    uv.Add(new Vector2((float)i / sides, (float)j / (profile.Length - 1)));
                    if (j > 0 && i > 0)
                    {
                        int n = j * (sides + 1) + i;
                        tr.Add(n); tr.Add(n - sides - 1); tr.Add(n - 1);
                        tr.Add(n - 1); tr.Add(n - sides - 1); tr.Add(n - sides - 2);
                    }
                }
            return Finish(v, tr, uv, "Lathed sculpture");
        }

        public static Mesh Arch(float radius, float rise, float thickness, float depth, int steps = 40)
        {
            var outer = new List<Vector2>(); var inner = new List<Vector2>();
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.PI * i / steps;
                outer.Add(new Vector2(Mathf.Cos(a) * (radius + thickness), Mathf.Sin(a) * (rise + thickness)));
                inner.Add(new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * rise));
            }
            return Ribbon(outer, inner, depth, "Curved arch");
        }

        public static Mesh Crescent(float radius, float innerRadius, float offset, float depth)
        {
            float x = (radius * radius - innerRadius * innerRadius + offset * offset) / (2 * offset);
            float a0 = Mathf.Acos(x / radius), b0 = Mathf.Acos((x - offset) / innerRadius);
            var outer = new List<Vector2>(); var inner = new List<Vector2>();
            for (int i = 0; i <= 48; i++)
            {
                float t = i / 48f;
                float a = Mathf.Lerp(a0, 2 * Mathf.PI - a0, t);
                float b = Mathf.Lerp(b0, 2 * Mathf.PI - b0, t);
                outer.Add(new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius));
                inner.Add(new Vector2(offset + Mathf.Cos(b) * innerRadius, Mathf.Sin(b) * innerRadius));
            }
            return Ribbon(outer, inner, depth, "Moon crest");
        }

        public static Mesh Tube(IList<Vector3> points, float radius, int sides = 8)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
            bool closed = (points[0] - points[points.Count - 1]).sqrMagnitude < .000001f;
            for (int j = 0; j < points.Count; j++)
            {
                Vector3 previous = j > 0 ? points[j - 1] : closed ? points[points.Count - 2] : points[0];
                Vector3 next = j < points.Count - 1 ? points[j + 1] : closed ? points[1] : points[j];
                Vector3 tangent = (next - previous).normalized;
                Vector3 axis = Mathf.Abs(tangent.y) < .95f ? Vector3.up : Vector3.forward;
                Vector3 side = Vector3.Cross(tangent, axis).normalized;
                Vector3 up = Vector3.Cross(tangent.normalized, side).normalized;
                for (int i = 0; i <= sides; i++)
                {
                    float a = i * Mathf.PI * 2 / sides;
                    v.Add(points[j] + radius * (side * Mathf.Cos(a) + up * Mathf.Sin(a)));
                    uv.Add(new Vector2((float)i / sides, (float)j / (points.Count - 1)));
                    if (j > 0 && i > 0)
                    {
                        int n = j * (sides + 1) + i;
                        tr.Add(n); tr.Add(n - sides - 1); tr.Add(n - 1);
                        tr.Add(n - 1); tr.Add(n - sides - 1); tr.Add(n - sides - 2);
                    }
                }
            }
            Reverse(tr);
            return Finish(v, tr, uv, "Curved metalwork");
        }

        private static Mesh Ribbon(List<Vector2> a, List<Vector2> b, float depth, string name)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
            for (int i = 0; i < a.Count - 1; i++)
            {
                var a0 = new Vector3(a[i].x, a[i].y, -depth / 2);
                var a1 = new Vector3(a[i + 1].x, a[i + 1].y, -depth / 2);
                var b0 = new Vector3(b[i].x, b[i].y, -depth / 2);
                var b1 = new Vector3(b[i + 1].x, b[i + 1].y, -depth / 2);
                Vector3 z = Vector3.forward * depth;
                Quad(v, tr, uv, a0, a1, b1, b0);
                Quad(v, tr, uv, b0 + z, b1 + z, a1 + z, a0 + z);
                Quad(v, tr, uv, a0 + z, a1 + z, a1, a0);
                Quad(v, tr, uv, b0, b1, b1 + z, b0 + z);
                if (i == 0) Quad(v, tr, uv, a0, b0, b0 + z, a0 + z);
                if (i == a.Count - 2) Quad(v, tr, uv, a1 + z, b1 + z, b1, a1);
            }
            Reverse(tr);
            return Finish(v, tr, uv, name);
        }

        private static void Quad(List<Vector3> v, List<int> tr, List<Vector2> uv, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int n = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
            tr.Add(n); tr.Add(n + 1); tr.Add(n + 2); tr.Add(n); tr.Add(n + 2); tr.Add(n + 3);
        }

        private static void Reverse(List<int> tr)
        { for (int i = 0; i < tr.Count; i += 3) { int t = tr[i]; tr[i] = tr[i + 2]; tr[i + 2] = t; } }

        private static Mesh Finish(List<Vector3> v, List<int> tr, List<Vector2> uv, string name)
        {
            var mesh = new Mesh { name = name };
            if (v.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v); mesh.SetTriangles(tr, 0); mesh.SetUVs(0, uv);
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
        }
    }
}
