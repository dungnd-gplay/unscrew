using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unscrew.Core;
using Unscrew.EditorTools;
using Unscrew.Game;

namespace Unscrew.Tests
{
    /// <summary>Catches an object that was deleted in the Hierarchy although a script still needs it.</summary>
    public class SceneTests
    {
        // Filled while the game runs, or empty on purpose.
        static readonly HashSet<string> MayBeEmpty = new HashSet<string> { "MapRoad.from", "MapRoad.to", "ScrewAuthoring.lockedBy", "GradientImage.m_Material" };

        static void Check(IEnumerable<GameObject> roots, string where)
        {
            var missing = new List<string>();
            foreach (MonoBehaviour b in roots.SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)))
            {
                if (b == null) { missing.Add("a component whose script is gone"); continue; }
                if (b.GetType().Namespace != "Unscrew.Game") continue;
                SerializedProperty p = new SerializedObject(b).GetIterator();
                while (p.NextVisible(true))
                    if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue == null && !MayBeEmpty.Contains(b.GetType().Name + "." + p.name))
                        missing.Add($"{b.name} > {b.GetType().Name} > {p.propertyPath}");
            }
            Assert.IsEmpty(missing, where + " has empty fields:\n" + string.Join("\n", missing));
        }

        [Test]
        public void MainSceneIsComplete()
        {
            const string path = "Assets/Game/Scenes/Main.unity";
            Scene scene = SceneManager.GetSceneByPath(path); // the one being edited, when it is open
            bool open = scene.isLoaded;
            if (!open) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try { Check(scene.GetRootGameObjects(), "Main"); }
            finally { if (!open) EditorSceneManager.CloseScene(scene, true); }
        }

        [TestCase(0f, 1)]
        [TestCase(5f, 1)]
        [TestCase(500f, 0)]
        public void OnePressIsOneTapUnlessDragged(float moved, int expected)
        {
            var go = new GameObject("Input");
            try
            {
                var input = go.AddComponent<InputController>();
                int taps = 0;
                input.Tap += _ => taps++;
                const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                typeof(InputController).GetMethod("Begin", Hidden).Invoke(input, new object[] { new Vector2(100, 100), false });
                typeof(InputController).GetMethod("End", Hidden).Invoke(input, new object[] { new Vector2(100 + moved, 100) });
                Assert.AreEqual(expected, taps);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void PrefabsAreComplete()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Game/Prefabs" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Check(new[] { AssetDatabase.LoadAssetAtPath<GameObject>(path) }, path);
            }
        }

        [Test]
        public void GameConfigIsComplete()
        {
            GameConfig cfg = GameConfig.Current;
            Assert.IsNotNull(cfg.partPrefab);
            Assert.IsNotNull(cfg.screwPrefab);
            foreach (BoosterType t in System.Enum.GetValues(typeof(BoosterType))) Assert.IsNotNull(cfg.ToolOf(t)?.icon, t.ToString());
        }

        [Test]
        public void LevelsSurviveOpeningAndSaving()
        {
            foreach (string id in LevelFiles.LoadIndex().levels)
            {
                LevelData before = LevelFiles.Load(LevelFiles.PathOf(id));
                LevelAuthoring root = LevelExporter.ToScene(before);
                try { Assert.AreEqual(Rounded(before), Rounded(LevelExporter.FromScene(root)), id); }
                finally { Object.DestroyImmediate(root.gameObject); }
            }
        }

        /// <summary>JSON without float noise such as 0.619999945.</summary>
        static string Rounded(LevelData data)
        {
            foreach (PartData p in data.parts) p.rot = p.rot?.Select(a => Mathf.Repeat(a, 360f)).ToArray(); // -90 and 270 are the same turn
            return Regex.Replace(LevelLoader.ToJson(data), @"-?\d+\.\d+(E-?\d+)?", m =>
            (System.Math.Round(double.Parse(m.Value, CultureInfo.InvariantCulture), 3) is double d && d == 0 ? 0 : d).ToString("0.###", CultureInfo.InvariantCulture));
        }

        [Test]
        public void ScaledPartIsSavedAtItsVisibleSize()
        {
            LevelAuthoring root = LevelExporter.ToScene(LevelFiles.Load(LevelFiles.PathOf("L001")));
            try
            {
                PartAuthoring part = root.GetComponentInChildren<PartAuthoring>();
                part.transform.localScale = new Vector3(2, 1, 1);
                float[] size = LevelExporter.FromScene(root).parts.First(p => p.id == part.name).size;
                Assert.AreEqual(part.size.x * 2, size[0], 1e-3f);
                Assert.AreEqual(part.size.y, size[1], 1e-3f);
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }
    }
}
