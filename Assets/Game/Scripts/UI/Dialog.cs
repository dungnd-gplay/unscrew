using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Unscrew.Game
{
    /// <summary>One window for every question: pause, buy, tray full, lose, new tool. Its height follows the content.</summary>
    public sealed class Dialog : MonoBehaviour
    {
        public enum Style { Good, Info, Quiet, Attention, Danger }

        public struct Option
        {
            public string Label;
            public Sprite Icon;
            public Style Style;
            public bool Disabled;
            public Action Click;
        }

        [SerializeField] RectTransform card;
        [SerializeField] Text title, body;
        [SerializeField] Image icon;
        [Tooltip("From top to bottom. More answers copy the last one")] [SerializeField] List<DialogButtonView> buttons = new List<DialogButtonView>();
        [SerializeField] float popTime = 0.22f;

        [Header("Button colors")]
        [SerializeField] Color good = new Color(0.21f, 0.73f, 0.35f);
        [SerializeField] Color info = new Color(0.2f, 0.47f, 0.96f), quiet = new Color(0.54f, 0.58f, 0.66f);
        [SerializeField] Color attention = new Color(1f, 0.77f, 0.18f), danger = new Color(0.9f, 0.28f, 0.3f);

        public bool IsOpen => gameObject.activeSelf;

        public void Close() => gameObject.SetActive(false);

        public void Show(string titleText, string bodyText, Sprite picture, params Option[] options)
        {
            gameObject.SetActive(true);
            title.text = titleText;
            body.text = bodyText ?? "";
            body.gameObject.SetActive(!string.IsNullOrEmpty(bodyText));
            icon.sprite = picture;
            icon.gameObject.SetActive(picture != null);
            while (buttons.Count < options.Length) buttons.Add(Instantiate(buttons[buttons.Count - 1], buttons[buttons.Count - 1].transform.parent));
            for (int i = 0; i < buttons.Count; i++)
            {
                buttons[i].gameObject.SetActive(i < options.Length);
                if (i >= options.Length) continue;
                Option o = options[i];
                // Closed first, because the answer may open the next question in the same window.
                buttons[i].Show(o.Label, o.Icon, ColorOf(o.Style), o.Disabled, () => { Close(); o.Click?.Invoke(); });
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(card);
            StopAllCoroutines();
            StartCoroutine(UiKit.Pop(card, popTime));
        }

        Color ColorOf(Style s)
        {
            switch (s)
            {
                case Style.Good: return good;
                case Style.Info: return info;
                case Style.Attention: return attention;
                case Style.Danger: return danger;
                default: return quiet;
            }
        }
    }
}
