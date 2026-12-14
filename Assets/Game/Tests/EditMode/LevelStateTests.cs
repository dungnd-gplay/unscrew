using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Unscrew.Core;

namespace Unscrew.Tests
{
    /// <summary>Rules only: small hand-made levels, blockers given directly, no physics.</summary>
    public class LevelStateTests
    {
        /// <summary>
        /// "part:color" per screw. Every screw also goes through part "base".
        /// blocked maps a screw index to the parts that cover it.
        /// </summary>
        static LevelState Make(string screws, Dictionary<int, string> blocked = null, Action<LevelData> tweak = null)
        {
            string[] list = screws.Split(' ');
            var parts = new List<string> { "base" };
            foreach (string s in list) { string p = s.Split(':')[0]; if (!parts.Contains(p)) parts.Add(p); }
            var data = new LevelData
            {
                id = "T", name = "Test",
                colors = list.Select(s => s.Split(':')[1]).Distinct().ToArray(),
                parts = parts.Select(p => new PartData { id = p, mesh = "proc/box", pos = new float[3], rot = new float[3] }).ToArray(),
                screws = list.Select((s, i) => new ScrewData
                {
                    id = "s" + (i + 1), color = s.Split(':')[1], pos = new float[] { i, 0, 0 }, dir = new float[] { 0, 1, 0 },
                    parts = s.StartsWith("base:") ? new[] { "base" } : new[] { s.Split(':')[0], "base" }
                }).ToArray()
            };
            tweak?.Invoke(data);
            int[][] blockers = list.Select((s, i) => blocked != null && blocked.TryGetValue(i, out string b)
                ? b.Split(',').Select(p => parts.IndexOf(p)).ToArray() : new int[0]).ToArray();
            var state = new LevelState(new LevelDef(data, blockers));
            state.Start();
            return state;
        }

        static List<GameEventType> Types(List<GameEvent> e) => e.Select(x => x.Type).ToList();

        [Test]
        public void MatchingScrewGoesToBox_OthersGoToBuffer()
        {
            LevelState st = Make("a:red a:red a:red a:blue a:blue a:blue a:green a:green a:green");
            Assert.That(new[] { st.SlotColor(0), st.SlotColor(1) }, Is.EqualTo(new[] { 0, 1 }), "Equal counts: colors order decides.");
            CollectionAssert.Contains(Types(st.TryRemove("s1")), GameEventType.ScrewToBox);
            CollectionAssert.Contains(Types(st.TryRemove("s7")), GameEventType.ScrewToBuffer);
            Assert.AreEqual(1, st.SlotCount(0));
            Assert.AreEqual(1, st.BufferUsed);
            Assert.AreEqual(2, st.RemovedCount);
        }

        [Test]
        public void BlockedScrewStays_UntilCoverFalls()
        {
            LevelState st = Make("a:red b:red b:red", new Dictionary<int, string> { [0] = "b" });
            List<GameEvent> e = st.TryRemove("s1");
            Assert.AreEqual(GameEventType.ScrewBlocked, e.Single().Type);
            Assert.AreEqual(st.Def.PartIndex("b"), e[0].Part);
            Assert.AreEqual(0, st.RemovedCount);

            st.TryRemove("s2");
            Assert.IsFalse(st.IsFree(0));
            CollectionAssert.Contains(Types(st.TryRemove("s3")), GameEventType.PlateFell);
            Assert.IsTrue(st.IsFree(0));
            e = st.TryRemove("s1");
            CollectionAssert.IsSubsetOf(new[] { GameEventType.BoxFilled, GameEventType.LevelWon }, Types(e));
            Assert.IsTrue(st.IsFallen(st.Def.PartIndex("base")), "The last part falls when nothing holds it.");
            Assert.AreEqual(GameStatus.Won, st.Status);
        }

        [Test]
        public void FullBox_IsReplaced_AndBufferFollows()
        {
            LevelState st = Make("a:red a:red a:red a:blue a:blue a:blue a:green a:green a:green");
            st.TryRemove("s7");
            st.TryRemove("s8");
            st.TryRemove("s1");
            st.TryRemove("s2");
            List<GameEvent> e = st.TryRemove("s3");
            Assert.That(Types(e).Where(t => t != GameEventType.PlateFell), Is.EqualTo(new[]
            {
                GameEventType.ScrewRemoved, GameEventType.ScrewToBox, GameEventType.BoxFilled, GameEventType.BoxOpened,
                GameEventType.BufferMovedToBox, GameEventType.BufferMovedToBox
            }));
            Assert.AreEqual(0, st.BufferUsed);
            Assert.AreEqual(2, st.SlotCount(0));
        }

        [Test]
        public void NewBox_TakesColorWithMostFreeScrews_ThenMostStored()
        {
            // After red is done: green has 1 free, yellow 3 free.
            LevelState st = Make("a:red a:red a:red a:blue a:blue a:blue a:green a:green a:green a:yellow a:yellow a:yellow",
                new Dictionary<int, string> { [6] = "base", [7] = "base" });
            foreach (string s in new[] { "s1", "s2", "s3" }) st.TryRemove(s);
            Assert.AreEqual("yellow", st.Def.Data.colors[st.SlotColor(0)]);

            // Same number free (2 and 2), but yellow has one in the buffer.
            st = Make("a:red a:red a:red a:blue a:blue a:blue a:green a:green a:green a:yellow a:yellow a:yellow",
                new Dictionary<int, string> { [6] = "base" });
            foreach (string s in new[] { "s10", "s1", "s2", "s3" }) st.TryRemove(s);
            Assert.AreEqual("yellow", st.Def.Data.colors[st.SlotColor(0)]);
        }

        [Test]
        public void StuckWhenBufferIsFull_RescueOrGiveUp()
        {
            // Two open boxes (red, blue) whose screws are covered; green and yellow fill the buffer.
            const string screws = "a:red a:red a:red a:blue a:blue a:blue b:green b:green b:green b:yellow b:yellow b:yellow";
            var blocked = new Dictionary<int, string>();
            LevelState Fresh()
            {
                for (int i = 0; i < 6; i++) blocked[i] = "b";
                return Make(screws, blocked, d => { d.boxQueueMode = "fixed"; d.boxQueue = new[] { "red", "blue", "green", "yellow" }; });
            }
            LevelState st = Fresh();
            foreach (string s in new[] { "s7", "s8", "s9", "s10" }) st.TryRemove(s);
            Assert.AreEqual(GameStatus.Playing, st.Status);
            CollectionAssert.Contains(Types(st.TryRemove("s11")), GameEventType.LevelStuck);
            Assert.IsEmpty(st.TryRemove("s12"), "No taps while the rescue screen is open.");

            LevelState drill = st.Clone();
            var e = new List<GameEvent>();
            Assert.IsTrue(drill.ExpandBuffer(e));
            CollectionAssert.Contains(Types(e), GameEventType.LevelResumed);
            drill.TryRemove("s12");
            Assert.AreEqual(GameStatus.Playing, drill.Status, "The cover fell, red and blue are free now.");

            LevelState broom = st.Clone();
            Assert.IsTrue(broom.SweepBuffer());
            Assert.AreEqual(0, broom.BufferUsed);
            Assert.AreEqual(5, broom.SideTrayCount);
            Assert.AreEqual(GameStatus.Playing, broom.Status);

            LevelState slot = st.Clone();
            Assert.IsTrue(slot.UnlockSlot(2));
            Assert.AreEqual(GameStatus.Playing, slot.Status);
            Assert.AreEqual(1, slot.BufferUsed + slot.SlotCount(2) - 1, "Green left the buffer and yellow took the slot.");

            st.GiveUp();
            Assert.AreEqual(GameStatus.Lost, st.Status);
            Assert.IsFalse(st.ExpandBuffer());
        }

        [Test]
        public void Drill_StopsAtMaximum()
        {
            LevelState st = Make("a:red a:red a:red");
            Assert.IsTrue(st.ExpandBuffer());
            Assert.IsTrue(st.ExpandBuffer());
            Assert.AreEqual(7, st.BufferCapacity);
            Assert.IsFalse(st.ExpandBuffer());
        }

        [Test]
        public void Hammer_TakesOnlyFreeScrews_AndDoesNotUseBuffer()
        {
            LevelState st = Make("a:green a:green a:green b:red b:red b:red b:blue b:blue b:blue c:yellow c:yellow c:yellow",
                new Dictionary<int, string> { [9] = "b" });
            Assert.IsTrue(st.HammerScrews(new[] { 0, 1, 9 }));
            Assert.AreEqual(ScrewPlace.Model, st.PlaceOf(9), "Covered screw stays.");
            Assert.AreEqual(0, st.BufferUsed);
            // Green had an open box, so its basket screws moved on at once.
            Assert.AreEqual(st.FindOpenSlot(0) >= 0 ? 0 : 2, st.BasketCount);
            Assert.IsFalse(st.HammerScrews(new[] { 9 }), "Nothing free: no use is spent.");
        }

        [Test]
        public void Magnet_FillsOpenBoxes_WithCoveredScrews()
        {
            LevelState st = Make("a:red a:red a:red a:blue a:blue a:blue b:green b:green b:green",
                new Dictionary<int, string> { [0] = "b", [1] = "b", [2] = "b", [3] = "b" });
            int first = st.SlotColor(0), second = st.SlotColor(1);
            var e = new List<GameEvent>();
            Assert.IsTrue(st.MagnetFill(e));
            Assert.AreEqual(2, e.Count(x => x.Type == GameEventType.BoxFilled));
            Assert.AreEqual(0, st.Remaining(first));
            Assert.AreEqual(0, st.Remaining(second));
            Assert.AreEqual(3, st.OnModel);
        }

        [Test]
        public void LockedScrew_NeedsItsKey()
        {
            LevelState st = Make("a:red a:red a:red", null, d => { d.screws[0].type = "lock"; d.screws[0].lockedBy = "s2"; });
            Assert.AreEqual(GameEventType.ScrewBlocked, st.TryRemove("s1").Single().Type);
            st.TryRemove("s2");
            Assert.IsTrue(st.IsFree(0));
        }

        [Test]
        public void SameTaps_GiveSameEvents()
        {
            string Run()
            {
                LevelState st = Make("a:red b:blue a:green b:red a:blue b:green a:red b:blue a:green");
                return string.Join("\n", new[] { 3, 1, 4, 8, 6, 2, 5, 7, 9 }.SelectMany(i => st.TryRemove("s" + i)).Select(e => e.ToString()));
            }
            Assert.AreEqual(Run(), Run());
        }

        [Test]
        public void Clone_IsIndependent()
        {
            LevelState a = Make("a:red a:red a:red"), b = a.Clone();
            b.TryRemove("s1");
            Assert.AreEqual(0, a.RemovedCount);
            Assert.AreEqual(1, b.RemovedCount);
        }

        [Test]
        public void BoosterService_SpendsFreeThenOwned_AndOnlyWhenUseful()
        {
            LevelState st = Make("a:red a:red a:red a:blue a:blue a:blue a:green a:green a:green");
            var owned = new int[4];
            owned[(int)BoosterType.Broom] = 1;
            var service = new BoosterService(st, new BoostersData { broom = 1 }, owned);
            Assert.IsFalse(service.IsInLevel(BoosterType.Drill));
            Assert.IsFalse(service.UseBroom(null), "Empty buffer.");
            Assert.AreEqual(2, service.Charges(BoosterType.Broom));
            st.TryRemove("s7");
            Assert.IsTrue(service.UseBroom(null));
            st.TryRemove("s8");
            Assert.IsTrue(service.UseBroom(null));
            Assert.AreEqual(0, owned[(int)BoosterType.Broom]);
            st.TryRemove("s9");
            Assert.IsFalse(service.UseBroom(null), "No uses left.");
        }

        [Test]
        public void Solver_FindsWin_AndProvesDeadLevel()
        {
            LevelState ok = Make("a:red a:red a:red a:blue a:blue a:blue a:green a:green a:green");
            SolveResult r = new LevelSolver(ok.Def).Solve();
            Assert.AreEqual(SolveStatus.Solved, r.Status);
            foreach (int s in r.Moves) Assert.IsTrue(ok.TryRemove(s));
            Assert.AreEqual(GameStatus.Won, ok.Status);

            // One open box that wants red, a buffer of 1, and red under three green screws.
            LevelState bad = Make("a:red a:red a:red b:green b:green b:green",
                new Dictionary<int, string> { [0] = "b", [1] = "b", [2] = "b" }, d =>
                {
                    d.rules.openBoxSlots = 1; d.rules.bufferSlots = 1;
                    d.boxQueueMode = "fixed"; d.boxQueue = new[] { "red", "green" };
                });
            Assert.AreEqual(SolveStatus.Unsolvable, new LevelSolver(bad.Def).Solve().Status);
            Assert.IsTrue(new LevelSolver(bad.Def).CanGetStuck());
        }

        [Test]
        public void Rules_ReportBadData()
        {
            LevelData d = Make("a:red a:red a:red").Def.Data;
            Assert.IsEmpty(LevelRules.CheckData(d));
            d.screws[0].color = "blue";
            d.screws[1].id = "s1";
            d.screws[2].parts = new[] { "a", "ghost" };
            d.screws[2].dir = new[] { 0, 0.5f, 0 };
            string text = string.Join("\n", LevelRules.CheckData(d));
            StringAssert.Contains("not in colors", text);
            StringAssert.Contains("used twice", text);
            StringAssert.Contains("ghost", text);
            StringAssert.Contains("needs 1", text);
            StringAssert.Contains("not a multiple", text);
        }
    }
}
