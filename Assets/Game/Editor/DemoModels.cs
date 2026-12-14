using System;
using System.Collections.Generic;
using UnityEngine;
using Unscrew.Core;
using Unscrew.Game;

namespace Unscrew.EditorTools
{
    /// <summary>Side of a part in its own axes. Screw offsets (u, v) are (z, y) on X sides, (x, z) on Y sides, (x, y) on Z sides.</summary>
    public enum Side { Right, Left, Top, Bottom, Front, Back }

    /// <summary>Collects parts and screws of one grey-box model. Colors are dealt later by LevelFactory.</summary>
    public sealed class Sketch
    {
        public readonly List<PartData> Parts = new List<PartData>();
        public readonly List<ScrewData> Screws = new List<ScrewData>();
        /// <summary>Boxes of the fixed anchor: position, size, paint. Empty when the model is taken apart completely.</summary>
        public readonly List<(Vector3 pos, Vector3 size, string color)> Anchor = new List<(Vector3, Vector3, string)>();

        public Sketch Part(string id, float x, float y, float z, float sx, float sy, float sz, string color,
            string material = "wood", int layer = 1, string mesh = "box", float rx = 0, float ry = 0, float rz = 0)
        {
            Parts.Add(new PartData
            {
                id = id, mesh = ProcMesh.Prefix + mesh, material = material, color = color, layer = layer,
                pos = new[] { x, y, z }, rot = new[] { rx, ry, rz }, size = new[] { sx, sy, sz }
            });
            return this;
        }

        /// <param name="joins">Parts under the head, outermost first. The head sits on the first one.</param>
        public Sketch Screw(string joins, Side side, params float[] uv)
        {
            string[] ids = joins.Split('+');
            PartData p = Parts.Find(x => x.id == ids[0]) ?? throw new ArgumentException("No part " + ids[0]);
            Vector3 h = ModelBuilder.ToVector(p.size, Vector3.one) * 0.5f;
            Quaternion q = Quaternion.Euler(ModelBuilder.ToVector(p.rot, Vector3.zero));
            for (int i = 0; i < uv.Length; i += 2)
            {
                float u = uv[i], v = uv[i + 1];
                Vector3 at, dir;
                switch (side)
                {
                    case Side.Right: at = new Vector3(h.x, v, u); dir = Vector3.right; break;
                    case Side.Left: at = new Vector3(-h.x, v, u); dir = Vector3.left; break;
                    case Side.Top: at = new Vector3(u, h.y, v); dir = Vector3.up; break;
                    case Side.Bottom: at = new Vector3(u, -h.y, v); dir = Vector3.down; break;
                    case Side.Front: at = new Vector3(u, v, -h.z); dir = Vector3.back; break;
                    default: at = new Vector3(u, v, h.z); dir = Vector3.forward; break;
                }
                Screws.Add(new ScrewData
                {
                    id = "s" + (Screws.Count + 1), parts = ids,
                    pos = ModelBuilder.ToArray(q * at + ModelBuilder.ToVector(p.pos, Vector3.zero)),
                    dir = ModelBuilder.ToArray(q * dir)
                });
            }
            return this;
        }

        /// <summary>n screws on a circle of a round part's cap.</summary>
        public Sketch Circle(string joins, Side side, int n, float radius, float startDegrees = 90)
        {
            var uv = new float[n * 2];
            for (int i = 0; i < n; i++)
            {
                float a = (startDegrees + 360f * i / n) * Mathf.Deg2Rad;
                uv[i * 2] = Mathf.Cos(a) * radius;
                uv[i * 2 + 1] = Mathf.Sin(a) * radius;
            }
            return Screw(joins, side, uv);
        }
    }

    /// <summary>
    /// The ten demo models as grey boxes. The player looks along +Z, so "front" is -Z.
    /// Covers lie flat on the part below; that is what blocks the screws under them.
    /// </summary>
    public static class DemoModels
    {
        public static Sketch Sign()
        {
            var m = new Sketch();
            m.Anchor.Add((new Vector3(0, -0.3f, 0), new Vector3(0.36f, 3.6f, 0.3f), "walnut"));
            m.Anchor.Add((new Vector3(0, 0.6f, -0.21f), new Vector3(2.3f, 1.7f, 0.12f), "brown"));
            for (int i = 0; i < 3; i++)
                m.Part("plank" + i, 0, 1.2f - 0.6f * i, -0.35f, 2.9f, 0.52f, 0.16f, i == 1 ? "cream" : "oak")
                 .Screw("plank" + i, Side.Front, -1.1f, 0, 0, 0, 1.1f, 0);
            return m;
        }

        public static Sketch Mailbox()
        {
            var m = new Sketch();
            m.Anchor.Add((new Vector3(0, -1.2f, 0), new Vector3(0.42f, 2.1f, 0.42f), "walnut"));
            m.Anchor.Add((new Vector3(0, 0.5f, 0), new Vector3(1.8f, 1.3f, 1.4f), "slate"));
            m.Part("door", 0, 0.5f, -0.78f, 1.75f, 1.25f, 0.14f, "brick", "metal").Screw("door", Side.Front, -0.66f, 0.42f, 0.66f, 0.42f, -0.66f, -0.42f, 0.66f, -0.42f);
            m.Part("left", -0.98f, 0.5f, 0, 0.14f, 1.25f, 1.35f, "navy", "metal").Screw("left", Side.Left, -0.45f, 0.4f, 0.45f, 0.4f, -0.45f, -0.4f, 0.45f, -0.4f);
            m.Part("right", 0.98f, 0.5f, 0, 0.14f, 1.25f, 1.35f, "navy", "metal").Screw("right", Side.Right, -0.45f, 0.4f, 0.45f, 0.4f, -0.45f, -0.4f, 0.45f, -0.4f);
            m.Part("roof", 0, 1.24f, 0, 2.3f, 0.16f, 1.8f, "slate", "metal").Screw("roof", Side.Top, -0.85f, -0.6f, 0.85f, -0.6f, -0.85f, 0.6f, 0.85f, 0.6f);
            m.Part("plate", 0, 0.5f, -0.91f, 0.95f, 0.36f, 0.12f, "cream", "metal", 2).Screw("plate", Side.Front, -0.28f, 0, 0.28f, 0);
            return m;
        }

        public static Sketch Bookshelf()
        {
            var m = new Sketch();
            m.Anchor.Add((new Vector3(0, 0, 0.4f), new Vector3(2.9f, 3.7f, 0.14f), "walnut"));
            m.Anchor.Add((new Vector3(0, -1.95f, 0.1f), new Vector3(3.1f, 0.2f, 0.9f), "walnut"));
            for (int i = 0; i < 3; i++)
                m.Part("board" + i, 0, 1.15f - 1.15f * i, 0.26f, 2.7f, 1.05f, 0.14f, i == 1 ? "cream" : "oak")
                 .Screw("board" + i, Side.Front, -1.1f, 0, 1.1f, 0, i == 2 ? -0.4f : -0.22f, 0, i == 2 ? 0.4f : 0.22f, 0);
            m.Part("postL", -1.1f, 0, 0.09f, 0.42f, 3.5f, 0.2f, "brown", layer: 2).Screw("postL", Side.Front, 0, 1.45f, 0, 0.5f, 0, -0.5f, 0, -1.45f);
            m.Part("postR", 1.1f, 0, 0.09f, 0.42f, 3.5f, 0.2f, "brown", layer: 2).Screw("postR", Side.Front, 0, 1.45f, 0, 0.5f, 0, -0.5f, 0, -1.45f);
            m.Part("books", 0, 1.15f, 0, 0.95f, 0.8f, 0.38f, "teal", "plastic", 2).Screw("books", Side.Front, -0.28f, 0.15f, 0.28f, 0.15f, 0, -0.2f);
            m.Part("atlas", 0, 0, 0, 1.0f, 0.8f, 0.38f, "brick", "plastic", 2).Screw("atlas", Side.Front, -0.3f, 0.2f, 0.3f, 0.2f, -0.3f, -0.2f, 0.3f, -0.2f);
            return m;
        }

        public static Sketch Stool()
        {
            var m = new Sketch();
            m.Anchor.Add((Vector3.zero, new Vector3(1.1f, 2.6f, 1.1f), "walnut"));
            // Four equal sides: an apron with a leg strip over its middle.
            for (int i = 0; i < 4; i++)
            {
                Quaternion q = Quaternion.Euler(0, 90 * i, 0);
                Vector3 apron = q * new Vector3(0, 0.72f, -0.62f), leg = q * new Vector3(0, -0.1f, -0.79f);
                m.Part("apron" + i, apron.x, apron.y, apron.z, 1.1f, 0.8f, 0.14f, "oak", ry: 90 * i)
                 .Screw("apron" + i, Side.Front, -0.39f, 0, 0.39f, 0, 0, 0.2f, 0, -0.2f);
                m.Part("leg" + i, leg.x, leg.y, leg.z, 0.44f, 2.6f, 0.2f, "brown", layer: 2, ry: 90 * i)
                 .Screw("leg" + i, Side.Front, 0, 0.9f, 0, 0, 0, -0.95f);
            }
            m.Part("seat", 0, 1.43f, 0, 2.7f, 0.26f, 2.7f, "cream", "plastic", 2, "cylinder").Circle("seat", Side.Top, 8, 1.0f);
            return m;
        }

        public static Sketch Bike()
        {
            var m = new Sketch();
            m.Part("frame", 0, -0.15f, 0, 0.7f, 1.3f, 0.2f, "slate", "metal", 0);
            foreach (int side in new[] { -1, 1 })
            {
                string w = side < 0 ? "wheelR" : "wheelF";
                m.Part(w, side * 1.25f, -0.7f, 0, 1.7f, 0.2f, 1.7f, "slate", "plastic", 0, "ring", rx: 90);
                foreach (int z in new[] { -1, 1 })
                {
                    string bar = (side < 0 ? "barR" : "barF") + (z < 0 ? "1" : "2");
                    m.Part(bar, side * 1.06f, -0.7f, z * 0.18f, 2.08f, 0.5f, 0.16f, z < 0 ? "brick" : "teal", "metal", 1);
                    Side s = z < 0 ? Side.Front : Side.Back;
                    m.Screw(bar + "+" + w, s, side * 0.87f, 0.15f, side * 0.87f, -0.15f, side * -0.51f, 0.15f, side * -0.51f, -0.15f);
                    m.Screw(bar + "+frame", s, side * -0.86f, 0.15f, side * -0.86f, -0.15f);
                }
            }
            m.Part("post", -0.2f, 0.4f, -0.18f, 0.3f, 1.5f, 0.16f, "steel", "metal").Screw("post+frame", Side.Front, 0, -0.6f, 0, -0.3f, 0, 0);
            m.Part("stem", 0.2f, 0.4f, -0.18f, 0.3f, 1.5f, 0.16f, "steel", "metal").Screw("stem+frame", Side.Front, 0, -0.6f, 0, -0.3f, 0, 0);
            m.Part("seat", -0.45f, 1.25f, -0.1f, 0.95f, 0.2f, 0.7f, "walnut", "plastic", 2).Screw("seat+post", Side.Top, -0.32f, -0.2f, 0.32f, -0.2f, -0.32f, 0.2f, 0.32f, 0.2f, 0, 0);
            m.Part("handle", 0.3f, 1.25f, -0.1f, 0.34f, 0.2f, 1.8f, "walnut", "plastic", 2).Screw("handle+stem", Side.Top, 0, -0.7f, 0, -0.35f, 0, 0, 0, 0.35f, 0, 0.7f);
            m.Part("crank", 0, -0.7f, -0.34f, 0.8f, 0.16f, 0.8f, "sand", "metal", 2, "cylinder", rx: -90).Circle("crank+frame", Side.Top, 5, 0.25f);
            return m;
        }

        public static Sketch Clock()
        {
            var m = new Sketch();
            m.Part("body", 0, 0, 0, 2.0f, 2.4f, 0.9f, "walnut", layer: 0);
            m.Part("face", 0, 0.1f, -0.53f, 1.8f, 1.9f, 0.16f, "cream").Screw("face+body", Side.Front, -0.74f, 0.78f, 0.74f, 0.78f, -0.74f, -0.78f, 0.74f, -0.78f, -0.25f, 0, 0.25f, 0);
            m.Part("dial", 0, 0.1f, -0.69f, 1.35f, 0.16f, 1.35f, "sky", "metal", 2, "cylinder", rx: -90).Circle("dial+face", Side.Top, 5, 0.47f);
            m.Part("hand", 0, 0.3f, -0.83f, 0.3f, 0.95f, 0.12f, "navy", "metal", 3).Screw("hand+dial", Side.Front, 0, 0.3f, 0, 0, 0, -0.3f);
            m.Part("base", 0, -1.33f, 0, 2.6f, 0.26f, 1.4f, "brown").Screw("base+body", Side.Bottom, -0.95f, -0.35f, -0.95f, 0.35f, 0.95f, -0.35f, 0.95f, 0.35f, -0.25f, 0, 0.25f, 0);
            foreach (int s in new[] { -1, 1 })
            {
                string n = s < 0 ? "L" : "R";
                m.Part("foot" + n, s * 0.95f, -1.54f, 0, 0.5f, 0.16f, 1.2f, "slate", "plastic", 2).Screw("foot" + n + "+base", Side.Bottom, 0, -0.42f, 0, 0, 0, 0.42f);
                m.Part("side" + n, s * 1.08f, 0, 0, 0.16f, 2.1f, 0.85f, "brown").Screw("side" + n + "+body", s < 0 ? Side.Left : Side.Right, -0.25f, 0.8f, 0.25f, 0.8f, -0.25f, -0.8f, 0.25f, -0.8f);
                m.Part("bell" + n, s * 0.62f, 1.5f, 0, 0.82f, 0.2f, 0.82f, "sand", "metal", 2, "cylinder").Circle("bell" + n + "+roof", Side.Top, 3, 0.23f);
            }
            m.Part("roof", 0, 1.3f, 0, 2.4f, 0.2f, 1.2f, "brown").Screw("roof+body", Side.Top, -0.62f, 0, 0.62f, 0, 0, -0.35f, 0, 0.35f);
            m.Part("back", 0, 0, 0.53f, 1.8f, 2.1f, 0.16f, "slate", "plastic").Screw("back+body", Side.Back, -0.7f, 0.85f, 0.7f, 0.85f, -0.7f, -0.85f, 0.7f, -0.85f, -0.2f, 0, 0.2f, 0);
            m.Part("battery", 0, 0, 0.69f, 1.74f, 2.04f, 0.16f, "teal", "plastic", 2).Screw("battery+back", Side.Back, -0.28f, 0.22f, 0.28f, 0.22f, -0.28f, -0.22f, 0.28f, -0.22f);
            return m;
        }

        public static Sketch Aquarium()
        {
            var m = new Sketch();
            m.Part("base", 0, -1.2f, 0, 2.9f, 0.3f, 2.0f, "walnut", layer: 0);
            m.Part("sand", 0, -0.95f, 0, 2.2f, 0.2f, 1.2f, "sand", layer: 0).Screw("sand+base", Side.Top, -0.9f, -0.4f, 0.9f, -0.4f, -0.9f, 0.4f, 0.9f, 0.4f);
            m.Part("castle", -0.36f, -0.5f, 0.05f, 0.76f, 0.7f, 0.6f, "lilac", "plastic").Screw("castle+sand", Side.Top, -0.2f, 0, 0.2f, 0);
            m.Part("plant", 0.5f, -0.3f, 0.15f, 0.34f, 1.1f, 0.2f, "olive", "plastic").Screw("plant+sand", Side.Front, 0, 0.36f, 0, -0.36f);
            m.Part("fish", 0.5f, -0.3f, -0.05f, 0.85f, 0.36f, 0.2f, "rose", "plastic", 2).Screw("fish+plant", Side.Front, -0.2f, 0, 0.2f, 0);
            foreach (int z in new[] { -1, 1 })
            {
                string n = z < 0 ? "Front" : "Back";
                Side s = z < 0 ? Side.Front : Side.Back;
                m.Part("glass" + n, 0, -0.1f, z * 0.72f, 2.5f, 1.8f, 0.1f, "glass", "glass", 2)
                 .Screw("glass" + n + "+base", s, -1.06f, 0.6f, 1.06f, 0.6f, -1.06f, -0.6f, 1.06f, -0.6f, 0, 0.5f, 0, -0.62f);
                foreach (int x in new[] { -1, 1 })
                {
                    string id = "pillar" + n + (x < 0 ? "L" : "R");
                    m.Part(id, x * 1.12f, -0.1f, z * 0.87f, 0.5f, 1.85f, 0.2f, "navy", "metal", 3)
                     .Screw(id + "+glass" + n, s, 0, 0.72f, 0, 0.24f, 0, -0.24f, 0, -0.72f);
                }
            }
            foreach (int x in new[] { -1, 1 })
            {
                string id = x < 0 ? "glassL" : "glassR";
                m.Part(id, x * 1.2f, -0.1f, 0, 0.1f, 1.8f, 1.3f, "glass", "glass", 2)
                 .Screw(id + "+base", x < 0 ? Side.Left : Side.Right, -0.4f, 0.65f, 0.4f, 0.65f, -0.4f, -0.65f, 0.4f, -0.65f);
            }
            m.Part("filter", 0, 0.35f, 0.88f, 0.95f, 0.85f, 0.2f, "slate", "plastic", 3).Screw("filter+glassBack", Side.Back, -0.28f, 0.22f, 0.28f, 0.22f, -0.28f, -0.22f, 0.28f, -0.22f);
            m.Part("lid", 0, 0.94f, 0, 3.0f, 0.2f, 2.1f, "navy", "metal", 3)
             .Screw("lid+glassFront+glassBack", Side.Top, -1.2f, -0.75f, 1.2f, -0.75f, -1.2f, 0.75f, 1.2f, 0.75f, -0.45f, 0, 0, 0, 0.45f, 0, 0, 0.75f);
            m.Part("lamp", 0, 1.14f, 0, 1.7f, 0.2f, 0.8f, "cream", "plastic", 4).Screw("lamp+lid", Side.Top, -0.6f, -0.2f, 0.6f, -0.2f, -0.6f, 0.2f, 0.6f, 0.2f, 0, 0);
            return m;
        }

        public static Sketch MusicBox()
        {
            var m = new Sketch();
            m.Part("body", 0, -0.4f, 0, 2.2f, 1.1f, 1.6f, "walnut", layer: 0);
            foreach (int z in new[] { -1, 1 })
            {
                string n = z < 0 ? "front" : "back", cover = z < 0 ? "drawer" : "badge";
                Side s = z < 0 ? Side.Front : Side.Back;
                m.Part(n, 0, -0.4f, z * 0.88f, 2.1f, 1.05f, 0.16f, "rose").Screw(n + "+body", s, -0.85f, 0.33f, 0.85f, 0.33f, -0.85f, -0.33f, 0.85f, -0.33f, -0.22f, 0, 0.22f, 0);
                m.Part(cover, 0, -0.4f, z * 1.04f, 1.1f, 0.76f, 0.16f, "cream", "plastic", 2).Screw(cover + "+" + n, s, -0.36f, 0.2f, 0.36f, 0.2f, -0.36f, -0.2f, 0.36f, -0.2f);
            }
            m.Part("left", -1.18f, -0.4f, 0, 0.16f, 1.05f, 1.5f, "lilac").Screw("left+body", Side.Left, -0.5f, 0.3f, 0.5f, 0.3f, -0.5f, -0.3f, 0.5f, -0.3f);
            m.Part("right", 1.18f, -0.4f, 0, 0.16f, 1.05f, 1.5f, "lilac").Screw("right+body", Side.Right, -0.5f, 0.3f, 0.5f, 0.3f, 0, 0.17f, 0, -0.17f);
            m.Part("crank", 1.36f, -0.4f, 0, 0.2f, 0.95f, 0.34f, "sand", "metal", 2).Screw("crank+right", Side.Right, 0, 0.28f, 0, -0.28f);
            m.Part("base", 0, -1.05f, 0, 2.7f, 0.2f, 2.2f, "brown").Screw("base+body", Side.Bottom, -0.95f, -0.6f, 0, -0.6f, 0.95f, -0.6f, -0.95f, 0.6f, 0, 0.6f, 0.95f, 0.6f);
            m.Part("lid", 0, 0.25f, 0, 2.6f, 0.2f, 2.1f, "rose").Screw("lid+body", Side.Top, -1.05f, -0.8f, 1.05f, -0.8f, -1.05f, 0.8f, 1.05f, 0.8f, -0.3f, 0, 0.3f, 0);
            m.Part("stage", 0, 0.45f, 0, 1.5f, 0.2f, 1.5f, "mint", "metal", 2, "cylinder").Circle("stage+lid", Side.Top, 5, 0.52f);
            m.Part("dancer", 0, 0.9f, 0, 0.42f, 0.7f, 0.42f, "cream", "plastic", 3, "cylinder").Screw("dancer+stage", Side.Top, 0, 0);
            return m;
        }

        public static Sketch Arcade()
        {
            var m = new Sketch();
            m.Part("cabinet", 0, -0.9f, 0, 1.8f, 2.0f, 1.4f, "slate", layer: 0);
            m.Part("tower", 0, 1.0f, 0.2f, 1.8f, 1.8f, 1.0f, "slate", layer: 0);
            foreach (int x in new[] { -1, 1 })
            {
                string n = x < 0 ? "L" : "R";
                Side s = x < 0 ? Side.Left : Side.Right;
                m.Part("side" + n, x * 1.0f, 0, 0, 0.2f, 3.8f, 1.6f, "navy")
                 .Screw("side" + n + "+cabinet", s, -0.6f, -1.6f, 0.6f, -1.6f, 0, -1.0f, -0.6f, 0)
                 .Screw("side" + n + "+tower", s, -0.6f, 1.6f, 0.6f, 1.6f, 0, 1.0f, 0.6f, 0);
                m.Part("trim" + n, x * 1.18f, 0, 0, 0.16f, 3.6f, 1.5f, "rose", "plastic", 2).Screw("trim" + n + "+side" + n, s, 0, 1.3f, 0, 0, 0, -1.3f);
                m.Part("foot" + n, x * 0.6f, -1.98f, 0, 0.46f, 0.16f, 1.4f, "walnut", "plastic").Screw("foot" + n + "+cabinet", Side.Bottom, 0, -0.45f, 0, 0, 0, 0.45f);
            }
            m.Part("backLow", 0, -0.9f, 0.78f, 1.7f, 1.85f, 0.16f, "steel", "metal").Screw("backLow+cabinet", Side.Back, -0.65f, -0.7f, 0.65f, -0.7f, -0.35f, 0.65f, 0.35f, 0.65f);
            m.Part("backTop", 0, 1.0f, 0.78f, 1.7f, 1.75f, 0.16f, "steel", "metal").Screw("backTop+tower", Side.Back, -0.65f, 0.7f, 0.65f, 0.7f, -0.35f, -0.65f, 0.35f, -0.65f);
            m.Part("vent", 0, 0.05f, 0.94f, 1.64f, 3.6f, 0.16f, "teal", "plastic", 2).Screw("vent+backLow", Side.Back, -0.5f, -1.2f, 0.5f, -1.2f).Screw("vent+backTop", Side.Back, -0.5f, 1.2f, 0.5f, 1.2f);
            m.Part("door", 0, -1.02f, -0.78f, 1.7f, 1.55f, 0.16f, "brick").Screw("door+cabinet", Side.Front, -0.65f, 0.55f, 0.65f, -0.55f, 0, 0.2f, 0, -0.2f);
            m.Part("coin", 0, -1.02f, -0.94f, 1.64f, 1.48f, 0.16f, "sand", "metal", 2).Screw("coin+door", Side.Front, -0.25f, 0.26f, 0.25f, 0.26f, -0.25f, -0.26f, 0.25f, -0.26f);
            m.Part("deck", 0, 0.2f, -0.7f, 1.8f, 0.2f, 0.8f, "steel", "metal").Screw("deck+cabinet", Side.Top, -0.74f, -0.02f, 0.74f, -0.02f, -0.74f, -0.3f, 0.74f, -0.3f, 0.13f, -0.05f, 0.45f, -0.05f);
            m.Part("pad", 0.29f, 0.36f, -0.78f, 0.62f, 0.12f, 0.54f, "cream", "plastic", 2).Screw("pad+deck", Side.Top, -0.16f, 0.03f, 0.16f, 0.03f, 0, -0.2f);
            m.Part("stick", -0.35f, 0.5f, -0.78f, 0.34f, 0.4f, 0.34f, "brick", "plastic", 2, "cylinder").Screw("stick+deck", Side.Top, 0, 0);
            m.Part("bezel", 0, 1.15f, -0.38f, 1.75f, 1.35f, 0.16f, "walnut", "plastic").Screw("bezel+tower", Side.Front, -0.72f, 0.52f, 0.72f, 0.52f, -0.72f, -0.52f, 0.72f, -0.52f, -0.25f, 0, 0.25f, 0);
            m.Part("screen", 0, 1.15f, -0.53f, 1.74f, 1.34f, 0.14f, "glass", "glass", 2).Screw("screen+bezel", Side.Front, -0.38f, 0.24f, 0.38f, 0.24f, -0.38f, -0.24f, 0.38f, -0.24f);
            m.Part("marquee", 0, 2.12f, 0.1f, 2.1f, 0.44f, 0.9f, "navy").Screw("marquee+tower", Side.Front, -0.86f, 0, 0.86f, 0, -0.3f, 0, 0.3f, 0);
            m.Part("sign", 0, 2.12f, -0.43f, 2.06f, 0.42f, 0.16f, "cream", "plastic", 2).Screw("sign+marquee", Side.Front, -0.45f, 0, 0, 0, 0.45f, 0);
            return m;
        }

        public static Sketch Locomotive()
        {
            var m = new Sketch();
            m.Part("chassis", 0, -0.6f, 0, 4.0f, 0.3f, 1.2f, "slate", "metal", 0);
            m.Part("boiler", 0.5f, 0.2f, 0, 1.2f, 2.4f, 1.2f, "teal", "metal", 0, "cylinder", rz: -90);
            m.Part("cab", -1.3f, 0.35f, 0, 1.2f, 1.5f, 1.2f, "brick", layer: 0);

            m.Part("roof", -1.3f, 1.2f, 0, 1.7f, 0.2f, 1.7f, "walnut").Screw("roof+cab", Side.Top, -0.62f, -0.62f, 0.62f, -0.62f, -0.62f, 0.62f, 0.62f, 0.62f, -0.2f, 0, 0.2f, 0);
            m.Part("vent", -1.3f, 1.37f, 0, 1.6f, 0.14f, 1.6f, "sand", "metal", 2).Screw("vent+roof", Side.Top, -0.25f, -0.25f, 0.25f, -0.25f, -0.25f, 0.25f, 0.25f, 0.25f);
            m.Part("rear", -1.98f, 0.35f, 0, 0.16f, 1.35f, 1.1f, "brown").Screw("rear+cab", Side.Left, -0.36f, 0.5f, 0.36f, 0.5f, -0.36f, 0, 0.36f, 0).Screw("rear+cab+chassis", Side.Left, -0.36f, -0.5f, 0.36f, -0.5f);

            m.Part("smokebox", 1.825f, 0.2f, 0, 1.3f, 0.25f, 1.3f, "slate", "metal", 1, "cylinder", rz: -90).Circle("smokebox+boiler", Side.Top, 4, 0.47f, 45).Screw("smokebox+boiler", Side.Top, 0, 0);
            m.Part("light", 2.05f, 0.2f, 0, 1.22f, 0.2f, 1.22f, "cream", "metal", 2, "cylinder", rz: -90).Circle("light+smokebox", Side.Top, 3, 0.17f);
            m.Part("chimney", 1.2f, 1.0f, 0, 0.45f, 0.6f, 0.45f, "slate", "metal", 1, "cylinder").Screw("chimney+boiler", Side.Top, 0, 0);
            m.Part("cap", 1.2f, 1.37f, 0, 0.74f, 0.14f, 0.74f, "sand", "metal", 2, "cylinder").Circle("cap+chimney", Side.Top, 3, 0.21f);
            m.Part("dome", 0.2f, 0.95f, 0, 0.74f, 0.4f, 0.74f, "sand", "metal", 1, "cylinder").Circle("dome+boiler", Side.Top, 4, 0.21f, 45);
            m.Part("bumper", 2.15f, -0.6f, 0, 0.3f, 0.4f, 1.6f, "brick").Screw("bumper+chassis", Side.Right, -0.62f, 0, -0.22f, 0, 0.22f, 0, 0.62f, 0);
            m.Part("plow", 2.38f, -0.72f, 0, 0.16f, 0.64f, 1.6f, "steel", "metal", 2).Screw("plow+bumper", Side.Right, -0.29f, 0, 0, 0, 0.29f, 0);
            m.Part("belly", 0, -0.83f, 0, 2.8f, 0.16f, 0.9f, "steel", "metal").Screw("belly+chassis", Side.Bottom, -1.1f, -0.25f, 0, -0.25f, 1.1f, -0.25f, -1.1f, 0.25f, 0, 0.25f, 1.1f, 0.25f);

            foreach (int z in new[] { -1, 1 })
            {
                string n = z < 0 ? "A" : "B";
                Side s = z < 0 ? Side.Front : Side.Back;
                m.Part("wall" + n, -1.3f, 0.35f, z * 0.68f, 1.15f, 1.35f, 0.16f, "brick").Screw("wall" + n + "+cab", s, -0.42f, 0.5f, 0.42f, 0.5f, -0.42f, -0.5f, 0.42f, -0.5f, -0.14f, 0.2f, 0.14f, 0.2f);
                m.Part("window" + n, -1.3f, 0.55f, z * 0.83f, 0.6f, 0.52f, 0.14f, "glass", "glass", 2).Screw("window" + n + "+wall" + n, s, -0.15f, -0.11f, 0.15f, -0.11f, 0, 0.12f);
                m.Part("board" + n, 0.6f, -0.35f, z * 0.75f, 2.4f, 0.14f, 0.4f, "oak").Screw("board" + n + "+chassis", Side.Top, -0.95f, 0, -0.32f, 0, 0.32f, 0, 0.95f, 0);
                m.Screw("boiler+chassis", s == Side.Front ? Side.Front : Side.Back, 0, -0.3f, 0, 0.6f);
                for (int w = 0; w < 3; w++)
                {
                    string wheel = "wheel" + n + (w + 1);
                    m.Part(wheel, -1.3f + 1.25f * w, -0.98f, z * 0.7f, 0.98f, 0.18f, 0.98f, "navy", "metal", 1, "cylinder", rx: z * 90)
                     .Circle(wheel + "+chassis", Side.Top, 3, 0.17f);
                }
                m.Part("rod" + n, -0.05f, -0.98f, z * 0.86f, 3.2f, 0.64f, 0.14f, "steel", "metal", 2).Screw($"rod{n}+wheel{n}1+wheel{n}2+wheel{n}3", s, -0.65f, 0, 0, 0, 0.65f, 0);
            }
            return m;
        }
    }
}
