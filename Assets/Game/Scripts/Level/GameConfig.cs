using System;
using System.Collections.Generic;
using Unscrew.Core;
using UnityEngine;

namespace Unscrew.Game
{
    /// <summary>
    /// Colors, prices, tools and texts that belong to no single object. Asset: Resources/GameConfig.
    /// It also shows in the inspector of the "Game" object. Motion and sizes are on the objects and prefabs themselves.
    /// </summary>
    [CreateAssetMenu(menuName = "Unscrew/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        [Serializable]
        public struct NamedColor
        {
            public string name;
            public Color color;
            public NamedColor(string n, string hex) { name = n; ColorUtility.TryParseHtmlString(hex, out color); }
        }

        [Serializable]
        public sealed class Tool
        {
            public BoosterType type;
            public string name;
            [TextArea] public string description;
            public Sprite icon;
            [Tooltip("Coins for one more use")] public int price = 50;
        }

        [Serializable]
        public sealed class Texts
        {
            public string level = "Level {0}";
            [Header("Pause")]
            public string paused = "Paused";
            public string resume = "Resume", soundOn = "Sound: on", soundOff = "Sound: off", vibrationOn = "Vibration: on", vibrationOff = "Vibration: off";
            public string restart = "Restart", home = "Home";
            [Header("Tools and shop")]
            public string newTool = "New: {0}";
            public string gotIt = "Got it", close = "Close", hammerHelp = "Tap a spot on the model";
            public string extraBox = "Extra box";
            [TextArea] public string extraBoxHelp = "Opens one more box slot\nuntil the level ends.";
            public string coins = "Coins", coinsHelp = "Demo shop: nothing is charged.", getCoins = "Get {0}";
            [Tooltip("{0} name, {1} price")] public string priced = "{0}  ({1})";
            [Header("Tray full and lose")]
            public string trayFull = "Tray is full!";
            public string trayFullHelp = "Make room to keep going.", giveUp = "Give up";
            public string failed = "Level failed", failedHelp = "{0}/{1} screws removed", tryAgain = "Try again";
        }

        [Header("Screw colors. The list position also picks the symbol on the head (color-blind aid)")]
        public List<NamedColor> screwColors = new List<NamedColor>
        {
            new NamedColor("red", "#E8343B"), new NamedColor("blue", "#2470E8"), new NamedColor("green", "#2FAE4A"),
            new NamedColor("yellow", "#FFC91F"), new NamedColor("purple", "#8E3FD1"), new NamedColor("orange", "#FF7A1A"),
            new NamedColor("pink", "#FF78B8"), new NamedColor("cyan", "#25C7D9"), new NamedColor("white", "#EDF1F5"),
            new NamedColor("black", "#343A46")
        };

        [Header("Part paints")]
        public List<NamedColor> partColors = new List<NamedColor>
        {
            new NamedColor("oak", "#C99A66"), new NamedColor("brown", "#8F6242"), new NamedColor("walnut", "#6B4A38"),
            new NamedColor("cream", "#EAD9B8"), new NamedColor("steel", "#98A5B5"), new NamedColor("slate", "#5C6B80"),
            new NamedColor("navy", "#3B5078"), new NamedColor("teal", "#5E9C9A"), new NamedColor("olive", "#8C9A63"),
            new NamedColor("brick", "#B4695A"), new NamedColor("sand", "#D8C08C"), new NamedColor("lilac", "#A99BC4"),
            new NamedColor("sky", "#9CC7E8"), new NamedColor("mint", "#A9D6BF"), new NamedColor("rose", "#DCA5A0"),
            new NamedColor("glass", "#BFE6FF")
        };
        [Range(0.05f, 0.8f)] public float glassAlpha = 0.26f;

        [Header("Model pieces. Open the prefab to change how they move")]
        public PartView partPrefab;
        [Tooltip("Put a mesh on this prefab to replace the screw made in code (local up is out, head radius 0.13, head height 0.06)")]
        public ScrewView screwPrefab;

        [Header("Tools, in the order of the rescue window")]
        public Tool[] tools =
        {
            new Tool { type = BoosterType.Drill, name = "Drill", description = "Adds one hole to the tray\nuntil the level ends." },
            new Tool { type = BoosterType.Broom, name = "Broom", description = "Moves every screw in the tray aside\nand makes room." },
            new Tool { type = BoosterType.Hammer, name = "Hammer", description = "Tap a spot: every loose screw\naround it goes to the basket." },
            new Tool { type = BoosterType.Magnet, name = "Magnet", description = "Pulls the missing screws\ninto the open boxes." }
        };
        [Tooltip("Reach of the hammer in model units")] public float hammerRadius = 0.95f;

        [Header("Coins (demo, no real purchases)")]
        public int startCoins = 200;
        public int slotPrice = 60;
        public int demoCoinPack = 100;

        [Header("Window icons")]
        public Sprite coinIcon;
        public Sprite lockIcon, plusIcon, screwIcon;

        public Texts texts = new Texts();

        static GameConfig cached;

        public static GameConfig Current
        {
            get
            {
                if (cached == null) cached = Resources.Load<GameConfig>("GameConfig");
                if (cached == null) cached = CreateInstance<GameConfig>();
                return cached;
            }
        }

        /// <summary>Color changes show at once, also while the game is running.</summary>
        void OnValidate() => ToyMaterials.Refresh(this);

        public Tool ToolOf(BoosterType type) => Array.Find(tools, t => t.type == type);

        public Color ScrewColor(string name) => Find(screwColors, name, out Color c) ? c : Color.magenta;

        public Color PartColor(string name) =>
            Find(partColors, name, out Color c) || Find(screwColors, name, out c) ? c : new Color(0.7f, 0.7f, 0.7f);

        public int SymbolOf(string screwColor)
        {
            int i = screwColors.FindIndex(c => c.name == screwColor);
            return i < 0 ? 0 : i;
        }

        static bool Find(List<NamedColor> list, string name, out Color color)
        {
            foreach (NamedColor c in list) if (c.name == name) { color = c.color; return true; }
            color = default;
            return false;
        }
    }
}
