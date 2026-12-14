using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace Unscrew.Core
{
    /// <summary>Demo analytics: one JSON object per line in a local file.</summary>
    public sealed class Analytics
    {
        readonly string path;
        readonly string session = Guid.NewGuid().ToString("N").Substring(0, 8);

        public Analytics(string filePath) { path = filePath; }

        public void Track(string name, params (string key, object value)[] fields)
        {
            var row = new Dictionary<string, object>
            {
                ["t"] = DateTime.UtcNow.ToString("o"), ["session"] = session, ["event"] = name
            };
            foreach (var f in fields) row[f.key] = f.value;
            try { File.AppendAllText(path, JsonConvert.SerializeObject(row) + "\n"); }
            catch (IOException) { /* Losing a playtest row must never stop the game. */ }
            catch (UnauthorizedAccessException) { }
        }
    }
}
