using System.Collections;
using UnityEngine;

namespace Unscrew.Game
{
    /// <summary>"Hard Level" card with a red border before a hard level.</summary>
    public sealed class HardIntro : MonoBehaviour
    {
        [Tooltip("This part pops in")] [SerializeField] RectTransform card;
        [SerializeField] float popTime = 0.3f, holdTime = 1.2f;

        public IEnumerator Play()
        {
            gameObject.SetActive(true);
            FeedbackService.HardIntro();
            yield return UiKit.Pop(card, popTime);
            yield return new WaitForSecondsRealtime(holdTime);
            Hide();
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
