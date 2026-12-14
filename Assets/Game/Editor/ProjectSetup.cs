using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unscrew.Core;
using Unscrew.Game;

namespace Unscrew.EditorTools
{
    /// <summary>
    /// Creates everything that is not code: URP assets, player settings, placeholder art, prefabs, config and scenes.
    /// Nothing that exists is overwritten, except by the two "Reset" menus, which ask first.
    /// </summary>
    public static class ProjectSetup
    {
        public const float FieldOfView = 40f;
        const string Root = "Assets/Game/", Settings = Root + "Settings/";

        /// <summary>Batch entry for a fresh checkout: -executeMethod Unscrew.EditorTools.ProjectSetup.All</summary>
        [MenuItem("Unscrew/Setup/Create Missing Assets")]
        public static void All()
        {
            if (!SaveOpenScenes()) return;
            Once();
            Assets();
            string open = EditorSceneManager.GetActiveScene().path;
            if (!File.Exists(SceneBuilder.MainPath)) { SceneBuilder.BuildMain(); open = SceneBuilder.MainPath; }
            if (!File.Exists(SceneBuilder.LevelEditorPath)) SceneBuilder.BuildLevelEditor();
            if (File.Exists(open) && EditorSceneManager.GetActiveScene().path != open) EditorSceneManager.OpenScene(open);
            AssetDatabase.SaveAssets();
            Debug.Log("SETUP: done.");
        }

        /// <summary>Batch entry: also generates the demo levels and their pictures.</summary>
        public static void AllWithLevels()
        {
            Once();
            Assets();
            LevelFactory.GenerateAll();
            RenderIcons();
            All();
        }

        /// <summary>Player and graphics settings are only written for a new project; later they are yours.</summary>
        static void Once()
        {
            if (File.Exists(Settings + "URP.asset")) return;
            Player();
            Pipeline();
        }

        [MenuItem("Unscrew/Setup/Reset Main Scene (loses your changes)...")]
        static void ResetMain()
        {
            if (!EditorUtility.DisplayDialog("Reset Main scene", "Main.unity goes back to the default layout. Everything you changed in that scene is lost. Prefabs stay as they are.", "Reset", "Cancel")) return;
            if (SaveOpenScenes()) SceneBuilder.BuildMain();
        }

        static bool SaveOpenScenes() => Application.isBatchMode || EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        static void Player()
        {
            PlayerSettings.companyName = "Demo";
            PlayerSettings.productName = "Unscrew 3D";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.demo.unscrew3d");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 1170;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            EditorSettings.serializationMode = SerializationMode.ForceText;
        }

        static void Pipeline()
        {
            Directory.CreateDirectory(Settings);
            string path = Settings + "URP.asset";
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (urp == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, Settings + "URP_Renderer.asset");
                ResourceReloader.ReloadAllNullIn(renderer, UniversalRenderPipelineAsset.packagePath);
                urp = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(urp, path);
            }
            urp.msaaSampleCount = 4;
            urp.supportsHDR = false;
            urp.shadowDistance = 34;
            urp.shadowDepthBias = 0.6f;
            urp.shadowNormalBias = 0.4f;
            var so = new SerializedObject(urp);
            so.FindProperty("m_MainLightShadowmapResolution").intValue = 2048;
            so.FindProperty("m_SoftShadowsSupported").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(urp);
            GraphicsSettings.defaultRenderPipeline = urp;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = null; // every level uses the default asset above
                QualitySettings.vSyncCount = 0;
            }
        }

        static void Assets()
        {
            Directory.CreateDirectory(Root + "Resources/Materials");
            Shader shader = Shader.Find("Unscrew/Toy");
            if (AssetDatabase.LoadAssetAtPath<Material>(Root + "Resources/Materials/Solid.mat") == null)
            {
                AssetDatabase.CreateAsset(new Material(shader), Root + "Resources/Materials/Solid.mat");
                var glass = new Material(shader) { renderQueue = (int)RenderQueue.Transparent };
                glass.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                glass.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                glass.SetFloat("_ZWrite", 0);
                glass.SetFloat("_Gloss", 0.9f);
                glass.SetOverrideTag("RenderType", "Transparent");
                glass.SetShaderPassEnabled("ShadowCaster", false);
                AssetDatabase.CreateAsset(glass, Root + "Resources/Materials/Glass.mat");
            }
            if (AssetDatabase.LoadAssetAtPath<Material>(Root + "Resources/Materials/Screw.mat") == null)
                AssetDatabase.CreateAsset(new Material(shader), Root + "Resources/Materials/Screw.mat");
            ArtBaker.BakeMissing();
            PrefabBuilder.BuildMissing();

            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>(Root + "Resources/GameConfig.asset");
            if (cfg == null) AssetDatabase.CreateAsset(cfg = ScriptableObject.CreateInstance<GameConfig>(), Root + "Resources/GameConfig.asset");
            if (cfg.partPrefab == null) cfg.partPrefab = PrefabBuilder.Load<PartView>("Part");
            if (cfg.screwPrefab == null) cfg.screwPrefab = PrefabBuilder.Load<ScrewView>("Screw");
            if (cfg.coinIcon == null) cfg.coinIcon = ArtBaker.Icon("coin");
            if (cfg.lockIcon == null) cfg.lockIcon = ArtBaker.Icon("lock");
            if (cfg.plusIcon == null) cfg.plusIcon = ArtBaker.Icon("plus");
            if (cfg.screwIcon == null) cfg.screwIcon = ArtBaker.Icon("screw");
            foreach (GameConfig.Tool t in cfg.tools) if (t.icon == null) t.icon = ArtBaker.Icon(t.type.ToString().ToLowerInvariant());
            EditorUtility.SetDirty(cfg);
        }

        [MenuItem("Unscrew/Levels/Render All Level Pictures")]
        public static void RenderIcons() { foreach (LevelData data in LevelFiles.LoadAll()) RenderIcon(data); }

        /// <summary>Takes the picture of a level for the map, in a hidden scene.</summary>
        public static void RenderIcon(LevelData data)
        {
            if (string.IsNullOrEmpty(data.model.icon)) return;
            const int size = 256;
            string folder = Root + "Resources/Icons/", path = folder + Path.GetFileName(data.model.icon) + ".png";
            Directory.CreateDirectory(folder);
            UnityEngine.SceneManagement.Scene stage = EditorSceneManager.NewPreviewScene();
            var target = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            try
            {
                Camera camera = SceneBuilder.CreateCamera();
                camera.backgroundColor = Color.clear;
                camera.scene = stage;
                camera.targetTexture = target;
                var pivot = new GameObject("Pivot").transform;
                foreach (GameObject go in new[] { camera.gameObject, SceneBuilder.CreateLight().gameObject, pivot.gameObject })
                    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, stage);
                ModelInstance model = ModelBuilder.Build(data, pivot);
                Bounds b = model.LocalBounds();
                model.Root.localPosition = -b.center;
                pivot.position = Vector3.forward * (b.extents.magnitude / Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad) * 0.98f + 0.5f);
                pivot.rotation = Quaternion.Euler(-data.camera.pitch, 0, 0) * Quaternion.Euler(0, data.camera.yaw, 0);
                camera.Render();
                RenderTexture.active = target;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                camera.targetTexture = null;
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(stage);
                target.Release();
            }
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        // ------------------------------------------------------------ builds

        [MenuItem("Unscrew/Build/Windows Test Build")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/Unscrew3D.exe", BuildOptions.Development);

        [MenuItem("Unscrew/Build/Android APK")]
        public static void BuildAndroid() => Build(BuildTarget.Android, "Builds/Android/Unscrew3D.apk", BuildOptions.None);

        static void Build(BuildTarget target, string path, BuildOptions options)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new[] { SceneBuilder.MainPath }, path, target, options);
            string text = $"BUILD {target}: {report.summary.result}, {report.summary.totalErrors} errors, {report.summary.totalSize / 1048576} MB, {path}";
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new BuildFailedException(text);
            Debug.Log(text);
        }
    }
}
