using System;
using UnityEngine;

namespace MciTriage.Runtime
{
    /// <summary>
    /// Generates all non-voice sounds of the trainer in code (mono, <see cref="SampleRate"/> Hz),
    /// so the project needs no audio files and has no licensing questions.
    /// All generators are deterministic (fixed seeds) and return samples in [-1, 1].
    /// Loops are built so that the last sample flows into the first one without a click.
    /// </summary>
    public static class ProceduralAudio
    {
        public const int SampleRate = 22050;

        // ------------------------------------------------------------------ breathing

        /// <summary>
        /// One breath cycle (inhale, exhale, pause) lasting exactly 60 / <paramref name="respiratoryRate"/> seconds,
        /// meant to be looped. <paramref name="snoring"/> adds a low rattle (airway only just opened).
        /// Returns an empty array for a rate of 0 (not breathing).
        /// </summary>
        public static float[] BreathCycle(int respiratoryRate, bool snoring, int seed = 11)
        {
            if (respiratoryRate <= 0) return Array.Empty<float>();
            int rate = Mathf.Clamp(respiratoryRate, 4, 60);
            float cycle = 60f / rate;
            int n = Mathf.RoundToInt(cycle * SampleRate);
            var data = new float[n];

            // Inhale and exhale get shorter when breathing fast, but never longer than a calm breath.
            float inhale = Mathf.Min(0.40f * cycle, 1.1f);
            float exhaleStart = inhale + Mathf.Min(0.05f * cycle, 0.15f);
            float exhale = Mathf.Min(0.48f * cycle, 1.5f);

            var rng = new System.Random(seed);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float env, brightness;
                if (t < inhale) { env = Bell(t / inhale); brightness = 0.30f; }
                else if (t >= exhaleStart && t < exhaleStart + exhale) { env = 0.8f * Bell((t - exhaleStart) / exhale); brightness = 0.16f; }
                else { env = 0f; brightness = 0.2f; }

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += brightness * (white - lp); // one-pole low-pass: airy hiss
                float s = lp * env;
                if (snoring && t < inhale) s *= 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Mathf.PI * 2f * 38f * t));
                data[i] = s;
            }
            return Normalize(data, 0.9f);
        }

        // ------------------------------------------------------------------ ambience

        /// <summary>Tunnel background: deep rumble (brown noise) plus a faint ventilation hum. Loopable.</summary>
        public static float[] TunnelAmbience(float seconds = 8f, int seed = 3)
        {
            var rng = new System.Random(seed);
            float brown = 0f;
            return Loop(seconds, 0.5f, t =>
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                brown = 0.995f * brown + 0.02f * white;
                float hum = 0.05f * Mathf.Sin(Mathf.PI * 2f * 50f * t) + 0.025f * Mathf.Sin(Mathf.PI * 2f * 100f * t);
                float swell = 0.85f + 0.15f * Mathf.Sin(Mathf.PI * 2f * 0.125f * t);
                return brown * swell + hum;
            }, 0.6f);
        }

        /// <summary>Hissing radiator / leaking coolant of the crashed car. Loopable.</summary>
        public static float[] Hiss(float seconds = 4f, int seed = 5)
        {
            var rng = new System.Random(seed);
            float lp = 0f;
            return Loop(seconds, 0.4f, t =>
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.08f * (white - lp);
                float high = white - lp; // high-pass = white minus its low part
                float flutter = 0.7f + 0.3f * Mathf.Sin(Mathf.PI * 2f * 0.5f * t) * Mathf.Sin(Mathf.PI * 2f * 3.1f * t);
                return high * flutter;
            }, 0.7f);
        }

        /// <summary>
        /// Distant German two-tone siren (a' 440 Hz / d'' 587 Hz), muffled by distance. Loopable:
        /// each tone holds a whole number of periods, so the phase is continuous everywhere.
        /// </summary>
        public static float[] Siren(int cycles = 4)
        {
            const float toneSeconds = 0.65f;
            int n1 = Periods(440f, toneSeconds), n2 = Periods(587.33f, toneSeconds);
            int len1 = Mathf.RoundToInt(n1 / 440f * SampleRate), len2 = Mathf.RoundToInt(n2 / 587.33f * SampleRate);
            var data = new float[(len1 + len2) * cycles];
            float lp = 0f;
            int i = 0;
            for (int c = 0; c < cycles; c++)
            {
                for (int k = 0; k < len1; k++, i++) data[i] = HornWave(440f, k);
                for (int k = 0; k < len2; k++, i++) data[i] = HornWave(587.33f, k);
            }
            // Distance: smooth the edges of the horn wave (two passes over the loop for a seamless filter state).
            for (int pass = 0; pass < 2; pass++)
                for (int k = 0; k < data.Length; k++) { lp += 0.25f * (data[k] - lp); if (pass == 1) data[k] = lp; }
            return Normalize(data, 0.8f);
        }

        /// <summary>Siren volume (0..1) over scenario time: from 5 s on the ambulance approaches, stays and drives off, every 120 s.</summary>
        public static float SirenEnvelope(double scenarioSeconds)
        {
            const double start = 5, rise = 20, hold = 25, fall = 15, period = 120;
            if (scenarioSeconds < start) return 0f;
            double t = (scenarioSeconds - start) % period;
            if (t < rise) return (float)(t / rise);
            if (t < rise + hold) return 1f;
            if (t < rise + hold + fall) return (float)(1 - (t - rise - hold) / fall);
            return 0f;
        }

        // ------------------------------------------------------------------ UI feedback

        public static float[] Click() => Tone(new[] { 1800f }, 0.035f, 120f, 0.6f);

        /// <summary>Rising two-tone confirmation when a triage tag is attached.</summary>
        public static float[] TagAttached() => Tone(new[] { 660f, 990f }, 0.09f, 25f, 0.7f);

        /// <summary>Radio-style double beep at scenario start.</summary>
        public static float[] ScenarioStart() => Tone(new[] { 1000f, 0f, 1000f }, 0.11f, 6f, 0.6f);

        /// <summary>Falling tone at scenario end.</summary>
        public static float[] ScenarioEnd() => Tone(new[] { 880f, 660f, 440f }, 0.16f, 10f, 0.6f);

        // ------------------------------------------------------------------ helpers

        public static AudioClip ToClip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, Mathf.Max(1, data.Length), 1, SampleRate, false);
            if (data.Length > 0) clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Smooth 0 → 1 → 0 bump on x in [0, 1].</summary>
        private static float Bell(float x)
        {
            float s = Mathf.Sin(Mathf.PI * Mathf.Clamp01(x));
            return s * s;
        }

        private static int Periods(float freq, float seconds) => Mathf.Max(1, Mathf.RoundToInt(freq * seconds));

        /// <summary>Horn-like wave: first five harmonics with falling amplitude.</summary>
        private static float HornWave(float freq, int sampleInTone)
        {
            float phase = Mathf.PI * 2f * freq * sampleInTone / SampleRate;
            float s = 0f;
            for (int h = 1; h <= 5; h++) s += Mathf.Sin(phase * h) / h;
            return s;
        }

        /// <summary>Consecutive short tones with exponential decay; a frequency of 0 is a pause.</summary>
        private static float[] Tone(float[] freqs, float toneSeconds, float decay, float peak)
        {
            int per = Mathf.RoundToInt(toneSeconds * SampleRate);
            var data = new float[per * freqs.Length];
            for (int f = 0; f < freqs.Length; f++)
            {
                if (freqs[f] <= 0f) continue;
                for (int k = 0; k < per; k++)
                {
                    float t = (float)k / SampleRate;
                    float attack = Mathf.Clamp01(k / (0.004f * SampleRate)); // 4 ms fade-in, no click
                    float release = Mathf.Clamp01((per - k) / (0.004f * SampleRate));
                    data[f * per + k] = Mathf.Sin(Mathf.PI * 2f * freqs[f] * t) * Mathf.Exp(-decay * t) * attack * release;
                }
            }
            return Normalize(data, peak);
        }

        /// <summary>
        /// Renders <paramref name="seconds"/> + <paramref name="fadeSeconds"/> of a signal and cross-fades the
        /// extra tail into the start, so the result loops without a seam.
        /// </summary>
        private static float[] Loop(float seconds, float fadeSeconds, Func<float, float> signal, float peak)
        {
            int n = Mathf.RoundToInt(seconds * SampleRate);
            int fade = Mathf.RoundToInt(fadeSeconds * SampleRate);
            var raw = new float[n + fade];
            for (int i = 0; i < raw.Length; i++) raw[i] = signal((float)i / SampleRate);

            var data = new float[n];
            Array.Copy(raw, data, n);
            for (int i = 0; i < fade; i++)
            {
                float w = (float)i / fade; // tail fades out, start fades in
                data[i] = raw[n + i] * (1f - w) + raw[i] * w;
            }
            return Normalize(data, peak);
        }

        private static float[] Normalize(float[] data, float peak)
        {
            float max = 0f;
            foreach (var s in data) max = Mathf.Max(max, Mathf.Abs(s));
            if (max < 1e-6f) return data;
            float k = peak / max;
            for (int i = 0; i < data.Length; i++) data[i] *= k;
            return data;
        }
    }
}
