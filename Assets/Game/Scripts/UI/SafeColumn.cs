using UnityEngine;

namespace Unscrew.Game
{
    /// <summary>
    /// Fits this rectangle into the part of the screen without notch or home bar, and keeps it narrow on tablets.
    /// Everything inside is placed relative to it.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeColumn : LiveLayout
    {
        [Tooltip("Widest shape allowed, width divided by height. 0 = always the full width")] [SerializeField] float maxAspect = 0.6f;
        DrivenRectTransformTracker tracker;
        Rect safe = new Rect(0, 0, 1, 1);

        protected override void OnEnable()
        {
            tracker.Add(this, (RectTransform)transform, DrivenTransformProperties.Anchors | DrivenTransformProperties.SizeDelta | DrivenTransformProperties.AnchoredPosition);
            base.OnEnable();
        }

        protected override void OnDisable() { tracker.Clear(); base.OnDisable(); }

        protected override void Layout()
        {
            var rt = (RectTransform)transform;
            Rect screen = ((RectTransform)rt.parent).rect;
            if (screen.width < 1 || screen.height < 1) return;
            if (ScreenIsGame())
            {
                Rect s = Screen.safeArea;
                safe = Rect.MinMaxRect(Mathf.Clamp01(s.xMin / Screen.width), Mathf.Clamp01(s.yMin / Screen.height), Mathf.Clamp01(s.xMax / Screen.width), Mathf.Clamp01(s.yMax / Screen.height));
                if (safe.width <= 0 || safe.height <= 0) safe = new Rect(0, 0, 1, 1);
            }
            float half = safe.width * 0.5f;
            if (maxAspect > 0) half = Mathf.Min(half, safe.height * screen.height * maxAspect / screen.width * 0.5f);
            rt.anchorMin = new Vector2(safe.center.x - half, safe.yMin);
            rt.anchorMax = new Vector2(safe.center.x + half, safe.yMax);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// <summary>While editing, "Screen" may describe the Inspector or another window instead of the Game view.</summary>
        bool ScreenIsGame()
        {
            if (Application.isPlaying) return Screen.width > 0 && Screen.height > 0;
            Canvas canvas = GetComponentInParent<Canvas>(true);
            return canvas != null && canvas.rootCanvas.pixelRect.size == new Vector2(Screen.width, Screen.height);
        }
    }
}
