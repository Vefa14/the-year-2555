using System;
using System.IO;
using UnityEngine;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Kleiner Klangbaukasten: Oszillatoren, Rauschen, Filter, Hüllkurven, Hall.
    /// Alle Klänge des Spiels entstehen hieraus – eine eigene, zusammenhängende Klangwelt.
    /// </summary>
    public class Snd
    {
        public const int SR = 44100;
        public float[] d;

        public Snd(float seconds) { d = new float[Mathf.Max(1, Mathf.RoundToInt(seconds * SR))]; }
        public Snd(float[] data) { d = data; }
        public int N => d.Length;
        public float Seconds => (float)d.Length / SR;

        static System.Random rnd = new System.Random(2555);
        public static void Reseed(int seed) => rnd = new System.Random(seed);
        public static float Rand(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        // ------------------------------------------------------------ Quellen

        public delegate float Curve(float t);   // t in Sekunden

        public static Snd Sine(float seconds, Curve freq, Curve amp = null, float phase = 0f)
        {
            var s = new Snd(seconds);
            double ph = phase;
            for (int i = 0; i < s.N; i++)
            {
                float t = (float)i / SR;
                ph += 2.0 * Math.PI * freq(t) / SR;
                s.d[i] = (float)Math.Sin(ph) * (amp != null ? amp(t) : 1f);
            }
            return s;
        }

        public static Snd Saw(float seconds, Curve freq, Curve amp = null)
        {
            var s = new Snd(seconds);
            double ph = 0;
            for (int i = 0; i < s.N; i++)
            {
                float t = (float)i / SR;
                ph += freq(t) / SR;
                ph -= Math.Floor(ph);
                s.d[i] = (float)(ph * 2.0 - 1.0) * (amp != null ? amp(t) : 1f);
            }
            return s;
        }

        public static Snd Square(float seconds, Curve freq, Curve amp = null, float duty = 0.5f)
        {
            var s = new Snd(seconds);
            double ph = 0;
            for (int i = 0; i < s.N; i++)
            {
                float t = (float)i / SR;
                ph += freq(t) / SR;
                ph -= Math.Floor(ph);
                s.d[i] = (ph < duty ? 1f : -1f) * (amp != null ? amp(t) : 1f);
            }
            return s;
        }

        /// <summary>Frequenzmodulation: Träger, Modulator-Verhältnis und Hub.</summary>
        public static Snd Fm(float seconds, Curve freq, float ratio, Curve index, Curve amp = null)
        {
            var s = new Snd(seconds);
            double pc = 0, pm = 0;
            for (int i = 0; i < s.N; i++)
            {
                float t = (float)i / SR;
                float f = freq(t);
                pm += 2.0 * Math.PI * f * ratio / SR;
                pc += 2.0 * Math.PI * f / SR;
                s.d[i] = (float)Math.Sin(pc + index(t) * Math.Sin(pm)) * (amp != null ? amp(t) : 1f);
            }
            return s;
        }

        public static Snd Noise(float seconds, Curve amp = null)
        {
            var s = new Snd(seconds);
            for (int i = 0; i < s.N; i++)
            {
                float t = (float)i / SR;
                s.d[i] = ((float)rnd.NextDouble() * 2f - 1f) * (amp != null ? amp(t) : 1f);
            }
            return s;
        }

        // ------------------------------------------------------------ Hüllkurven

        public static Curve Const(float v) => t => v;
        public static Curve Decay(float time, float power = 1f) => t => Mathf.Pow(Mathf.Exp(-t / Mathf.Max(time, 1e-4f)), power);
        public static Curve Glide(float from, float to, float time) => t => Mathf.Lerp(to, from, Mathf.Exp(-t / Mathf.Max(time, 1e-4f)));
        public static Curve Line(float from, float to, float time) => t => Mathf.Lerp(from, to, Mathf.Clamp01(t / time));
        public static Curve Adsr(float a, float dTime, float sustain, float hold, float r) => t =>
        {
            if (t < a) return t / a;
            if (t < a + dTime) return Mathf.Lerp(1f, sustain, (t - a) / dTime);
            if (t < a + dTime + hold) return sustain;
            return sustain * Mathf.Clamp01(1f - (t - a - dTime - hold) / r);
        };

        public Snd Env(Curve c)
        {
            for (int i = 0; i < N; i++) d[i] *= c((float)i / SR);
            return this;
        }

        public Snd Gain(float g) { for (int i = 0; i < N; i++) d[i] *= g; return this; }

        public Snd Fade(float inTime, float outTime)
        {
            int ni = Mathf.RoundToInt(inTime * SR), no = Mathf.RoundToInt(outTime * SR);
            for (int i = 0; i < ni && i < N; i++) d[i] *= (float)i / ni;
            for (int i = 0; i < no && i < N; i++) d[N - 1 - i] *= (float)i / no;
            return this;
        }

        // ------------------------------------------------------------ Filter

        /// <summary>Biquad-Filter. type: 0 Tiefpass, 1 Hochpass, 2 Bandpass. Grenzfrequenz darf sich über die Zeit ändern.</summary>
        public Snd Filter(int type, Curve cutoff, float q = 0.707f)
        {
            float x1 = 0, x2 = 0, y1 = 0, y2 = 0;
            float b0 = 0, b1 = 0, b2 = 0, a1 = 0, a2 = 0;
            for (int i = 0; i < N; i++)
            {
                if ((i & 31) == 0)
                {
                    float f = Mathf.Clamp(cutoff((float)i / SR), 20f, SR * 0.45f);
                    float w = 2f * Mathf.PI * f / SR;
                    float alpha = Mathf.Sin(w) / (2f * q), cs = Mathf.Cos(w);
                    float a0 = 1f + alpha;
                    if (type == 0) { b0 = (1f - cs) / 2f; b1 = 1f - cs; b2 = (1f - cs) / 2f; }
                    else if (type == 1) { b0 = (1f + cs) / 2f; b1 = -(1f + cs); b2 = (1f + cs) / 2f; }
                    else { b0 = alpha; b1 = 0f; b2 = -alpha; }
                    b0 /= a0; b1 /= a0; b2 /= a0;
                    a1 = -2f * cs / a0; a2 = (1f - alpha) / a0;
                }
                float x = d[i];
                float y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1; x1 = x; y2 = y1; y1 = y;
                d[i] = y;
            }
            return this;
        }

        public Snd Lp(float f, float q = 0.707f) => Filter(0, Const(f), q);
        public Snd Hp(float f, float q = 0.707f) => Filter(1, Const(f), q);
        public Snd Bp(float f, float q = 2f) => Filter(2, Const(f), q);

        public Snd Drive(float amount)
        {
            for (int i = 0; i < N; i++) d[i] = (float)Math.Tanh(d[i] * amount);
            return this;
        }

        public Snd Crush(int hold)
        {
            float last = 0;
            for (int i = 0; i < N; i++) { if (i % hold == 0) last = d[i]; d[i] = last; }
            return this;
        }

        /// <summary>Kammfilter: metallische Resonanz.</summary>
        public Snd Comb(float freq, float feedback)
        {
            int delay = Mathf.Max(1, Mathf.RoundToInt(SR / freq));
            for (int i = delay; i < N; i++) d[i] += d[i - delay] * feedback;
            return this;
        }

        public Snd Echo(float time, float feedback, float mix)
        {
            int delay = Mathf.Max(1, Mathf.RoundToInt(time * SR));
            var o = (float[])d.Clone();
            for (int i = delay; i < N; i++) { o[i] += o[i - delay] * feedback; }
            for (int i = 0; i < N; i++) d[i] = d[i] * (1f - mix) + o[i] * mix;
            return this;
        }

        /// <summary>Einfacher Hall (vier Kämme, zwei Allpässe). Verlängert den Klang um tail Sekunden.</summary>
        public Snd Reverb(float size, float mix, float tail = 1.2f, float damp = 0.35f)
        {
            int extra = Mathf.RoundToInt(tail * SR);
            var input = new float[N + extra];
            Array.Copy(d, input, N);
            var wet = new float[input.Length];
            int[] combs = { 1557, 1617, 1491, 1422, 1277, 1356 };
            foreach (int c0 in combs)
            {
                int c = Mathf.RoundToInt(c0 * (0.6f + size));
                var buf = new float[c];
                float filt = 0; int idx = 0;
                float fb = 0.72f + 0.2f * Mathf.Clamp01(size);
                for (int i = 0; i < input.Length; i++)
                {
                    float y = buf[idx];
                    filt = y * (1f - damp) + filt * damp;
                    buf[idx] = input[i] + filt * fb;
                    idx = (idx + 1) % c;
                    wet[i] += y;
                }
            }
            int[] alls = { 225, 556, 441 };
            foreach (int a in alls)
            {
                var buf = new float[a]; int idx = 0;
                for (int i = 0; i < wet.Length; i++)
                {
                    float b = buf[idx];
                    float y = -wet[i] + b;
                    buf[idx] = wet[i] + b * 0.5f;
                    idx = (idx + 1) % a;
                    wet[i] = y;
                }
            }
            for (int i = 0; i < input.Length; i++) input[i] = input[i] * (1f - mix) + wet[i] * mix * 0.16f;
            d = input;
            return this;
        }

        // ------------------------------------------------------------ Mischen

        public Snd Add(Snd other, float at = 0f, float gain = 1f)
        {
            int off = Mathf.RoundToInt(at * SR);
            int need = off + other.N;
            if (need > N) Array.Resize(ref d, need);
            for (int i = 0; i < other.N; i++) d[off + i] += other.d[i] * gain;
            return this;
        }

        public Snd Normalize(float peak = 0.92f)
        {
            float m = 1e-6f;
            for (int i = 0; i < N; i++) m = Mathf.Max(m, Mathf.Abs(d[i]));
            float g = peak / m;
            for (int i = 0; i < N; i++) d[i] *= g;
            return this;
        }

        /// <summary>Macht den Klang nahtlos schleifbar: blendet das Ende über den Anfang.</summary>
        public Snd Loopable(float cross = 0.4f)
        {
            int c = Mathf.Min(Mathf.RoundToInt(cross * SR), N / 2);
            int len = N - c;
            var o = new float[len];
            for (int i = 0; i < len; i++) o[i] = d[i];
            for (int i = 0; i < c; i++)
            {
                float t = (float)i / c;
                o[i] = d[i] * Mathf.Sqrt(t) + d[len + i] * Mathf.Sqrt(1f - t);
            }
            d = o;
            return this;
        }

        public Snd Trim(float seconds)
        {
            int n = Mathf.Min(N, Mathf.RoundToInt(seconds * SR));
            Array.Resize(ref d, n);
            return this;
        }

        public Snd Clone() => new Snd((float[])d.Clone());

        // ------------------------------------------------------------ Datei

        public static void WriteWav(string path, Snd left, Snd right = null)
        {
            int channels = right != null ? 2 : 1;
            int n = right != null ? Mathf.Min(left.N, right.N) : left.N;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using (var fs = new FileStream(path, FileMode.Create))
            using (var w = new BinaryWriter(fs))
            {
                int dataSize = n * channels * 2;
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                w.Write(36 + dataSize);
                w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                w.Write(16); w.Write((short)1); w.Write((short)channels);
                w.Write(SR); w.Write(SR * channels * 2); w.Write((short)(channels * 2)); w.Write((short)16);
                w.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                w.Write(dataSize);
                for (int i = 0; i < n; i++)
                {
                    w.Write((short)(Mathf.Clamp(left.d[i], -1f, 1f) * 32000f));
                    if (right != null) w.Write((short)(Mathf.Clamp(right.d[i], -1f, 1f) * 32000f));
                }
            }
        }
    }
}
