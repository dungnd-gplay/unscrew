using System;
using Unscrew.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Unscrew.Game
{
    /// <summary>One tool button of the play screen (prefab Prefabs/UI/ToolButton). Name, icon and price are in GameConfig.</summary>
    public sealed class BoosterButtonView : MonoBehaviour
    {
        [SerializeField] BoosterType type;
        [SerializeField] ToyButton button;
        [SerializeField] Image icon;
        [SerializeField] Text count;
        [Tooltip("Shown instead of the number when no uses are left")] [SerializeField] GameObject plus;

        public BoosterType Type => type;

        public void Init(Action<BoosterType> click)
        {
            Sprite sprite = GameConfig.Current.ToolOf(type)?.icon;
            if (sprite != null) icon.sprite = sprite;
            button.OnClick(() => click(type));
        }

        public void Show(int uses, bool useful)
        {
            button.Interactable = useful;
            count.text = uses > 0 ? uses.ToString() : "";
            plus.SetActive(uses == 0);
        }
    }
}
