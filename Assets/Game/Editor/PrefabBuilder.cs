using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Unscrew.Core;
using Unscrew.Game;

namespace Unscrew.EditorTools
{
    /// <summary>Creates the default prefabs. A prefab that exists is never touched.</summary>
    static class PrefabBuilder
    {
        const string Folder = "Assets/Game/Prefabs/";

        public static T Load<T>(string name) where T : Object => AssetDatabase.LoadAssetAtPath<T>(Folder + name + ".prefab");

        /// <summary>Linked copy in the open scene: a change of the prefab reaches every copy.</summary>
        public static T Place<T>(string prefab, string name, Transform parent) where T : Component
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(prefab), parent);
            go.name = name;
            return go.GetComponent<T>();
        }

        public static void BuildMissing()
        {
            Directory.CreateDirectory(Folder + "UI");
            Save("Part", Part);
            Save("Screw", Screw);
            Save("Box", Box);
            Save("Slot", Slot);
            Save("TrayHole", TrayHole);
            Save("UI/CoinCounter", CoinCounter);
            Save("UI/ChainNode", ChainNode);
            Save("UI/LevelNode", LevelNode);
            Save("UI/Road", Road);
            Save("UI/ToolButton", ToolButton);
            Save("UI/DialogButton", DialogButton);
        }

        static void Save(string name, System.Func<GameObject> build)
        {
            string path = Folder + name + ".prefab";
            if (File.Exists(path)) return;
            GameObject go = build();
            go.name = Path.GetFileName(name);
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
        }

        // ------------------------------------------------------------ 3D

        /// <summary>Shelf pieces have no collider and cast no shadow.</summary>
        public static MeshRenderer Shape(string name, Transform parent, string mesh, string material, Vector3 position)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.GetComponent<MeshFilter>().sharedMesh = ArtBaker.Mesh(mesh);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = ArtBaker.Material(material);
            r.shadowCastingMode = ShadowCastingMode.Off;
            return r;
        }

        static GameObject Part() => new GameObject("Part", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider), typeof(PartView));
        static GameObject Screw() => new GameObject("Screw", typeof(MeshFilter), typeof(MeshRenderer), typeof(ScrewView));

        static GameObject Box()
        {
            const float w = ArtBaker.W;
            var root = new GameObject("Box");
            MeshRenderer body = Shape("Body", root.transform, "BoxBody", "Box", Vector3.zero);
            MeshRenderer inner = Shape("Inner", root.transform, "BoxInner", "Box", new Vector3(0, 0, -0.036f / w));
            var painted = new System.Collections.Generic.List<BoxView.Painted>
            {
                new BoxView.Painted { renderer = body }, new BoxView.Painted { renderer = inner, shade = 0.35f }
            };
            var holes = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                float a = (90f + 120f * i) * Mathf.Deg2Rad;
                holes[i] = new GameObject("Hole " + (i + 1)).transform;
                holes[i].SetParent(root.transform, false);
                holes[i].localPosition = new Vector3(Mathf.Cos(a) * 0.235f, Mathf.Sin(a) * 0.235f - 0.05f, -0.045f / w);
                holes[i].localRotation = Quaternion.Euler(-90, 0, 0); // screw head toward the camera
                painted.Add(new BoxView.Painted { renderer = Shape("Disc", holes[i], "BoxHole", "Box", Vector3.zero), shade = -0.6f });
            }
            MeshRenderer lid = Shape("Lid", root.transform, "BoxLid", "BoxLid", new Vector3(0, 0, -0.11f / w));
            painted.Add(new BoxView.Painted { renderer = Shape("Plank", lid.transform, "BoxPlank", "Box", new Vector3(0, 0, -0.025f / w)) });
            Ui.Set(root.AddComponent<BoxView>(), ("painted", painted), ("holes", holes), ("lid", lid.transform));
            return root;
        }

        /// <summary>Dark recess that stays visible while no box is in the slot.</summary>
        static GameObject Slot()
        {
            var root = new GameObject("Slot");
            Shape("Bed", root.transform, "SlotBed", "Slot", new Vector3(0, 0, 0.05f / ArtBaker.W));
            return root;
        }

        static GameObject TrayHole()
        {
            var root = new GameObject("TrayHole");
            Shape("Disc", root.transform, "TrayHole", "TrayHole", Vector3.zero);
            return root;
        }

        // ------------------------------------------------------------ UI

        static GameObject CoinCounter()
        {
            Image pill = Ui.Round("Coins", null, 40, Ui.Shade);
            pill.rectTransform.At(0.5f, 0.5f, 290, 80);
            Ui.Icon("Coin", "coin", pill.transform).rectTransform.At(0.12f, 0.5f, 84, 84);
            Ui.Label("Amount", "200", pill.transform, 44, Color.white).rectTransform.At(0.5f, 0.5f, 150, 70);
            ToyButton b = Ui.Button("Add", pill.transform, Ui.Green, 24);
            b.Rt().At(0.88f, 0.5f, 70, 74);
            Ui.Icon("Plus", "plus", b.Face()).rectTransform.Stretch(12);
            return pill.gameObject;
        }

        static GameObject ChainNode()
        {
            RectTransform root = Ui.Rect("ChainNode", null).At(0.5f, 0.5f, 74, 74);
            Image link = Ui.Image("Link", root, null, Ui.Green);
            link.rectTransform.At(0.5f, 0.5f, 110, 12).anchoredPosition = new Vector2(-92, 0);
            Image circle = Ui.Image("Circle", root, ArtBaker.Icon("circle"), Ui.Navy);
            RawImage model = Picture(circle.transform, 4);
            Text number = Ui.Label("Number", "1", circle.transform, 34, Color.white);
            Image skull = Ui.Icon("Skull", "skull", circle.transform), check = Ui.Icon("Check", "check", circle.transform), corner = Ui.Icon("Corner Check", "check", circle.transform);
            skull.rectTransform.At(0.9f, 0.1f, 38, 38);
            check.rectTransform.At(0.5f, 0.5f, 46, 46);
            corner.rectTransform.At(0.9f, 0.9f, 33, 33);
            model.gameObject.SetActive(false);
            skull.gameObject.SetActive(false);
            check.gameObject.SetActive(false);
            corner.gameObject.SetActive(false);
            Ui.Set(root.gameObject.AddComponent<ChainNodeView>(), ("circle", circle), ("link", link), ("model", model), ("skull", skull.gameObject),
                ("check", check.gameObject), ("cornerCheck", corner.gameObject), ("number", number), ("current", Ui.Gold), ("passed", Ui.Green), ("hard", Ui.Red),
                ("ahead", Ui.Navy), ("numberOnCurrent", Ui.Ink), ("linkPassed", Ui.Green));
            return root.gameObject;
        }

        static RawImage Picture(Transform parent, float margin)
        {
            var img = Ui.Rect("Model", parent).Stretch(margin).gameObject.AddComponent<RawImage>();
            img.raycastTarget = false;
            return img;
        }

        static GameObject LevelNode()
        {
            ToyButton node = Ui.Button("LevelNode", null, Ui.Green, 60);
            RectTransform rt = node.Rt().At(0.5f, 0.5f, 200, 200);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0); // positions on the map count from the bottom
            RawImage model = Picture(node.Face(), 22);
            Image locked = Ui.Icon("Lock", "lock", node.Face());
            locked.rectTransform.At(0.5f, 0.5f, 90, 90);
            Image badge = Ui.Image("Passed Badge", node.transform, ArtBaker.Icon("circle"), Ui.Green);
            badge.rectTransform.At(0.94f, 0.06f, 70, 70);
            Ui.Icon("Check", "check", badge.transform).rectTransform.Stretch(12);
            Text number = Ui.Label("Number", "1", node.transform, 52, Color.white, TextAnchor.MiddleCenter, true);
            number.rectTransform.At(0.5f, 0.98f, 120, 70);
            Image tag = Ui.Round("Hard Tag", node.transform, 24, Ui.Red);
            tag.rectTransform.At(0.5f, -0.06f, 190, 66);
            Ui.Label("Text", "HARD", tag.transform, 46, Color.white, TextAnchor.MiddleCenter, true);
            locked.gameObject.SetActive(false);
            badge.gameObject.SetActive(false);
            tag.gameObject.SetActive(false);
            Ui.Set(node.gameObject.AddComponent<LevelNodeView>(), ("button", node), ("model", model), ("lockIcon", locked.gameObject), ("passedBadge", badge.gameObject),
                ("hardTag", tag.gameObject), ("number", number), ("next", Ui.Gold), ("passed", Ui.Green), ("hard", Ui.Red));
            return node.gameObject;
        }

        static GameObject Road()
        {
            Image road = Ui.Round("Road", null, 12, Ui.Gold);
            road.rectTransform.At(0.5f, 1, 300, 26);
            road.gameObject.AddComponent<MapRoad>();
            return road.gameObject;
        }

        static GameObject ToolButton()
        {
            ToyButton b = Ui.Button("ToolButton", null, Ui.Panel, 44);
            b.Rt().At(0.5f, 0.5f, 200, 200);
            Image icon = Ui.Icon("Icon", "drill", b.Face());
            icon.rectTransform.Stretch(26);
            Image badge = Ui.Image("Badge", b.transform, ArtBaker.Icon("circle"), Ui.Green);
            badge.rectTransform.At(0.92f, 0.06f, 72, 72);
            Text count = Ui.Label("Count", "1", badge.transform, 42, Color.white);
            Image plus = Ui.Icon("Plus", "plus", badge.transform);
            plus.rectTransform.Stretch(14);
            plus.gameObject.SetActive(false);
            Ui.Set(b.gameObject.AddComponent<BoosterButtonView>(), ("button", b), ("icon", icon), ("count", count), ("plus", plus.gameObject), ("type", BoosterType.Drill));
            return b.gameObject;
        }

        static GameObject DialogButton()
        {
            ToyButton b = Ui.Button("DialogButton", null, Ui.Blue, 44);
            b.Rt().At(0.5f, 0.5f, 700, 132);
            b.gameObject.AddComponent<LayoutElement>().preferredHeight = 132;
            Image icon = Ui.Icon("Icon", "coin", b.Face());
            icon.rectTransform.At(0.1f, 0.5f, 96, 96);
            Text label = Ui.Label("Label", "Answer", b.Face(), 52, Color.white, TextAnchor.MiddleCenter, true);
            Ui.Set(b.gameObject.AddComponent<DialogButtonView>(), ("button", b), ("label", label), ("icon", icon));
            return b.gameObject;
        }
    }
}
