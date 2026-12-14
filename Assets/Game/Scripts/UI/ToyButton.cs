using System;
using UnityEngine;
using UnityEngine.UI;

namespace Unscrew.Game
{
    /// <summary>Chunky button: a face on a darker edge. Change "Color" here; both images follow.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class ToyButton : MonoBehaviour
    {
        [SerializeField] Color color = Color.white;
        [Tooltip("How much darker the edge is")] [Range(0, 1)] [SerializeField] float edgeDarkness = 0.28f;
        [SerializeField] Graphic face;
        [SerializeField] Graphic edge;
        [Tooltip("Play the Button sound of the Audio object")] [SerializeField] bool clickSound = true;

        Button button;
        Button Button => button != null ? button : button = GetComponent<Button>();
        public bool Interactable { set => Button.interactable = value; }

        public void SetColor(Color c)
        {
            color = c;
            if (face != null) face.color = c;
            if (edge != null) { Color e = Color.Lerp(c, Color.black, edgeDarkness); e.a = c.a; edge.color = e; }
        }

        /// <summary>Sets what a click does, instead of adding one more action.</summary>
        public void OnClick(Action action)
        {
            Button.onClick.RemoveAllListeners();
            Button.onClick.AddListener(() =>
            {
                if (clickSound) FeedbackService.Button();
                action?.Invoke();
            });
        }

#if UNITY_EDITOR
        void OnValidate() => SetColor(color);
#endif
    }
}
