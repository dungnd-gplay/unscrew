using System.Collections.Generic;
using UnityEngine;

namespace Unscrew.EditorTools
{
    /// <summary>
    /// Paints the placeholder icons from simple shapes (signed distances, coordinates -1..1, y up).
    /// ArtBaker saves them as PNG files in Art/UI; the game only knows those files.
    /// </summary>
    static class IconPainter
    {
        static readonly Color White = Color.white, Dark = Hex("#2B3350"), Steel = Hex("#C9D3E0"), Wood = Hex("#D59A58"),
            Gold = Hex("#FFC42E"), Amber = Hex("#E3921A"), Red = Hex("#F0454B"), Green = Hex("#3CC25B"), Blue = Hex("#3D8BFF");

        static Color Hex(string s) { ColorUtility.TryParseHtmlString(s, out Color c); return c; }

        /// <summary>White rounded square for nine-slicing.</summary>
        public static Texture2D Rounded(int radius)
        {
            int size = radius * 2 + 4;
            return Fill(size, (x, y) =>
            {
                float dx = Mathf.Max(0, Mathf.Abs(x - size * 0.5f) - 2), dy = Mathf.Max(0, Mathf.Abs(y - size * 0.5f) - 2);
                return new Color(1, 1, 1, Mathf.Clamp01(radius + 0.5f - Mathf.Sqrt(dx * dx + dy * dy)));
            });
        }

        /// <summary>White frame that fades toward the middle (red border of hard levels).</summary>
        public static Texture2D Vignette(int size) => Fill(size, (x, y) =>
        {
            float edge = Mathf.Max(Mathf.Abs(x - size * 0.5f), Mathf.Abs(y - size * 0.5f)) / (size * 0.5f);
            return new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01((edge - 0.55f) / 0.45f), 1.8f));
        });

        static Texture2D Fill(int size, System.Func<float, float, Color> at)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++) px[y * size + x] = at(x + 0.5f, y + 0.5f);
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        // ------------------------------------------------------------ painting

        delegate float Shape(Vector2 p);

        sealed class Canvas
        {
            public readonly List<(Shape shape, Color color)> Layers = new List<(Shape, Color)>();
            public Canvas Add(Color c, Shape s) { Layers.Add((s, c)); return this; }
        }

        public static Texture2D Paint(string name, int size)
        {
            Canvas c = Draw(name);
            return Fill(size, (x, y) =>
            {
                var p = new Vector2(x / size * 2 - 1, y / size * 2 - 1);
                Color o = new Color(1, 1, 1, 0);
                foreach ((Shape shape, Color color) in c.Layers)
                {
                    float a = Mathf.Clamp01(0.5f - shape(p) * size * 0.5f) * color.a;
                    if (a <= 0) continue;
                    float outA = a + o.a * (1 - a);
                    Color mixed = (color * a + o * (o.a * (1 - a))) / outA;
                    o = new Color(mixed.r, mixed.g, mixed.b, outA);
                }
                return o;
            });
        }

        static Shape Circle(float x, float y, float r) => p => Vector2.Distance(p, new Vector2(x, y)) - r;
        static Shape Ring(float x, float y, float r, float w) => p => Mathf.Abs(Vector2.Distance(p, new Vector2(x, y)) - r) - w;

        static Shape Box(float x, float y, float hx, float hy, float round = 0.04f, float angle = 0)
        {
            float c = Mathf.Cos(angle * Mathf.Deg2Rad), s = Mathf.Sin(angle * Mathf.Deg2Rad);
            return p =>
            {
                p -= new Vector2(x, y);
                p = new Vector2(p.x * c + p.y * s, -p.x * s + p.y * c);
                float dx = Mathf.Abs(p.x) - hx + round, dy = Mathf.Abs(p.y) - hy + round;
                return new Vector2(Mathf.Max(dx, 0), Mathf.Max(dy, 0)).magnitude + Mathf.Min(Mathf.Max(dx, dy), 0) - round;
            };
        }

        static Shape Line(float ax, float ay, float bx, float by, float w) => p =>
        {
            Vector2 a = new Vector2(ax, ay), ab = new Vector2(bx, by) - a;
            return Vector2.Distance(p, a + ab * Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude)) - w;
        };

        static Shape Triangle(Vector2 a, Vector2 b, Vector2 c) => p =>
        {
            // E is negative inside only for counter-clockwise corners.
            if ((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x) < 0) (b, c) = (c, b);
            float E(Vector2 u, Vector2 v) { Vector2 n = new Vector2(v.y - u.y, u.x - v.x).normalized; return Vector2.Dot(p - u, n); }
            return Mathf.Max(E(a, b), Mathf.Max(E(b, c), E(c, a)));
        };

        static Shape Union(params Shape[] s) => p => { float d = 9; foreach (Shape f in s) d = Mathf.Min(d, f(p)); return d; };
        static Shape Cut(Shape a, Shape b) => p => Mathf.Max(a(p), -b(p));
        static Shape Both(Shape a, Shape b) => p => Mathf.Max(a(p), b(p));
        static Shape Below(float y) => p => p.y - y;
        static Shape Above(float y) => p => y - p.y;

        static Canvas Draw(string name)
        {
            var c = new Canvas();
            switch (name)
            {
                case "circle": return c.Add(White, Circle(0, 0, 0.97f));
                case "plus": return c.Add(White, Union(Box(0, 0, 0.62f, 0.17f), Box(0, 0, 0.17f, 0.62f)));
                case "pause": return c.Add(White, Union(Box(-0.28f, 0, 0.15f, 0.5f), Box(0.28f, 0, 0.15f, 0.5f)));
                case "check": return c.Add(White, Union(Line(-0.5f, 0, -0.12f, -0.38f, 0.14f), Line(-0.12f, -0.38f, 0.55f, 0.42f, 0.14f)));
                case "target":
                    return c.Add(White, Union(Ring(0, 0, 0.55f, 0.09f), Circle(0, 0, 0.16f), Box(0, 0.72f, 0.08f, 0.2f), Box(0, -0.72f, 0.08f, 0.2f), Box(0.72f, 0, 0.2f, 0.08f), Box(-0.72f, 0, 0.2f, 0.08f)));
                case "coin": return c.Add(Amber, Circle(0, 0, 0.92f)).Add(Gold, Circle(0, 0, 0.74f)).Add(Amber, Box(0, 0, 0.13f, 0.4f));
                case "screw":
                    return c.Add(Steel, Box(0, -0.35f, 0.16f, 0.5f, 0.08f)).Add(Hex("#8FA0B8"), Union(Box(0, -0.2f, 0.24f, 0.05f), Box(0, -0.42f, 0.24f, 0.05f), Box(0, -0.64f, 0.2f, 0.05f)))
                        .Add(Hex("#E9EEF5"), Box(0, 0.42f, 0.56f, 0.32f, 0.2f)).Add(Dark, Union(Box(0, 0.42f, 0.28f, 0.06f), Box(0, 0.42f, 0.06f, 0.2f)));
                case "skull":
                    return c.Add(White, Union(Circle(0, 0.15f, 0.66f), Box(0, -0.5f, 0.36f, 0.3f, 0.1f)))
                        .Add(Dark, Union(Circle(-0.27f, 0.08f, 0.2f), Circle(0.27f, 0.08f, 0.2f), Triangle(new Vector2(-0.1f, -0.3f), new Vector2(0, -0.1f), new Vector2(0.1f, -0.3f)), Box(-0.12f, -0.66f, 0.03f, 0.14f), Box(0.12f, -0.66f, 0.03f, 0.14f)));
                case "drill":
                    return c.Add(Blue, Union(Box(-0.2f, 0.32f, 0.5f, 0.25f, 0.1f), Box(-0.4f, -0.25f, 0.17f, 0.45f, 0.06f, -10))).Add(Dark, Box(-0.46f, -0.68f, 0.3f, 0.14f, 0.05f))
                        .Add(Steel, Union(Box(0.4f, 0.32f, 0.13f, 0.17f, 0.03f), Line(0.5f, 0.32f, 0.88f, 0.32f, 0.06f))).Add(Gold, Box(-0.12f, 0.02f, 0.06f, 0.1f));
                case "broom":
                    return c.Add(Wood, Line(0.62f, 0.8f, -0.05f, -0.02f, 0.08f)).Add(Red, Box(-0.12f, -0.1f, 0.3f, 0.12f, 0.04f, -40))
                        .Add(Gold, Triangle(new Vector2(-0.86f, -0.5f), new Vector2(0.06f, -0.28f), new Vector2(-0.2f, -0.94f)))
                        .Add(Gold, Triangle(new Vector2(-0.86f, -0.5f), new Vector2(-0.34f, 0.06f), new Vector2(0.08f, -0.3f)));
                case "hammer":
                    return c.Add(Wood, Line(-0.6f, -0.7f, 0.12f, 0.2f, 0.11f)).Add(Steel, Box(0.18f, 0.36f, 0.56f, 0.24f, 0.08f, -39)).Add(Hex("#8FA0B8"), Box(0.53f, 0.07f, 0.12f, 0.28f, 0.04f, -39));
                case "magnet":
                    return c.Add(Red, Union(Both(Ring(0, 0.12f, 0.5f, 0.2f), Above(0.1f)), Box(-0.5f, -0.22f, 0.2f, 0.34f, 0.01f), Box(0.5f, -0.22f, 0.2f, 0.34f, 0.01f)))
                        .Add(Steel, Union(Box(-0.5f, -0.6f, 0.2f, 0.18f, 0.02f), Box(0.5f, -0.6f, 0.2f, 0.18f, 0.02f)));
                case "basket":
                    return c.Add(Wood, Both(Ring(0, 0.05f, 0.55f, 0.07f), Above(0.05f))).Add(Amber, Box(0, -0.32f, 0.72f, 0.42f, 0.16f))
                        .Add(Wood, Union(Box(0, -0.18f, 0.62f, 0.05f), Box(0, -0.42f, 0.62f, 0.05f))).Add(Wood, Box(0, 0.08f, 0.8f, 0.1f, 0.08f));
                case "tray": return c.Add(Hex("#7C8DB5"), Box(0, 0, 0.9f, 0.45f, 0.2f)).Add(Dark, Union(Circle(-0.5f, 0, 0.2f), Circle(0, 0, 0.2f), Circle(0.5f, 0, 0.2f)));
                case "lock":
                    return c.Add(White, Union(Both(Ring(0, 0.2f, 0.34f, 0.09f), Above(0.1f)), Box(0, -0.28f, 0.52f, 0.42f, 0.1f))).Add(Dark, Union(Circle(0, -0.2f, 0.11f), Box(0, -0.36f, 0.05f, 0.14f)));
                case "hand":
                    return c.Add(Dark, Union(Line(-0.1f, 0.62f, -0.1f, -0.3f, 0.22f), Box(0.12f, -0.45f, 0.48f, 0.42f, 0.2f), Line(0.2f, 0.05f, 0.2f, -0.3f, 0.19f), Line(0.46f, -0.05f, 0.46f, -0.3f, 0.18f), Line(-0.52f, -0.2f, -0.2f, -0.55f, 0.18f)))
                        .Add(White, Union(Line(-0.1f, 0.62f, -0.1f, -0.3f, 0.14f), Box(0.12f, -0.45f, 0.4f, 0.34f, 0.16f), Line(0.2f, 0.05f, 0.2f, -0.3f, 0.12f), Line(0.46f, -0.05f, 0.46f, -0.3f, 0.11f), Line(-0.52f, -0.2f, -0.2f, -0.55f, 0.11f)));
                default: return c.Add(Green, Cut(Circle(0, 0, 0.9f), Circle(0, 0, 0.6f)));
            }
        }
    }
}
