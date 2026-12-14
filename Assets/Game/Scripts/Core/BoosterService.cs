using System;
using System.Collections.Generic;

namespace Unscrew.Core
{
    public enum BoosterType { Drill, Broom, Hammer, Magnet }

    /// <summary>Counts booster uses and applies them to a LevelState. A use is only spent when it did something.</summary>
    public sealed class BoosterService
    {
        readonly LevelState state;
        readonly int[] free, owned;
        readonly bool[] inLevel;

        /// <param name="ownedCharges">Bought charges per BoosterType. Changed in place, so the caller can save it.</param>
        public BoosterService(LevelState state, BoostersData data, int[] ownedCharges)
        {
            this.state = state;
            owned = ownedCharges ?? new int[4];
            free = new[] { data.drill, data.broom, data.hammer, data.magnet };
            inLevel = Array.ConvertAll(free, n => n > 0);
        }

        /// <summary>False when the level gives 0 uses: the button is hidden.</summary>
        public bool IsInLevel(BoosterType t) => inLevel[(int)t];
        public int Charges(BoosterType t) => free[(int)t] + owned[(int)t];
        public void AddOwned(BoosterType t, int count) => owned[(int)t] += count;

        /// <summary>Would a use do anything right now (charges not considered)?</summary>
        public bool IsUseful(BoosterType t)
        {
            if (!state.CanBoost) return false;
            switch (t)
            {
                case BoosterType.Drill: return state.BufferCapacity < state.Def.BufferMax;
                case BoosterType.Broom: return state.BufferUsed > 0;
                case BoosterType.Hammer:
                    for (int s = 0; s < state.Def.ScrewCount; s++) if (state.IsFree(s)) return true;
                    return false;
                default: return state.OnModel > 0;
            }
        }

        public bool UseDrill(List<GameEvent> ev) => Use(BoosterType.Drill, () => state.ExpandBuffer(ev));
        public bool UseBroom(List<GameEvent> ev) => Use(BoosterType.Broom, () => state.SweepBuffer(ev));
        public bool UseMagnet(List<GameEvent> ev) => Use(BoosterType.Magnet, () => state.MagnetFill(ev));

        /// <param name="center">Hit point in model space.</param>
        /// <param name="toward">Direction from the model to the player in model space; screws facing away are skipped.</param>
        public bool UseHammer(float[] center, float radius, float[] toward, List<GameEvent> ev) =>
            Use(BoosterType.Hammer, () => state.HammerScrews(HammerTargets(center, radius, toward), ev));

        public List<int> HammerTargets(float[] center, float radius, float[] toward)
        {
            var list = new List<int>();
            for (int s = 0; s < state.Def.ScrewCount; s++)
            {
                if (!state.IsFree(s)) continue;
                float[] p = state.Def.Data.screws[s].pos, d = state.Def.Data.screws[s].dir;
                float dx = p[0] - center[0], dy = p[1] - center[1], dz = p[2] - center[2];
                if (dx * dx + dy * dy + dz * dz > radius * radius) continue;
                if (toward != null && d[0] * toward[0] + d[1] * toward[1] + d[2] * toward[2] < -0.1f) continue;
                list.Add(s);
            }
            return list;
        }

        bool Use(BoosterType t, Func<bool> apply)
        {
            int i = (int)t;
            if (Charges(t) <= 0 || !apply()) return false;
            if (free[i] > 0) free[i]--; else owned[i]--;
            return true;
        }
    }
}
