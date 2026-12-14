using UnityEngine;

namespace Unscrew.Game
{
    /// <summary>Spreads the active children evenly around the middle. Only sets X; height and size stay yours.</summary>
    public sealed class EvenRow : LiveLayout
    {
        [Tooltip("Distance between two children, as a fraction of the width of this rectangle")] [Range(0.02f, 1f)] [SerializeField] float step = 0.2f;

        protected override void Layout() => Arrange();

        public void Arrange()
        {
            int count = 0, i = 0;
            foreach (Transform t in transform) if (t.gameObject.activeSelf) count++;
            foreach (Transform t in transform)
            {
                if (!t.gameObject.activeSelf || !(t is RectTransform rt)) continue;
                float x = 0.5f + (i++ - (count - 1) * 0.5f) * step;
                if (Mathf.Approximately(rt.anchorMin.x, x) && Mathf.Approximately(rt.anchorMax.x, x)) continue;
                rt.anchorMin = new Vector2(x, rt.anchorMin.y);
                rt.anchorMax = new Vector2(x, rt.anchorMax.y);
                rt.anchoredPosition = new Vector2(0, rt.anchoredPosition.y);
            }
        }

        /// <summary>Distance that fills the whole width with a number of children.</summary>
        public void Fill(int count) { step = 1f / count; Arrange(); }
    }
}
