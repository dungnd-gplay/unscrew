using System;
using UnityEngine;
using UnityEngine.UI;

namespace Unscrew.Game
{
    /// <summary>One answer in the window (prefab Prefabs/UI/DialogButton).</summary>
    public sealed class DialogButtonView : MonoBehaviour
    {
        [SerializeField] ToyButton button;
        [SerializeField] Text label;
        [SerializeField] Image icon;
        [Tooltip("The text moves right by this much when there is an icon")] [SerializeField] float indentWithIcon = 90;

        public void Show(string text, Sprite sprite, Color color, bool disabled, Action click)
        {
            label.text = text;
            icon.sprite = sprite;
            icon.gameObject.SetActive(sprite != null);
            label.rectTransform.offsetMin = new Vector2(sprite != null ? indentWithIcon : 0, label.rectTransform.offsetMin.y);
            button.SetColor(color);
            button.Interactable = !disabled;
            button.OnClick(click);
        }
    }
}
