using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using Unscrew.Core;
using Unscrew.Game;

namespace Unscrew.EditorTools
{
    /// <summary>Names of all levels for drop-down lists, and "play this level" from any scene.</summary>
    [InitializeOnLoad]
    static class LevelPicker
    {
        static LevelPicker() => EditorApplication.playModeStateChanged += s =>
        {
            // Only "Play this level" borrows the start scene. The normal Play button keeps playing the open scene.
            if (s == PlayModeStateChange.EnteredEditMode) EditorSceneManager.playModeStartScene = null;
        };

        public static string[] Ids => File.Exists(LevelFiles.PathOf("index")) ? LevelFiles.LoadIndex().levels : new string[0];

        public static int Popup(string label, int index, string[] ids) =>
            EditorGUILayout.Popup(label, Mathf.Clamp(index, 0, Mathf.Max(0, ids.Length - 1)), ids.Select((id, i) => $"{i + 1}:  {id}").ToArray());

        public static void Play(string id)
        {
            SessionState.SetString(GameApp.TestLevelKey, id);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(SceneBuilder.MainPath);
            EditorApplication.EnterPlaymode();
        }
    }

    /// <summary>"Game" object: quick tests, which screen is visible, level order and the whole GameConfig.</summary>
    [CustomEditor(typeof(GameApp))]
    sealed class GameAppEditor : Editor
    {
        static readonly (string field, string label)[] Screens =
            { ("hud", "Play"), ("home", "Home"), ("loading", "Loading"), ("hardIntro", "Hard Level"), ("win", "Win"), ("dialog", "Dialog") };
        static int level;
        static bool showOrder, showConfig = true;
        Editor config;
        ReorderableList order;

        void OnDisable() { if (config != null) DestroyImmediate(config); }

        public override void OnInspectorGUI()
        {
            var app = (GameApp)target;
            string[] ids = LevelPicker.Ids;
            EditorGUILayout.LabelField("Test", EditorStyles.boldLabel);
            level = LevelPicker.Popup("Level", level, ids);
            using (new EditorGUI.DisabledScope(ids.Length == 0))
            if (GUILayout.Button("Play this level"))
            {
                if (!Application.isPlaying) LevelPicker.Play(ids[level]);
                else if (app.IsReady) app.StartLevel(app.Library.Levels.FindIndex(l => l.id == ids[level]));
            }
            using (new EditorGUI.DisabledScope(Application.isPlaying))
            if (GUILayout.Button("Delete saved progress and coins")) ProgressStore.Delete();

            if (!Application.isPlaying)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Show in the scene while editing", EditorStyles.boldLabel);
                using (new EditorGUILayout.HorizontalScope())
                foreach ((string field, string label) in Screens)
                {
                    var screen = (Component)serializedObject.FindProperty(field).objectReferenceValue;
                    if (screen == null) continue;
                    if (GUILayout.Toggle(screen.gameObject.activeSelf, label, EditorStyles.miniButton) != screen.gameObject.activeSelf) ShowOnly(screen);
                }
                EditorGUILayout.HelpBox("The game itself picks the right screen. This only changes what you see while editing.", MessageType.None);
            }

            EditorGUILayout.Space();
            DrawDefaultInspector();

            EditorGUILayout.Space();
            if (!Application.isPlaying && (showOrder = EditorGUILayout.Foldout(showOrder, "Level order", true))) DrawOrder(ids);
            showConfig = EditorGUILayout.Foldout(showConfig, "Colors, tools, prices and texts (Resources/GameConfig)", true);
            if (!showConfig) return;
            CreateCachedEditor(GameConfig.Current, null, ref config);
            using (new EditorGUI.IndentLevelScope()) config.OnInspectorGUI();
        }

        void ShowOnly(Component chosen)
        {
            foreach ((string field, _) in Screens)
            {
                var screen = (Component)serializedObject.FindProperty(field).objectReferenceValue;
                if (screen == null) continue;
                Undo.RecordObject(screen.gameObject, "Show screen");
                screen.gameObject.SetActive(screen == chosen);
            }
            Selection.activeGameObject = chosen.gameObject;
        }

        void DrawOrder(string[] ids)
        {
            if (order == null || !order.list.Cast<string>().OrderBy(x => x).SequenceEqual(ids.OrderBy(x => x)))
            {
                order = new ReorderableList(ids.ToList(), typeof(string), true, false, false, false);
                order.drawElementCallback = (r, i, _, __) => EditorGUI.LabelField(r, $"{i + 1}:  {order.list[i]}");
                order.onReorderCallback = l => LevelFiles.SaveOrder(l.list.Cast<string>().ToArray());
            }
            order.DoLayoutList();
        }
    }

    /// <summary>"Level" object: shows a model in edit mode, exactly where the game will put it.</summary>
    [CustomEditor(typeof(LevelView))]
    sealed class LevelViewEditor : Editor
    {
        static int level;
        static GameObject preview;

        public override void OnInspectorGUI()
        {
            if (!Application.isPlaying)
            {
                string[] ids = LevelPicker.Ids;
                EditorGUILayout.LabelField("Preview while editing (not saved)", EditorStyles.boldLabel);
                EditorGUI.BeginChangeCheck();
                level = LevelPicker.Popup("Level", level, ids);
                bool changed = EditorGUI.EndChangeCheck() && preview != null;
                using (new EditorGUILayout.HorizontalScope())
                {
                    if ((GUILayout.Button(preview == null ? "Show model" : "Refresh") || changed) && ids.Length > 0)
                    {
                        Hide();
                        preview = ((LevelView)target).BuildPreview(LevelFiles.Load(LevelFiles.PathOf(ids[level])));
                        foreach (Transform t in preview.GetComponentsInChildren<Transform>()) t.gameObject.hideFlags = HideFlags.DontSave;
                    }
                    using (new EditorGUI.DisabledScope(preview == null)) if (GUILayout.Button("Hide")) Hide();
                }
                EditorGUILayout.Space();
            }
            DrawDefaultInspector();
        }

        static void Hide() { if (preview != null) DestroyImmediate(preview); }

        [InitializeOnLoadMethod]
        static void HideBeforePlay() => EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.ExitingEditMode) Hide(); };
    }

    /// <summary>Root of a level in the LevelEditor scene: load, add pieces, check, save, play.</summary>
    [CustomEditor(typeof(LevelAuthoring))]
    sealed class LevelAuthoringEditor : Editor
    {
        string result;
        MessageType resultType;

        public override void OnInspectorGUI()
        {
            var root = (LevelAuthoring)target;
            string[] ids = LevelPicker.Ids;

            EditorGUILayout.LabelField("Open another level", EditorStyles.boldLabel);
            int now = Array.IndexOf(ids, root.header.id), pick = EditorGUILayout.Popup("Level", now, ids);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Reload from file") && now >= 0 && Sure()) { Open(root, ids[now]); return; }
                if (GUILayout.Button("New level") && Sure()) { Replace(root, LevelExporter.CreateNew()); return; }
            }
            if (pick != now && pick >= 0 && Sure()) { Open(root, ids[pick]); return; }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Add", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Part")) LevelExporter.AddPart(root);
                if (GUILayout.Button("Screw")) LevelExporter.AddScrew(root);
            }
            EditorGUILayout.HelpBox("Move and turn pieces with the normal tools. Duplicate with Ctrl+D. Yellow line of a screw = direction it comes out. " +
                "The object name is the id, so every name must be different. Each color needs a multiple of 3 screws.", MessageType.None);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Finish", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Check")) Report(LevelValidator.Check(LevelExporter.FromScene(root)), "Checked, not saved.");
                if (GUILayout.Button("Save")) Save(root);
                if (GUILayout.Button("Save and play") && Save(root)) { LevelPicker.Play(root.header.id); return; }
            }
            if (result != null) EditorGUILayout.HelpBox(result, resultType);

            EditorGUILayout.Space();
            serializedObject.Update();
            SerializedProperty header = serializedObject.FindProperty("header"), p = header.Copy(), end = header.GetEndProperty();
            for (bool enter = true; p.NextVisible(enter) && !SerializedProperty.EqualContents(p, end); enter = false)
                // Parts and screws are the child objects; the stored solution is written by Save.
                if (p.name != "parts" && p.name != "screws" && p.name != "schemaVersion") EditorGUILayout.PropertyField(p, true);
            serializedObject.ApplyModifiedProperties();
        }

        bool Save(LevelAuthoring root)
        {
            LevelValidator.Report report = LevelExporter.Save(root);
            Report(report, report.HasErrors ? "NOT SAVED. Fix the errors first." : $"Saved {root.header.id}.");
            return !report.HasErrors;
        }

        void Report(LevelValidator.Report report, string title)
        {
            result = title + "\n\n" + report;
            resultType = report.HasErrors ? MessageType.Error : MessageType.Info;
        }

        static bool Sure() => EditorUtility.DisplayDialog("Open level", "Changes since the last Save of the open level are lost.", "Continue", "Cancel");

        static void Open(LevelAuthoring old, string id) => Replace(old, LevelExporter.ToScene(LevelFiles.Load(LevelFiles.PathOf(id))));

        static void Replace(LevelAuthoring old, LevelAuthoring fresh)
        {
            Undo.DestroyObjectImmediate(old.gameObject);
            Undo.RegisterCreatedObjectUndo(fresh.gameObject, "Open level");
            Selection.activeGameObject = fresh.gameObject;
            EditorSceneManager.MarkSceneDirty(fresh.gameObject.scene);
            GUIUtility.ExitGUI();
        }
    }

    [CustomPropertyDrawer(typeof(PartColorAttribute))]
    [CustomPropertyDrawer(typeof(ScrewColorAttribute))]
    sealed class ColorNameDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect r, SerializedProperty p, GUIContent label)
        {
            GameConfig cfg = GameConfig.Current;
            var names = new List<string>();
            if (attribute is PartColorAttribute) names.AddRange(cfg.partColors.Select(c => c.name));
            names.AddRange(cfg.screwColors.Select(c => c.name));
            if (!names.Contains(p.stringValue)) names.Insert(0, p.stringValue);
            Color color = attribute is PartColorAttribute ? cfg.PartColor(p.stringValue) : cfg.ScrewColor(p.stringValue);
            var swatch = new Rect(r.xMax - 40, r.y + 1, 40, r.height - 2);
            r.width -= 44;
            EditorGUI.BeginProperty(r, label, p);
            EditorGUI.BeginChangeCheck();
            EditorGUI.showMixedValue = p.hasMultipleDifferentValues;
            int i = EditorGUI.Popup(r, label, names.IndexOf(p.stringValue), names.Select(n => new GUIContent(n)).ToArray());
            EditorGUI.showMixedValue = false;
            if (EditorGUI.EndChangeCheck()) p.stringValue = names[i];
            EditorGUI.EndProperty();
            EditorGUI.DrawRect(swatch, color);
        }
    }
}
