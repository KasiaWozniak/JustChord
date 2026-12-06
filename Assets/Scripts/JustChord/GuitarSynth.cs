using UnityEngine;

namespace JustChord
{
    /// <summary>
    /// Renders the backing track of a song into an AudioClip: Karplus-Strong strummed
    /// guitar playing the chart's chords, a soft bass, light drums and a count-in.
    /// </summary>
    public static class GuitarSynth
    {
        const int SR = 44100;

        // strum pattern for a 4/4 bar: (beat, isDownstroke, accent)
        static readonly (float beat, bool down, float vel)[] Pattern =
        {
            (0f, true, 1f), (1f, true, 0.8f), (1.5f, false, 0.6f), (2.5f, false, 0.65f), (3f, true, 0.8f), (3.5f, false, 0.6f)
        };

        public static AudioClip Render(Song song)
        {
            int total = Mathf.CeilToInt(song.Length * SR);
            var buf = new float[total];
            var rng = new System.Random(1234);
            float beat = song.BeatDur;

            // intro: hi-hats on bar 1, count-in clicks on bar 2
            for (int i = 0; i < 8; i++) HiHat(buf, i * beat * 0.5f, 0.035f, rng);
            for (int i = 0; i < 4; i++) Click(buf, song.BarDur + i * beat, i == 0 ? 1600f : 1100f);

            for (int b = 0; b < song.Bars.Count; b++)
            {
                var (barStart, chord, last) = song.Bars[b];

                if (last)
                {
                    Strum(buf, barStart, chord, true, 1f, 3.2f, rng);
                    Bass(buf, barStart, chord.BassMidi, 0.32f, 2.5f);
                    Kick(buf, barStart);
                    continue;
                }

                for (int p = 0; p < Pattern.Length; p++)
                {
                    float t = barStart + Pattern[p].beat * beat;
                    float next = p + 1 < Pattern.Length ? barStart + Pattern[p + 1].beat * beat : barStart + song.BarDur;
                    Strum(buf, t, chord, Pattern[p].down, Pattern[p].vel, next - t + 0.04f, rng);
                }
                Bass(buf, barStart, chord.BassMidi, 0.3f, beat * 1.9f);
                Bass(buf, barStart + 2 * beat, chord.BassMidi, 0.24f, beat * 1.9f);
                Kick(buf, barStart);
                Kick(buf, barStart + 2 * beat);
                Snare(buf, barStart + beat, rng);
                Snare(buf, barStart + 3 * beat, rng);
                for (int h = 0; h < 8; h++) HiHat(buf, barStart + h * beat * 0.5f, h % 2 == 0 ? 0.03f : 0.018f, rng);
            }

            // normalize + gentle soft clip
            float peak = 0.0001f;
            for (int i = 0; i < total; i++) peak = Mathf.Max(peak, Mathf.Abs(buf[i]));
            float gain = 0.9f / peak;
            for (int i = 0; i < total; i++) buf[i] = (float)System.Math.Tanh(buf[i] * gain * 1.1f) * 0.92f;

            var clip = AudioClip.Create(song.Title, total, 1, SR, false);
            clip.SetData(buf, 0);
            return clip;
        }

        static float MidiToHz(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

        static void Strum(float[] buf, float time, ChordShape chord, bool down, float vel, float dur, System.Random rng)
        {
            const float spread = 0.012f;
            int order = 0;
            for (int k = 0; k < 6; k++)
            {
                int s = down ? k : 5 - k;
                if (chord.Frets[s] < 0) continue;
                if (!down && s < 2) continue; // upstrokes catch only the higher strings
                int midi = ChordShape.OpenMidi[s] + chord.Frets[s];
                float t = time + order * spread * (down ? 1f : 0.8f);
                Pluck(buf, t, MidiToHz(midi), 0.16f * vel * (down ? 1f : 0.85f), dur - order * spread, down ? 2 : 3, rng);
                order++;
            }
        }

        static void Pluck(float[] buf, float startSec, float freq, float amp, float durSec, int smoothing, System.Random rng)
        {
            int start = Mathf.RoundToInt(startSec * SR);
            int len = Mathf.RoundToInt(durSec * SR);
            int n = Mathf.Max(2, Mathf.RoundToInt(SR / freq));
            var d = new float[n];
            float mean = 0;
            for (int i = 0; i < n; i++) { d[i] = (float)(rng.NextDouble() * 2 - 1); }
            for (int pass = 0; pass < smoothing; pass++)
                for (int i = 0; i < n; i++) d[i] = 0.5f * (d[i] + d[(i + 1) % n]);
            for (int i = 0; i < n; i++) mean += d[i];
            mean /= n;
            for (int i = 0; i < n; i++) d[i] -= mean;

            int fade = (int)(0.025f * SR);
            int idx = 0;
            for (int i = 0; i < len; i++)
            {
                int o = start + i;
                if (o >= buf.Length) break;
                float v = d[idx];
                int j = idx + 1; if (j == n) j = 0;
                d[idx] = 0.4985f * (d[idx] + d[j]);
                idx = j;
                float env = i > len - fade ? (len - i) / (float)fade : 1f;
                if (o >= 0) buf[o] += v * amp * env;
            }
        }

        static void Bass(float[] buf, float startSec, int midi, float amp, float durSec)
        {
            int start = Mathf.RoundToInt(startSec * SR);
            int len = Mathf.RoundToInt(durSec * SR);
            float f = MidiToHz(midi);
            for (int i = 0; i < len && start + i < buf.Length; i++)
            {
                float t = i / (float)SR;
                float env = Mathf.Min(1f, t / 0.008f) * Mathf.Exp(-t * 2.2f) * Mathf.Min(1f, (len - i) / (0.03f * SR));
                float ph = 2f * Mathf.PI * f * t;
                buf[start + i] += amp * env * (Mathf.Sin(ph) + 0.25f * Mathf.Sin(2 * ph));
            }
        }

        static void Kick(float[] buf, float startSec)
        {
            int start = Mathf.RoundToInt(startSec * SR);
            int len = (int)(0.25f * SR);
            float ph = 0;
            for (int i = 0; i < len && start + i < buf.Length; i++)
            {
                float t = i / (float)SR;
                float f = 45f + 90f * Mathf.Exp(-t * 30f);
                ph += 2f * Mathf.PI * f / SR;
                buf[start + i] += 0.42f * Mathf.Sin(ph) * Mathf.Exp(-t * 14f);
            }
        }

        static void Snare(float[] buf, float startSec, System.Random rng)
        {
            int start = Mathf.RoundToInt(startSec * SR);
            int len = (int)(0.18f * SR);
            float lp = 0;
            for (int i = 0; i < len && start + i < buf.Length; i++)
            {
                float t = i / (float)SR;
                float noise = (float)(rng.NextDouble() * 2 - 1);
                lp += (noise - lp) * 0.35f;
                float tone = Mathf.Sin(2f * Mathf.PI * 190f * t) * Mathf.Exp(-t * 35f);
                buf[start + i] += (0.1f * (noise - lp) + 0.06f * tone) * Mathf.Exp(-t * 22f);
            }
        }

        static void HiHat(float[] buf, float startSec, float amp, System.Random rng)
        {
            int start = Mathf.RoundToInt(startSec * SR);
            int len = (int)(0.05f * SR);
            float prev = 0;
            for (int i = 0; i < len && start + i < buf.Length; i++)
            {
                float t = i / (float)SR;
                float noise = (float)(rng.NextDouble() * 2 - 1);
                float hp = noise - prev; prev = noise;
                buf[start + i] += amp * hp * Mathf.Exp(-t * 80f);
            }
        }

        static void Click(float[] buf, float startSec, float freq)
        {
            int start = Mathf.RoundToInt(startSec * SR);
            int len = (int)(0.06f * SR);
            for (int i = 0; i < len && start + i < buf.Length; i++)
            {
                float t = i / (float)SR;
                buf[start + i] += 0.3f * Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-t * 70f);
            }
        }
    }
}
