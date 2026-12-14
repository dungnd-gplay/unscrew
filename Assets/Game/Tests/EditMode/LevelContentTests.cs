using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Unscrew.Core;
using Unscrew.EditorTools;
using Unscrew.Game;

namespace Unscrew.Tests
{
    /// <summary>The shipped level files and the loader.</summary>
    public class LevelContentTests
    {
        static string[] Ids => LevelFiles.LoadIndex().levels;

        [TestCaseSource(nameof(Ids))]
        public void Level_IsValid_AndStoredSolutionWins(string id)
        {
            LevelData data = LevelFiles.Load(LevelFiles.PathOf(id));
            CollectionAssert.IsEmpty(LevelRules.CheckData(data));
            var issues = new System.Collections.Generic.List<Issue>();
            LevelDef def = LevelValidator.Measure(data, issues);
            issues.AddRange(LevelRules.CheckBlocking(def));
            CollectionAssert.IsEmpty(issues);

            Assert.IsNotNull(data.meta.solution, "No stored solution.");
            LevelState st = LevelSolver.Begin(def);
            foreach (string s in data.meta.solution) Assert.IsTrue(st.TryRemove(def.ScrewIndex(s)), "Tap on " + s);
            Assert.AreEqual(GameStatus.Won, st.Status);
            Assert.IsTrue(Enumerable.Range(0, def.PartCount).All(st.IsFallen), "Every part must have fallen.");
        }

        [Test]
        public void FirstTwoLevels_CannotBeLost()
        {
            foreach (string id in Ids.Take(2))
            {
                LevelDef def = LevelValidator.Measure(LevelFiles.Load(LevelFiles.PathOf(id)), null);
                Assert.AreEqual(false, new LevelSolver(def).CanGetStuck(), id);
            }
        }

        [Test]
        public void SceneRoundTrip_KeepsTheLevel()
        {
            foreach (string id in new[] { Ids[0], Ids[Ids.Length - 1] })
            {
                LevelData data = LevelFiles.Load(LevelFiles.PathOf(id));
                LevelAuthoring root = LevelExporter.ToScene(data);
                LevelData back = LevelExporter.FromScene(root);
                Object.DestroyImmediate(root.gameObject);
                Assert.AreEqual(data.model.anchorPrefab, back.model.anchorPrefab);
                CollectionAssert.AreEqual(data.screws.Select(s => s.id + s.color + s.head + string.Join("+", s.parts)), back.screws.Select(s => s.id + s.color + s.head + string.Join("+", s.parts)));
                CollectionAssert.AreEqual(LevelValidator.Measure(data, null).ScrewBlockers, LevelValidator.Measure(back, null).ScrewBlockers);
            }
        }

        /// <summary>The "treasure chest" sample of the design document, shortened to the fields that matter.</summary>
        [Test]
        public void DocumentSample_LoadsAndPlays()
        {
            const string json = @"{ ""schemaVersion"": 2, ""id"": ""L005_sample"", ""name"": ""Ruong kho bau"", ""difficulty"": 2, ""hard"": false,
              ""model"": { ""anchorPrefab"": null, ""scale"": 1.0, ""icon"": ""Icons/Chest"" },
              ""camera"": { ""yaw"": 30, ""pitch"": 20, ""distance"": 6.0, ""zoom"": [0.8, 2.0] },
              ""rules"": { ""boxCapacity"": 3, ""boxSlots"": 4, ""openBoxSlots"": 2, ""bufferSlots"": 5, ""bufferMax"": 7 },
              ""boosters"": { ""drill"": 1, ""broom"": 1, ""hammer"": 1, ""magnet"": 1 }, ""colors"": [""red"", ""blue""], ""boxQueueMode"": ""auto"", ""boxQueue"": null,
              ""parts"": [ { ""id"": ""p_base"", ""mesh"": ""Chest/Base"", ""material"": ""wood"", ""pos"": [0,0,0], ""rot"": [0,0,0] },
                { ""id"": ""p_lid"", ""mesh"": ""Chest/Lid"", ""material"": ""wood"", ""pos"": [0,1.2,0], ""rot"": [0,0,0] },
                { ""id"": ""p_front"", ""mesh"": ""Chest/Front"", ""material"": ""glass"", ""pos"": [0,0.5,0.8], ""rot"": [0,0,0] },
                { ""id"": ""p_back"", ""mesh"": ""Chest/Back"", ""material"": ""metal"", ""pos"": [0,0.5,-0.8], ""rot"": [0,180,0] } ],
              ""screws"": [
                { ""id"": ""s1"", ""parts"": [""p_lid"",""p_base""], ""color"": ""red"", ""pos"": [-0.6,1.3,0.4], ""dir"": [0,1,0] },
                { ""id"": ""s2"", ""parts"": [""p_lid"",""p_base""], ""color"": ""red"", ""pos"": [0.6,1.3,0.4], ""dir"": [0,1,0] },
                { ""id"": ""s3"", ""parts"": [""p_lid"",""p_base""], ""color"": ""blue"", ""pos"": [0,1.3,-0.4], ""dir"": [0,1,0] },
                { ""id"": ""s4"", ""parts"": [""p_front"",""p_base""], ""color"": ""red"", ""pos"": [-0.6,0.9,0.85], ""dir"": [0,0,1] },
                { ""id"": ""s5"", ""parts"": [""p_front"",""p_base""], ""color"": ""blue"", ""pos"": [0.6,0.9,0.85], ""dir"": [0,0,1] },
                { ""id"": ""s6"", ""parts"": [""p_front"",""p_base""], ""color"": ""red"", ""pos"": [0,0.2,0.85], ""dir"": [0,0,1] },
                { ""id"": ""s7"", ""parts"": [""p_back"",""p_base""], ""color"": ""red"", ""pos"": [-0.6,0.9,-0.85], ""dir"": [0,0,-1] },
                { ""id"": ""s8"", ""parts"": [""p_back"",""p_base""], ""color"": ""blue"", ""pos"": [0.6,0.9,-0.85], ""dir"": [0,0,-1] },
                { ""id"": ""s9"", ""parts"": [""p_back"",""p_base""], ""color"": ""red"", ""pos"": [0,0.2,-0.85], ""dir"": [0,0,-1] } ],
              ""reward"": { ""coins"": 10 }, ""meta"": { ""solution"": [""s3"",""s1"",""s2"",""s4"",""s5"",""s6"",""s7"",""s8"",""s9""] } }";
            LevelData data = LevelLoader.Parse(json);
            Assert.AreEqual(2, data.camera.zoom.Length, "Array defaults must be replaced, not extended.");
            CollectionAssert.IsEmpty(LevelRules.CheckData(data));

            var st = LevelSolver.Begin(new LevelDef(data, data.screws.Select(_ => new int[0]).ToArray()));
            var fell = new System.Collections.Generic.Dictionary<string, string>();
            foreach (string s in data.meta.solution)
                foreach (GameEvent e in st.TryRemove(s))
                    if (e.Type == GameEventType.PlateFell) fell[data.parts[e.Part].id] = s;
            Assert.AreEqual("s2", fell["p_lid"]);
            Assert.AreEqual("s6", fell["p_front"]);
            Assert.AreEqual("s9", fell["p_back"]);
            Assert.AreEqual("s9", fell["p_base"]);
            Assert.AreEqual(GameStatus.Won, st.Status);
        }

        [Test]
        public void JsonRoundTrip_IsStable()
        {
            LevelData data = LevelFiles.Load(LevelFiles.PathOf(Ids[4]));
            string once = LevelLoader.ToJson(data);
            Assert.AreEqual(once, LevelLoader.ToJson(LevelLoader.Parse(once)));
        }

        [Test]
        public void OldSchema_IsMigrated_NewerIsRefused()
        {
            const string body = @"""id"":""x"",""colors"":[""red""],""parts"":[],""screws"":[]";
            LevelData old = LevelLoader.Parse("{" + body + @",""schemaVersion"":1,""boxQueue"":[""red""]}");
            Assert.AreEqual("fixed", old.boxQueueMode);
            Assert.AreEqual(LevelLoader.CurrentSchema, old.schemaVersion);
            Assert.Throws<System.FormatException>(() => LevelLoader.Parse("{" + body + @",""schemaVersion"":99}"));
        }
    }
}
