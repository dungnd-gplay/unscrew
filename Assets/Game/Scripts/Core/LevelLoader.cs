using System;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Unscrew.Core
{
    /// <summary>JSON text in, LevelData out. Old schemas are migrated before they are read.</summary>
    public static class LevelLoader
    {
        public const int CurrentSchema = 2;

        static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore,
            // Without this, array defaults such as camera.zoom get the JSON values appended to them.
            ObjectCreationHandling = ObjectCreationHandling.Replace,
            Culture = CultureInfo.InvariantCulture
        };

        public static LevelData Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new FormatException("Level JSON is empty.");
            JObject root = JObject.Parse(json);
            Migrate(root);
            var data = root.ToObject<LevelData>(JsonSerializer.Create(Settings));
            if (data.parts == null || data.screws == null || data.colors == null)
                throw new FormatException($"Level '{data.id}' needs colors, parts and screws.");
            return data;
        }

        public static LevelIndexData ParseIndex(string json) =>
            JsonConvert.DeserializeObject<LevelIndexData>(json, Settings);

        public static string ToJson(object data)
        {
            using (var text = new StringWriter(CultureInfo.InvariantCulture) { NewLine = "\n" })
            {
                using (var writer = new CompactArrayWriter(text))
                    JsonSerializer.Create(Settings).Serialize(writer, data);
                return text + "\n";
            }
        }

        static void Migrate(JObject root)
        {
            int version = (int?)root["schemaVersion"] ?? 1;
            if (version > CurrentSchema)
                throw new FormatException($"Level schema {version} is newer than this build supports ({CurrentSchema}).");
            if (version < 2)
            {
                // Schema 1 had no box queue mode: a listed queue meant a fixed order.
                if (root["boxQueueMode"] == null)
                    root["boxQueueMode"] = root["boxQueue"] is JArray q && q.Count > 0 ? "fixed" : "auto";
                version = 2;
            }
            root["schemaVersion"] = version;
        }

        /// <summary>Keeps arrays of numbers and strings on one line so level files stay readable in diffs.</summary>
        sealed class CompactArrayWriter : JsonTextWriter
        {
            public CompactArrayWriter(TextWriter w) : base(w) { Formatting = Formatting.Indented; Indentation = 2; }

            protected override void WriteIndent()
            {
                // Only "parts" and "screws" hold objects; every other array holds plain values.
                if (WriteState == WriteState.Array)
                {
                    string path = Path;
                    int bracket = path.LastIndexOf('[');
                    string name = bracket >= 0 && path.IndexOf('.', bracket) < 0 ? path.Substring(0, bracket) : path;
                    if (name != "parts" && name != "screws")
                    {
                        if (!path.EndsWith("[0]")) WriteIndentSpace();
                        return;
                    }
                }
                base.WriteIndent();
            }
        }
    }
}
