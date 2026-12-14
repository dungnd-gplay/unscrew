using System;
using Unscrew.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Unscrew.Game
{
    /// <summary>One level button on the home map (prefab Prefabs/UI/LevelNode). Drag it in the scene to shape the map.</summary>
    public sealed class LevelNodeView : MonoBehaviour
    {
        [SerializeField] ToyButton button;
        [SerializeField] RawImage model;
        [SerializeField] GameObject lockIcon, passedBadge, hardTag;
        [SerializeField] Text number;

        [Header("Colors")]
        [SerializeField] Color next = new Color(1f, 0.77f, 0.18f);
        [SerializeField] Color passed = new Color(0.21f, 0.73f, 0.35f), hard = new Color(0.9f, 0.28f, 0.3f), closed = new Color(0.54f, 0.58f, 0.66f);

        [Tooltip("Size of the level to play next compared to the others")] [SerializeField] float nextScale = 1.2f;

        public RectTransform Rect => (RectTransform)transform;

        public void Show(int index, LevelData level, bool isPassed, bool isNext, bool isOpen, Action<int> click)
        {
            button.SetColor(level.hard ? hard : isNext ? next : isPassed ? passed : closed);
            button.Interactable = isOpen;
            button.OnClick(() => click(index));
            transform.localScale = Vector3.one * (isNext ? nextScale : 1f);
            model.texture = HudView.IconOf(level);
            model.enabled = model.texture != null;
            lockIcon.SetActive(!isOpen);
            passedBadge.SetActive(isPassed);
            hardTag.SetActive(level.hard);
            number.text = (index + 1).ToString();
        }
    }
}
