using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unscrew.Core;
using UnityEngine;

namespace Unscrew.Game
{
    /// <summary>
    /// The only object in the scene that knows the whole flow:
    /// Loading, Home, (Hard Level), Play, Win or Rescue/Lose, Home.
    /// </summary>
    public sealed class GameApp : MonoBehaviour
    {
        [Header("Screens")]
        [SerializeField] LoadingScreen loading;
        [SerializeField] HomeScreen home;
        [SerializeField] HudView hud;
        [SerializeField] HardIntro hardIntro;
        [SerializeField] WinScreen win;
        [SerializeField] Dialog dialog;

        [Header("World")]
        [SerializeField] LevelView view;
        [SerializeField] InputController input;

        [Header("Pace, in seconds")]
        [Tooltip("Without a touch for this long, a good screw starts to glow")] [SerializeField] float hintDelay = 8f;
        [Tooltip("The first levels teach without words: the hand shows up at once")] [SerializeField] int levelsWithHand = 2;
        [SerializeField] float handDelay = 0.8f;
        [Tooltip("Between the last box and the win screen")] [SerializeField] float winDelay = 0.25f;
        [Tooltip("Between a full tray and the rescue window")] [SerializeField] float rescueDelay = 0.2f;

        [Header("Technical")]
        [SerializeField] int frameRate = 60;

        GameConfig cfg;
        GameConfig.Texts texts;
        ProgressStore progress;
        Analytics analytics;
        BoosterService boosters;
        int levelIndex = -1, attempts, blockedTaps;
        bool hammerArmed, inLevel, rescuing;
        float levelStart, lastAction;

        public readonly LevelLibrary Library = new LevelLibrary();
        public LevelView View => view;
        public bool IsReady { get; private set; }

        IEnumerator Start()
        {
            Application.targetFrameRate = frameRate;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            cfg = GameConfig.Current;
            texts = cfg.texts;
            progress = new ProgressStore(cfg.startCoins);
            analytics = new Analytics(Path.Combine(Application.persistentDataPath, "analytics.jsonl"));
            FeedbackService.SoundOn = progress.Sound;
            FeedbackService.HapticOn = progress.Haptic;

            // The scene may be saved with any screen visible.
            home.Hide();
            hud.gameObject.SetActive(false);
            hardIntro.Hide();
            win.Hide();
            dialog.Close();
            input.Enabled = false;
            loading.Show();
            yield return null;

            yield return Library.Load(loading.SetProgress);
            if (Library.Levels.Count == 0)
            {
                dialog.Show("No levels", Library.Error ?? "StreamingAssets/Levels is empty", null);
                yield break;
            }

            input.Tap += OnTap;
            input.Rotate += d => { view.MarkDragging(); view.RotateBy(d); Touched(); };
            input.Pinch += f => { view.ZoomBy(f); hud.SetZoom(view.Zoom01); Touched(); };

            hud.Init();
            hud.Pause += ShowPause;
            hud.Aim += () => { view.Recenter(); hud.SetZoom(view.Zoom01); Touched(); };
            hud.Zoom += v => { view.SetZoom01(v); Touched(); };
            hud.Booster += OnBoosterButton;
            hud.BufferPlus += () => OnBoosterButton(BoosterType.Drill);
            hud.SlotPlus += OnSlotButton;
            hud.CoinsPlus += ShowCoinPack;
            home.Init(StartLevel, ShowCoinPack);
            progress.CoinsChanged += () => { hud.SetCoins(progress.Coins); home.SetCoins(progress.Coins); };
            hud.SetCoins(progress.Coins);

            yield return new WaitForSecondsRealtime(loading.HoldTime);
            loading.Hide();
            analytics.Track("app_start", ("content", Library.ContentVersion), ("device", SystemInfo.deviceModel));
            IsReady = true;
            int first = TakeTestLevel();
            if (first >= 0) StartLevel(first); else GoHome();
        }

        /// <summary>Level asked for by "Play this level" in the editor, or -1.</summary>
        int TakeTestLevel()
        {
#if UNITY_EDITOR
            string id = UnityEditor.SessionState.GetString(TestLevelKey, "");
            UnityEditor.SessionState.EraseString(TestLevelKey);
            return Library.Levels.FindIndex(l => l.id == id);
#else
            return -1;
#endif
        }
        public const string TestLevelKey = "Unscrew.TestLevel";

        // ------------------------------------------------------------ flow

        public void GoHome()
        {
            EndLevel();
            hud.gameObject.SetActive(false);
            home.Show(Library.Levels, progress.IsPassed, progress.Coins);
        }

        void EndLevel()
        {
            StopAllCoroutines();
            rescuing = false;
            inLevel = false;
            input.Enabled = false;
            dialog.Close();
            hardIntro.Hide();
            win.Hide();
            view.Clear();
        }

        public void StartLevel(int index)
        {
            attempts = index == levelIndex ? attempts + 1 : 1;
            levelIndex = index;
            EndLevel();
            home.Hide();
            StartCoroutine(RunLevel(Library.Levels[index]));
        }

        IEnumerator RunLevel(LevelData data)
        {
            view.Build(data);
            boosters = new BoosterService(view.State, data.boosters, progress.Boosters);
            view.PocketChanged += hud.RefreshPockets;
            hud.gameObject.SetActive(true);
            hud.Bind(view, boosters, levelIndex, Library.Levels, progress.IsPassed);
            hud.SetZoom(view.Zoom01);
            SetHammer(false);
            blockedTaps = 0;
            levelStart = Time.time;
            analytics.Track("level_start", ("level", data.id), ("attempt", attempts));

            if (data.hard && attempts == 1) yield return hardIntro.Play();
            var events = new List<GameEvent>();
            view.State.Start(events);
            view.Play(events);
            hud.Refresh();

            GameConfig.Tool lesson = NewTool();
            if (lesson != null && attempts == 1)
            {
                dialog.Show(string.Format(texts.newTool, lesson.name), lesson.description, lesson.icon,
                    new Dialog.Option { Label = texts.gotIt, Style = Dialog.Style.Good });
                while (dialog.IsOpen) yield return null;
            }
            inLevel = true;
            input.Enabled = true;
            Touched();
            if (levelIndex < levelsWithHand) lastAction = Time.time - hintDelay + handDelay;
        }

        /// <summary>The tool that no earlier level offered.</summary>
        GameConfig.Tool NewTool()
        {
            foreach (GameConfig.Tool tool in cfg.tools)
            {
                if (!boosters.IsInLevel(tool.type)) continue;
                bool known = false;
                for (int i = 0; i < levelIndex; i++) known |= new BoosterService(view.State, Library.Levels[i].boosters, null).IsInLevel(tool.type);
                if (!known) return tool;
            }
            return null;
        }

        void Touched() { lastAction = Time.time; view.HideHint(); hud.HideHand(); }

        void Update()
        {
            if (!inLevel) return;
            input.Enabled = !dialog.IsOpen;
            if (input.Enabled && view.State.Status == GameStatus.Playing && !hammerArmed && Time.time - lastAction > hintDelay)
            {
                lastAction = float.MaxValue; // until the next touch
                int s = view.ShowHint();
                if (levelIndex < levelsWithHand) hud.PointHandAt(s);
            }
        }

        // ------------------------------------------------------------ actions

        public void OnTap(Vector2 screen)
        {
            Touched();
            if (hammerArmed)
            {
                if (!view.PickPoint(screen, out Vector3 local)) return;
                var ev = new List<GameEvent>();
                float[] toward = ModelBuilder.ToArray(view.TowardCamera);
                if (!boosters.UseHammer(ModelBuilder.ToArray(local), cfg.hammerRadius, toward, ev)) { FeedbackService.Blocked(); return; }
                SetHammer(false);
                BoosterUsed(BoosterType.Hammer);
                Handle(ev);
                return;
            }
            int screw = view.PickScrew(screen);
            if (screw >= 0) TapScrew(screw);
        }

        public void TapScrew(int screw)
        {
            var ev = new List<GameEvent>();
            view.State.TryRemove(screw, ev);
            Handle(ev);
        }

        void Handle(List<GameEvent> events)
        {
            view.Play(events);
            hud.Refresh();
            foreach (GameEvent e in events)
            {
                if (e.Type == GameEventType.ScrewBlocked) blockedTaps++;
                else if (e.Type == GameEventType.LevelWon) StartCoroutine(Win());
            }
            if (view.State.Status == GameStatus.Stuck) StartCoroutine(Rescue());
        }

        public void OnBoosterButton(BoosterType type)
        {
            if (!inLevel || !view.State.CanBoost) return;
            Touched();
            if (type == BoosterType.Hammer && hammerArmed)
            {
                SetHammer(false);
                if (view.State.Status == GameStatus.Stuck) StartCoroutine(Rescue());
                return;
            }
            SetHammer(false);
            if (!boosters.IsUseful(type)) return;
            if (boosters.Charges(type) > 0) { UseBooster(type); return; }
            GameConfig.Tool tool = cfg.ToolOf(type);
            Buy(tool.name, tool.description, tool.icon, tool.price, () =>
            {
                boosters.AddOwned(type, 1);
                progress.Flush();
                UseBooster(type);
            });
        }

        void UseBooster(BoosterType type)
        {
            if (type == BoosterType.Hammer) { SetHammer(true); hud.Refresh(); return; }
            var ev = new List<GameEvent>();
            bool used = type == BoosterType.Drill ? boosters.UseDrill(ev) : type == BoosterType.Broom ? boosters.UseBroom(ev) : boosters.UseMagnet(ev);
            if (!used) return;
            BoosterUsed(type);
            Handle(ev);
        }

        void BoosterUsed(BoosterType type)
        {
            progress.Flush();
            analytics.Track("booster", ("level", Library.Levels[levelIndex].id), ("type", type.ToString()), ("removed", view.State.RemovedCount));
        }

        void SetHammer(bool on)
        {
            hammerArmed = on;
            hud.SetBanner(on ? texts.hammerHelp : null);
        }

        void OnSlotButton(int slot)
        {
            if (!inLevel || !view.State.CanBoost) return;
            Touched();
            Buy(texts.extraBox, texts.extraBoxHelp, cfg.lockIcon, cfg.slotPrice, () => UnlockSlot(slot));
        }

        void UnlockSlot(int slot)
        {
            var ev = new List<GameEvent>();
            if (!view.State.UnlockSlot(slot, ev)) return;
            analytics.Track("slot_unlocked", ("level", Library.Levels[levelIndex].id), ("slot", slot));
            Handle(ev);
        }

        /// <summary>Closes the open window without choosing an answer (automatic tests).</summary>
        public void CloseDialog() => dialog.Close();

        // ------------------------------------------------------------ dialogs

        void Buy(string title, string body, Sprite icon, int price, Action bought)
        {
            dialog.Show(title, body, icon,
                new Dialog.Option { Label = price.ToString(), Icon = cfg.coinIcon, Style = Dialog.Style.Good, Disabled = progress.Coins < price, Click = () => { if (progress.Spend(price)) bought(); } },
                new Dialog.Option { Label = texts.close, Style = Dialog.Style.Quiet });
        }

        void ShowCoinPack()
        {
            if (dialog.IsOpen) return;
            dialog.Show(texts.coins, texts.coinsHelp, cfg.coinIcon,
                new Dialog.Option { Label = string.Format(texts.getCoins, cfg.demoCoinPack), Style = Dialog.Style.Good, Click = () => progress.AddCoins(cfg.demoCoinPack) },
                new Dialog.Option { Label = texts.close, Style = Dialog.Style.Quiet });
        }

        void ShowPause()
        {
            if (!inLevel || dialog.IsOpen || view.State.Status != GameStatus.Playing) return;
            SetHammer(false);
            int level = levelIndex;
            dialog.Show(texts.paused, null, null,
                new Dialog.Option { Label = texts.resume, Style = Dialog.Style.Good },
                new Dialog.Option { Label = progress.Sound ? texts.soundOn : texts.soundOff, Style = Dialog.Style.Info, Click = () => { FeedbackService.SoundOn = progress.Sound = !progress.Sound; ShowPause(); } },
                new Dialog.Option { Label = progress.Haptic ? texts.vibrationOn : texts.vibrationOff, Style = Dialog.Style.Info, Click = () => { FeedbackService.HapticOn = progress.Haptic = !progress.Haptic; ShowPause(); } },
                new Dialog.Option { Label = texts.restart, Style = Dialog.Style.Attention, Click = () => { TrackEnd("level_quit"); StartLevel(level); } },
                new Dialog.Option { Label = texts.home, Style = Dialog.Style.Danger, Click = () => { TrackEnd("level_quit"); GoHome(); } });
        }

        void TrackEnd(string name) => analytics.Track(name, ("level", Library.Levels[levelIndex].id), ("attempt", attempts),
            ("seconds", Mathf.Round(Time.time - levelStart)), ("removed", view.State.RemovedCount), ("blocked_taps", blockedTaps));

        IEnumerator Win()
        {
            inLevel = false;
            input.Enabled = false;
            LevelData data = Library.Levels[levelIndex];
            TrackEnd("level_win");
            progress.MarkPassed(data.id);
            while (view.Busy) yield return null;
            yield return new WaitForSeconds(winDelay);
            progress.AddCoins(data.reward.coins);
            win.Show(data.reward.coins, GoHome);
        }

        IEnumerator Rescue()
        {
            if (rescuing) yield break;
            rescuing = true;
            input.Enabled = inLevel = false;
            while (view.Busy) yield return null;
            yield return new WaitForSeconds(rescueDelay);
            rescuing = false;
            inLevel = true;

            var options = new List<Dialog.Option>();
            foreach (GameConfig.Tool tool in cfg.tools)
            {
                if (!boosters.IsInLevel(tool.type) || !boosters.IsUseful(tool.type)) continue;
                bool owned = boosters.Charges(tool.type) > 0;
                options.Add(new Dialog.Option
                {
                    Label = owned ? tool.name : string.Format(texts.priced, tool.name, tool.price), Icon = tool.icon, Style = Dialog.Style.Info,
                    Disabled = !owned && progress.Coins < tool.price,
                    Click = () =>
                    {
                        if (!owned) { if (!progress.Spend(tool.price)) return; boosters.AddOwned(tool.type, 1); progress.Flush(); }
                        UseBooster(tool.type);
                    }
                });
            }
            for (int i = 0; i < view.State.Def.BoxSlots; i++)
            {
                if (view.State.IsSlotOpen(i)) continue;
                int slot = i;
                options.Add(new Dialog.Option
                {
                    Label = string.Format(texts.priced, texts.extraBox, cfg.slotPrice), Icon = cfg.plusIcon, Style = Dialog.Style.Info, Disabled = progress.Coins < cfg.slotPrice,
                    Click = () => { if (progress.Spend(cfg.slotPrice)) UnlockSlot(slot); }
                });
                break;
            }
            options.Add(new Dialog.Option { Label = texts.giveUp, Style = Dialog.Style.Quiet, Click = Lose });
            analytics.Track("rescue_shown", ("level", Library.Levels[levelIndex].id), ("removed", view.State.RemovedCount));
            dialog.Show(texts.trayFull, texts.trayFullHelp, null, options.ToArray());
        }

        void Lose()
        {
            TrackEnd("level_lose");
            view.State.GiveUp();
            inLevel = false;
            input.Enabled = false;
            FeedbackService.Lose();
            int level = levelIndex;
            dialog.Show(texts.failed, string.Format(texts.failedHelp, view.State.RemovedCount, view.State.Def.ScrewCount), cfg.screwIcon,
                new Dialog.Option { Label = texts.tryAgain, Style = Dialog.Style.Good, Click = () => StartLevel(level) },
                new Dialog.Option { Label = texts.home, Style = Dialog.Style.Quiet, Click = GoHome });
        }
    }
}
