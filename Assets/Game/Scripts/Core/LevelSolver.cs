using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Unscrew.Core
{
    public enum SolveStatus { Solved, Unsolvable, Unknown }

    public sealed class SolveResult
    {
        public SolveStatus Status;
        public int[] Moves = Array.Empty<int>();
        public long Nodes;
    }

    /// <summary>
    /// Finds a win without boosters. Small levels: complete depth-first search.
    /// Levels from 40 screws: bounded depth-first search, then beam search; may answer Unknown.
    /// </summary>
    public sealed class LevelSolver
    {
        public const int FullSearchLimit = 40;

        readonly LevelDef def;
        readonly LevelState[] pool;
        readonly HashSet<ulong> seen = new HashSet<ulong>();
        readonly List<int> path = new List<int>();
        long nodes, nodeLimit;
        bool cut;

        public LevelSolver(LevelDef def)
        {
            this.def = def;
            pool = new LevelState[def.ScrewCount + 1];
            for (int i = 0; i < pool.Length; i++) pool[i] = new LevelState(def);
        }

        public static LevelState Begin(LevelDef def)
        {
            var s = new LevelState(def);
            s.Start();
            return s;
        }

        public SolveResult Solve(double seconds = 20)
        {
            LevelState start = Begin(def);
            if (def.ScrewCount < FullSearchLimit) return Search(start, 20_000_000);
            SolveResult quick = Search(start, 200_000);
            return quick.Status != SolveStatus.Unknown ? quick : Beam(start, seconds);
        }

        /// <summary>Depth-first search. Unsolvable is only answered when everything was visited.</summary>
        public SolveResult Search(LevelState from, long maxNodes)
        {
            seen.Clear(); path.Clear();
            nodes = 0; nodeLimit = maxNodes; cut = false;
            pool[0].CopyFrom(from);
            bool ok = Dfs(0);
            return new SolveResult
            {
                Status = ok ? SolveStatus.Solved : cut ? SolveStatus.Unknown : SolveStatus.Unsolvable,
                Moves = ok ? path.ToArray() : Array.Empty<int>(),
                Nodes = nodes
            };
        }

        bool Dfs(int depth)
        {
            LevelState state = pool[depth];
            if (state.Status == GameStatus.Won) return true;
            if (state.Status != GameStatus.Playing) return false;
            if (++nodes > nodeLimit) { cut = true; return false; }
            if (!seen.Add(state.SearchHash())) return false;

            foreach (int s in OrderedMoves(state))
            {
                pool[depth + 1].CopyFrom(state);
                pool[depth + 1].TryRemove(s);
                path.Add(s);
                if (Dfs(depth + 1)) return true;
                path.RemoveAt(path.Count - 1);
                if (cut) return false;
            }
            return false;
        }

        /// <summary>Legal moves, one per group of interchangeable screws, most promising first.</summary>
        public List<int> OrderedMoves(LevelState state)
        {
            var moves = new List<int>();
            var score = new List<int>();
            var classes = new HashSet<int>();
            for (int s = 0; s < def.ScrewCount; s++)
            {
                if (!state.IsLegalMove(s) || !classes.Add(def.ScrewClass[s])) continue;
                int slot = state.FindOpenSlot(def.ScrewColor[s]);
                int v = slot >= 0 ? 1000 + 100 * state.SlotCount(slot) : 100 * state.StoredCount(def.ScrewColor[s]);
                foreach (int p in def.ScrewParts[s])
                {
                    if (def.CoveredScrews[p].Length == 0) continue;
                    int left = 0;
                    foreach (int t in def.PartScrews[p]) if (state.PlaceOf(t) == ScrewPlace.Model) left++;
                    v += 60 / Math.Max(1, left);
                }
                int at = moves.Count;
                while (at > 0 && score[at - 1] < v) at--;
                moves.Insert(at, s);
                score.Insert(at, v);
            }
            return moves;
        }

        sealed class Node { public Node Parent; public int Move; public LevelState State; public int Score; }

        SolveResult Beam(LevelState from, double seconds)
        {
            Stopwatch clock = Stopwatch.StartNew();
            long count = 0;
            for (int width = 200; width <= 12800; width *= 4)
            {
                var layer = new List<Node> { new Node { State = from.Clone(), Move = -1 } };
                while (layer.Count > 0)
                {
                    var next = new List<Node>();
                    var known = new HashSet<ulong>();
                    foreach (Node n in layer)
                    {
                        if (clock.Elapsed.TotalSeconds > seconds) return new SolveResult { Status = SolveStatus.Unknown, Nodes = count };
                        foreach (int s in OrderedMoves(n.State))
                        {
                            LevelState st = n.State.Clone();
                            st.TryRemove(s);
                            count++;
                            var node = new Node { Parent = n, Move = s, State = st };
                            if (st.Status == GameStatus.Won) return new SolveResult { Status = SolveStatus.Solved, Moves = PathOf(node), Nodes = count };
                            if (st.Status != GameStatus.Playing || !known.Add(st.SearchHash())) continue;
                            node.Score = Evaluate(st);
                            next.Add(node);
                        }
                        n.State = null;
                    }
                    next.Sort((a, b) => b.Score.CompareTo(a.Score));
                    if (next.Count > width) next.RemoveRange(width, next.Count - width);
                    layer = next;
                }
            }
            return new SolveResult { Status = SolveStatus.Unknown, Nodes = count };
        }

        int Evaluate(LevelState st)
        {
            int free = 0, matching = 0;
            for (int s = 0; s < def.ScrewCount; s++)
            {
                if (!st.IsFree(s)) continue;
                free++;
                if (st.FindOpenSlot(def.ScrewColor[s]) >= 0) matching++;
            }
            return -60 * st.BufferUsed + 12 * Math.Min(matching, 6) + 2 * free;
        }

        static int[] PathOf(Node n)
        {
            var list = new List<int>();
            for (; n.Parent != null; n = n.Parent) list.Add(n.Move);
            list.Reverse();
            return list.ToArray();
        }

        // ------------------------------------------------------------ reports

        public struct StepReport
        {
            /// <summary>Taps that still win, taps that lose for sure, taps the search gave up on.</summary>
            public int Safe, Dead, Unknown;
            /// <summary>Only one right tap among several: the designer should look at this step.</summary>
            public bool IsChokePoint => Safe == 1 && Dead > 0 && Unknown == 0;
        }

        /// <summary>For each step of a solution: how many of the possible taps still lead to a win.</summary>
        public List<StepReport> SafeMoves(int[] solution, long nodesPerMove = 4000)
        {
            var report = new List<StepReport>();
            LevelState state = Begin(def);
            foreach (int move in solution)
            {
                var step = new StepReport();
                foreach (int s in OrderedMoves(state))
                {
                    if (def.ScrewClass[s] == def.ScrewClass[move]) { step.Safe++; continue; }
                    LevelState next = state.Clone();
                    next.TryRemove(s);
                    switch (Search(next, nodesPerMove).Status)
                    {
                        case SolveStatus.Solved: step.Safe++; break;
                        case SolveStatus.Unsolvable: step.Dead++; break;
                        default: step.Unknown++; break;
                    }
                }
                report.Add(step);
                state.TryRemove(move);
            }
            return report;
        }

        /// <summary>Visits every reachable state. Null when there are too many to be sure.</summary>
        public bool? CanGetStuck(int maxStates = 2_000_000)
        {
            var visited = new HashSet<ulong>();
            var stack = new Stack<LevelState>();
            stack.Push(Begin(def));
            while (stack.Count > 0)
            {
                LevelState st = stack.Pop();
                if (st.Status == GameStatus.Stuck) return true;
                if (st.Status != GameStatus.Playing || !visited.Add(st.SearchHash())) continue;
                if (visited.Count > maxStates) return null;
                foreach (int s in OrderedMoves(st))
                {
                    LevelState next = st.Clone();
                    next.TryRemove(s);
                    stack.Push(next);
                }
            }
            return false;
        }
    }

    /// <summary>Plays like a person who takes matching screws and otherwise guesses. Used to compare difficulty.</summary>
    public static class CasualBot
    {
        /// <param name="attention">Chance to notice a free screw that fits an open box.</param>
        public static float WinRate(LevelDef def, int games, int seed, double attention = 0.9)
        {
            var rng = new Random(seed);
            LevelState start = LevelSolver.Begin(def), st = new LevelState(def);
            List<int> matching = new List<int>(), other = new List<int>();
            int wins = 0;
            for (int g = 0; g < games; g++)
            {
                st.CopyFrom(start);
                while (st.Status == GameStatus.Playing)
                {
                    matching.Clear(); other.Clear();
                    for (int s = 0; s < def.ScrewCount; s++)
                    {
                        if (!st.IsFree(s)) continue;
                        (st.FindOpenSlot(def.ScrewColor[s]) >= 0 ? matching : other).Add(s);
                    }
                    bool match = matching.Count > 0 && (other.Count == 0 || st.BufferFull || rng.NextDouble() < attention);
                    List<int> from = match ? matching : other;
                    st.TryRemove(from[rng.Next(from.Count)]);
                }
                if (st.Status == GameStatus.Won) wins++;
            }
            return wins / (float)games;
        }
    }
}
