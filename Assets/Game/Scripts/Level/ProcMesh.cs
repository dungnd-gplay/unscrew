using System.Collections.Generic;
using UnityEngine;

namespace Unscrew.Game
{
    /// <summary>
    /// Grey-box meshes: "proc/box", "proc/cylinder" (axis Y), "proc/ring" (axis Y), "proc/sphere", "proc/prism" (roof, ridge along Z).
    /// Also builds the screw. Real art replaces these by putting a Resources path in PartData.mesh.
    /// </summary>
    public static class ProcMesh
    {
        public const string Prefix = "proc/";
        public const float HeadRadius = 0.13f, HeadHeight = 0.06f;
        const int Segments = 24;

        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        /// <summary>Mesh for a part, from code or from Resources. Null when the path does not exist.</summary>
        public static Mesh Get(string path, Vector3 size)
        {
            if (path == null) return null;
            if (!path.StartsWith(Prefix)) return Resources.Load<Mesh>("Meshes/" + path);

            string key = $"{path}|{size.x:F3}|{size.y:F3}|{size.z:F3}";
            if (Cache.TryGetValue(key, out Mesh mesh) && mesh != null) return mesh;
            var b = new Builder();
            switch (path.Substring(Prefix.Length))
            {
                case "box": Box(b, size); break;
                case "cylinder": Cylinder(b, size); break;
                case "ring": Ring(b, size); break;
                case "sphere": Sphere(b, size); break;
                case "prism": Prism(b, size); break;
                default: return null;
            }
            return Cache[key] = b.ToMesh(key);
        }

        /// <summary>Local Y is the removal direction; y = 0 is the surface the head sits on.</summary>
        public static Mesh Screw(string head, int symbol)
        {
            string key = $"screw|{head}|{symbol}";
            if (Cache.TryGetValue(key, out Mesh mesh) && mesh != null) return mesh;
            var b = new Builder();
            const float r = HeadRadius, h = HeadHeight;

            b.Color = new Color(0.72f, 0.75f, 0.8f, 0.15f); // steel shaft
            Lathe(b, new[] { V(0, -0.19f), V(0.035f, -0.16f), V(0.045f, -0.12f), V(0.045f, 0) }, Vector2.one, 10);
            b.Color = Color.white;
            Lathe(b, new[] { V(r * 0.9f, 0), V(r, h * 0.25f), V(r, h * 0.6f), V(r * 0.84f, h), V(0, h) }, Vector2.one, 20);

            // Light symbol plate under a dark driver slot.
            b.Color = new Color(1, 1, 1, 0.42f);
            Plate(b, SymbolOutline(symbol), r * 0.76f, h + 0.002f);
            b.Color = new Color(0.16f, 0.16f, 0.2f, 1);
            float turn = head == "x" ? 45f : 0f;
            float arm = head == "x" ? r * 0.50f : r * 0.46f, half = head == "x" ? 0.011f : 0.015f;
            Bar(b, arm, half, h + 0.004f, turn);
            Bar(b, arm, half, h + 0.004f, turn + 90f);
            return Cache[key] = b.ToMesh(key);
        }

        /// <summary>One closed outline per screw color, in unit size.</summary>
        static Vector2[] SymbolOutline(int symbol)
        {
            switch (symbol % 10)
            {
                case 0: return Poly(20, 0);                 // circle
                case 1: return Poly(4, 45);                 // square
                case 2: return Poly(3, 90);                 // triangle
                case 3: return Star(5, 0.5f, 90);           // star
                case 4: return Poly(4, 0);                  // diamond
                case 5: return Poly(6, 0);                  // hexagon
                case 6: return Star(4, 0.42f, 0);           // four-point star
                case 7: return Poly(3, -90);                // triangle pointing down
                case 8: return Star(8, 0.72f, 0);           // gear
                default: return Poly(5, 90);                // pentagon
            }
        }

        static Vector2[] Poly(int n, float offset) => Star(n, -1, offset);

        static Vector2[] Star(int n, float inner, float offset)
        {
            bool star = inner > 0;
            var p = new Vector2[star ? n * 2 : n];
            for (int i = 0; i < p.Length; i++)
            {
                float a = (offset + 360f * i / p.Length) * Mathf.Deg2Rad;
                float r = star && i % 2 == 1 ? inner : 1f;
                p[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            }
            return p;
        }

        static void Plate(Builder b, Vector2[] outline, float radius, float y)
        {
            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 p = outline[i] * radius, q = outline[(i + 1) % outline.Length] * radius;
                b.Tri(new Vector3(0, y, 0), new Vector3(q.x, y, q.y), new Vector3(p.x, y, p.y));
            }
        }

        static void Bar(Builder b, float arm, float half, float y, float angle)
        {
            Quaternion q = Quaternion.Euler(0, angle, 0);
            b.Quad(q * new Vector3(-arm, y, -half), q * new Vector3(-arm, y, half), q * new Vector3(arm, y, half), q * new Vector3(arm, y, -half));
        }

        static Vector2 V(float r, float y) => new Vector2(r, y);

        static float Bevel(Vector3 size) => Mathf.Min(0.035f, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.25f);

        static void Box(Builder b, Vector3 size)
        {
            Vector3 h = size * 0.5f;
            float e = Bevel(size);
            for (int axis = 0; axis < 3; axis++)
            for (int sign = -1; sign <= 1; sign += 2)
            {
                int u = (axis + 1) % 3, v = (axis + 2) % 3;
                Vector3 C(int su, int sv) { var p = new Vector3(); p[axis] = sign * h[axis]; p[u] = su * (h[u] - e); p[v] = sv * (h[v] - e); return p; }
                b.Quad(C(-1, -1), C(1, -1), C(1, 1), C(-1, 1), sign > 0);
            }
            // Edges: one bevel quad between each pair of neighbouring faces.
            for (int axis = 0; axis < 3; axis++)
            {
                int u = (axis + 1) % 3, v = (axis + 2) % 3;
                for (int su = -1; su <= 1; su += 2)
                for (int sv = -1; sv <= 1; sv += 2)
                {
                    Vector3 P(int along, bool onU)
                    {
                        var p = new Vector3();
                        p[axis] = along * (h[axis] - e);
                        p[u] = su * (onU ? h[u] : h[u] - e);
                        p[v] = sv * (onU ? h[v] - e : h[v]);
                        return p;
                    }
                    b.Quad(P(-1, true), P(1, true), P(1, false), P(-1, false), su * sv < 0);
                }
            }
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                var x = new Vector3(sx * h.x, sy * (h.y - e), sz * (h.z - e));
                var y = new Vector3(sx * (h.x - e), sy * h.y, sz * (h.z - e));
                var z = new Vector3(sx * (h.x - e), sy * (h.y - e), sz * h.z);
                if (sx * sy * sz > 0) b.Tri(x, y, z); else b.Tri(x, z, y);
            }
        }

        static void Cylinder(Builder b, Vector3 s)
        {
            float e = Bevel(s), hy = s.y * 0.5f, r = s.x * 0.5f;
            Lathe(b, new[] { V(0, -hy), V(r - e, -hy), V(r, -hy + e), V(r, hy - e), V(r - e, hy), V(0, hy) }, new Vector2(1, s.z / s.x), Segments);
        }

        static void Ring(Builder b, Vector3 s)
        {
            float outer = s.x * 0.5f, inner = outer * 0.66f, hy = s.y * 0.5f, e = Mathf.Min(Bevel(s), (outer - inner) * 0.25f);
            Lathe(b, new[]
            {
                V(inner, -hy + e), V(inner + e, -hy), V(outer - e, -hy), V(outer, -hy + e), V(outer, hy - e),
                V(outer - e, hy), V(inner + e, hy), V(inner, hy - e), V(inner, -hy + e)
            }, new Vector2(1, s.z / s.x), Segments + 8);
        }

        static void Sphere(Builder b, Vector3 s)
        {
            const int rings = 12;
            var p = new Vector2[rings + 1];
            for (int i = 0; i <= rings; i++)
            {
                float a = Mathf.PI * (i / (float)rings - 0.5f);
                p[i] = V(Mathf.Max(0, Mathf.Cos(a)) * s.x * 0.5f, Mathf.Sin(a) * s.y * 0.5f);
            }
            Lathe(b, p, new Vector2(1, s.z / s.x), Segments);
        }

        static void Prism(Builder b, Vector3 s)
        {
            Vector3 h = s * 0.5f;
            Vector3 a0 = new Vector3(-h.x, -h.y, -h.z), b0 = new Vector3(h.x, -h.y, -h.z), c0 = new Vector3(0, h.y, -h.z);
            Vector3 d = new Vector3(0, 0, s.z), a1 = a0 + d, b1 = b0 + d, c1 = c0 + d;
            b.Tri(a0, c0, b0); b.Tri(a1, b1, c1);
            b.Quad(a0, b0, b1, a1);
            b.Quad(b0, c0, c1, b1);
            b.Quad(c0, a0, a1, c1);
        }

        /// <summary>Revolves a (radius, height) profile, listed bottom to top on the outside, around Y.</summary>
        static void Lathe(Builder b, Vector2[] profile, Vector2 xz, int segments)
        {
            for (int i = 0; i + 1 < profile.Length; i++)
            {
                Vector2 p = profile[i], q = profile[i + 1], d = q - p;
                var n2 = new Vector2(d.y, -d.x).normalized;
                for (int s = 0; s < segments; s++)
                {
                    float a = Mathf.PI * 2 * s / segments, c = Mathf.PI * 2 * (s + 1) / segments;
                    Vector3 P(Vector2 v, float t) => new Vector3(Mathf.Cos(t) * v.x * xz.x, v.y, Mathf.Sin(t) * v.x * xz.y);
                    Vector3 N(float t) => new Vector3(Mathf.Cos(t) * n2.x / xz.x, n2.y, Mathf.Sin(t) * n2.x / xz.y).normalized;
                    b.SmoothQuad(P(p, a), P(q, a), P(q, c), P(p, c), N(a), N(a), N(c), N(c));
                }
            }
        }

        sealed class Builder
        {
            readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            readonly List<Color> colors = new List<Color>();
            readonly List<int> t = new List<int>();
            public Color Color = Color.white;

            void Add(Vector3 p, Vector3 normal) { v.Add(p); n.Add(normal); colors.Add(Color); }

            /// <summary>Unity winding: clockwise when seen from the front.</summary>
            public void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                int i = v.Count;
                Add(a, normal); Add(b, normal); Add(c, normal);
                t.Add(i); t.Add(i + 1); t.Add(i + 2);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool keep = true)
            {
                if (!keep) { Vector3 swap = b; b = d; d = swap; }
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                SmoothQuad(a, b, c, d, normal, normal, normal, normal);
            }

            public void SmoothQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd)
            {
                int i = v.Count;
                Add(a, na); Add(b, nb); Add(c, nc); Add(d, nd);
                if ((b - a).sqrMagnitude > 1e-12f && (c - b).sqrMagnitude > 1e-12f) { t.Add(i); t.Add(i + 1); t.Add(i + 2); }
                if ((d - c).sqrMagnitude > 1e-12f && (a - d).sqrMagnitude > 1e-12f) { t.Add(i); t.Add(i + 2); t.Add(i + 3); }
            }

            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name, hideFlags = HideFlags.DontSave };
                m.SetVertices(v); m.SetNormals(n); m.SetColors(colors); m.SetTriangles(t, 0);
                m.RecalculateBounds();
                return m;
            }
        }
    }
}
