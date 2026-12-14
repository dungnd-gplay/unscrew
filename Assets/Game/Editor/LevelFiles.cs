using System.Collections.Generic;
using System.IO;
using Unscrew.Core;
using UnityEngine;

namespace Unscrew.EditorTools
{
    /// <summary>Reads and writes StreamingAssets/Levels.</summary>
    public static class LevelFiles
    {
        public static string Folder => Path.Combine(Application.streamingAssetsPath, "Levels");
        static string IndexPath => Path.Combine(Folder, "index.json");
        public static string PathOf(string id) => Path.Combine(Folder, id + ".json");

        public static LevelData Load(string path) => LevelLoader.Parse(File.ReadAllText(path));
        public static LevelIndexData LoadIndex() => LevelLoader.ParseIndex(File.ReadAllText(IndexPath));

        public static IEnumerable<LevelData> LoadAll()
        {
            foreach (string id in LoadIndex().levels) yield return Load(PathOf(id));
        }

        public static void Save(LevelData data)
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(PathOf(data.id), LevelLoader.ToJson(data));
            AddToIndex(data.id);
        }

        public static void SaveOrder(string[] ids)
        {
            LevelIndexData index = LoadIndex();
            index.levels = ids;
            index.contentVersion++;
            File.WriteAllText(IndexPath, LevelLoader.ToJson(index));
        }

        /// <summary>New levels go to the end of the list; every save raises the content version.</summary>
        static void AddToIndex(string id)
        {
            LevelIndexData index = File.Exists(IndexPath) ? LoadIndex() : new LevelIndexData { contentVersion = 0, levels = new string[0] };
            var list = new List<string>(index.levels);
            if (!list.Contains(id)) list.Add(id);
            index.levels = list.ToArray();
            index.contentVersion++;
            File.WriteAllText(IndexPath, LevelLoader.ToJson(index));
        }
    }
}
