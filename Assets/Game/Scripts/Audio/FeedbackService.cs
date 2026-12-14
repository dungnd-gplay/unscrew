using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unscrew.Game
{
    public enum Sfx { Unscrew, Land, Blocked, FallWood, FallMetal, FallPlastic, FallGlass, Ting, Warning, Button, Drum, Win, Lose }

    /// <summary>
    /// Sound and vibration for each game moment ("Audio" object in the scene). Call sites say what happened;
    /// clips, loudness and vibration are set in the list.
    /// </summary>
    public sealed class FeedbackService : MonoBehaviour
    {
        [Serializable]
        public sealed class Sound
        {
            [HideInInspector] public string name; // title of the list entry
            public Sfx id;
            public AudioClip clip;
            [Range(0, 1)] public float volume = 1f;
            [Tooltip("Random change of the pitch, so repeats sound less alike")] [Range(0, 0.5f)] public float pitchVariation;
            [Header("Vibration, phones only")]
            [Tooltip("0 = none")] public int milliseconds;
            [Range(0, 255)] public int strength;
            [Tooltip("Pause before a second pulse. 0 = one pulse")] public int pause;
        }

        [Range(0, 1)] [SerializeField] float masterVolume = 1f;
        [Tooltip("How many sounds can play at once")] [SerializeField] int voices = 10;
        [Tooltip("Loudness of a screw that moves on by itself, compared to one the player removed")] [Range(0, 1)] [SerializeField] float quietLanding = 0.5f;
        [SerializeField] List<Sound> sounds = new List<Sound>();

        [Header("Boxes closed in a row ring higher each time")]
        [Tooltip("Seconds until the row starts over")] [SerializeField] float streakSeconds = 8f;
        [Tooltip("Steps of the melody in semitones")] [SerializeField] int[] streakNotes = { 0, 2, 4, 5, 7, 9, 11, 12 };

        static FeedbackService instance;
        readonly Dictionary<Sfx, float> lastPlayed = new Dictionary<Sfx, float>();
        AudioSource[] sources;
        int next, boxStreak;
        float lastBox = -100f;

        public static bool SoundOn = true, HapticOn = true;

        void Awake()
        {
            instance = this;
            sources = new AudioSource[Mathf.Max(1, voices)];
            for (int i = 0; i < sources.Length; i++)
            {
                sources[i] = gameObject.AddComponent<AudioSource>();
                sources[i].playOnAwake = false;
            }
            Haptics.Init();
        }

        static void Play(Sfx id, float volume = 1f, float pitch = 1f)
        {
            if (instance != null) instance.PlayHere(id, volume, pitch);
        }

        void PlayHere(Sfx id, float volume, float pitch)
        {
            Sound sound = sounds.Find(s => s.id == id);
            if (sound == null) return;
            if (HapticOn && sound.milliseconds > 0) Haptics.Vibrate(sound.milliseconds, sound.strength, sound.pause, sound.pause > 0 ? sound.milliseconds : 0);
            if (!SoundOn || sound.clip == null) return;
            // Hammer and magnet move many screws in one frame; identical clips on top of each other only clip.
            if (lastPlayed.TryGetValue(id, out float last) && Time.unscaledTime - last < 0.03f) return;
            lastPlayed[id] = Time.unscaledTime;
            AudioSource s = sources[next];
            next = (next + 1) % sources.Length;
            s.clip = sound.clip;
            s.volume = volume * sound.volume * masterVolume;
            s.pitch = pitch * (1f + UnityEngine.Random.Range(-sound.pitchVariation, sound.pitchVariation));
            s.Play();
        }

        public static void Unscrew() => Play(Sfx.Unscrew);
        public static void ScrewLanded(bool quiet) => Play(Sfx.Land, quiet && instance != null ? instance.quietLanding : 1f);
        public static void Blocked() => Play(Sfx.Blocked);
        public static void BufferWarning() => Play(Sfx.Warning);
        public static void Button() => Play(Sfx.Button);
        public static void HardIntro() => Play(Sfx.Drum);
        public static void Win() => Play(Sfx.Win);
        public static void Lose() => Play(Sfx.Lose);

        public static void PartFell(string material) =>
            Play(material == "metal" ? Sfx.FallMetal : material == "plastic" ? Sfx.FallPlastic : material == "glass" ? Sfx.FallGlass : Sfx.FallWood);

        /// <summary>Each box closed soon after the last one rings one step higher.</summary>
        public static void BoxClosed()
        {
            if (instance == null) return;
            int[] notes = instance.streakNotes;
            instance.boxStreak = Time.unscaledTime - instance.lastBox < instance.streakSeconds ? Mathf.Min(instance.boxStreak + 1, notes.Length - 1) : 0;
            instance.lastBox = Time.unscaledTime;
            Play(Sfx.Ting, 1f, notes.Length == 0 ? 1f : Mathf.Pow(2f, notes[Mathf.Max(0, instance.boxStreak)] / 12f));
        }

#if UNITY_EDITOR
        void OnValidate() { foreach (Sound s in sounds) s.name = s.id.ToString(); }
#endif
    }

    /// <summary>Short vibrations on Android. Other platforms stay silent until a native plugin is added.</summary>
    static class Haptics
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject vibrator;
        static int sdk;

        public static void Init()
        {
            try
            {
                using (var version = new AndroidJavaClass("android.os.Build$VERSION")) sdk = version.GetStatic<int>("SDK_INT");
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            }
            catch (AndroidJavaException) { vibrator = null; }
        }

        public static void Vibrate(int ms, int strength, int pause, int second)
        {
            if (vibrator == null) return;
            try
            {
                if (sdk < 26) { vibrator.Call("vibrate", (long)ms); return; }
                using (var effect = new AndroidJavaClass("android.os.VibrationEffect"))
                using (AndroidJavaObject e = second > 0
                    ? effect.CallStatic<AndroidJavaObject>("createWaveform", new long[] { 0, ms, pause, second }, new[] { 0, strength, 0, strength }, -1)
                    : effect.CallStatic<AndroidJavaObject>("createOneShot", (long)ms, strength))
                    vibrator.Call("vibrate", e);
            }
            catch (AndroidJavaException) { vibrator = null; }
        }

        /// <summary>Never called. Referencing it makes Unity add the VIBRATE permission to the manifest.</summary>
        static void KeepPermission() => Handheld.Vibrate();
#else
        public static void Init() { }
        public static void Vibrate(int ms, int strength, int pause, int second) { }
#endif
    }
}
