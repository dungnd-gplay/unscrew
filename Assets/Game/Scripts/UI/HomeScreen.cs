using System;
using System.Collections.Generic;
using Unscrew.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Unscrew.Game
{
    /// <summary>
    /// Vertical level map with one big Play button. The level buttons are in the scene: drag them anywhere.
    /// When there are more levels than buttons, the rest is added above on a gentle wave.
    /// </summary>
    public sealed class HomeScreen : MonoBehaviour
    {
        [SerializeField] Text coins;
        [SerializeField] ToyButton coinsButton, playButton;
        [SerializeField] Text playLabel;
        [Tooltip("{0} is the level number")] [TextArea] [SerializeField] string playText = "PLAY\n<size=44>Level {0}</size>";

        [Header("Map")]
        [SerializeField] ScrollRect scroll;
        [Tooltip("In level order")] [SerializeField] List<LevelNodeView> nodes = new List<LevelNodeView>();
        [Tooltip("Road 1 joins level 1 and 2")] [SerializeField] List<MapRoad> roads = new List<MapRoad>();
        [Tooltip("Free space above the last level")] [SerializeField] float topSpace = 320;
        [Tooltip("Where the next level sits on screen when the map opens. 0 = bottom")] [Range(0, 1)] [SerializeField] float focusHeight = 0.45f;

        [Header("Buttons added for extra levels")]
        [SerializeField] LevelNodeView nodePrefab;
        [SerializeField] MapRoad roadPrefab;
        [SerializeField] float stepUp = 330, waveWidth = 230, waveLength = 1.15f;

        Action<int> play;
        int next;

        public void Init(Action<int> playLevel, Action coinsPlus)
        {
            play = playLevel;
            playButton.OnClick(() => play(next));
            coinsButton.OnClick(coinsPlus);
        }

        public void Show(IReadOnlyList<LevelData> levels, Func<string, bool> passed, int coinCount)
        {
            gameObject.SetActive(true);
            SetCoins(coinCount);
            next = 0;
            while (next < levels.Count - 1 && passed(levels[next].id)) next++;
            playLabel.text = string.Format(playText, next + 1);

            while (nodes.Count < levels.Count) AddNode();
            float highest = 0;
            for (int i = 0; i < nodes.Count; i++)
            {
                nodes[i].gameObject.SetActive(i < levels.Count);
                if (i >= levels.Count) continue;
                nodes[i].Show(i, levels[i], passed(levels[i].id), i == next, i <= next, play);
                highest = Mathf.Max(highest, nodes[i].Rect.anchoredPosition.y);
            }
            for (int i = 0; i < roads.Count; i++)
            {
                roads[i].gameObject.SetActive(i < levels.Count - 1);
                roads[i].Show(i < next);
            }

            float height = highest + topSpace;
            scroll.content.sizeDelta = new Vector2(scroll.content.sizeDelta.x, height);
            Canvas.ForceUpdateCanvases();
            float view = scroll.viewport.rect.height;
            scroll.verticalNormalizedPosition = Mathf.Clamp01((nodes[next].Rect.anchoredPosition.y - view * focusHeight) / Mathf.Max(1, height - view));
        }

        void AddNode()
        {
            int i = nodes.Count;
            LevelNodeView last = i > 0 ? nodes[i - 1] : null;
            LevelNodeView node = Instantiate(nodePrefab, scroll.content);
            node.name = "Level " + (i + 1);
            node.Rect.anchorMin = node.Rect.anchorMax = new Vector2(0.5f, 0);
            node.Rect.anchoredPosition = new Vector2(Mathf.Sin(i * waveLength) * waveWidth, last == null ? 520 : last.Rect.anchoredPosition.y + stepUp);
            nodes.Add(node);
            if (last == null) return;
            MapRoad road = Instantiate(roadPrefab, scroll.content);
            road.name = "Road " + i;
            road.transform.SetAsFirstSibling(); // under the buttons
            road.from = last.Rect;
            road.to = node.Rect;
            roads.Add(road);
        }

        public void SetCoins(int v) => coins.text = v.ToString();
        public void Hide() => gameObject.SetActive(false);
    }
}
