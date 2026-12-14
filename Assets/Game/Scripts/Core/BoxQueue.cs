namespace Unscrew.Core
{
    /// <summary>Chooses the color of the next box. Never random, so the solver can replay it.</summary>
    public static class BoxQueue
    {
        /// <returns>Color index, or -1 when no color still needs a box.</returns>
        public static int Next(LevelState state)
        {
            LevelDef def = state.Def;
            if (def.FixedQueue != null)
                return state.BoxesOpened < def.FixedQueue.Length ? def.FixedQueue[state.BoxesOpened] : -1;

            int best = -1, bestFree = -1, bestStored = -1;
            for (int c = 0; c < def.ColorCount; c++)
            {
                if (state.Remaining(c) == 0 || state.HasOpenBox(c)) continue;
                int free = 0;
                for (int s = 0; s < def.ScrewCount; s++)
                    if (def.ScrewColor[s] == c && state.IsFree(s)) free++;
                int stored = state.StoredCount(c);
                // Strict ">" keeps the earlier entry of the colors list on a full tie.
                if (free > bestFree || (free == bestFree && stored > bestStored))
                {
                    best = c; bestFree = free; bestStored = stored;
                }
            }
            return best;
        }
    }
}
