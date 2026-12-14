using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Unscrew.Core;
using Unscrew.Game;

namespace Unscrew.EditorTools
{
    /// <summary>Lays out the default Main and LevelEditor scenes. After that the scenes belong to the person editing them.</summary>
    static class SceneBuilder
    {
        public const string MainPath = "Assets/Game/Scenes/Main.unity", LevelEditorPath = "Assets/Game/Scenes/LevelEditor.unity";

        public static void BuildMain()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera cam = CreateCamera();
            cam.tag = "MainCamera";
            cam.gameObject.AddComponent<AudioListener>();
            CreateLight();
            Background(cam);

            var level = new GameObject("Level").AddComponent<LevelView>();
            var game = new GameObject("Game").AddComponent<GameApp>();
            var input = game.gameObject.AddComponent<InputController>();
            Audio();
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            Transform screens = Ui.Canvas("UI Screens", 0), windows = Ui.Canvas("UI Windows", 10);
            HudView hud = Play(screens, cam, level);
            HomeScreen home = Home(screens);
            LoadingScreen loading = Loading(windows);
            HardIntro hard = Hard(windows);
            WinScreen win = Win(windows);
            Dialog dialog = Window(windows);
            Ui.Set(game, ("loading", loading), ("home", home), ("hud", hud), ("hardIntro", hard), ("win", win), ("dialog", dialog), ("view", level), ("input", input));
            // Only the play screen is visible while editing; the buttons in the inspector of "Game" switch.
            foreach (Component c in new Component[] { home, loading, hard, win, dialog }) c.gameObject.SetActive(false);

            EditorSceneManager.SaveScene(scene, MainPath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainPath, true) };
        }

        public static void BuildLevelEditor()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera cam = CreateCamera();
            cam.tag = "MainCamera";
            cam.transform.SetPositionAndRotation(new Vector3(0, 1.5f, -7), Quaternion.Euler(10, 0, 0));
            CreateLight();
            LevelExporter.ToScene(LevelFiles.Load(LevelFiles.PathOf(LevelFiles.LoadIndex().levels[0])));
            EditorSceneManager.SaveScene(scene, LevelEditorPath);
        }

        // ------------------------------------------------------------ world

        public static Camera CreateCamera()
        {
            var camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.6f, 0.72f, 0.9f);
            camera.fieldOfView = ProjectSetup.FieldOfView;
            camera.nearClipPlane = 1f;
            camera.farClipPlane = 100f;
            return camera;
        }

        public static Light CreateLight()
        {
            var light = new GameObject("Sun").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(42, 28, 0);
            light.intensity = 1f;
            light.color = new Color(1f, 0.97f, 0.91f);
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.75f;
            return light;
        }

        static void Background(Camera cam)
        {
            var canvas = new GameObject("Background", typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 80;
            canvas.sortingOrder = -100;
            Gradient("Gradient", canvas.transform, "#6C8FD6", "#C9DDF2", false);
        }

        static void Gradient(string name, Transform parent, string top, string bottom, bool blocksTouch)
        {
            var g = Ui.Rect(name, parent).gameObject.AddComponent<GradientImage>();
            g.raycastTarget = blocksTouch;
            Ui.Set(g, ("top", ArtBaker.Hex(top)), ("bottom", ArtBaker.Hex(bottom)));
        }

        static void Audio()
        {
            var audio = new GameObject("Audio").AddComponent<FeedbackService>();
            var so = new SerializedObject(audio);
            SerializedProperty list = so.FindProperty("sounds");
            void Add(Sfx id, float volume, float vary, int ms = 0, int strength = 0, int pause = 0)
            {
                SerializedProperty p = list.GetArrayElementAtIndex(list.arraySize++);
                p.FindPropertyRelative("name").stringValue = id.ToString();
                p.FindPropertyRelative("id").intValue = (int)id;
                p.FindPropertyRelative("clip").objectReferenceValue = ArtBaker.Sound(id);
                p.FindPropertyRelative("volume").floatValue = volume;
                p.FindPropertyRelative("pitchVariation").floatValue = vary;
                p.FindPropertyRelative("milliseconds").intValue = ms;
                p.FindPropertyRelative("strength").intValue = strength;
                p.FindPropertyRelative("pause").intValue = pause;
            }
            Add(Sfx.Unscrew, 0.8f, 0.05f, 12, 70);
            Add(Sfx.Land, 0.7f, 0.04f);
            Add(Sfx.Blocked, 1f, 0, 18, 110, 60);
            foreach (Sfx fall in new[] { Sfx.FallWood, Sfx.FallMetal, Sfx.FallPlastic, Sfx.FallGlass }) Add(fall, 0.9f, 0.06f, 30, 140);
            Add(Sfx.Ting, 0.9f, 0, 15, 90);
            Add(Sfx.Warning, 0.7f, 0);
            Add(Sfx.Button, 0.7f, 0);
            Add(Sfx.Drum, 1f, 0, 40, 150);
            Add(Sfx.Win, 1f, 0, 90, 255);
            Add(Sfx.Lose, 1f, 0);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------ play screen

        static (Text, ToyButton) Coins(Transform parent, float x, float y)
        {
            Image pill = PrefabBuilder.Place<Image>("UI/CoinCounter", "Coins", parent);
            pill.rectTransform.At(x, y, 290, 80);
            return (pill.transform.Find("Amount").GetComponent<Text>(), pill.GetComponentInChildren<ToyButton>());
        }

        static HudView Play(Transform canvas, Camera cam, LevelView level)
        {
            RectTransform root = Ui.Rect("Play", canvas);
            var hud = root.gameObject.AddComponent<HudView>();
            RectTransform column = Ui.Rect("Column", root);
            column.gameObject.AddComponent<SafeColumn>();

            RectTransform bar = Ui.Rect("Top Bar", column).Span(0, 1, 0, 0.05f);
            ToyButton pause = Ui.Button("Pause", bar, Ui.Blue, 30);
            pause.Rt().At(0.08f, 0.5f, 100, 100);
            Ui.Icon("Icon", "pause", pause.Face()).rectTransform.Stretch(16);
            Text title = Ui.Label("Title", "Level 1", bar, 58, Color.white, TextAnchor.MiddleCenter, true);
            title.rectTransform.At(0.5f, 0.5f, 400, 90);
            (Text coins, ToyButton coinsPlus) = Coins(bar, 0.83f, 0.5f);

            EvenRow chainRow = Row("Level Chain", column, 0.05f, 0.10f, 0.17f);
            var chain = new ChainNodeView[5];
            for (int i = 0; i < chain.Length; i++) 
            {
                chain[i] = PrefabBuilder.Place<ChainNodeView>("UI/ChainNode", "Node " + (i + 1), chainRow.transform);
                chain[i].transform.Find("Circle/Number").GetComponent<Text>().text = (i + 1).ToString();
            }
            chain[0].transform.Find("Link").gameObject.SetActive(false);

            EvenRow slotRow = Row("Box Area", column, 0.10f, 0.24f, 0.25f);
            slotRow.Rt().Span(0.02f, 0.98f, 0.10f, 0.24f);
            var unlock = new ToyButton[4];
            for (int i = 0; i < unlock.Length; i++)
            {
                RectTransform cell = Ui.Rect("Slot " + (i + 1), slotRow.transform).At(0.5f, 0.5f, 104, 110);
                unlock[i] = Ui.Button("Unlock", cell, Ui.Green, 30);
                Ui.Icon("Plus", "plus", unlock[i].Face()).rectTransform.Stretch(14);
                unlock[i].gameObject.SetActive(i >= 2);
            }

            RectTransform trayArea = Ui.Rect("Tray Area", column).Span(0.09f, 0.91f, 0.24f, 0.28f);
            ToyButton trayPlus = Ui.Button("Tray Plus", column, Ui.Green, 24);
            trayPlus.Rt().At(0.055f, 0.26f, 74, 78);
            Ui.Icon("Plus", "plus", trayPlus.Face()).rectTransform.Stretch(10);

            RectTransform counterRow = Ui.Rect("Counters", column).Span(0, 1, 0.28f, 0.32f);
            Ui.Icon("Screw Icon", "screw", counterRow).rectTransform.At(0.07f, 0.5f, 64, 64);
            Text counter = Ui.Label("Screw Count", "0/0", counterRow, 48, Color.white, TextAnchor.MiddleLeft, true);
            counter.rectTransform.At(0.24f, 0.5f, 260, 70);
            (RectTransform sideTray, Text sideTrayCount) = Pocket("Side Tray", "tray", 0.70f, counterRow);
            (RectTransform basket, Text basketCount) = Pocket("Basket", "basket", 0.88f, counterRow);

            RectTransform modelArea = Ui.Rect("Model Area", column).Span(0, 1, 0.32f, 0.85f);
            ToyButton aim = Ui.Button("Aim", column, Ui.Navy, 40);
            aim.Rt().At(0.07f, 0.40f, 100, 100);
            Ui.Icon("Icon", "target", aim.Face()).rectTransform.Stretch(16);
            Slider zoom = Zoom(column);

            EvenRow toolRow = Row("Tools", column, 0.87f, 0.97f, 0.235f);
            var types = new[] { BoosterType.Drill, BoosterType.Broom, BoosterType.Hammer, BoosterType.Magnet };
            BoosterButtonView[] tools = types.Select(t =>
            {
                BoosterButtonView b = PrefabBuilder.Place<BoosterButtonView>("UI/ToolButton", t.ToString(), toolRow.transform);
                b.transform.Find("Face/Icon").GetComponent<Image>().sprite = ArtBaker.Icon(t.ToString().ToLowerInvariant());
                return Ui.Set(b, ("type", t));
            }).ToArray();

            Image banner = Ui.Round("Banner", column, 40, new Color(0.1f, 0.13f, 0.24f, 0.88f));
            banner.rectTransform.At(0.5f, 0.82f, 860, 100);
            Text bannerText = Ui.Label("Text", "Tap a spot on the model", banner.transform, 42, Color.white);
            banner.gameObject.SetActive(false);

            RectTransform hand = Ui.Icon("Hand", "hand", root).rectTransform.At(0.5f, 0.5f, 170, 170);
            hand.pivot = new Vector2(0.45f, 0.9f);
            hand.gameObject.SetActive(false);

            Ui.Set(hud, ("pauseButton", pause), ("title", title), ("coins", coins), ("coinsButton", coinsPlus), ("chain", chain), ("chainRow", chainRow),
                ("slotButtons", unlock), ("slotRow", slotRow), ("trayPlusButton", trayPlus), ("screwCounter", counter),
                ("sideTray", sideTray.gameObject), ("basket", basket.gameObject), ("sideTrayCount", sideTrayCount), ("basketCount", basketCount),
                ("aimButton", aim), ("zoomSlider", zoom), ("tools", tools), ("toolRow", toolRow), ("banner", banner.gameObject), ("bannerText", bannerText), ("hand", hand));

            // The shelf is a child of the camera, so it stays in front when the camera moves.
            var boxes = new GameObject("Box Bar").AddComponent<BoxBarView>();
            boxes.transform.SetParent(cam.transform, false);
            var slots = new Transform[4];
            for (int i = 0; i < slots.Length; i++) slots[i] = PrefabBuilder.Place<Transform>("Slot", "Slot " + (i + 1), boxes.transform);
            Ui.Set(boxes, ("cam", cam), ("area", slotRow.Rt()), ("boxPrefab", PrefabBuilder.Load<BoxView>("Box")), ("slots", slots));

            var buffer = new GameObject("Tray").AddComponent<BufferView>();
            buffer.transform.SetParent(cam.transform, false);
            Transform plate = PrefabBuilder.Shape("Plate", buffer.transform, "TrayPlate", "TrayPlate", new Vector3(0, 0, 0.03f)).transform;
            var holes = new Transform[7];
            for (int i = 0; i < holes.Length; i++) holes[i] = PrefabBuilder.Place<Transform>("TrayHole", "Hole " + (i + 1), buffer.transform);
            Ui.Set(buffer, ("cam", cam), ("area", trayArea), ("sideTrayIcon", sideTray), ("basketIcon", basket), ("plate", plate), ("holes", holes),
                ("sideTray", Point("Side Tray Point", buffer.transform)), ("basket", Point("Basket Point", buffer.transform)));
            Ui.Set(level, ("cam", cam), ("area", modelArea), ("boxes", boxes), ("buffer", buffer));
            return hud;
        }

        static Transform Point(string name, Transform parent)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static EvenRow Row(string name, Transform parent, float top, float bottom, float step) =>
            Ui.Set(Ui.Rect(name, parent).Span(0, 1, top, bottom).gameObject.AddComponent<EvenRow>(), ("step", step));

        static (RectTransform, Text) Pocket(string name, string icon, float x, Transform parent)
        {
            RectTransform root = Ui.Rect(name, parent).At(x, 0.5f, 110, 90);
            Ui.Icon("Icon", icon, root);
            Text t = Ui.Label("Count", "0", root, 40, Color.white, TextAnchor.LowerRight, true);
            t.rectTransform.offsetMin = new Vector2(0, -8);
            return (root, t);
        }

        static Slider Zoom(Transform column)
        {
            RectTransform root = Ui.Rect("Zoom", column).At(0.07f, 0.545f, 60, 460);
            Image track = Ui.Round("Track", root, 12, new Color(0.1f, 0.13f, 0.24f, 0.6f), true);
            track.rectTransform.offsetMin = new Vector2(18, 0);
            track.rectTransform.offsetMax = new Vector2(-18, 0);
            RectTransform area = Ui.Rect("Knob Area", root);
            area.offsetMin = new Vector2(0, 36);
            area.offsetMax = new Vector2(0, -36);
            Image knob = Ui.Image("Knob", area, ArtBaker.Icon("circle"), Color.white, true);
            knob.rectTransform.sizeDelta = new Vector2(16, 76);
            var zoom = root.gameObject.AddComponent<Slider>();
            zoom.direction = Slider.Direction.BottomToTop;
            zoom.handleRect = knob.rectTransform;
            zoom.targetGraphic = knob;
            zoom.SetValueWithoutNotify(0.2f);
            return zoom;
        }

        // ------------------------------------------------------------ other screens

        static HomeScreen Home(Transform canvas)
        {
            RectTransform root = Ui.Rect("Home", canvas);
            var home = root.gameObject.AddComponent<HomeScreen>();
            Gradient("Background", root, "#7CC4F2", "#3B5BA9", true);

            // The clear image gives the scroll view something to catch drags between the buttons.
            RectTransform view = Ui.Image("Map", root, null, Color.clear, true).rectTransform;
            view.gameObject.AddComponent<RectMask2D>();
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            RectTransform content = Ui.Rect("Content", view);
            content.anchorMin = new Vector2(0, 0);
            content.anchorMax = new Vector2(1, 0);
            content.pivot = new Vector2(0.5f, 0);
            scroll.horizontal = false;
            scroll.content = content;
            scroll.viewport = view;

            string[] levels = LevelFiles.LoadIndex().levels;
            var nodes = new List<LevelNodeView>();
            var roads = new List<MapRoad>();
            for (int i = 0; i < levels.Length - 1; i++) roads.Add(PrefabBuilder.Place<MapRoad>("UI/Road", "Road " + (i + 1), content)); // under the buttons
            for (int i = 0; i < levels.Length; i++)
            {
                LevelNodeView n = PrefabBuilder.Place<LevelNodeView>("UI/LevelNode", "Level " + (i + 1), content);
                n.Rect.anchoredPosition = new Vector2(Mathf.Round(Mathf.Sin(i * 1.15f) * 230), 520 + 330 * i);
                n.transform.Find("Number").GetComponent<Text>().text = (i + 1).ToString();
                n.transform.Find("Face/Model").GetComponent<RawImage>().texture = Resources.Load<Texture2D>("Icons/" + levels[i]);
                nodes.Add(n);
            }
            for (int i = 0; i < roads.Count; i++) { roads[i].from = nodes[i].Rect; roads[i].to = nodes[i + 1].Rect; }
            content.sizeDelta = new Vector2(0, nodes[nodes.Count - 1].Rect.anchoredPosition.y + 320);

            RectTransform column = Ui.Rect("Column", root);
            column.gameObject.AddComponent<SafeColumn>();
            Image header = Ui.Image("Header", column, null, new Color(0.13f, 0.2f, 0.42f, 0.85f), true);
            header.rectTransform.Span(0, 1, 0, 0.07f);
            header.rectTransform.offsetMin = new Vector2(-2000, 0); // also covers the notch and the sides on tablets
            header.rectTransform.offsetMax = new Vector2(2000, 200);
            Ui.Label("Logo", "UNSCREW 3D", column, 64, Color.white, TextAnchor.MiddleLeft, true).rectTransform.At(0.28f, 0.035f, 480, 90);
            (Text coins, ToyButton coinsPlus) = Coins(column, 0.82f, 0.035f);
            ToyButton play = Ui.Button("Play", column, Ui.Green, 60);
            play.Rt().At(0.5f, 0.92f, 560, 190);
            Text label = Ui.Label("Text", "PLAY\n<size=44>Level 1</size>", play.Face(), 70, Color.white, TextAnchor.MiddleCenter, true);

            return Ui.Set(home, ("coins", coins), ("coinsButton", coinsPlus), ("playButton", play), ("playLabel", label), ("scroll", scroll), ("nodes", nodes), ("roads", roads),
                ("nodePrefab", PrefabBuilder.Load<LevelNodeView>("UI/LevelNode")), ("roadPrefab", PrefabBuilder.Load<MapRoad>("UI/Road")));
        }

        static LoadingScreen Loading(Transform canvas)
        {
            Image root = Ui.Image("Loading", canvas, null, Ui.Navy, true);
            Ui.Icon("Screw", "screw", root.transform).rectTransform.At(0.5f, 0.30f, 260, 260);
            Ui.Label("Logo", "UNSCREW 3D", root.transform, 130, Color.white, TextAnchor.MiddleCenter, true).rectTransform.At(0.5f, 0.42f, 900, 200);
            Image bar = Ui.Round("Bar", root.transform, 24, new Color(0, 0, 0, 0.35f));
            bar.rectTransform.At(0.5f, 0.75f, 720, 56);
            Image fill = Ui.Round("Fill", bar.transform, 24, Ui.Gold);
            fill.rectTransform.anchorMax = new Vector2(0.6f, 1);
            return Ui.Set(root.gameObject.AddComponent<LoadingScreen>(), ("fill", fill.rectTransform));
        }

        static HardIntro Hard(Transform canvas)
        {
            Image root = Ui.Image("Hard Level", canvas, null, new Color(0.1f, 0.02f, 0.05f, 0.75f), true);
            Ui.Image("Border", root.transform, ArtBaker.Frame, Ui.Red);
            RectTransform card = Ui.Rect("Card", root.transform);
            Ui.Icon("Skull", "skull", card).rectTransform.At(0.5f, 0.42f, 320, 320);
            Ui.Label("Text", "Hard Level", card, 130, ArtBaker.Hex("#FF6A6A"), TextAnchor.MiddleCenter, true).rectTransform.At(0.5f, 0.55f, 900, 200);
            return Ui.Set(root.gameObject.AddComponent<HardIntro>(), ("card", card));
        }

        static WinScreen Win(Transform canvas)
        {
            Image root = Ui.Image("Win", canvas, null, new Color(0.06f, 0.08f, 0.18f, 0.72f), true);
            Image paper = Ui.Image("Paper Sample", Ui.Rect("Confetti", root.transform), null, Ui.Red);
            paper.rectTransform.At(0.5f, 0.2f, 26, 36);
            paper.gameObject.SetActive(false);
            RectTransform card = Ui.Rect("Card", root.transform);
            Ui.Label("Title", "NICE", card, 260, Ui.Gold, TextAnchor.MiddleCenter, true).rectTransform.At(0.5f, 0.38f, 900, 320);
            Image pill = Ui.Round("Reward", card, 60, new Color(0, 0, 0, 0.4f));
            pill.rectTransform.At(0.5f, 0.52f, 380, 130);
            Ui.Icon("Coin", "coin", pill.transform).rectTransform.At(0.25f, 0.5f, 110, 110);
            Text reward = Ui.Label("Amount", "+10", pill.transform, 84, Color.white, TextAnchor.MiddleCenter, true);
            reward.rectTransform.At(0.64f, 0.5f, 200, 110);
            ToyButton next = Ui.Button("Continue", card, Ui.Green, 60);
            next.Rt().At(0.5f, 0.68f, 560, 170);
            Ui.Label("Text", "Continue", next.Face(), 70, Color.white, TextAnchor.MiddleCenter, true);
            return Ui.Set(root.gameObject.AddComponent<WinScreen>(), ("card", card), ("reward", reward), ("continueButton", next), ("paper", paper));
        }

        static Dialog Window(Transform canvas)
        {
            Image dim = Ui.Image("Dialog", canvas, null, new Color(0.06f, 0.08f, 0.18f, 0.7f), true);
            Image card = Ui.Round("Card", dim.transform, 60, Ui.Panel, true);
            card.rectTransform.At(0.5f, 0.5f, 860, 900);
            var column = card.gameObject.AddComponent<VerticalLayoutGroup>();
            column.padding = new RectOffset(80, 80, 55, 60);
            column.spacing = 28;
            column.childAlignment = TextAnchor.UpperCenter;
            column.childControlWidth = column.childControlHeight = true;
            column.childForceExpandHeight = false;
            card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Text title = Ui.Label("Title", "Title", card.transform, 72, Ui.Ink);
            title.gameObject.AddComponent<LayoutElement>().minHeight = 90;
            Image icon = Ui.Icon("Icon", "hammer", card.transform);
            icon.gameObject.AddComponent<LayoutElement>().preferredHeight = 200;
            Text body = Ui.Label("Body", "Text that explains\nwhat this is about.", card.transform, 44, Ui.Navy);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.lineSpacing = 1.1f;
            var list = Ui.Rect("Answers", card.transform).gameObject.AddComponent<VerticalLayoutGroup>();
            list.spacing = 20;
            list.childControlWidth = list.childControlHeight = true;
            list.childForceExpandHeight = false;
            var buttons = new List<DialogButtonView>();
            for (int i = 0; i < 6; i++)
            {
                buttons.Add(PrefabBuilder.Place<DialogButtonView>("UI/DialogButton", "Answer " + (i + 1), list.transform));
                buttons[i].gameObject.SetActive(i < 2);
            }
            return Ui.Set(dim.gameObject.AddComponent<Dialog>(), ("card", card.rectTransform), ("title", title), ("body", body), ("icon", icon), ("buttons", buttons));
        }
    }
}
