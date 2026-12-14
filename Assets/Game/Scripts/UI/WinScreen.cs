using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Unscrew.Game
{
    /// <summary>"NICE", confetti, coins and Continue.</summary>
    public sealed class WinScreen : MonoBehaviour
    {
        [Tooltip("This part pops in")] [SerializeField] RectTransform card;
        [SerializeField] Text reward;
        [Tooltip("{0} is the number of coins")] [SerializeField] string rewardText = "+{0}";
        [SerializeField] ToyButton continueButton;
        [SerializeField] float popTime = 0.4f;

        [Header("Confetti, shot from both sides")]
        [Tooltip("Hidden sample that is copied for each paper")] [SerializeField] Image paper;
        [SerializeField] int papers = 80;
        [Tooltip("0 = bottom of the screen, 1 = top")] [Range(0, 1)] [SerializeField] float startHeight = 0.28f;
        [SerializeField] Vector2 minSize = new Vector2(16, 24), maxSize = new Vector2(34, 46);
        [Tooltip("Random between x and y")] [SerializeField] Vector2 speedSideways = new Vector2(150, 1000), speedUp = new Vector2(1300, 2700);
        [SerializeField] float spin = 500, gravity = 1500, airDrag = 1.1f;
        [Tooltip("Empty = the screw colors")] [SerializeField] Color[] paperColors = new Color[0];

        struct Flying { public RectTransform Rt; public Vector2 Velocity; public float Spin; }
        readonly List<Flying> flying = new List<Flying>();

        public void Show(int coins, Action done)
        {
            gameObject.SetActive(true);
            reward.text = string.Format(rewardText, coins);
            continueButton.OnClick(() => { Hide(); done(); });
            paper.gameObject.SetActive(false);
            Clear();
            for (int i = 0; i < papers; i++) Launch(i);
            FeedbackService.Win();
            StartCoroutine(UiKit.Pop(card, popTime));
        }

        public void Hide() { Clear(); gameObject.SetActive(false); }

        void Clear()
        {
            foreach (Flying p in flying) Destroy(p.Rt.gameObject);
            flying.Clear();
        }

        void Launch(int i)
        {
            Image img = Instantiate(paper, paper.transform.parent);
            img.gameObject.SetActive(true);
            var screws = GameConfig.Current.screwColors;
            img.color = paperColors.Length > 0 ? paperColors[i % paperColors.Length] : screws[i % screws.Count].color;
            RectTransform rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(i % 2, startHeight);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(UnityEngine.Random.Range(minSize.x, maxSize.x), UnityEngine.Random.Range(minSize.y, maxSize.y));
            float side = i % 2 == 0 ? 1 : -1;
            flying.Add(new Flying
            {
                Rt = rt,
                Velocity = new Vector2(side * UnityEngine.Random.Range(speedSideways.x, speedSideways.y), UnityEngine.Random.Range(speedUp.x, speedUp.y)),
                Spin = UnityEngine.Random.Range(-spin, spin)
            });
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < flying.Count; i++)
            {
                Flying p = flying[i];
                p.Velocity = p.Velocity * Mathf.Exp(-airDrag * dt) + Vector2.down * (gravity * dt);
                p.Rt.anchoredPosition += p.Velocity * dt;
                p.Rt.Rotate(0, 0, p.Spin * dt);
                flying[i] = p;
            }
        }
    }
}
