using System;
using System.Collections.Generic;
using System.Linq;

namespace Unscrew.Core
{
    public enum IssueLevel { Error, Warning, Info }

    public readonly struct Issue
    {
        public readonly IssueLevel Level;
        public readonly string Text;
        public Issue(IssueLevel level, string text) { Level = level; Text = text; }
        public override string ToString() => $"[{Level}] {Text}";
    }

    /// <summary>Level checks that need no scene. Which part covers which screw is measured outside and passed in.</summary>
    public static class LevelRules
    {
        public const int MaxScrews = 120, MaxParts = 40, MaxTriangles = 60000;
        static readonly string[] Materials = { "wood", "metal", "plastic", "glass" };
        static readonly string[] Heads = { "cross", "x" };
        static readonly string[] Types = { "normal", "lock", "hidden" };

        public static List<Issue> CheckData(LevelData d)
        {
            var issues = new List<Issue>();
            void Error(string t) => issues.Add(new Issue(IssueLevel.Error, t));
            void Warn(string t) => issues.Add(new Issue(IssueLevel.Warning, t));

            RulesData r = d.rules;
            if (r.boxCapacity < 1) Error("rules.boxCapacity must be at least 1.");
            if (r.openBoxSlots < 1 || r.openBoxSlots > r.boxSlots) Error("rules.openBoxSlots must be between 1 and boxSlots.");
            if (r.bufferSlots > r.bufferMax) Error("rules.bufferSlots is larger than bufferMax.");
            if (d.difficulty < 1 || d.difficulty > 5) Error("difficulty must be 1 to 5.");
            if (d.camera.zoom == null || d.camera.zoom.Length != 2 || d.camera.zoom[0] >= d.camera.zoom[1]) Error("camera.zoom needs [min, max].");
            if (d.colors.Distinct().Count() != d.colors.Length) Error("colors has duplicates.");
            if (d.screws.Length == 0) Error("The level has no screws.");

            var partIds = new HashSet<string>();
            foreach (PartData p in d.parts)
            {
                if (string.IsNullOrEmpty(p.id) || !partIds.Add(p.id)) Error($"Part id '{p.id}' is empty or used twice.");
                if (string.IsNullOrEmpty(p.mesh)) Error($"Part '{p.id}' has no mesh.");
                if (Array.IndexOf(Materials, p.material) < 0) Error($"Part '{p.id}' has unknown material '{p.material}'.");
                if (p.pos?.Length != 3 || p.rot?.Length != 3) Error($"Part '{p.id}' needs pos and rot with 3 numbers.");
            }

            bool anchored = !string.IsNullOrEmpty(d.model.anchorPrefab);
            var screws = new Dictionary<string, ScrewData>();
            var used = new HashSet<string>();
            foreach (ScrewData s in d.screws)
            {
                if (string.IsNullOrEmpty(s.id) || screws.ContainsKey(s.id)) Error($"Screw id '{s.id}' is empty or used twice.");
                else screws.Add(s.id, s);
                string[] parts = s.parts ?? Array.Empty<string>();
                if (parts.Distinct().Count() < (anchored ? 1 : 2)) Error($"Screw '{s.id}' joins {parts.Length} part(s); needs {(anchored ? 1 : 2)}.");
                foreach (string p in parts)
                {
                    if (!partIds.Contains(p)) Error($"Screw '{s.id}' points to unknown part '{p}'.");
                    used.Add(p);
                }
                if (Array.IndexOf(d.colors, s.color) < 0) Error($"Screw '{s.id}' has color '{s.color}' that is not in colors.");
                if (Array.IndexOf(Heads, s.head) < 0) Error($"Screw '{s.id}' has unknown head '{s.head}'.");
                if (Array.IndexOf(Types, s.type) < 0) Error($"Screw '{s.id}' has unknown type '{s.type}'.");
                else if (s.type == "hidden") Warn($"Screw '{s.id}' is 'hidden', which the demo draws as a normal screw.");
                if (s.pos?.Length != 3 || s.dir?.Length != 3) { Error($"Screw '{s.id}' needs pos and dir with 3 numbers."); continue; }
                double len = Math.Sqrt(s.dir.Sum(v => (double)v * v));
                if (Math.Abs(len - 1) > 0.01) Error($"Screw '{s.id}': dir has length {len:0.###}, needs 1.");
            }
            foreach (string p in partIds) if (!used.Contains(p)) Error($"Part '{p}' has no screw.");

            if (d.boxQueueMode != "auto" && d.boxQueueMode != "fixed") Error($"Unknown boxQueueMode '{d.boxQueueMode}'.");
            foreach (string c in d.colors)
            {
                int n = d.screws.Count(s => s.color == c);
                if (n == 0) Warn($"Color '{c}' is not used.");
                if (r.boxCapacity < 1) continue;
                if (n % r.boxCapacity != 0) Error($"Color '{c}' has {n} screws, not a multiple of {r.boxCapacity}.");
                if (d.boxQueueMode == "fixed")
                {
                    int boxes = d.boxQueue?.Count(q => q == c) ?? 0;
                    if (boxes != n / r.boxCapacity) Error($"boxQueue has {boxes} '{c}' boxes, needs {n / r.boxCapacity}.");
                }
            }

            foreach (ScrewData s in d.screws)
            {
                if (s.type != "lock") continue;
                if (string.IsNullOrEmpty(s.lockedBy) || !screws.ContainsKey(s.lockedBy)) { Error($"Lock screw '{s.id}' points to unknown screw '{s.lockedBy}'."); continue; }
                string at = s.id;
                for (int hops = 0; at != null && screws.TryGetValue(at, out ScrewData k) && k.type == "lock"; hops++)
                {
                    at = k.lockedBy;
                    if (at == s.id || hops > d.screws.Length) { Error($"Lock screw '{s.id}' is part of a lockedBy loop."); break; }
                }
            }

            if (d.screws.Length > MaxScrews) Error($"{d.screws.Length} screws, limit is {MaxScrews}.");
            if (d.parts.Length > MaxParts) Error($"{d.parts.Length} parts, limit is {MaxParts}.");
            return issues;
        }

        /// <summary>Checks that need to know which parts cover which screws.</summary>
        public static List<Issue> CheckBlocking(LevelDef def)
        {
            var issues = new List<Issue>();
            for (int s = 0; s < def.ScrewCount; s++)
            {
                string id = def.Data.screws[s].id;
                if (def.NeverFree[s]) issues.Add(new Issue(IssueLevel.Error, $"Screw '{id}' points into the fixed anchor and can never come out."));
                foreach (int p in def.ScrewBlockers[s])
                    if (Array.IndexOf(def.ScrewParts[s], p) >= 0)
                        issues.Add(new Issue(IssueLevel.Error, $"Screw '{id}' is covered by its own part '{def.Data.parts[p].id}'."));
            }

            // Take every free screw off, ignoring colors: whatever stays is locked in a blocking loop.
            var gone = new bool[def.ScrewCount];
            int[] left = def.PartScrews.Select(a => a.Length).ToArray();
            bool progress;
            do
            {
                progress = false;
                for (int s = 0; s < def.ScrewCount; s++)
                {
                    if (gone[s] || def.NeverFree[s] || def.ScrewBlockers[s].Any(p => left[p] > 0)) continue;
                    if (def.LockedBy[s] >= 0 && !gone[def.LockedBy[s]]) continue;
                    gone[s] = true;
                    progress = true;
                    foreach (int p in def.ScrewParts[s]) left[p]--;
                }
            } while (progress);
            string stuck = string.Join(", ", Enumerable.Range(0, def.ScrewCount).Where(s => !gone[s]).Select(s => def.Data.screws[s].id));
            if (stuck.Length > 0) issues.Add(new Issue(IssueLevel.Error, "These screws block each other forever: " + stuck));
            return issues;
        }
    }
}
