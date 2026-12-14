using System;
using Unscrew.Core;
using UnityEngine;

namespace Unscrew.Game
{
    /// <summary>GameObjects of one level. Index i matches LevelData.parts[i] / screws[i].</summary>
    public sealed class ModelInstance
    {
        public Transform Root;
        public PartView[] Parts;
        public ScrewView[] Screws;
        public GameObject Anchor;

        public int TriangleCount()
        {
            int n = 0;
            foreach (MeshFilter f in Root.GetComponentsInChildren<MeshFilter>())
                if (f.sharedMesh != null) n += (int)f.sharedMesh.GetIndexCount(0) / 3;
            return n;
        }

        /// <summary>Bounds in model space of everything that has not fallen.</summary>
        public Bounds LocalBounds(Func<int, bool> include = null)
        {
            var total = new Bounds();
            bool any = false;
            void Add(Transform t, Mesh m)
            {
                Bounds b = m.bounds;
                Matrix4x4 toRoot = Root.worldToLocalMatrix * t.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 p = toRoot.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents,
                        new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1)));
                    if (any) total.Encapsulate(p); else { total = new Bounds(p, Vector3.zero); any = true; }
                }
            }
            for (int i = 0; i < Parts.Length; i++)
                if (include == null || include(i)) Add(Parts[i].transform, Parts[i].GetComponent<MeshFilter>().sharedMesh);
            if (Anchor != null)
                foreach (MeshFilter f in Anchor.GetComponentsInChildren<MeshFilter>()) Add(f.transform, f.sharedMesh);
            return total;
        }
    }

    /// <summary>LevelData to GameObjects. Works in play mode and in editor tools.</summary>
    public static class ModelBuilder
    {
        public static ModelInstance Build(LevelData data, Transform parent)
        {
            var root = new GameObject("Model " + data.id).transform;
            root.SetParent(parent, false);
            root.localScale = Vector3.one * data.model.scale;
            var model = new ModelInstance { Root = root, Parts = new PartView[data.parts.Length], Screws = new ScrewView[data.screws.Length] };

            if (!string.IsNullOrEmpty(data.model.anchorPrefab))
            {
                var prefab = Resources.Load<GameObject>(data.model.anchorPrefab);
                if (prefab == null) throw new InvalidOperationException($"Anchor prefab '{data.model.anchorPrefab}' not found in Resources.");
                model.Anchor = UnityEngine.Object.Instantiate(prefab, root, false);
            }

            GameConfig cfg = GameConfig.Current;
            for (int i = 0; i < data.parts.Length; i++)
            {
                PartData p = data.parts[i];
                Mesh mesh = ProcMesh.Get(p.mesh, ToVector(p.size, Vector3.one));
                if (mesh == null) throw new InvalidOperationException($"Mesh '{p.mesh}' of part '{p.id}' not found.");
                PartView part = Piece(cfg.partPrefab, p.id, root);
                GameObject go = part.gameObject;
                go.transform.localPosition = ToVector(p.pos, Vector3.zero);
                go.transform.localEulerAngles = ToVector(p.rot, Vector3.zero);
                Need<MeshFilter>(go).sharedMesh = mesh;
                Need<MeshRenderer>(go).sharedMaterial = ToyMaterials.Part(p.color, p.material == "glass");
                Need<MeshCollider>(go).sharedMesh = mesh;
                part.Init(i, p);
                model.Parts[i] = part;
            }

            for (int i = 0; i < data.screws.Length; i++)
            {
                ScrewData s = data.screws[i];
                ScrewView screw = Piece(cfg.screwPrefab, s.id, root);
                GameObject go = screw.gameObject;
                go.transform.localPosition = ToVector(s.pos, Vector3.zero);
                go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, ToVector(s.dir, Vector3.up));
                var filter = Need<MeshFilter>(go);
                // A mesh on the prefab replaces the one made in code.
                if (filter.sharedMesh == null) filter.sharedMesh = ProcMesh.Screw(s.head, cfg.SymbolOf(s.color));
                Need<MeshRenderer>(go).sharedMaterial = ToyMaterials.Screw(s.color);
                screw.Index = i;
                model.Screws[i] = screw;
            }
            return model;
        }

        static T Piece<T>(T prefab, string name, Transform parent) where T : Component
        {
            T piece;
            if (prefab != null) piece = UnityEngine.Object.Instantiate(prefab, parent, false);
            else
            {
                piece = new GameObject().AddComponent<T>();
                piece.transform.SetParent(parent, false);
            }
            piece.name = name;
            return piece;
        }

        static T Need<T>(GameObject go) where T : Component => go.TryGetComponent(out T c) ? c : go.AddComponent<T>();

        public static Vector3 ToVector(float[] a, Vector3 fallback) =>
            a == null || a.Length < 3 ? fallback : new Vector3(a[0], a[1], a[2]);

        public static float[] ToArray(Vector3 v) => new[] { Round(v.x), Round(v.y), Round(v.z) };

        static float Round(float v) => (float)Math.Round(v, 4);
    }
}
