using UnityEngine;
using UnityEngine.UI;

namespace Unscrew.Game
{
    /// <summary>Road between two level buttons. Follows both ends, also in edit mode. Width is the height of this rectangle.</summary>
    [RequireComponent(typeof(Image))]
    public sealed class MapRoad : LiveLayout
    {
        public RectTransform from, to;
        [SerializeField] Color passed = new Color(1f, 0.77f, 0.18f), ahead = new Color(1, 1, 1, 0.35f);

        public void Show(bool isPassed) { GetComponent<Image>().color = isPassed ? passed : ahead; Layout(); }

        protected override void Layout()
        {
            if (from == null || to == null) return;
            var rt = (RectTransform)transform;
            Vector2 a = from.anchoredPosition, d = to.anchoredPosition - a;
            rt.anchorMin = from.anchorMin;
            rt.anchorMax = from.anchorMax;
            rt.anchoredPosition = a + d * 0.5f;
            rt.sizeDelta = new Vector2(d.magnitude, rt.sizeDelta.y);
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }
    }
}
