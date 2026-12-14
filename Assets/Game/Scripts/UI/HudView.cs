using System;
using System.Collections.Generic;
using Unscrew.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Unscrew.Game
{
    /// <summary>
    /// Play screen. All objects are in the scene; this script only fills in numbers and shows or hides them.
    /// The "... Area" rectangles also place the 3D shelf, tray and model.
    /// </summary>
    public sealed class HudView : MonoBehaviour
    {
        public event Action Pause, Aim, BufferPlus, CoinsPlus;
        public event Action<float> Zoom;
        public event Action<int> SlotPlus;
        public event Action<BoosterType> Booster;

        [Header("Top bar")]
        [SerializeField] ToyButton pauseButton;
        [SerializeField] Text title;
        [SerializeField] Color titleColor = Color.white, hardTitleColor = new Color(1f, 0.62f, 0.6f);
        [SerializeField] Text coins;
        [SerializeField] ToyButton coinsButton;
        [Tooltip("Dots of the level chain, from left to right")] [SerializeField] ChainNodeView[] chain;
        [SerializeField] EvenRow chainRow;

        [Header("Shelf and tray")]
        [Tooltip("The + of each locked slot, from left to right. Each sits in its own cell of the row")] [SerializeField] ToyButton[] slotButtons;
        [SerializeField] EvenRow slotRow;
        [SerializeField] ToyButton trayPlusButton;
        [SerializeField] Text screwCounter;
        [SerializeField] GameObject sideTray, basket;
        [SerializeField] Text sideTrayCount, basketCount;

        [Header("View")]
        [SerializeField] ToyButton aimButton;
        [SerializeField] Slider zoomSlider;

        [Header("Tools")]
        [SerializeField] BoosterButtonView[] tools;
        [SerializeField] EvenRow toolRow;
        [Tooltip("Text strip that tells what to do, for example with the hammer")] [SerializeField] GameObject banner;
        [SerializeField] Text bannerText;

        [Header("Pointing hand of the first levels")]
        [SerializeField] RectTransform hand;
        [SerializeField] float handPulse = 0.12f, handSpeed = 7f;

        LevelState state;
        BoosterService service;
        LevelView view;
        int handScrew = -1;

        public void Init()
        {
            pauseButton.OnClick(() => Pause?.Invoke());
            coinsButton.OnClick(() => CoinsPlus?.Invoke());
            aimButton.OnClick(() => Aim?.Invoke());
            trayPlusButton.OnClick(() => BufferPlus?.Invoke());
            for (int i = 0; i < slotButtons.Length; i++) { int slot = i; slotButtons[i].OnClick(() => SlotPlus?.Invoke(slot)); }
            zoomSlider.onValueChanged.AddListener(v => Zoom?.Invoke(v));
            foreach (BoosterButtonView t in tools) t.Init(type => Booster?.Invoke(type));
        }

        public void Bind(LevelView levelView, BoosterService boosterService, int levelIndex, IReadOnlyList<LevelData> levels, Func<string, bool> passed)
        {
            view = levelView;
            state = levelView.State;
            service = boosterService;
            title.text = string.Format(GameConfig.Current.texts.level, levelIndex + 1);
            title.color = levels[levelIndex].hard ? hardTitleColor : titleColor;
            foreach (BoosterButtonView t in tools) t.gameObject.SetActive(service.IsInLevel(t.Type));
            toolRow.Arrange();
            ShowChain(levelIndex, levels, passed);
            SetBanner(null);
            HideHand();
            for (int i = 0; i < slotButtons.Length; i++) slotButtons[i].transform.parent.gameObject.SetActive(i < state.Def.BoxSlots);
            slotRow.Fill(state.Def.BoxSlots);
            Refresh();
        }

        void ShowChain(int current, IReadOnlyList<LevelData> levels, Func<string, bool> passed)
        {
            int first = current / chain.Length * chain.Length, count = Mathf.Min(chain.Length, levels.Count - first);
            for (int i = 0; i < chain.Length; i++)
            {
                chain[i].gameObject.SetActive(i < count);
                if (i >= count) continue;
                LevelData level = levels[first + i];
                chain[i].Show(first + i + 1, first + i == current, passed(level.id), level.hard, i == 0, i == count - 1, first + i <= current, IconOf(level));
            }
            chainRow.Arrange();
        }

        public static Texture IconOf(LevelData level) =>
            string.IsNullOrEmpty(level.model.icon) ? null : Resources.Load<Texture2D>(level.model.icon);

        /// <summary>Copies the rules state into the widgets. Call after every event batch.</summary>
        public void Refresh()
        {
            if (state == null) return;
            screwCounter.text = $"{state.RemovedCount}/{state.Def.ScrewCount}";
            for (int i = 0; i < slotButtons.Length && i < state.Def.BoxSlots; i++) slotButtons[i].gameObject.SetActive(!state.IsSlotOpen(i));
            trayPlusButton.gameObject.SetActive(service.IsInLevel(BoosterType.Drill) && state.BufferCapacity < state.Def.BufferMax);
            foreach (BoosterButtonView t in tools) t.Show(service.Charges(t.Type), service.IsUseful(t.Type));
            RefreshPockets();
        }

        public void RefreshPockets()
        {
            basket.SetActive(state.BasketCount > 0);
            basketCount.text = state.BasketCount.ToString();
            sideTray.SetActive(state.SideTrayCount > 0);
            sideTrayCount.text = state.SideTrayCount.ToString();
        }

        public void SetCoins(int value) => coins.text = value.ToString();
        public void SetZoom(float v) => zoomSlider.SetValueWithoutNotify(v);

        /// <summary>Text strip above the tools; null hides it.</summary>
        public void SetBanner(string text)
        {
            banner.SetActive(text != null);
            bannerText.text = text ?? "";
        }

        public void PointHandAt(int screw) { handScrew = screw; hand.gameObject.SetActive(screw >= 0); }
        public void HideHand() => PointHandAt(-1);

        void LateUpdate()
        {
            if (handScrew < 0 || view == null || view.State == null || view.State.PlaceOf(handScrew) != ScrewPlace.Model)
            {
                if (hand.gameObject.activeSelf) HideHand();
                return;
            }
            hand.anchorMin = hand.anchorMax = view.Camera.WorldToViewportPoint(view.Model.Screws[handScrew].HeadPosition);
            hand.localScale = Vector3.one * (1f + handPulse * Mathf.Sin(Time.time * handSpeed));
        }
    }
}
