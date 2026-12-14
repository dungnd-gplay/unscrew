using System;
using System.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Unscrew.Game;

namespace Unscrew.EditorTools
{
    /// <summary>Builders used once to lay out the default scene and prefabs. Sizes are in 1080 x 2340 reference pixels.</summary>
    static class Ui
    {
        public static readonly Color Ink = ArtBaker.Hex("#24304F"), Panel = ArtBaker.Hex("#F7F3E9"), Blue = ArtBaker.Hex("#3478F6"),
            Green = ArtBaker.Hex("#35B958"), Red = ArtBaker.Hex("#E5484D"), Navy = ArtBaker.Hex("#2E3A62"), Gold = ArtBaker.Hex("#FFC42E"),
            Shade = new Color(0.1f, 0.13f, 0.24f, 0.75f);

        public static Transform Canvas(string name, int order)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 2340);
            scaler.matchWidthOrHeight = 1; // sizes follow the height, like the 3D camera
            return go.transform;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt.Stretch();
        }

        public static RectTransform Stretch(this RectTransform rt, float margin = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.one * margin; rt.offsetMax = -Vector2.one * margin;
            return rt;
        }

        /// <summary>Fixed size, centered on a point of the parent. y is measured from the top, 0..1.</summary>
        public static RectTransform At(this RectTransform rt, float x, float yFromTop, float width, float height)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(x, 1 - yFromTop);
            rt.pivot = Vector2.one * 0.5f;
            rt.sizeDelta = new Vector2(width, height);
            rt.anchoredPosition = Vector2.zero;
            return rt;
        }

        /// <summary>Part of the parent, as fractions. y is measured from the top.</summary>
        public static RectTransform Span(this RectTransform rt, float left, float right, float top, float bottom)
        {
            rt.anchorMin = new Vector2(left, 1 - bottom);
            rt.anchorMax = new Vector2(right, 1 - top);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static RectTransform Rt(this Component c) => (RectTransform)c.transform;

        public static Image Image(string name, Transform parent, Sprite sprite, Color color, bool blocksTouch = false)
        {
            var img = Rect(name, parent).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = blocksTouch;
            return img;
        }

        /// <summary>One round sprite serves every corner radius: "Pixels Per Unit Multiplier" of the image sets it.</summary>
        public static Image Round(string name, Transform parent, float radius, Color color, bool blocksTouch = false)
        {
            Image img = Image(name, parent, ArtBaker.Rounded, color, blocksTouch);
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = ArtBaker.RoundRadius / radius;
            return img;
        }

        public static Image Icon(string name, string icon, Transform parent)
        {
            Image img = Image(name, parent, ArtBaker.Icon(icon), Color.white);
            img.preserveAspect = true;
            return img;
        }

        public static Text Label(string name, string text, Transform parent, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, bool outline = false)
        {
            var t = Rect(name, parent).gameObject.AddComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontStyle = FontStyle.Bold;
            t.fontSize = size;
            t.text = text;
            t.color = color;
            t.alignment = anchor;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            if (!outline) return t;
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = Ink;
            o.effectDistance = new Vector2(size * 0.05f, -size * 0.05f);
            return t;
        }

        public static ToyButton Button(string name, Transform parent, Color color, float radius = 36)
        {
            Image edge = Round(name, parent, radius, color, true), face = Round("Face", edge.transform, radius, color);
            face.rectTransform.offsetMin = new Vector2(0, 10);
            var b = edge.gameObject.AddComponent<Button>();
            b.targetGraphic = face;
            ColorBlock cb = b.colors;
            cb.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            cb.disabledColor = new Color(0.62f, 0.62f, 0.66f, 0.85f);
            cb.fadeDuration = 0.05f;
            b.colors = cb;
            var toy = edge.gameObject.AddComponent<ToyButton>();
            Set(toy, ("face", face), ("edge", edge), ("color", color));
            toy.SetColor(color);
            return toy;
        }

        public static Transform Face(this ToyButton b) => b.transform.Find("Face");

        /// <summary>Fills in the private inspector fields of a component by name.</summary>
        public static T Set<T>(T target, params (string field, object value)[] values) where T : UnityEngine.Object
        {
            var so = new SerializedObject(target);
            foreach ((string field, object value) in values)
            {
                SerializedProperty p = so.FindProperty(field);
                if (p == null) throw new ArgumentException($"{target.GetType().Name} has no field '{field}'.");
                if (value is IList list)
                {
                    p.arraySize = list.Count;
                    for (int i = 0; i < list.Count; i++) Put(p.GetArrayElementAtIndex(i), list[i]);
                }
                else Put(p, value);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return target;
        }

        static void Put(SerializedProperty p, object value)
        {
            switch (value)
            {
                case UnityEngine.Object o:
                    p.objectReferenceValue = o;
                    if (p.objectReferenceValue == null) throw new ArgumentException($"{p.propertyPath} does not accept a {o.GetType().Name}.");
                    break;
                case float f: p.floatValue = f; break;
                case int i: p.intValue = i; break;
                case Enum e: p.intValue = Convert.ToInt32(e); break;
                case Color c: p.colorValue = c; break;
                case string s: p.stringValue = s; break;
                case BoxView.Painted b:
                    p.FindPropertyRelative("renderer").objectReferenceValue = b.renderer;
                    p.FindPropertyRelative("shade").floatValue = b.shade;
                    break;
                default: throw new ArgumentException("Cannot store " + value);
            }
        }
    }
}
