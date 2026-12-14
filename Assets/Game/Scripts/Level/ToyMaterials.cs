using System.Collections.Generic;
using UnityEngine;

namespace Unscrew.Game
{
    /// <summary>
    /// Shared material per color, so the SRP batcher can draw the whole level cheaply.
    /// Copies of Resources/Materials/Solid, Glass and Screw: change those to change every piece.
    /// </summary>
    public static class ToyMaterials
    {
        public static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        public static readonly int Flash = Shader.PropertyToID("_Flash");
        public static readonly int FlashColor = Shader.PropertyToID("_FlashColor");

        enum Kind { Solid, Glass, Screw }
        static readonly Dictionary<(Kind kind, string color), Material> Cache = new Dictionary<(Kind, string), Material>();

        public static Material Part(string color, bool glass) => Get(glass ? Kind.Glass : Kind.Solid, color);
        public static Material Screw(string color) => Get(Kind.Screw, color);

        static Material Get(Kind kind, string color)
        {
            color ??= "";
            if (Cache.TryGetValue((kind, color), out Material m) && m != null) return m;
            var template = Resources.Load<Material>("Materials/" + kind);
            m = template != null ? new Material(template) : new Material(Shader.Find("Unscrew/Toy"));
            m.name = kind + " " + color;
            m.hideFlags = HideFlags.DontSave;
            Paint(m, kind, color, GameConfig.Current);
            return Cache[(kind, color)] = m;
        }

        static void Paint(Material m, Kind kind, string color, GameConfig cfg)
        {
            Color c = kind == Kind.Screw ? cfg.ScrewColor(color) : cfg.PartColor(color);
            if (kind == Kind.Glass) c.a = cfg.glassAlpha;
            m.SetColor(BaseColor, c);
        }

        /// <summary>Gives every material its color again after the config changed.</summary>
        public static void Refresh(GameConfig cfg)
        {
            foreach (var pair in Cache) if (pair.Value != null) Paint(pair.Value, pair.Key.kind, pair.Key.color, cfg);
        }
    }
}
