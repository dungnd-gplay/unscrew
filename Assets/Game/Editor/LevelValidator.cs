using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Unscrew.Core;
using Unscrew.Game;

namespace Unscrew.EditorTools
{
    /// <summary>Full level check: data, geometry, then a solution without boosters.</summary>
    public static class LevelValidator
    {
        public sealed class Report
        {
            public List<Issue> Issues = new List<Issue>();
            public LevelDef Def;
            public SolveResult Solution;
            public bool HasErrors => Issues.Any(i => i.Level == IssueLevel.Error);

            public override string ToString()
            {
                var b = new StringBuilder();
                foreach (Issue i in Issues) b.AppendLine(i.ToString());
                return b.ToString();
            }
        }

        /// <summary>Builds the model for a moment, so blockers are measured exactly as in the game.</summary>
        public static LevelDef Measure(LevelData data, List<Issue> issues)
        {
            ModelInstance model = ModelBuilder.Build(data, null);
            try
            {
                var def = new LevelDef(data, BlockingService.Compute(data, model));
                int triangles = model.TriangleCount();
                if (triangles > LevelRules.MaxTriangles) issues?.Add(new Issue(IssueLevel.Error, $"{triangles} triangles, limit is {LevelRules.MaxTriangles}."));
                if (issues != null) CheckBuriedHeads(def, model, issues);
                return def;
            }
            finally { UnityEngine.Object.DestroyImmediate(model.Root.gameObject); }
        }

        /// <summary>A head inside a part that the ray does not count as a cover looks blocked but can be tapped.</summary>
        static void CheckBuriedHeads(LevelDef def, ModelInstance model, List<Issue> issues)
        {
            foreach (PartView p in model.Parts) p.GetComponent<MeshCollider>().convex = p.GetComponent<MeshFilter>().sharedMesh.name.Contains("ring") == false;
            Physics.SyncTransforms();
            PhysicsScene physics = model.Root.gameObject.scene.GetPhysicsScene();
            var hits = new Collider[32];
            for (int s = 0; s < def.ScrewCount; s++)
            {
                int n = physics.OverlapSphere(model.Screws[s].HeadPosition, ProcMesh.HeadRadius * 0.8f * model.Root.lossyScale.x, hits, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    if (!hits[i].TryGetComponent(out PartView part) || !part.transform.IsChildOf(model.Root)) continue;
                    if (Array.IndexOf(def.ScrewParts[s], part.Index) >= 0 || Array.IndexOf(def.ScrewBlockers[s], part.Index) >= 0) continue;
                    issues.Add(new Issue(IssueLevel.Warning, $"Head of '{def.Data.screws[s].id}' touches '{def.Data.parts[part.Index].id}', which does not count as a cover."));
                }
            }
        }

        public static Report Check(LevelData data, bool deep = true, double seconds = 20)
        {
            var report = new Report { Issues = LevelRules.CheckData(data) };
            if (report.HasErrors) return report;
            report.Def = Measure(data, report.Issues);
            report.Issues.AddRange(LevelRules.CheckBlocking(report.Def));
            if (report.HasErrors) return report;

            var solver = new LevelSolver(report.Def);
            report.Solution = solver.Solve(seconds);
            if (report.Solution.Status == SolveStatus.Unsolvable)
                report.Issues.Add(new Issue(IssueLevel.Error, "No solution exists with the starting slots and buffer."));
            else if (report.Solution.Status == SolveStatus.Unknown)
                report.Issues.Add(new Issue(IssueLevel.Warning, "Not proven solvable in time. Play it by hand before shipping."));
            else if (deep)
            {
                List<LevelSolver.StepReport> steps = solver.SafeMoves(report.Solution.Moves);
                var chokes = Enumerable.Range(0, steps.Count).Where(i => steps[i].IsChokePoint).Select(i => i + 1).ToList();
                report.Issues.Add(new Issue(IssueLevel.Info,
                    $"Solved in {report.Solution.Moves.Length} taps. Safe taps per step: {steps.Min(x => x.Safe)} to {steps.Max(x => x.Safe)}. " +
                    $"Steps with a losing tap: {steps.Count(x => x.Dead > 0)}. Unproven taps: {steps.Sum(x => x.Unknown)}. Choke points: {(chokes.Count == 0 ? "none" : string.Join(", ", chokes))}."));
            }
            if (deep)
                report.Issues.Add(new Issue(IssueLevel.Info, $"Casual bot wins {CasualBot.WinRate(report.Def, 400, 1):P0} (attentive), {CasualBot.WinRate(report.Def, 400, 1, 0.5):P0} (careless)."));
            return report;
        }

        [MenuItem("Unscrew/Levels/Check All Levels")]
        public static void ValidateAll()
        {
            int errors = 0;
            foreach (LevelData data in LevelFiles.LoadAll())
            {
                Report r = Check(data);
                string text = $"VALIDATE {data.id} {data.name}: {data.parts.Length} parts, {data.screws.Length} screws, {data.colors.Length} colors\n{r}";
                if (r.HasErrors) { errors++; Debug.LogError(text); } else Debug.Log(text);
            }
            Debug.Log(errors == 0 ? "VALIDATE: all levels are valid." : $"VALIDATE: {errors} level(s) have errors.");
        }
    }
}
