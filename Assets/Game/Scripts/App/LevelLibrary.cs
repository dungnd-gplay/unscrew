using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unscrew.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace Unscrew.Game
{
    /// <summary>Reads index.json and every level from StreamingAssets. Uses web requests because Android keeps them inside the APK.</summary>
    public sealed class LevelLibrary
    {
        public readonly List<LevelData> Levels = new List<LevelData>();
        public int ContentVersion { get; private set; }
        public string Error { get; private set; }

        public IEnumerator Load(Action<float> progress)
        {
            string text = null;
            yield return Read("index.json", t => text = t);
            if (text == null) yield break;
            LevelIndexData index = LevelLoader.ParseIndex(text);
            ContentVersion = index.contentVersion;
            for (int i = 0; i < index.levels.Length; i++)
            {
                text = null;
                yield return Read(index.levels[i] + ".json", t => text = t);
                if (text != null)
                    // One broken file must not hide the other levels.
                    try { Levels.Add(LevelLoader.Parse(text)); }
                    catch (Exception e) { Error = $"{index.levels[i]}: {e.Message}"; Debug.LogError(Error); }
                progress?.Invoke((i + 1f) / index.levels.Length);
            }
        }

        IEnumerator Read(string file, Action<string> done)
        {
            string path = Path.Combine(Application.streamingAssetsPath, "Levels", file).Replace('\\', '/');
            string url = path.Contains("://") ? path : new Uri(path).AbsoluteUri;
            using (UnityWebRequest request = UnityWebRequest.Get(url))
            {
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success) { done(request.downloadHandler.text); yield break; }
                Error = $"{file}: {request.error}";
                Debug.LogError(Error);
            }
        }
    }
}
