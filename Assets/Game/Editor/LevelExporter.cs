using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unscrew.Core;
using Unscrew.Game;

namespace Unscrew.EditorTools
{
    /// <summary>Scene (authoring components) to JSON and back.</summary>
    public static class LevelExporter
    {
        [MenuItem("Unscrew/Levels/Open Level Editor Scene")]
        static void OpenEditor()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(SceneBuilder.LevelEditorPath);
            Selection.activeObject = UnityEngine.Object.FindObjectOfType<LevelAuthoring>();
        }

        /// <summary>Empty level with the first free id.</summary>
        public static LevelAuthoring CreateNew()
        {
            int n = 1;
            while (File.Exists(LevelFiles.PathOf($"L{n:000}"))) n++;
            var a = new GameObject($"L{n:000}").AddComponent<LevelAuthoring>();
            a.header.id = a.name;
            a.header.name = "New level";
            a.header.colors = new[] { "red", "blue" };
            Group("Parts", a.transform);
            Group("Screws", a.transform);
            return a;
        }

        public static void AddPart(LevelAuthoring root)
        {
            var part = new GameObject(FreeName(root, "part")).AddComponent<PartAuthoring>();
            Finish(part, root, "Parts");
            part.transform.localPosition = Vector3.zero;
            part.Apply();
        }

        /// <summary>The new screw sits on top of the selected part and holds it.</summary>
        public static void AddScrew(LevelAuthoring root)
        {
            PartAuthoring on = root.lastPart != null ? root.lastPart : root.GetComponentInChildren<PartAuthoring>();
            var screw = new GameObject(FreeName(root, "s")).AddComponent<ScrewAuthoring>();
            Finish(screw, root, "Screws");
            screw.parts = on == null ? new PartAuthoring[0] : new[] { on };
            if (on != null)
            {
                screw.transform.rotation = on.transform.rotation;
                screw.transform.position = on.transform.position + on.transform.up * (on.GetComponent<MeshRenderer>().localBounds.extents.y * on.transform.lossyScale.y);
            }
            screw.Apply();
        }

        static void Finish(Component piece, LevelAuthoring root, string group)
        {
            Transform parent = root.transform.Find(group);
            piece.transform.SetParent(parent != null ? parent : root.transform, false);
            Undo.RegisterCreatedObjectUndo(piece.gameObject, "Add " + group);
            Selection.activeGameObject = piece.gameObject;
        }

        static string FreeName(LevelAuthoring root, string prefix)
        {
            var used = new HashSet<string>(root.GetComponentsInChildren<Transform>().Select(t => t.name));
            int n = 1;
            while (used.Contains(prefix + n)) n++;
            return prefix + n;
        }

        /// <summary>Checks and writes the JSON, the solution and the picture. A level with errors is not written.</summary>
        public static LevelValidator.Report Save(LevelAuthoring root)
        {
            if (string.IsNullOrEmpty(root.header.model.icon)) root.header.model.icon = "Icons/" + root.header.id;
            LevelData data = FromScene(root);
            LevelValidator.Report report = LevelValidator.Check(data);
            if (report.HasErrors) { Debug.LogError($"{data.id} was not saved:\n{report}"); return report; }
            StoreSolution(data, report);
            LevelFiles.Save(data);
            AssetDatabase.Refresh();
            ProjectSetup.RenderIcon(data);
            Debug.Log($"{data.id} saved:\n{report}");
            return report;
        }

        public static void StoreSolution(LevelData data, LevelValidator.Report report)
        {
            data.meta ??= new MetaData();
            data.meta.solution = report.Solution.Status == SolveStatus.Solved
                ? Array.ConvertAll(report.Solution.Moves, i => data.screws[i].id) : null;
        }

        public static LevelData FromScene(LevelAuthoring root)
        {
            // Copied through JSON, so the export never changes the scene object.
            LevelData data = JsonUtility.FromJson<LevelData>(JsonUtility.ToJson(root.header));
            if (string.IsNullOrEmpty(data.model.anchorPrefab)) data.model.anchorPrefab = null;
            if (string.IsNullOrEmpty(data.model.icon)) data.model.icon = null;
            if (data.boxQueueMode != "fixed") data.boxQueue = null;
            if (data.stars != null && data.stars.two <= 0 && data.stars.three <= 0) data.stars = null;

            Transform t = root.transform;
            data.parts = root.GetComponentsInChildren<PartAuthoring>().Select(p => new PartData
            {
                id = p.name, mesh = p.mesh, material = p.material.ToString(), color = p.color, layer = p.layer,
                pos = ModelBuilder.ToArray(t.InverseTransformPoint(p.transform.position)),
                rot = ModelBuilder.ToArray((Quaternion.Inverse(t.rotation) * p.transform.rotation).eulerAngles),
                // The scale tool works too: it ends up in the size.
                size = p.mesh.StartsWith(ProcMesh.Prefix) ? ModelBuilder.ToArray(Vector3.Scale(p.size, p.transform.localScale)) : null,
                fallImpulse = p.fallImpulse == Vector3.zero ? null : ModelBuilder.ToArray(p.fallImpulse)
            }).ToArray();
            data.screws = root.GetComponentsInChildren<ScrewAuthoring>().Select(s => new ScrewData
            {
                id = s.name, color = s.color, head = s.head.ToString(), type = s.type.ToString(),
                parts = s.parts.Where(p => p != null).Select(p => p.name).ToArray(),
                lockedBy = s.type == ScrewType.@lock && s.lockedBy != null ? s.lockedBy.name : null,
                pos = ModelBuilder.ToArray(t.InverseTransformPoint(s.transform.position)),
                dir = ModelBuilder.ToArray(t.InverseTransformDirection(s.transform.up))
            }).ToArray();
            return data;
        }

        public static LevelAuthoring ToScene(LevelData data)
        {
            var root = new GameObject(data.id).AddComponent<LevelAuthoring>();
            root.header = JsonUtility.FromJson<LevelData>(JsonUtility.ToJson(data));
            root.header.parts = null;
            root.header.screws = null;
            if (!string.IsNullOrEmpty(data.model.anchorPrefab))
            {
                var prefab = Resources.Load<GameObject>(data.model.anchorPrefab);
                if (prefab != null) PrefabUtility.InstantiatePrefab(prefab, root.transform);
            }

            Transform partRoot = Group("Parts", root.transform), screwRoot = Group("Screws", root.transform);
            var parts = new Dictionary<string, PartAuthoring>();
            foreach (PartData p in data.parts)
            {
                var a = new GameObject(p.id).AddComponent<PartAuthoring>();
                a.transform.SetParent(partRoot, false);
                a.transform.localPosition = ModelBuilder.ToVector(p.pos, Vector3.zero);
                a.transform.localEulerAngles = ModelBuilder.ToVector(p.rot, Vector3.zero);
                a.mesh = p.mesh;
                a.size = ModelBuilder.ToVector(p.size, Vector3.one);
                Enum.TryParse(p.material, out a.material);
                a.color = p.color;
                a.layer = p.layer;
                a.fallImpulse = ModelBuilder.ToVector(p.fallImpulse, Vector3.zero);
                a.Apply();
                parts[p.id] = a;
            }
            var screws = new Dictionary<string, ScrewAuthoring>();
            foreach (ScrewData s in data.screws)
            {
                var a = new GameObject(s.id).AddComponent<ScrewAuthoring>();
                a.transform.SetParent(screwRoot, false);
                a.transform.localPosition = ModelBuilder.ToVector(s.pos, Vector3.zero);
                a.transform.localRotation = Quaternion.FromToRotation(Vector3.up, ModelBuilder.ToVector(s.dir, Vector3.up));
                a.parts = Array.ConvertAll(s.parts, id => parts[id]);
                a.color = s.color;
                Enum.TryParse(s.head, out a.head);
                Enum.TryParse(s.type, out a.type);
                a.Apply();
                screws[s.id] = a;
            }
            foreach (ScrewData s in data.screws)
                if (!string.IsNullOrEmpty(s.lockedBy)) screws[s.id].lockedBy = screws[s.lockedBy];
            return root;
        }

        static Transform Group(string name, Transform parent)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }
    }
}
