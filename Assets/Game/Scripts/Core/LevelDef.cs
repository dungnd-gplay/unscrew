using System;
using System.Collections.Generic;

namespace Unscrew.Core
{
    /// <summary>
    /// Immutable, index-based form of a level, shared by every LevelState copy.
    /// The model never moves while screws are in it, so which parts cover which screw is measured once
    /// (by BlockingService) and passed in. After that the rules need no physics.
    /// </summary>
    public sealed class LevelDef
    {
        /// <summary>Blocker index that means "the fixed anchor": it never falls, so the screw can never be freed.</summary>
        public const int AnchorBlocker = -1;

        public readonly LevelData Data;
        public readonly int ScrewCount, PartCount, ColorCount;
        public readonly int[] ScrewColor, LockedBy, ColorTotal;
        public readonly int[][] ScrewParts, ScrewBlockers, CoveredScrews, PartScrews;
        public readonly bool[] NeverFree;
        /// <summary>Null in auto mode.</summary>
        public readonly int[] FixedQueue;
        public readonly int BoxCapacity, BoxSlots, OpenBoxSlots, BufferSlots, BufferMax;

        /// <summary>Screws with the same class are interchangeable (same color, parts, blockers and lock).</summary>
        public readonly int[] ScrewClass;

        readonly Dictionary<string, int> screwIndex = new Dictionary<string, int>();
        readonly Dictionary<string, int> partIndex = new Dictionary<string, int>();

        public LevelDef(LevelData data, int[][] blockers)
        {
            Data = data ?? throw new ArgumentNullException(nameof(data));
            ScrewCount = data.screws.Length;
            PartCount = data.parts.Length;
            ColorCount = data.colors.Length;
            if (blockers == null || blockers.Length != ScrewCount)
                throw new ArgumentException("blockers needs one entry per screw.");

            RulesData r = data.rules;
            BoxCapacity = r.boxCapacity;
            BoxSlots = r.boxSlots;
            OpenBoxSlots = r.openBoxSlots;
            BufferSlots = r.bufferSlots;
            BufferMax = Math.Max(r.bufferMax, r.bufferSlots);

            for (int i = 0; i < PartCount; i++) partIndex.Add(data.parts[i].id, i);
            for (int i = 0; i < ScrewCount; i++) screwIndex.Add(data.screws[i].id, i);

            ScrewColor = new int[ScrewCount];
            LockedBy = new int[ScrewCount];
            ScrewParts = new int[ScrewCount][];
            ScrewBlockers = new int[ScrewCount][];
            NeverFree = new bool[ScrewCount];
            ColorTotal = new int[ColorCount];
            List<int>[] partScrews = NewLists(PartCount), covered = NewLists(PartCount);

            for (int s = 0; s < ScrewCount; s++)
            {
                ScrewData screw = data.screws[s];
                int color = Array.IndexOf(data.colors, screw.color);
                if (color < 0) throw new FormatException($"Screw '{screw.id}' uses color '{screw.color}' that is not in colors.");
                ScrewColor[s] = color;
                ColorTotal[color]++;
                LockedBy[s] = screw.type == "lock" && !string.IsNullOrEmpty(screw.lockedBy) ? ScrewIndex(screw.lockedBy) : -1;

                ScrewParts[s] = Array.ConvertAll(screw.parts, PartIndex);
                foreach (int p in ScrewParts[s]) partScrews[p].Add(s);

                var list = new List<int>();
                foreach (int b in blockers[s])
                {
                    if (b == AnchorBlocker) { NeverFree[s] = true; continue; }
                    if (list.Contains(b)) continue;
                    list.Add(b);
                    covered[b].Add(s);
                }
                list.Sort();
                ScrewBlockers[s] = list.ToArray();
            }
            PartScrews = Array.ConvertAll(partScrews, l => l.ToArray());
            CoveredScrews = Array.ConvertAll(covered, l => l.ToArray());

            if (data.boxQueueMode == "fixed" && data.boxQueue != null)
                FixedQueue = Array.ConvertAll(data.boxQueue, c => Array.IndexOf(data.colors, c));

            ScrewClass = new int[ScrewCount];
            var classes = new Dictionary<string, int>();
            var isKey = new bool[ScrewCount];
            foreach (int key in LockedBy) if (key >= 0) isKey[key] = true;
            for (int s = 0; s < ScrewCount; s++)
            {
                var parts = (int[])ScrewParts[s].Clone();
                Array.Sort(parts);
                string signature = ScrewColor[s] + "|" + string.Join(",", parts) + "|" + string.Join(",", ScrewBlockers[s]) +
                                   "|" + LockedBy[s] + "|" + NeverFree[s] + (isKey[s] ? "|key" + s : "");
                if (!classes.TryGetValue(signature, out int cls)) classes.Add(signature, cls = classes.Count);
                ScrewClass[s] = cls;
            }
        }

        public int ScrewIndex(string id) =>
            screwIndex.TryGetValue(id, out int i) ? i : throw new KeyNotFoundException($"Unknown screw '{id}'.");

        public int PartIndex(string id) =>
            partIndex.TryGetValue(id, out int i) ? i : throw new KeyNotFoundException($"Unknown part '{id}'.");

        static List<int>[] NewLists(int n)
        {
            var a = new List<int>[n];
            for (int i = 0; i < n; i++) a[i] = new List<int>();
            return a;
        }
    }
}
