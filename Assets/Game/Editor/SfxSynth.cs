using System;
using Unscrew.Game;
using UnityEngine;

namespace Unscrew.EditorTools
{
    /// <summary>
    /// Placeholder sounds made in code. ArtBaker saves them as WAV files in Art/Sounds; the game only knows those files.
    /// </summary>
    static class SfxSynth
    {
        public const int Rate = 44100;
        delegate float Voice(float t, System.Random rng);

        public static float[] Make(Sfx id)
        {
            switch (id)
            {
                case Sfx.Unscrew: return Screech();
                case Sfx.Land: return Modal("Land", 0.09f, 0.5f, 0.10f, (2350, 0.016f, 0.6f), (3900, 0.010f, 0.35f), (900, 0.012f, 0.4f));
                case Sfx.Blocked: return Modal("Blocked", 0.22f, 0.75f, 0.12f, (135, 0.05f, 1f), (262, 0.03f, 0.5f), (610, 0.012f, 0.22f));
                case Sfx.FallWood: return Modal("FallWood", 0.4f, 0.7f, 0.22f, (172, 0.06f, 1f), (395, 0.04f, 0.6f), (820, 0.022f, 0.35f));
                case Sfx.FallMetal: return Modal("FallMetal", 0.9f, 0.5f, 0.10f, (310, 0.22f, 0.7f), (843, 0.19f, 0.5f), (1570, 0.14f, 0.32f), (2610, 0.09f, 0.2f));
                case Sfx.FallPlastic: return Modal("FallPlastic", 0.3f, 0.6f, 0.15f, (340, 0.035f, 1f), (760, 0.024f, 0.6f), (1480, 0.012f, 0.3f));
                case Sfx.FallGlass: return Modal("FallGlass", 0.8f, 0.4f, 0.06f, (1890, 0.15f, 0.6f), (3120, 0.12f, 0.45f), (4770, 0.08f, 0.3f), (620, 0.04f, 0.3f));
                case Sfx.Ting: return Modal("Ting", 1.0f, 0.5f, 0.02f, (1318, 0.30f, 0.8f), (2637, 0.18f, 0.35f), (3956, 0.09f, 0.16f), (330, 0.03f, 0.35f));
                case Sfx.Warning: return Notes("Warning", 0.35f, 0.32f, 0.12f, 0.10f, 659f, 523f);
                case Sfx.Button: return Modal("Button", 0.07f, 0.35f, 0.05f, (720, 0.012f, 1f), (1440, 0.008f, 0.3f));
                case Sfx.Drum: return Drum();
                case Sfx.Win: return Notes("Win", 2.0f, 0.42f, 0.12f, 0.45f, 523f, 659f, 784f, 1047f, 784f, 1047f, 1319f);
                default: return Notes("Lose", 1.0f, 0.36f, 0.2f, 0.25f, 440f, 370f, 294f);
            }
        }

        static float[] Render(string name, float seconds, float peak, Voice voice)
        {
            var rng = new System.Random(name.GetHashCode() & 0xffff);
            var data = new float[(int)(Rate * seconds)];
            float max = 1e-4f;
            for (int i = 0; i < data.Length; i++)
            {
                data[i] = voice(i / (float)Rate, rng);
                max = Mathf.Max(max, Mathf.Abs(data[i]));
            }
            int fade = Math.Min(data.Length / 4, Rate / 100);
            for (int i = 0; i < data.Length; i++)
                data[i] *= peak / max * Mathf.Min(1f, (data.Length - i) / (float)fade);
            return data;
        }

        /// <summary>A struck object: a few decaying tones (Hz, decay seconds, level) plus a soft contact noise.</summary>
        static float[] Modal(string name, float seconds, float peak, float noise, params (float hz, float decay, float level)[] modes)
        {
            float low = 0;
            return Render(name, seconds, peak, (t, rng) =>
            {
                float attack = Mathf.Min(1f, t / 0.0012f), sum = 0;
                foreach (var m in modes) sum += m.level * Mathf.Sin(2 * Mathf.PI * m.hz * t) * Mathf.Exp(-t / m.decay);
                low += 0.35f * ((float)rng.NextDouble() * 2 - 1 - low);
                return attack * (sum + low * noise * 6f * Mathf.Exp(-t / 0.008f));
            });
        }

        /// <summary>Thread turning in metal: narrow noise band that rises, with a smooth swell for each of the two turns.</summary>
        static float[] Screech()
        {
            float a1 = 0, a2 = 0, b1 = 0, b2 = 0;
            const float length = 0.27f;
            return Render("Unscrew", length, 0.28f, (t, rng) =>
            {
                float x = (float)rng.NextDouble() * 2 - 1, k = t / length;
                float s = Resonate(x, Mathf.Lerp(1500, 2300, k), 0.985f, ref a1, ref a2) + 0.6f * Resonate(x, Mathf.Lerp(2900, 3900, k), 0.98f, ref b1, ref b2);
                float turns = 0.6f + 0.4f * Mathf.Sin(2 * Mathf.PI * 2 * k - Mathf.PI / 2);
                return s * turns * Mathf.Sin(Mathf.PI * Mathf.Pow(k, 0.7f));
            });
        }

        static float Resonate(float x, float hz, float r, ref float y1, ref float y2)
        {
            float y = x * (1 - r) + 2 * r * Mathf.Cos(2 * Mathf.PI * hz / Rate) * y1 - r * r * y2;
            y2 = y1; y1 = y;
            return y;
        }

        static float[] Notes(string name, float seconds, float peak, float step, float decay, params float[] hz) =>
            Render(name, seconds, peak, (t, rng) =>
            {
                float sum = 0;
                for (int i = 0; i < hz.Length; i++)
                {
                    float u = t - i * step;
                    if (u < 0) break;
                    float env = Mathf.Min(1f, u / 0.005f) * Mathf.Exp(-u / decay);
                    sum += env * (Mathf.Sin(2 * Mathf.PI * hz[i] * u) + 0.25f * Mathf.Sin(4 * Mathf.PI * hz[i] * u));
                }
                return sum;
            });

        static float[] Drum() =>
            Render("Drum", 1.3f, 0.8f, (t, rng) =>
            {
                float sum = 0;
                foreach (float hit in new[] { 0f, 0.22f, 0.44f })
                {
                    float u = t - hit;
                    if (u < 0) continue;
                    float phase = 2 * Mathf.PI * (58f * u + 2.2f * (1 - Mathf.Exp(-u * 22f)));
                    sum += Mathf.Sin(phase) * Mathf.Min(1, u / 0.002f) * Mathf.Exp(-u / (hit > 0.4f ? 0.28f : 0.14f));
                }
                return sum;
            });
    }
}
