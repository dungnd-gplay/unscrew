using System;
using System.Collections.Generic;

namespace Unscrew.Core
{
    public enum ScrewPlace : byte { Model, Buffer, SideTray, Basket, Boxed }
    public enum GameStatus : byte { Playing, Stuck, Won, Lost }

    /// <summary>
    /// All rules of one running level. No Unity and no randomness: the same taps always give the same result.
    /// Every call that changes something appends what happened to an event list (null is allowed; the solver uses that).
    /// </summary>
    public sealed class LevelState
    {
        public readonly LevelDef Def;

        readonly ScrewPlace[] place;
        readonly int[] blockersLeft, partScrewsLeft, remaining;
        readonly bool[] partFallen, slotOpen;
        readonly int[] slotColor, slotCount, slotBox;
        readonly int[] buffer; // screw index or -1
        readonly List<int> sideTray = new List<int>(), basket = new List<int>();

        public GameStatus Status { get; private set; }
        public int BufferCapacity { get; private set; }
        public int BufferUsed { get; private set; }
        public int OnModel { get; private set; }
        /// <summary>Also the id of the next box.</summary>
        public int BoxesOpened { get; private set; }

        public LevelState(LevelDef def)
        {
            Def = def;
            place = new ScrewPlace[def.ScrewCount];
            blockersLeft = Array.ConvertAll(def.ScrewBlockers, b => b.Length);
            partScrewsLeft = Array.ConvertAll(def.PartScrews, p => p.Length);
            partFallen = new bool[def.PartCount];
            remaining = (int[])def.ColorTotal.Clone();
            slotOpen = new bool[def.BoxSlots];
            slotColor = new int[def.BoxSlots];
            slotCount = new int[def.BoxSlots];
            slotBox = new int[def.BoxSlots];
            for (int i = 0; i < def.BoxSlots; i++) { slotOpen[i] = i < def.OpenBoxSlots; slotColor[i] = -1; slotBox[i] = -1; }
            buffer = new int[def.BufferMax];
            for (int i = 0; i < buffer.Length; i++) buffer[i] = -1;
            BufferCapacity = def.BufferSlots;
            OnModel = def.ScrewCount;
        }

        /// <summary>Fills the first boxes. Call once before the first tap.</summary>
        public void Start(List<GameEvent> events = null)
        {
            ResolveBoxes(events);
            CheckEnd(events);
        }

        /// <summary>A full copy. Undo can be built on this.</summary>
        public LevelState Clone()
        {
            var copy = new LevelState(Def);
            copy.CopyFrom(this);
            return copy;
        }

        public void CopyFrom(LevelState o)
        {
            Array.Copy(o.place, place, place.Length);
            Array.Copy(o.blockersLeft, blockersLeft, blockersLeft.Length);
            Array.Copy(o.partScrewsLeft, partScrewsLeft, partScrewsLeft.Length);
            Array.Copy(o.remaining, remaining, remaining.Length);
            Array.Copy(o.partFallen, partFallen, partFallen.Length);
            Array.Copy(o.slotOpen, slotOpen, slotOpen.Length);
            Array.Copy(o.slotColor, slotColor, slotColor.Length);
            Array.Copy(o.slotCount, slotCount, slotCount.Length);
            Array.Copy(o.slotBox, slotBox, slotBox.Length);
            Array.Copy(o.buffer, buffer, buffer.Length);
            sideTray.Clear(); sideTray.AddRange(o.sideTray);
            basket.Clear(); basket.AddRange(o.basket);
            Status = o.Status;
            BufferCapacity = o.BufferCapacity;
            BufferUsed = o.BufferUsed;
            OnModel = o.OnModel;
            BoxesOpened = o.BoxesOpened;
        }

        // ------------------------------------------------------------ queries

        public ScrewPlace PlaceOf(int screw) => place[screw];
        public bool IsFallen(int part) => partFallen[part];
        public int RemovedCount => Def.ScrewCount - OnModel;
        /// <summary>Screws of this color that are not inside a box yet.</summary>
        public int Remaining(int color) => remaining[color];
        public bool IsSlotOpen(int slot) => slotOpen[slot];
        public int SlotColor(int slot) => slotColor[slot];
        public int SlotCount(int slot) => slotCount[slot];
        public int BufferAt(int index) => buffer[index];
        public bool BufferFull => BufferUsed >= BufferCapacity;
        public int BasketCount => basket.Count;
        public int SideTrayCount => sideTray.Count;

        public bool IsFree(int s) =>
            place[s] == ScrewPlace.Model && blockersLeft[s] == 0 && !Def.NeverFree[s] &&
            (Def.LockedBy[s] < 0 || place[Def.LockedBy[s]] != ScrewPlace.Model);

        public bool HasOpenBox(int color) => Array.IndexOf(slotColor, color) >= 0;

        /// <summary>Slot of an open box of this color that still has a hole, or -1.</summary>
        public int FindOpenSlot(int color)
        {
            for (int i = 0; i < slotColor.Length; i++)
                if (slotColor[i] == color && slotCount[i] < Def.BoxCapacity) return i;
            return -1;
        }

        /// <summary>Screws of this color waiting in the buffer, side tray and basket.</summary>
        public int StoredCount(int color)
        {
            int n = 0;
            for (int i = 0; i < BufferCapacity; i++) if (buffer[i] >= 0 && Def.ScrewColor[buffer[i]] == color) n++;
            foreach (int s in sideTray) if (Def.ScrewColor[s] == color) n++;
            foreach (int s in basket) if (Def.ScrewColor[s] == color) n++;
            return n;
        }

        public bool IsLegalMove(int s) => IsFree(s) && (!BufferFull || FindOpenSlot(Def.ScrewColor[s]) >= 0);

        public bool HasLegalMove()
        {
            for (int s = 0; s < Def.ScrewCount; s++) if (IsLegalMove(s)) return true;
            return false;
        }

        public IEnumerable<int> ActiveBlockers(int screw)
        {
            foreach (int p in Def.ScrewBlockers[screw]) if (!partFallen[p]) yield return p;
        }

        // ------------------------------------------------------------ the tap

        public List<GameEvent> TryRemove(string screwId)
        {
            var events = new List<GameEvent>();
            TryRemove(Def.ScrewIndex(screwId), events);
            return events;
        }

        /// <returns>True when the screw came out.</returns>
        public bool TryRemove(int s, List<GameEvent> events = null)
        {
            if (Status != GameStatus.Playing || place[s] != ScrewPlace.Model) return false;

            // 1. Blocked?
            if (!IsFree(s))
            {
                if (events != null)
                {
                    int part = -1;
                    foreach (int p in ActiveBlockers(s)) { part = p; break; }
                    events.Add(new GameEvent(GameEventType.ScrewBlocked, s, part, color: Def.ScrewColor[s]));
                }
                return false;
            }

            // 2. Matching box, else the first empty buffer hole.
            int slot = FindOpenSlot(Def.ScrewColor[s]);
            if (slot < 0 && BufferFull)
            {
                events?.Add(new GameEvent(GameEventType.ScrewNoRoom, s, color: Def.ScrewColor[s]));
                return false;
            }
            TakeOffModel(s, events);
            if (slot >= 0) PutInBox(s, slot, GameEventType.ScrewToBox, events);
            else PutInBuffer(s, events);

            // 3. Parts without screws fall.
            DropLooseParts(s, events);
            // 4. Full boxes leave, new ones arrive, stored screws follow.
            ResolveBoxes(events);
            // 5. Win or stuck.
            CheckEnd(events);
            return true;
        }

        /// <summary>The player refused every rescue.</summary>
        public void GiveUp(List<GameEvent> events = null)
        {
            if (Status != GameStatus.Stuck) return;
            Status = GameStatus.Lost;
            events?.Add(new GameEvent(GameEventType.LevelLost));
        }

        // ------------------------------------------------------------ boosters (charges live in BoosterService)

        public bool CanBoost => Status == GameStatus.Playing || Status == GameStatus.Stuck;

        /// <summary>Drill.</summary>
        public bool ExpandBuffer(List<GameEvent> events = null)
        {
            if (!CanBoost || BufferCapacity >= Def.BufferMax) return false;
            BufferCapacity++;
            events?.Add(new GameEvent(GameEventType.BufferExpanded, index: BufferCapacity));
            CheckEnd(events);
            return true;
        }

        public bool UnlockSlot(int slot, List<GameEvent> events = null)
        {
            if (!CanBoost || slot < 0 || slot >= slotOpen.Length || slotOpen[slot]) return false;
            slotOpen[slot] = true;
            events?.Add(new GameEvent(GameEventType.SlotUnlocked, slot: slot));
            ResolveBoxes(events);
            CheckEnd(events);
            return true;
        }

        /// <summary>Broom: the whole buffer moves to a side tray that does not count for losing.</summary>
        public bool SweepBuffer(List<GameEvent> events = null)
        {
            if (!CanBoost || BufferUsed == 0) return false;
            for (int i = 0; i < BufferCapacity; i++)
            {
                int s = buffer[i];
                if (s < 0) continue;
                buffer[i] = -1;
                BufferUsed--;
                place[s] = ScrewPlace.SideTray;
                sideTray.Add(s);
                events?.Add(new GameEvent(GameEventType.BufferMovedToSideTray, s, index: i, color: Def.ScrewColor[s]));
            }
            CheckEnd(events);
            return true;
        }

        /// <summary>
        /// Hammer: every listed screw that is free right now comes off at once and goes to the basket.
        /// Screws that only become free because of this hit stay.
        /// </summary>
        public bool HammerScrews(IReadOnlyList<int> screws, List<GameEvent> events = null)
        {
            if (!CanBoost) return false;
            var free = new List<int>();
            foreach (int s in screws) if (IsFree(s) && !free.Contains(s)) free.Add(s);
            if (free.Count == 0) return false;
            foreach (int s in free)
            {
                TakeOffModel(s, events);
                place[s] = ScrewPlace.Basket;
                basket.Add(s);
                events?.Add(new GameEvent(GameEventType.ScrewToBasket, s, color: Def.ScrewColor[s]));
            }
            foreach (int s in free) DropLooseParts(s, events);
            // Basket screws whose box is already open leave at once; otherwise that box could never fill.
            ResolveBoxes(events);
            CheckEnd(events);
            return true;
        }

        /// <summary>Magnet: fills every box that is open now, taking covered screws too. Easiest screws first.</summary>
        public bool MagnetFill(List<GameEvent> events = null)
        {
            if (!CanBoost) return false;
            var taken = new List<int>();
            for (int slot = 0; slot < slotColor.Length; slot++)
            {
                int color = slotColor[slot];
                while (color >= 0 && slotCount[slot] < Def.BoxCapacity)
                {
                    int best = -1;
                    for (int s = 0; s < Def.ScrewCount; s++)
                    {
                        if (place[s] != ScrewPlace.Model || Def.ScrewColor[s] != color) continue;
                        if (best < 0 || MagnetCost(s) < MagnetCost(best)) best = s;
                    }
                    if (best < 0) break;
                    TakeOffModel(best, events);
                    PutInBox(best, slot, GameEventType.ScrewToBox, events);
                    taken.Add(best);
                }
            }
            if (taken.Count == 0) return false;
            foreach (int s in taken) DropLooseParts(s, events);
            ResolveBoxes(events);
            CheckEnd(events);
            return true;
        }

        int MagnetCost(int s) => IsFree(s) ? 0 : 1 + blockersLeft[s];

        // ------------------------------------------------------------ internals

        void TakeOffModel(int s, List<GameEvent> events)
        {
            OnModel--;
            place[s] = ScrewPlace.Boxed; // the caller sets the real target right away
            events?.Add(new GameEvent(GameEventType.ScrewRemoved, s, color: Def.ScrewColor[s]));
        }

        void PutInBox(int s, int slot, GameEventType type, List<GameEvent> events)
        {
            place[s] = ScrewPlace.Boxed;
            remaining[Def.ScrewColor[s]]--;
            int hole = slotCount[slot]++;
            events?.Add(new GameEvent(type, s, slot: slot, box: slotBox[slot], index: hole, color: Def.ScrewColor[s]));
        }

        void PutInBuffer(int s, List<GameEvent> events)
        {
            int i = Array.IndexOf(buffer, -1);
            buffer[i] = s;
            BufferUsed++;
            place[s] = ScrewPlace.Buffer;
            events?.Add(new GameEvent(GameEventType.ScrewToBuffer, s, index: i, color: Def.ScrewColor[s]));
        }

        void DropLooseParts(int removedScrew, List<GameEvent> events)
        {
            foreach (int p in Def.ScrewParts[removedScrew])
            {
                if (--partScrewsLeft[p] > 0 || partFallen[p]) continue;
                partFallen[p] = true;
                foreach (int covered in Def.CoveredScrews[p]) blockersLeft[covered]--;
                events?.Add(new GameEvent(GameEventType.PlateFell, part: p));
            }
        }

        void ResolveBoxes(List<GameEvent> events)
        {
            bool changed;
            do
            {
                changed = false;
                for (int slot = 0; slot < slotOpen.Length; slot++)
                {
                    if (!slotOpen[slot]) continue;
                    if (slotColor[slot] >= 0 && slotCount[slot] >= Def.BoxCapacity)
                    {
                        events?.Add(new GameEvent(GameEventType.BoxFilled, slot: slot, box: slotBox[slot], color: slotColor[slot]));
                        slotColor[slot] = -1; slotCount[slot] = 0; slotBox[slot] = -1;
                        changed = true;
                    }
                    if (slotColor[slot] < 0)
                    {
                        int color = BoxQueue.Next(this);
                        if (color < 0) continue;
                        slotColor[slot] = color;
                        slotBox[slot] = BoxesOpened++;
                        events?.Add(new GameEvent(GameEventType.BoxOpened, slot: slot, box: slotBox[slot], color: color));
                        changed = true;
                    }
                    if (PullStored(slot, events)) changed = true;
                }
            } while (changed);
        }

        bool PullStored(int slot, List<GameEvent> events)
        {
            bool any = false;
            int color = slotColor[slot];
            if (BufferUsed > 0)
                for (int i = 0; i < BufferCapacity && slotCount[slot] < Def.BoxCapacity; i++)
                {
                    int s = buffer[i];
                    if (s < 0 || Def.ScrewColor[s] != color) continue;
                    buffer[i] = -1;
                    BufferUsed--;
                    PutInBox(s, slot, GameEventType.BufferMovedToBox, events);
                    any = true;
                }
            any |= PullList(sideTray, slot, color, GameEventType.SideTrayMovedToBox, events);
            any |= PullList(basket, slot, color, GameEventType.BasketMovedToBox, events);
            return any;
        }

        bool PullList(List<int> list, int slot, int color, GameEventType type, List<GameEvent> events)
        {
            bool any = false;
            for (int i = 0; i < list.Count && slotCount[slot] < Def.BoxCapacity; i++)
            {
                int s = list[i];
                if (Def.ScrewColor[s] != color) continue;
                list.RemoveAt(i--);
                PutInBox(s, slot, type, events);
                any = true;
            }
            return any;
        }

        void CheckEnd(List<GameEvent> events)
        {
            if (!CanBoost) return;
            if (OnModel == 0)
            {
                Status = GameStatus.Won;
                events?.Add(new GameEvent(GameEventType.LevelWon));
                return;
            }
            bool canMove = HasLegalMove();
            if (!canMove && Status == GameStatus.Playing)
            {
                Status = GameStatus.Stuck;
                events?.Add(new GameEvent(GameEventType.LevelStuck));
            }
            else if (canMove && Status == GameStatus.Stuck)
            {
                Status = GameStatus.Playing;
                events?.Add(new GameEvent(GameEventType.LevelResumed));
            }
        }

        // ------------------------------------------------------------ solver support

        /// <summary>Equal for states that play out the same from here on (ignores boosters and which twin screw was used).</summary>
        public ulong SearchHash()
        {
            unchecked
            {
                ulong h = 0;
                for (int s = 0; s < place.Length; s++)
                    if (place[s] != ScrewPlace.Model) h += Mix(0x9E3779B97F4A7C15UL * (ulong)(Def.ScrewClass[s] + 1));
                for (int i = 0; i < slotColor.Length; i++)
                    if (slotColor[i] >= 0) h += Mix(0xC2B2AE3D27D4EB4FUL * (ulong)(slotColor[i] * 64 + slotCount[i] + 1));
                if (BufferUsed > 0)
                    for (int i = 0; i < BufferCapacity; i++)
                        if (buffer[i] >= 0) h += Mix(0x165667B19E3779F9UL * (ulong)(Def.ScrewColor[buffer[i]] + 1));
                return h;
            }
        }

        static ulong Mix(ulong x)
        {
            unchecked
            {
                x ^= x >> 30; x *= 0xBF58476D1CE4E5B9UL;
                x ^= x >> 27; x *= 0x94D049BB133111EBUL;
                return x ^ (x >> 31);
            }
        }
    }
}
