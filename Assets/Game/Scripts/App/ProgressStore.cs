using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace Unscrew.Game
{
    /// <summary>Saved progress: passed levels, coins, bought booster charges and settings, as JSON in PlayerPrefs.</summary>
    public sealed class ProgressStore
    {
        const string Key = "unscrew.progress";

        sealed class Save
        {
            public int version = 1;
            public int coins;
            public int[] boosters = new int[4];
            public HashSet<string> passed = new HashSet<string>();
            public bool sound = true, haptic = true;
        }

        Save save;

        public ProgressStore(int startCoins)
        {
            string json = PlayerPrefs.GetString(Key, "");
            if (json.Length > 0)
                try { save = JsonConvert.DeserializeObject<Save>(json, new JsonSerializerSettings { ObjectCreationHandling = ObjectCreationHandling.Replace }); }
                catch (JsonException e) { Debug.LogWarning("Save data is damaged, starting over. " + e.Message); }
            if (save == null) save = new Save { coins = startCoins };
            if (save.boosters == null || save.boosters.Length != 4) save.boosters = new int[4];
            if (save.passed == null) save.passed = new HashSet<string>();
        }

        public event Action CoinsChanged;
        public int Coins => save.coins;
        /// <summary>Live array handed to BoosterService. Call Flush after it changes.</summary>
        public int[] Boosters => save.boosters;
        public bool IsPassed(string levelId) => save.passed.Contains(levelId);

        public bool Sound { get => save.sound; set { save.sound = value; Flush(); } }
        public bool Haptic { get => save.haptic; set { save.haptic = value; Flush(); } }

        public void AddCoins(int amount)
        {
            save.coins += amount;
            Flush();
            CoinsChanged?.Invoke();
        }

        public bool Spend(int amount)
        {
            if (save.coins < amount) return false;
            AddCoins(-amount);
            return true;
        }

        public void MarkPassed(string levelId) { save.passed.Add(levelId); Flush(); }

        public void Flush()
        {
            PlayerPrefs.SetString(Key, JsonConvert.SerializeObject(save));
            PlayerPrefs.Save();
        }

        public static void Delete() => PlayerPrefs.DeleteKey(Key);
    }
}
