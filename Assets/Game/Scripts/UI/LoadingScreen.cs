using UnityEngine;

namespace Unscrew.Game
{
    /// <summary>Logo and progress bar.</summary>
    public sealed class LoadingScreen : MonoBehaviour
    {
        [Tooltip("Stretches from left to right inside the bar")] [SerializeField] RectTransform fill;
        [Tooltip("Filled part at the very start, so the round ends look right")] [Range(0, 1)] [SerializeField] float emptyFill = 0.08f;
        [Tooltip("Seconds the full bar stays")] [SerializeField] float holdTime = 0.3f;

        public float HoldTime => holdTime;

        public void Show() { gameObject.SetActive(true); SetProgress(0); }
        public void Hide() => gameObject.SetActive(false);
        public void SetProgress(float v) => fill.anchorMax = new Vector2(Mathf.Lerp(emptyFill, 1f, v), fill.anchorMax.y);
    }
}
