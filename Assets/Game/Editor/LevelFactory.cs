using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Unscrew.Core;
using Unscrew.Game;

namespace Unscrew.EditorTools
{
    /// <summary>
    /// Turns the grey-box models into L001..L010. Positions come from DemoModels; colors are dealt by a seeded
    /// search that aims at a win rate of the casual bot and keeps only deals the solver can finish.
    /// </summary>
    public static class LevelFactory
    {
        sealed class Plan
        {
            public string Name;
            public Func<Sketch> Model;
            public int Difficulty, Coins = 10;
            public bool Hard, CannotLose;
            public int[] PerColor;
            public float TargetWin = 1f, Yaw = 30, Pitch = 18;
            public BoostersData Boosters = new BoostersData();
        }

        static BoostersData Tools(int drill, int broom, int hammer, int magnet) =>
            new BoostersData { drill = drill, broom = broom, hammer = hammer, magnet = magnet };

        // TargetWin is for the casual bot, not for people. It only orders the levels: teach, practice, challenge, rest.
        static readonly Plan[] Plans =
        {
            new Plan { Name = "Wooden Sign", Model = DemoModels.Sign, Difficulty = 1, PerColor = new[] { 6, 3 }, CannotLose = true, Yaw = 18, Pitch = 8 },
            new Plan { Name = "Mailbox", Model = DemoModels.Mailbox, Difficulty = 1, PerColor = new[] { 6, 6, 6 }, CannotLose = true },
            new Plan { Name = "Bookshelf", Model = DemoModels.Bookshelf, Difficulty = 2, PerColor = new[] { 9, 6, 6, 6 }, TargetWin = 0.92f, Yaw = 22, Pitch = 10 },
            new Plan { Name = "Stool", Model = DemoModels.Stool, Difficulty = 2, PerColor = new[] { 9, 9, 6, 6, 6 }, TargetWin = 0.88f, Boosters = Tools(0, 1, 0, 0) },
            new Plan { Name = "Mini Bike", Model = DemoModels.Bike, Difficulty = 3, PerColor = new[] { 9, 9, 9, 9, 9 }, TargetWin = 0.80f, Yaw = 25, Pitch = 12, Boosters = Tools(1, 1, 0, 0) },
            new Plan { Name = "Table Clock", Model = DemoModels.Clock, Difficulty = 3, PerColor = new[] { 9, 9, 9, 9, 9, 9 }, TargetWin = 0.75f, Boosters = Tools(1, 1, 1, 0) },
            new Plan { Name = "Fish Tank", Model = DemoModels.Aquarium, Difficulty = 4, PerColor = new[] { 9, 9, 9, 9, 9, 9, 9 }, TargetWin = 0.55f, Boosters = Tools(1, 1, 1, 1) },
            new Plan { Name = "Music Box", Model = DemoModels.MusicBox, Difficulty = 2, PerColor = new[] { 9, 9, 9, 9, 6, 6 }, TargetWin = 0.88f, Pitch = 24, Boosters = Tools(1, 1, 1, 1) },
            new Plan { Name = "Arcade", Model = DemoModels.Arcade, Difficulty = 4, PerColor = new[] { 12, 12, 9, 9, 9, 9, 9, 6 }, TargetWin = 0.50f, Pitch = 12, Boosters = Tools(1, 1, 1, 1) },
            new Plan { Name = "Steam Engine", Model = DemoModels.Locomotive, Difficulty = 5, Coins = 50, Hard = true, PerColor = new[] { 12, 12, 12, 9, 9, 9, 9, 9, 9, 9 }, TargetWin = 0.40f, Yaw = -32, Pitch = 16, Boosters = Tools(1, 1, 1, 1) }
        };

        [MenuItem("Unscrew/Setup/Reset 10 Demo Levels (loses your changes)...")]
        static void GenerateMenu()
        {
            if (EditorUtility.DisplayDialog("Reset demo levels", "L001 to L010 are generated again. Every change you made to these levels is lost.", "Reset", "Cancel")) GenerateAll();
        }

        public static void GenerateAll()
        {
            for (int i = 0; i < Plans.Length; i++)
            {
                LevelData data = Generate(Plans[i], i);
                LevelValidator.Report report = LevelValidator.Check(data);
                LevelExporter.StoreSolution(data, report);
                LevelFiles.Save(data);
                Debug.Log($"GENERATED {data.id} {data.name}: {data.parts.Length} parts, {data.screws.Length} screws\n{report}");
            }
            AssetDatabase.Refresh();
        }

        static LevelData Generate(Plan plan, int index)
        {
            Sketch sketch = plan.Model();
            string id = $"L{index + 1:000}";
            var data = new LevelData
            {
                id = id, name = plan.Name, difficulty = plan.Difficulty, hard = plan.Hard,
                boosters = plan.Boosters, parts = sketch.Parts.ToArray(), screws = sketch.Screws.ToArray(),
                colors = GameConfig.Current.screwColors.Take(plan.PerColor.Length).Select(c => c.name).ToArray(),
                reward = new RewardData { coins = plan.Coins },
                meta = new MetaData { author = "demo generator", notes = "Grey-box model" }
            };
            data.model.icon = "Icons/" + id;
            if (sketch.Anchor.Count > 0) data.model.anchorPrefab = SaveAnchor(id, sketch);
            if (plan.PerColor.Sum() != data.screws.Length)
                throw new InvalidOperationException($"{id}: {data.screws.Length} screws but the color plan has {plan.PerColor.Sum()}.");

            data.camera = new CameraData { yaw = plan.Yaw, pitch = plan.Pitch, distance = FitDistance(data, plan) };
            DealColors(data, plan, index);
            for (int s = 0; s < data.screws.Length; s++)
                data.screws[s].head = Array.IndexOf(data.colors, data.screws[s].color) % 2 == 1 ? "x" : "cross";
            return data;
        }

        static string SaveAnchor(string id, Sketch sketch)
        {
            var root = new GameObject(id + "_Anchor");
            foreach (var a in sketch.Anchor)
            {
                var go = new GameObject("Anchor part", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = a.pos;
                var shape = go.AddComponent<ProcShape>();
                shape.size = a.size;
                shape.color = a.color;
            }
            PrefabUtility.SaveAsPrefabAsset(root, $"Assets/Game/Resources/Anchors/{root.name}.prefab");
            UnityEngine.Object.DestroyImmediate(root);
            return $"Anchors/{id}_Anchor";
        }

        /// <summary>Camera distance at which the turned model fills the play field of a 1080 x 2340 phone.</summary>
        static float FitDistance(LevelData data, Plan plan)
        {
            ModelInstance model = ModelBuilder.Build(data, null);
            Bounds b = model.LocalBounds();
            UnityEngine.Object.DestroyImmediate(model.Root.gameObject);
            float yaw = plan.Yaw * Mathf.Deg2Rad, pitch = plan.Pitch * Mathf.Deg2Rad;
            float width = b.size.x * Mathf.Abs(Mathf.Cos(yaw)) + b.size.z * Mathf.Abs(Mathf.Sin(yaw));
            float depth = b.size.x * Mathf.Abs(Mathf.Sin(yaw)) + b.size.z * Mathf.Abs(Mathf.Cos(yaw));
            float height = b.size.y * Mathf.Cos(pitch) + depth * Mathf.Sin(pitch);
            float perUnit = 2 * Mathf.Tan(ProjectSetup.FieldOfView * 0.5f * Mathf.Deg2Rad);
            float forWidth = width / (perUnit * LevelView.ReferenceAspect * 0.86f);
            float forHeight = height / (perUnit * LevelView.ReferenceAreaHeight * 0.92f);
            return (float)Math.Round(Mathf.Max(forWidth, forHeight) + depth * 0.5f, 1);
        }

        static void DealColors(LevelData data, Plan plan, int index)
        {
            var rng = new System.Random(1000 + index);
            var deal = new List<string>();
            for (int c = 0; c < plan.PerColor.Length; c++) deal.AddRange(Enumerable.Repeat(data.colors[c], plan.PerColor[c]));
            void Shuffle() { for (int i = deal.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (deal[i], deal[j]) = (deal[j], deal[i]); } Apply(); }
            void Apply() { for (int i = 0; i < deal.Count; i++) data.screws[i].color = deal[i]; }

            Shuffle();
            int[][] blockers = LevelValidator.Measure(data, null).ScrewBlockers;
            LevelDef Def() => new LevelDef(data, blockers);

            if (plan.CannotLose)
            {
                for (int tries = 0; tries < 500; tries++, Shuffle())
                    if (new LevelSolver(Def()).CanGetStuck() == false) return;
                throw new InvalidOperationException($"{data.id}: no deal without dead ends found.");
            }

            float Miss() => Mathf.Abs(CasualBot.WinRate(Def(), 80, 7, 0.75) - plan.TargetWin);
            float best = Miss();
            for (int step = 0; step < 1500 && best > 0.03f; step++)
            {
                var before = new List<string>(deal);
                for (int k = rng.Next(1, 4); k > 0; k--) { int a = rng.Next(deal.Count), b = rng.Next(deal.Count); (deal[a], deal[b]) = (deal[b], deal[a]); }
                Apply();
                float now = Miss();
                // A harder deal only counts when it still has a solution.
                if (now <= best && new LevelSolver(Def()).Search(LevelSolver.Begin(Def()), 30000).Status == SolveStatus.Solved) best = now;
                else { deal = before; Apply(); }
            }
            Debug.Log($"{data.id}: casual bot {CasualBot.WinRate(Def(), 400, 99, 0.75):P0}, target {plan.TargetWin:P0}");
        }
    }
}
