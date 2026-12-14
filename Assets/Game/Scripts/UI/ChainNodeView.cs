using UnityEngine;
using UnityEngine.UI;

namespace Unscrew.Game
{
    /// <summary>One dot of the level chain at the top of the play screen (prefab Prefabs/UI/ChainNode).</summary>
    public sealed class ChainNodeView : MonoBehaviour
    {
        [SerializeField] Image circle;
        [Tooltip("Line to the dot on the left")] [SerializeField] Image link;
        [Tooltip("Small picture of the model, only on the last dot")] [SerializeField] RawImage model;
        [SerializeField] GameObject skull, check;
        [Tooltip("Used instead of Check when the picture fills the dot")] [SerializeField] GameObject cornerCheck;
        [SerializeField] Text number;

        [Header("Colors")]
        [SerializeField] Color current = new Color(1f, 0.77f, 0.18f);
        [SerializeField] Color passed = new Color(0.21f, 0.73f, 0.35f), hard = new Color(0.9f, 0.28f, 0.3f), ahead = new Color(0.18f, 0.23f, 0.38f);
        [SerializeField] Color numberOnCurrent = new Color(0.14f, 0.19f, 0.31f), numberColor = Color.white;
        [SerializeField] Color linkPassed = new Color(0.21f, 0.73f, 0.35f), linkAhead = new Color(1, 1, 1, 0.3f);

        [Tooltip("Size of the last dot compared to the others")] [SerializeField] float lastScale = 1.4f;

        public void Show(int levelNumber, bool isCurrent, bool isPassed, bool isHard, bool first, bool last, bool linkDone, Texture picture)
        {
            bool showModel = last && picture != null;
            circle.color = isCurrent ? current : isPassed ? passed : isHard ? hard : ahead;
            circle.transform.localScale = Vector3.one * (last ? lastScale : 1f);
            link.gameObject.SetActive(!first);
            link.color = linkDone ? linkPassed : linkAhead;
            model.gameObject.SetActive(showModel);
            model.texture = picture;
            skull.SetActive(isHard);
            check.SetActive(!isHard && isPassed && !showModel);
            cornerCheck.SetActive(!isHard && isPassed && showModel);
            number.gameObject.SetActive(!isHard && !isPassed && !showModel);
            number.text = levelNumber.ToString();
            number.color = isCurrent ? numberOnCurrent : numberColor;
        }
    }
}
