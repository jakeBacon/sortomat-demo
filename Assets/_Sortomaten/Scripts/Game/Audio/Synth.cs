using System;
using UnityEngine;

namespace Sortomaten.Audio
{
    /// <summary>
    /// Syntetiserer al lyd i kode, så der aldrig er licensspørgsmål. Lydene laves én gang ved start
    /// som almindelige AudioClips, fordi WebGL ikke understøtter OnAudioFilterRead.
    /// </summary>
    public static class Synth
    {
        public const int Rate = 22050;
        static readonly System.Random rng = new System.Random(1234);

        static float[] Buf(float seconds) => new float[Mathf.CeilToInt(seconds * Rate)];

        static AudioClip Clip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Noise() => (float)(rng.NextDouble() * 2.0 - 1.0);
        static float Sq(float phase, float duty = 0.5f) => phase - Mathf.Floor(phase) < duty ? 1f : -1f;
        static float Saw(float phase) => 2f * (phase - Mathf.Floor(phase)) - 1f;
        static float Tri(float phase) => 1f - 4f * Mathf.Abs(phase - Mathf.Floor(phase) - 0.5f);
        static float Sin(float phase) => Mathf.Sin(phase * 2f * Mathf.PI);

        static float Env(float t, float attack, float length)
        {
            if (t < attack) return t / attack;
            return Mathf.Clamp01(1f - (t - attack) / Mathf.Max(1e-4f, length - attack));
        }

        static void Normalize(float[] d, float peak)
        {
            float max = 1e-4f;
            foreach (var s in d)
                max = Mathf.Max(max, Mathf.Abs(s));
            for (int i = 0; i < d.Length; i++)
                d[i] = d[i] / max * peak;
        }

        static void LowPass(float[] d, float amount)
        {
            float y = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                y += (d[i] - y) * amount;
                d[i] = y;
            }
        }

        static float Note(int semitonesFromA4) => 440f * Mathf.Pow(2f, semitonesFromA4 / 12f);

        public static AudioClip Beep()
        {
            var d = Buf(0.06f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                d[i] = Sq(t * 1250f) * Env(t, 0.002f, 0.06f);
            }

            LowPass(d, 0.5f);
            Normalize(d, 0.5f);
            return Clip("beep", d);
        }

        public static AudioClip Tick()
        {
            var d = Buf(0.025f);
            for (int i = 0; i < d.Length; i++)
                d[i] = Noise() * Env(i / (float)Rate, 0.001f, 0.025f);
            LowPass(d, 0.35f);
            Normalize(d, 0.3f);
            return Clip("tick", d);
        }

        public static AudioClip Bell(string name, float freq, float length = 0.9f, float peak = 0.5f)
        {
            var d = Buf(length);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Exp(-t / 0.28f) * Mathf.Clamp01(t / 0.003f);
                d[i] = (Sin(t * freq) + 0.45f * Sin(t * freq * 2f) + 0.25f * Sin(t * freq * 3.01f) + 0.12f * Sin(t * freq * 4.2f)) * env;
            }

            Normalize(d, peak);
            return Clip(name, d);
        }

        public static AudioClip Thunk()
        {
            var d = Buf(0.22f);
            float phase = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float f = Mathf.Lerp(190f, 55f, Mathf.Clamp01(t / 0.14f));
                phase += f / Rate;
                d[i] = Sin(phase) * Env(t, 0.002f, 0.22f) + (t < 0.006f ? Noise() * 0.6f : 0f);
            }

            Normalize(d, 0.7f);
            return Clip("thunk", d);
        }

        public static AudioClip Honk()
        {
            var d = Buf(0.42f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float vib = 1f + 0.03f * Sin(t * 9f);
                d[i] = (Saw(t * 196f * vib) + Saw(t * 207f * vib)) * Env(t, 0.02f, 0.42f);
            }

            LowPass(d, 0.25f);
            Normalize(d, 0.55f);
            return Clip("honk", d);
        }

        public static AudioClip Cough()
        {
            var d = Buf(0.36f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float a = t < 0.12f ? Env(t, 0.005f, 0.12f) : t > 0.17f && t < 0.33f ? Env(t - 0.17f, 0.005f, 0.16f) : 0f;
                d[i] = Noise() * a;
            }

            LowPass(d, 0.18f);
            Normalize(d, 0.45f);
            return Clip("cough", d);
        }

        public static AudioClip Whoosh()
        {
            var d = Buf(0.3f);
            float y = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float cut = Mathf.Lerp(0.02f, 0.35f, t / 0.3f);
                y += (Noise() - y) * cut;
                d[i] = y * Mathf.Sin(Mathf.PI * t / 0.3f);
            }

            Normalize(d, 0.35f);
            return Clip("whoosh", d);
        }

        public static AudioClip Boom()
        {
            var d = Buf(0.9f);
            float y = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                y += (Noise() - y) * 0.12f;
                d[i] = (y * 1.4f + Sin(t * Mathf.Lerp(70f, 35f, t)) * 0.8f) * Mathf.Exp(-t / 0.25f);
            }

            Normalize(d, 0.8f);
            return Clip("boom", d);
        }

        public static AudioClip Alarm()
        {
            var d = Buf(1.1f);
            float phase = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float f = ((int)(t / 0.18f)) % 2 == 0 ? 720f : 960f;
                phase += f / Rate;
                d[i] = Sq(phase) * Env(t, 0.01f, 1.1f);
            }

            LowPass(d, 0.3f);
            Normalize(d, 0.35f);
            return Clip("alarm", d);
        }

        public static AudioClip Stamp()
        {
            var d = Buf(0.7f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float click = t < 0.012f ? Noise() * 0.9f : 0f;
                float thump = Sin(t * Mathf.Lerp(120f, 60f, Mathf.Clamp01(t / 0.1f))) * Env(t, 0.002f, 0.16f);
                float bell = t > 0.14f ? (Sin((t - 0.14f) * 1760f) + 0.4f * Sin((t - 0.14f) * 3520f)) * Mathf.Exp(-(t - 0.14f) / 0.18f) * 0.5f : 0f;
                d[i] = click + thump + bell;
            }

            Normalize(d, 0.7f);
            return Clip("stamp", d);
        }

        public static AudioClip Horn()
        {
            var d = Buf(1.3f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t / 0.12f) * Mathf.Clamp01((1.3f - t) / 0.3f);
                d[i] = (Saw(t * 147f) + Saw(t * 185f) + Saw(t * 220f) * 0.8f) * env;
            }

            LowPass(d, 0.12f);
            Normalize(d, 0.45f);
            return Clip("horn", d);
        }

        /// <summary>Sortomatens selvsikre firma-jingle.</summary>
        public static AudioClip Jingle()
        {
            int[] notes = { 3, 7, 10, 15 };
            var d = Buf(1.1f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float s = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float start = n * 0.1f;
                    float len = n == notes.Length - 1 ? 0.7f : 0.11f;
                    if (t >= start && t < start + len)
                        s += Sq((t - start) * Note(notes[n]), 0.25f) * Env(t - start, 0.004f, len) * 0.6f;
                }

                if (t >= 0.3f)
                    s += Tri((t - 0.3f) * Note(-9)) * Env(t - 0.3f, 0.01f, 0.8f) * 0.7f + Sq((t - 0.3f) * Note(19), 0.125f) * Env(t - 0.3f, 0.01f, 0.6f) * 0.3f;
                d[i] = s;
            }

            LowPass(d, 0.6f);
            Normalize(d, 0.5f);
            return Clip("jingle", d);
        }

        /// <summary>»Deal with it«: solbrillerne falder ned.</summary>
        public static AudioClip Deal()
        {
            var d = Buf(0.6f);
            int[] notes = { 15, 19, 22, 27 };
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                int n = Mathf.Min(notes.Length - 1, (int)(t / 0.05f));
                float s = Sq(t * Note(notes[n]), 0.5f) * Env(t, 0.003f, 0.6f) * 0.5f;
                if (t > 0.2f)
                    s += Noise() * Mathf.Exp(-(t - 0.2f) / 0.08f) * 0.3f;
                d[i] = s;
            }

            LowPass(d, 0.55f);
            Normalize(d, 0.45f);
            return Clip("deal", d);
        }

        /// <summary>Robotpludren: aldrig rigtige ord, kun bip i tilfældig tonehøjde.</summary>
        public static AudioClip Babble(int seed, int blips)
        {
            var r = new System.Random(seed);
            var d = Buf(blips * 0.07f + 0.05f);
            float phase = 0f;
            for (int b = 0; b < blips; b++)
            {
                float f = 320f + (float)r.NextDouble() * 620f;
                float glide = ((float)r.NextDouble() - 0.5f) * 300f;
                int start = (int)(b * 0.07f * Rate);
                int len = (int)((0.035f + (float)r.NextDouble() * 0.025f) * Rate);
                for (int i = 0; i < len && start + i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    phase += (f + glide * t / 0.06f) / Rate;
                    d[start + i] = Sq(phase, 0.35f) * Env(t, 0.003f, len / (float)Rate);
                }
            }

            LowPass(d, 0.4f);
            Normalize(d, 0.35f);
            return Clip("babble" + seed, d);
        }

        public static AudioClip Glitch()
        {
            var d = Buf(0.3f);
            float hold = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                if (i % 23 == 0)
                    hold = Noise() > 0.2f ? Noise() : Sq(i / (float)Rate * 1800f);
                d[i] = Mathf.Round(hold * 3f) / 3f * Env(i / (float)Rate, 0.002f, 0.3f);
            }

            Normalize(d, 0.35f);
            return Clip("glitch", d);
        }

        public static AudioClip Squeak()
        {
            var d = Buf(0.22f);
            float phase = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float f = Mathf.Lerp(900f, 1500f, t / 0.12f) * (1f + 0.05f * Sin(t * 30f));
                phase += f / Rate;
                d[i] = Sq(phase, 0.3f) * Env(t, 0.01f, 0.22f);
            }

            LowPass(d, 0.5f);
            Normalize(d, 0.4f);
            return Clip("squeak", d);
        }

        public static AudioClip Crunch()
        {
            var d = Buf(0.3f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                d[i] = (rng.NextDouble() < 0.08 ? Noise() : 0f) * Env(t, 0.002f, 0.3f);
            }

            Normalize(d, 0.45f);
            return Clip("crunch", d);
        }

        public static AudioClip Blip(string name, float from, float to, float length, float peak = 0.35f)
        {
            var d = Buf(length);
            float phase = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                phase += Mathf.Lerp(from, to, t / length) / Rate;
                d[i] = Sq(phase, 0.5f) * Env(t, 0.003f, length);
            }

            LowPass(d, 0.45f);
            Normalize(d, peak);
            return Clip(name, d);
        }

        public static AudioClip ChaChing()
        {
            var d = Buf(0.6f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float s = t < 0.015f ? Noise() * 0.7f : 0f;
                if (t > 0.05f)
                    s += (Sin((t - 0.05f) * 2093f) + Sin((t - 0.05f) * 2637f) * 0.7f) * Mathf.Exp(-(t - 0.05f) / 0.15f) * 0.6f;
                d[i] = s;
            }

            Normalize(d, 0.45f);
            return Clip("chaching", d);
        }

        public static AudioClip StopBuzz()
        {
            var d = Buf(0.5f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                d[i] = (Sq(t * 110f) * 0.7f + Noise() * 0.3f * Mathf.Exp(-t / 0.2f)) * Env(t, 0.005f, 0.5f);
            }

            LowPass(d, 0.3f);
            Normalize(d, 0.55f);
            return Clip("stopbuzz", d);
        }

        public static AudioClip PowerDown()
        {
            var d = Buf(1.3f);
            float phase = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                phase += Mathf.Lerp(900f, 30f, Mathf.Pow(t / 1.3f, 0.6f)) / Rate;
                d[i] = Sin(phase) * (1f - t / 1.3f);
            }

            Normalize(d, 0.45f);
            return Clip("powerdown", d);
        }

        public static AudioClip WahWah()
        {
            int[] notes = { -14, -15, -16, -17 };
            float[] lens = { 0.32f, 0.32f, 0.32f, 0.9f };
            var d = Buf(2f);
            float start = 0f;
            for (int n = 0; n < notes.Length; n++)
            {
                for (int i = (int)(start * Rate); i < Mathf.Min(d.Length, (int)((start + lens[n]) * Rate)); i++)
                {
                    float t = i / (float)Rate - start;
                    float vib = n == notes.Length - 1 ? 1f + 0.02f * Sin(t * 6f) : 1f;
                    d[i] = Saw(t * Note(notes[n]) * vib) * Env(t, 0.03f, lens[n]) * (0.6f + 0.4f * Sin(t * 2.5f));
                }

                start += lens[n];
            }

            LowPass(d, 0.15f);
            Normalize(d, 0.5f);
            return Clip("wahwah", d);
        }

        // ---------- Løkker ----------

        public static AudioClip Hum()
        {
            var d = Buf(1f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                d[i] = Saw(t * 110f) * 0.6f + Sin(t * 220f) * 0.4f + Sin(t * 330f) * 0.2f;
            }

            LowPass(d, 0.2f);
            Normalize(d, 0.5f);
            return Clip("hum", d);
        }

        public static AudioClip NoiseLoop()
        {
            var d = Buf(1f);
            for (int i = 0; i < d.Length; i++)
                d[i] = Noise();
            LowPass(d, 0.3f);
            Normalize(d, 0.45f);
            return Clip("noise", d);
        }

        /// <summary>Fire takter chiptune, der stiger i tempo for hver fase (via pitch).</summary>
        public static AudioClip Music()
        {
            const float bpm = 116f;
            float beat = 60f / bpm;
            float bar = beat * 4f;
            var d = new float[Mathf.RoundToInt(bar * 4f * Rate)];
            int[][] chords = { new[] { -21, -17, -14 }, new[] { -24, -20, -17 }, new[] { -28, -24, -21 }, new[] { -26, -22, -19 } };
            int[] melody = { 3, 7, 10, 7, 5, 3, 0, 3, 7, 10, 12, 10, 7, 5, 3, -2 };
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                int b = Mathf.Min(3, (int)(t / bar));
                var chord = chords[b];
                float tb = t - b * bar;
                int beatIndex = (int)(tb / beat);
                float tBeat = tb - beatIndex * beat;

                float bass = Tri(t * Note(chord[0] - 12)) * Env(tBeat, 0.005f, beat * 0.9f) * 0.55f;
                int sixteenth = (int)(tb / (beat / 4f));
                float t16 = tb - sixteenth * beat / 4f;
                float arp = Sq(t * Note(chord[sixteenth % 3] + 12), 0.125f) * Env(t16, 0.002f, beat / 4f) * 0.18f;
                int eighth = (int)(tb / (beat / 2f));
                float t8 = tb - eighth * beat / 2f;
                float hat = Noise() * Mathf.Exp(-t8 / 0.015f) * (eighth % 2 == 1 ? 0.22f : 0.08f);
                float kick = beatIndex % 2 == 0 ? Sin(tBeat * Mathf.Lerp(120f, 45f, Mathf.Clamp01(tBeat / 0.08f))) * Mathf.Exp(-tBeat / 0.09f) * 0.6f : 0f;
                int mi = (b * 4 + beatIndex) % melody.Length;
                float lead = b % 2 == 1 ? Sq(t * Note(melody[mi] + 3), 0.25f) * Env(tBeat, 0.01f, beat * 0.8f) * 0.12f : 0f;
                d[i] = bass + arp + hat + kick + lead;
            }

            LowPass(d, 0.6f);
            Normalize(d, 0.3f);
            return Clip("music", d);
        }
    }
}
