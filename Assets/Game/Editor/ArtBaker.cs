using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Unscrew.Game;

namespace Unscrew.EditorTools
{
    /// <summary>
    /// Writes the placeholder icons, sounds, meshes and materials as normal files, so they can be replaced by hand.
    /// A file that exists is never touched.
    /// </summary>
    static class ArtBaker
    {
        const string Art = "Assets/Game/Art/";
        public const int RoundRadius = 64;
        /// <summary>Box width on a 1080 x 2340 phone. Shelf meshes are modelled at that size and saved in box widths.</summary>
        public const float W = 0.28385f;
        const float TrayHole = 0.0862f, TrayHeight = 0.1165f;

        static readonly string[] Icons =
        {
            "circle", "plus", "pause", "check", "target", "coin", "screw", "skull", "drill", "broom", "hammer", "magnet", "basket", "tray", "lock", "hand"
        };

        public static Sprite Icon(string name) => Load<Sprite>("UI/" + name + ".png");
        public static Sprite Rounded => Load<Sprite>("UI/rounded.png");
        public static Sprite Frame => Load<Sprite>("UI/frame.png");
        public static AudioClip Sound(Sfx id) => Load<AudioClip>("Sounds/" + id + ".wav");
        public static Mesh Mesh(string name) => Load<Mesh>("Meshes/" + name + ".asset");
        public static Material Material(string name) => Load<Material>("Materials/" + name + ".mat");

        static T Load<T>(string file) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(Art + file);
            if (asset == null) throw new FileNotFoundException(Art + file + " is missing. Run Unscrew/Setup/Create Missing Assets.");
            return asset;
        }

        public static void BakeMissing()
        {
            foreach (string folder in new[] { "UI", "Sounds", "Meshes", "Materials" }) Directory.CreateDirectory(Art + folder);
            foreach (string icon in Icons) SaveSprite(icon, () => IconPainter.Paint(icon, 256), 0);
            SaveSprite("rounded", () => IconPainter.Rounded(RoundRadius), RoundRadius);
            SaveSprite("frame", () => IconPainter.Vignette(256), 0);
            foreach (Sfx id in Enum.GetValues(typeof(Sfx))) SaveSound(id);

            const float k = 1 / W, h = 1.08f;
            SaveMesh("BoxBody", "proc/box", new Vector3(W, W * h, 0.07f), Vector3.one * k);
            SaveMesh("BoxInner", "proc/box", new Vector3(W * 0.88f, W * h * 0.88f, 0.012f), Vector3.one * k);
            SaveMesh("BoxHole", "proc/cylinder", new Vector3(W * 0.37f, 0.004f, W * 0.37f), Vector3.one * k);
            SaveMesh("BoxLid", "proc/box", new Vector3(W * 1.04f, W * h * 1.04f, 0.04f), Vector3.one * k);
            SaveMesh("BoxPlank", "proc/box", new Vector3(W * 0.2f, W * h * 0.9f, 0.02f), Vector3.one * k);
            SaveMesh("SlotBed", "proc/box", new Vector3(W * 1.06f, W * h * 1.06f, 0.02f), Vector3.one * k);
            SaveMesh("TrayHole", "proc/cylinder", new Vector3(TrayHole, 0.006f, TrayHole), Vector3.one / TrayHole);
            SaveMesh("TrayPlate", "proc/box", new Vector3(1, TrayHeight, 0.02f), new Vector3(1, 1 / TrayHeight, 1));

            SaveMaterial("Box", Color.white);
            SaveMaterial("BoxLid", Hex("#C99A66"));
            SaveMaterial("Slot", new Color(0.13f, 0.17f, 0.29f));
            SaveMaterial("TrayPlate", new Color(0.22f, 0.28f, 0.45f));
            SaveMaterial("TrayHole", new Color(0.09f, 0.12f, 0.22f));
            AssetDatabase.SaveAssets();
        }

        public static Color Hex(string s) { ColorUtility.TryParseHtmlString(s, out Color c); return c; }

        static void SaveSprite(string name, Func<Texture2D> paint, int border)
        {
            string path = Art + "UI/" + name + ".png";
            if (File.Exists(path)) return;
            Texture2D tex = paint();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = Vector4.one * border;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = border == 0;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        static void SaveSound(Sfx id)
        {
            string path = Art + "Sounds/" + id + ".wav";
            if (File.Exists(path)) return;
            float[] data = SfxSynth.Make(id);
            using (var w = new BinaryWriter(File.Create(path)))
            {
                int bytes = data.Length * 2;
                w.Write("RIFF".ToCharArray()); w.Write(36 + bytes); w.Write("WAVEfmt ".ToCharArray());
                w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(SfxSynth.Rate); w.Write(SfxSynth.Rate * 2); w.Write((short)2); w.Write((short)16);
                w.Write("data".ToCharArray()); w.Write(bytes);
                foreach (float f in data) w.Write((short)Mathf.RoundToInt(Mathf.Clamp(f, -1, 1) * 32767));
            }
            AssetDatabase.ImportAsset(path);
        }

        static void SaveMesh(string name, string shape, Vector3 size, Vector3 scale)
        {
            string path = Art + "Meshes/" + name + ".asset";
            if (File.Exists(path)) return;
            Mesh from = ProcMesh.Get(shape, size);
            Vector3[] v = from.vertices;
            for (int i = 0; i < v.Length; i++) v[i] = Vector3.Scale(v[i], scale);
            var mesh = new Mesh { name = name, vertices = v, normals = from.normals, colors = from.colors, triangles = from.triangles };
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
        }

        static void SaveMaterial(string name, Color color)
        {
            string path = Art + "Materials/" + name + ".mat";
            if (File.Exists(path)) return;
            var m = new Material(Shader.Find("Unscrew/Toy"));
            m.SetColor(ToyMaterials.BaseColor, color);
            AssetDatabase.CreateAsset(m, path);
        }
    }
}
