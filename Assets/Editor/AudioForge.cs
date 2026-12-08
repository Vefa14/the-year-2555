using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Y2555.Core;
using static Y2555.EditorTools.Snd;

namespace Y2555.EditorTools
{
    /// <summary>Erzeugt alle Klänge des Spiels per Synthese und trägt sie in die Bibliothek ein.</summary>
    public static partial class AudioForge
    {
        public const string Folder = "Assets/Game/Art/Audio";

        class Entry { public string name; public List<string> paths = new List<string>(); public float volume, pitchVar, range; public bool longClip; }
        static readonly List<Entry> entries = new List<Entry>();

        static void Save(string name, Snd snd, float volume = 1f, float pitchVar = 0.06f, float range = 60f, Snd right = null, bool longClip = false)
        {
            var e = entries.Find(x => x.name == name);
            if (e == null) { e = new Entry { name = name, volume = volume, pitchVar = pitchVar, range = range, longClip = longClip }; entries.Add(e); }
            string file = $"{Folder}/{name.Replace(' ', '_')}_{e.paths.Count + 1}.wav";
            WriteWav(file, snd, right);
            e.paths.Add(file);
        }

        // ------------------------------------------------------------ Waffen

        static Snd RifleShot(int v)
        {
            Reseed(100 + v);
            var s = new Snd(0.5f);
            // Knall: breites Rauschen, sehr kurz
            s.Add(Noise(0.09f, Decay(0.016f)).Hp(900f).Gain(1.0f));
            // Körper: Bandrauschen
            s.Add(Noise(0.16f, Decay(0.04f)).Bp(1500f + v * 130f, 1.2f).Gain(1.5f));
            // Druck: fallender Sinus
            s.Add(Sine(0.14f, Glide(240f, 58f, 0.03f), Decay(0.05f)).Gain(1.3f));
            // Mechanik: metallisches Klicken des Verschlusses
            s.Add(Noise(0.03f, Decay(0.006f)).Bp(3600f, 4f).Comb(1900f, 0.6f).Gain(0.5f), 0.045f);
            s.Drive(1.9f);
            s.Reverb(0.5f, 0.3f, 0.5f, 0.5f);
            return s.Fade(0.0005f, 0.12f).Normalize(0.95f);
        }

        static Snd HeavyShot(int v)
        {
            Reseed(140 + v);
            var s = new Snd(0.6f);
            s.Add(Noise(0.12f, Decay(0.02f)).Hp(500f));
            s.Add(Noise(0.25f, Decay(0.07f)).Bp(700f + v * 60f, 1f).Gain(1.8f));
            s.Add(Sine(0.25f, Glide(170f, 38f, 0.05f), Decay(0.09f)).Gain(1.8f));
            s.Add(Noise(0.04f, Decay(0.008f)).Bp(2500f, 5f).Comb(1200f, 0.7f).Gain(0.6f), 0.05f);
            s.Drive(2.4f).Reverb(0.7f, 0.3f, 0.7f, 0.5f);
            return s.Fade(0.0005f, 0.15f).Normalize(0.95f);
        }

        static Snd EnemyShot(int v)
        {
            Reseed(180 + v);
            var s = new Snd(0.45f);
            // Energiewaffe der Maschinen: abfallender Sägezahn mit Biss
            s.Add(Saw(0.22f, Glide(1700f + v * 120f, 240f, 0.035f), Decay(0.07f)).Filter(0, Glide(6000f, 700f, 0.05f), 2.5f));
            s.Add(Noise(0.08f, Decay(0.015f)).Hp(2500f).Gain(0.6f));
            s.Add(Sine(0.12f, Glide(300f, 70f, 0.03f), Decay(0.05f)).Gain(0.8f));
            s.Drive(1.6f).Reverb(0.5f, 0.25f, 0.5f);
            return s.Fade(0.0005f, 0.1f).Normalize(0.9f);
        }

        static Snd ImpactMetal(int v)
        {
            Reseed(200 + v);
            var s = new Snd(0.5f);
            float f = 1500f + v * 420f;
            s.Add(Noise(0.03f, Decay(0.006f)).Hp(1500f));
            s.Add(Sine(0.4f, Const(f), Decay(0.07f)).Gain(0.5f));
            s.Add(Sine(0.4f, Const(f * 1.47f), Decay(0.05f)).Gain(0.35f));
            s.Add(Sine(0.4f, Const(f * 2.31f), Decay(0.03f)).Gain(0.25f));
            s.Add(Noise(0.08f, Decay(0.02f)).Bp(f * 0.7f, 6f).Gain(0.7f));
            return s.Reverb(0.3f, 0.2f, 0.3f).Fade(0.0005f, 0.1f).Normalize(0.85f);
        }

        static Snd ImpactStone(int v)
        {
            Reseed(230 + v);
            var s = new Snd(0.35f);
            s.Add(Noise(0.12f, Decay(0.025f)).Lp(1800f - v * 200f).Gain(1.4f));
            s.Add(Sine(0.1f, Glide(190f, 70f, 0.02f), Decay(0.03f)));
            s.Add(Noise(0.25f, Decay(0.07f)).Hp(2500f).Gain(0.16f), 0.03f);
            return s.Drive(1.4f).Fade(0.0005f, 0.08f).Normalize(0.85f);
        }

        static Snd Explosion(int v)
        {
            Reseed(260 + v);
            var s = new Snd(2.2f);
            s.Add(Noise(0.2f, Decay(0.03f)).Hp(400f));
            s.Add(Noise(1.6f, Decay(0.35f)).Filter(0, Glide(3200f, 180f, 0.3f), 0.8f).Gain(2.2f));
            s.Add(Sine(1.2f, Glide(120f, 28f, 0.2f), Decay(0.4f)).Gain(2.4f));
            // nachrieselnde Trümmer
            for (int i = 0; i < 9; i++)
                s.Add(Noise(0.05f, Decay(0.012f)).Bp(Rand(1200f, 4500f), 5f).Gain(Rand(0.1f, 0.3f)), Rand(0.3f, 1.4f));
            s.Drive(2.2f).Reverb(0.9f, 0.35f, 1.4f, 0.6f);
            return s.Fade(0.0005f, 0.4f).Normalize(0.97f);
        }

        // ------------------------------------------------------------ Mechanik

        static Snd Click(float freq, float len = 0.05f)
        {
            var s = new Snd(len + 0.05f);
            s.Add(Noise(len, Decay(len * 0.18f)).Bp(freq, 3.5f).Gain(1.5f));
            s.Add(Sine(len, Const(freq * 0.4f), Decay(len * 0.2f)).Gain(0.4f));
            return s;
        }

        static Snd Reload()
        {
            Reseed(300);
            var s = new Snd(1.8f);
            s.Add(Click(1800f, 0.05f), 0.16f);                                   // Riegel
            s.Add(Noise(0.2f, Line(0f, 1f, 0.2f)).Bp(900f, 2f).Gain(0.25f), 0.2f); // Magazin gleitet heraus
            s.Add(Click(700f, 0.09f).Gain(0.8f), 0.42f);
            s.Add(Noise(0.22f, Line(1f, 0f, 0.22f)).Bp(1300f, 2f).Gain(0.3f), 0.92f); // neues Magazin
            s.Add(Click(1100f, 0.07f).Gain(1.2f), 1.12f);
            s.Add(Click(2600f, 0.04f), 1.42f);                                   // Verschluss
            s.Add(Click(1500f, 0.06f).Gain(1.3f), 1.5f);
            return s.Reverb(0.2f, 0.12f, 0.2f).Normalize(0.7f);
        }

        static Snd Servo(float f0, float f1, float len, int seed)
        {
            Reseed(seed);
            var s = Saw(len, Line(f0, f1, len), Adsr(0.03f, 0.05f, 0.8f, len - 0.16f, 0.08f));
            s.Filter(2, Line(f0 * 3f, f1 * 3f, len), 3f);
            s.Add(Noise(len, Adsr(0.02f, 0.05f, 0.5f, len - 0.12f, 0.05f)).Bp((f0 + f1) * 2f, 4f).Gain(0.25f));
            // feines Rattern des Getriebes
            var gear = Square(len, Const(Mathf.Lerp(f0, f1, 0.5f) * 0.25f), Const(0.3f)).Hp(900f);
            s.Add(gear, 0f, 0.2f);
            return s.Fade(0.01f, 0.04f).Normalize(0.75f);
        }

        static Snd Clank(float pitch, int seed)
        {
            Reseed(seed);
            var s = new Snd(0.9f);
            s.Add(Noise(0.05f, Decay(0.008f)).Hp(800f).Gain(1.2f));
            s.Add(Sine(0.3f, Glide(160f * pitch, 60f * pitch, 0.03f), Decay(0.06f)).Gain(1.6f));
            float[] part = { 410f, 643f, 977f, 1432f, 2210f };
            foreach (float p in part) s.Add(Sine(0.6f, Const(p * pitch * Rand(0.97f, 1.03f)), Decay(Rand(0.05f, 0.16f))).Gain(0.25f));
            return s.Drive(1.5f).Reverb(0.5f, 0.25f, 0.5f).Fade(0.0005f, 0.2f).Normalize(0.92f);
        }

        static Snd Sparks(int seed)
        {
            Reseed(seed);
            var s = new Snd(0.5f);
            for (int i = 0; i < 14; i++)
                s.Add(Noise(0.012f, Decay(0.003f)).Hp(Rand(3000f, 7000f)).Gain(Rand(0.3f, 1f)), Rand(0f, 0.4f) * Rand(0f, 1f));
            return s.Normalize(0.7f);
        }

        static Snd Hiss(float len)
        {
            Reseed(410);
            var s = Noise(len, t => Mathf.Exp(-t / (len * 0.3f)) * Mathf.Clamp01(t / 0.03f));
            s.Filter(1, Glide(5200f, 1800f, len * 0.4f), 1.2f);
            s.Add(Noise(len, Decay(len * 0.12f)).Bp(900f, 2f).Gain(0.3f));
            return s.Reverb(0.4f, 0.2f, 0.6f).Fade(0.005f, 0.3f).Normalize(0.75f);
        }

        // ------------------------------------------------------------ Spieler

        static Snd Step(int v, bool metal)
        {
            Reseed(500 + v + (metal ? 50 : 0));
            var s = new Snd(0.3f);
            s.Add(Noise(0.08f, Decay(0.018f)).Lp(metal ? 2600f : 900f + v * 90f).Gain(1.3f));
            s.Add(Sine(0.07f, Glide(130f, 60f, 0.015f), Decay(0.02f)).Gain(0.9f));
            s.Add(Noise(0.12f, Decay(0.035f)).Hp(3000f).Gain(0.08f), 0.02f);
            if (metal) s.Add(Sine(0.2f, Const(520f + v * 60f), Decay(0.04f)).Gain(0.2f));
            // Anzug: leises Servo im Knie
            s.Add(Saw(0.06f, Line(300f, 420f, 0.06f), Decay(0.03f)).Bp(1200f, 3f).Gain(0.06f), 0.05f);
            return s.Fade(0.0005f, 0.05f).Normalize(0.6f);
        }

        static Snd Jet()
        {
            Reseed(560);
            var s = Noise(0.55f, Adsr(0.01f, 0.08f, 0.5f, 0.12f, 0.3f));
            s.Filter(2, Glide(600f, 2400f, 0.12f), 1.1f);
            s.Add(Sine(0.3f, Glide(60f, 110f, 0.1f), Decay(0.1f)).Gain(0.7f));
            s.Add(Noise(0.5f, Decay(0.12f)).Hp(5000f).Gain(0.2f));
            return s.Drive(1.5f).Fade(0.003f, 0.2f).Normalize(0.8f);
        }

        static Snd Land()
        {
            Reseed(570);
            var s = new Snd(0.5f);
            s.Add(Noise(0.15f, Decay(0.03f)).Lp(700f).Gain(1.5f));
            s.Add(Sine(0.2f, Glide(110f, 40f, 0.03f), Decay(0.06f)).Gain(1.5f));
            s.Add(Saw(0.12f, Line(500f, 250f, 0.12f), Decay(0.05f)).Bp(1000f, 3f).Gain(0.1f), 0.03f);
            return s.Drive(1.3f).Fade(0.0005f, 0.1f).Normalize(0.8f);
        }

        static Snd SlideSound()
        {
            Reseed(580);
            var s = Noise(0.9f, Adsr(0.03f, 0.1f, 0.7f, 0.35f, 0.4f));
            s.Filter(2, Glide(2200f, 700f, 0.4f), 0.9f);
            return s.Fade(0.01f, 0.3f).Normalize(0.5f);
        }

        static Snd PlayerHit(int v)
        {
            Reseed(590 + v);
            var s = new Snd(0.4f);
            s.Add(Sine(0.2f, Glide(140f, 50f, 0.04f), Decay(0.06f)).Gain(1.5f));
            s.Add(Noise(0.1f, Decay(0.02f)).Bp(1200f, 1.5f).Gain(0.8f));
            s.Add(Square(0.15f, Const(90f + v * 12f), Decay(0.05f)).Crush(6).Gain(0.25f));
            return s.Drive(2f).Fade(0.0005f, 0.1f).Normalize(0.8f);
        }

        static Snd SuitFail()
        {
            Reseed(600);
            var s = new Snd(2.2f);
            s.Add(Saw(1.6f, Glide(520f, 40f, 0.5f), Decay(0.7f)).Filter(0, Glide(3000f, 200f, 0.6f), 2f));
            s.Add(Noise(1.8f, t => (Mathf.Sin(t * 37f) > 0.2f ? 1f : 0.1f) * Mathf.Exp(-t / 0.7f)).Hp(2500f).Gain(0.3f));
            s.Add(Sine(2f, Const(55f), Decay(0.9f)).Gain(0.8f));
            return s.Reverb(0.8f, 0.3f, 0.8f).Fade(0.01f, 0.5f).Normalize(0.8f);
        }

        // ------------------------------------------------------------ Roboterstimmen

        /// <summary>Pieptöne als Sprache: eine Folge kurzer Töne mit Tonhöhenverlauf.</summary>
        static Snd Beeps(int seed, int count, float baseFreq, float spread, float noteLen, float gap, int wave, float glide = 0.25f)
        {
            Reseed(seed);
            var s = new Snd(count * (noteLen + gap) + 0.3f);
            float t = 0f;
            for (int i = 0; i < count; i++)
            {
                float f = baseFreq * Mathf.Pow(2f, Rand(-spread, spread));
                float f2 = f * Mathf.Pow(2f, Rand(-glide, glide));
                float len = noteLen * Rand(0.6f, 1.3f);
                Snd n;
                var amp = Adsr(0.006f, 0.02f, 0.8f, Mathf.Max(0.01f, len - 0.05f), 0.03f);
                if (wave == 0) n = Sine(len, Line(f, f2, len), amp);
                else if (wave == 1) n = Square(len, Line(f, f2, len), amp, 0.35f).Lp(f * 4f);
                else if (wave == 2) n = Fm(len, Line(f, f2, len), 2.01f, Decay(len * 0.5f), amp);
                else n = Saw(len, Line(f, f2, len), amp).Filter(2, Line(f * 2f, f2 * 3f, len), 4f);
                s.Add(n, t, 0.8f);
                t += len + gap * Rand(0.5f, 1.5f);
            }
            return s.Trim(t + 0.25f).Reverb(0.25f, 0.15f, 0.25f).Normalize(0.7f);
        }

        static Snd AlarmChirp()
        {
            var s = new Snd(0.5f);
            for (int i = 0; i < 3; i++) s.Add(Square(0.09f, Line(1900f, 2700f, 0.09f), Adsr(0.004f, 0.01f, 0.9f, 0.05f, 0.02f), 0.3f).Lp(6000f), i * 0.12f, 0.6f);
            return s.Normalize(0.6f);
        }

        static Snd RollLoop()
        {
            Reseed(700);
            var s = Noise(2.4f, Const(1f)).Lp(420f).Gain(1.2f);
            // Lagerklackern der Rollen
            var clicks = new Snd(2.4f);
            for (float t = 0f; t < 2.35f; t += 0.075f)
                clicks.Add(Noise(0.012f, Decay(0.003f)).Bp(Rand(1500f, 2600f), 6f).Gain(Rand(0.3f, 0.7f)), t + Rand(0f, 0.012f));
            s.Add(clicks, 0f, 0.6f);
            s.Add(Saw(2.4f, t => 190f + Mathf.Sin(t * 5.2f) * 8f, Const(0.12f)).Bp(600f, 3f));
            return s.Loopable(0.3f).Normalize(0.5f);
        }

        static Snd HoverLoop(float f, int seed)
        {
            Reseed(seed);
            var s = Saw(3f, t => f + Mathf.Sin(t * 2.094f * 2f) * 3f, Const(0.5f)).Lp(f * 5f);
            s.Add(Sine(3f, t => f * 0.5f, Const(0.7f)));
            s.Add(Noise(3f, t => 0.35f + 0.15f * Mathf.Sin(t * 2.094f * 3f)).Bp(f * 9f, 1.2f).Gain(0.5f));
            return s.Loopable(0.4f).Normalize(0.5f);
        }

        // ------------------------------------------------------------ Kapseln

        static Snd CapsuleTake()
        {
            var s = new Snd(0.6f);
            s.Add(Click(2200f, 0.03f), 0f, 0.6f);
            s.Add(Fm(0.16f, Const(1320f), 2.01f, Decay(0.08f), Adsr(0.004f, 0.02f, 0.7f, 0.08f, 0.05f)), 0.03f, 0.6f);
            s.Add(Fm(0.3f, Const(1980f), 2.01f, Decay(0.12f), Adsr(0.004f, 0.03f, 0.6f, 0.1f, 0.15f)), 0.13f, 0.6f);
            return s.Reverb(0.3f, 0.2f, 0.4f).Normalize(0.7f);
        }

        static Snd HoloBuild()
        {
            Reseed(1500);
            float len = 2.6f;
            var s = Saw(len, Line(110f, 440f, len), Adsr(0.2f, 0.1f, 0.8f, len - 0.5f, 0.2f)).Filter(2, Line(400f, 2600f, len), 3f);
            s.Add(Sine(len, Line(220f, 880f, len), Line(0f, 0.6f, len)));
            // Abtastknistern
            var ticks = new Snd(len);
            for (float t = 0.1f; t < len - 0.1f; t += Rand(0.03f, 0.07f)) ticks.Add(Noise(0.01f, Decay(0.002f)).Hp(Rand(3000f, 8000f)).Gain(Rand(0.2f, 0.6f)), t);
            s.Add(ticks, 0f, 0.5f);
            return s.Reverb(0.4f, 0.2f, 0.5f).Fade(0.02f, 0.1f).Normalize(0.7f);
        }

        static Snd HoloFade()
        {
            Reseed(1510);
            float len = 1.1f;
            var s = Saw(len, Line(700f, 90f, len), Adsr(0.01f, 0.1f, 0.6f, len - 0.4f, 0.3f)).Filter(2, Line(2400f, 300f, len), 3f);
            var ticks = new Snd(len);
            for (float t = 0f; t < len - 0.1f; t += Rand(0.015f, 0.05f)) ticks.Add(Noise(0.012f, Decay(0.003f)).Hp(Rand(2500f, 7000f)).Gain(Rand(0.2f, 0.7f) * (1f - t / len)), t);
            s.Add(ticks, 0f, 0.7f);
            return s.Crush(3).Reverb(0.4f, 0.25f, 0.6f).Fade(0.005f, 0.2f).Normalize(0.7f);
        }

        static Snd BarrelLoop()
        {
            Reseed(1520);
            var s = Saw(2f, t => 96f + Mathf.Sin(t * Mathf.PI * 3f) * 1.5f, Const(0.5f)).Lp(900f);
            s.Add(Noise(2f, Const(0.4f)).Bp(2400f, 1.5f).Gain(0.35f));
            var clicks = new Snd(2f);
            for (float t = 0f; t < 1.98f; t += 1f / 36f) clicks.Add(Noise(0.006f, Decay(0.002f)).Bp(3200f, 5f).Gain(0.5f), t);
            s.Add(clicks, 0f, 0.5f);
            return s.Loopable(0.3f).Normalize(0.5f);
        }

        static Snd ShieldHit(int v)
        {
            Reseed(1530 + v);
            var s = new Snd(0.7f);
            s.Add(Fm(0.5f, Glide(900f + v * 180f, 300f, 0.08f), 1.41f, Decay(0.2f), Decay(0.14f)).Gain(0.8f));
            s.Add(Noise(0.08f, Decay(0.02f)).Hp(3000f).Gain(0.6f));
            return s.Reverb(0.5f, 0.3f, 0.6f).Normalize(0.7f);
        }

        // ------------------------------------------------------------ THE WARDEN

        static Snd WardenHorn()
        {
            Reseed(1600);
            float len = 2.8f;
            var s = new Snd(len + 1f);
            float[] part = { 41f, 61.5f, 82f, 123f };
            foreach (float f in part)
                s.Add(Saw(len, t => f * (1f + 0.012f * Mathf.Sin(t * 5f)) * Mathf.Lerp(0.82f, 1f, Mathf.Clamp01(t / 0.5f)), Adsr(0.25f, 0.3f, 0.85f, len - 1.1f, 0.5f)).Filter(0, Line(300f, 1500f, len * 0.6f), 2.2f).Gain(0.5f));
            s.Add(Noise(len, Adsr(0.4f, 0.4f, 0.5f, len - 1.4f, 0.6f)).Bp(420f, 1.2f).Gain(0.35f));
            s.Add(Square(len, Const(20.5f), Adsr(0.1f, 0.2f, 0.7f, len - 0.8f, 0.4f), 0.3f).Lp(240f).Gain(0.5f));
            return s.Drive(2.4f).Reverb(1.6f, 0.4f, 2.2f).Fade(0.02f, 0.6f).Normalize(0.9f);
        }

        static Snd MortarThump(int v)
        {
            Reseed(1610 + v);
            var s = new Snd(1.2f);
            s.Add(Sine(0.5f, Glide(150f, 38f, 0.05f), Decay(0.14f)).Drive(2f).Gain(1.4f));
            s.Add(Noise(0.25f, Decay(0.05f)).Bp(600f + v * 120f, 1.2f).Gain(0.7f));
            s.Add(Noise(0.6f, t => Mathf.Exp(-t / 0.2f) * Mathf.Clamp01(t / 0.05f)).Filter(2, Glide(2400f, 500f, 0.2f), 2f).Gain(0.3f), 0.04f);
            return s.Reverb(0.9f, 0.3f, 1f).Normalize(0.85f);
        }

        static Snd BeamCharge()
        {
            Reseed(1620);
            float len = 1.25f;
            var s = Saw(len, Line(180f, 1500f, len), Line(0.1f, 1f, len)).Filter(2, Line(500f, 5200f, len), 4f);
            s.Add(Sine(len, Line(360f, 3000f, len), Line(0f, 0.5f, len)));
            s.Add(Noise(len, Line(0f, 0.4f, len)).Hp(4000f).Gain(0.4f));
            return s.Fade(0.02f, 0.02f).Normalize(0.7f);
        }

        static Snd BeamLoop()
        {
            Reseed(1630);
            var s = Saw(2f, t => 110f + Mathf.Sin(t * Mathf.PI * 5f) * 4f, Const(0.6f)).Drive(3f).Lp(2600f);
            s.Add(Square(2f, Const(55f), Const(0.4f), 0.4f).Lp(500f));
            s.Add(Noise(2f, t => 0.5f + 0.2f * Mathf.Sin(t * Mathf.PI * 9f)).Bp(3400f, 1.4f).Gain(0.6f));
            s.Add(Sine(2f, t => 1760f + Mathf.Sin(t * Mathf.PI * 13f) * 30f, Const(0.12f)));
            return s.Loopable(0.3f).Normalize(0.6f);
        }

        /// <summary>Bossmusik: schwer, langsam, unerbittlich – Schmiedehämmer statt Schlagzeug.</summary>
        static void WardenMusic(out Snd left, out Snd right)
        {
            Reseed(1640);
            float bpm = 92f, beat = 60f / bpm;
            int beats = 32;
            var l = new Snd(beats * beat + 2f); var r = new Snd(beats * beat + 2f);
            int[] bass = { 0, 0, -1, 0, 0, 0, 3, 1, 0, 0, -1, 0, 0, 6, 5, 1 };
            for (int b = 0; b < beats * 2; b++)
            {
                float at = b * beat * 0.5f;
                int n = bass[b % bass.Length] - 17;
                var bs = Saw(beat * 0.48f, Const(Note(n)), Decay(0.16f)).Filter(0, Glide(1200f, 180f, 0.09f), 3.5f).Drive(3f).Gain(0.7f);
                l.Add(bs, at); r.Add(bs, at);
                if (b % 4 == 0)
                {
                    // Hammer auf Amboss
                    var hit = Sine(0.4f, Glide(120f, 34f, 0.04f), Decay(0.14f)).Drive(2.6f).Gain(1.3f);
                    hit.Add(Clank(0.45f, 1650 + b).Gain(0.4f));
                    l.Add(hit, at); r.Add(hit, at);
                }
                if (b % 8 == 6)
                {
                    var anvil = Clank(1.9f, 1700 + b).Gain(0.5f);
                    if ((b / 8) % 2 == 0) l.Add(anvil, at); else r.Add(anvil, at);
                }
                if (b % 2 == 1)
                {
                    var tick = Noise(0.05f, Decay(0.012f)).Bp(5200f, 3f).Gain(0.16f);
                    l.Add(tick, at, b % 4 == 1 ? 1f : 0.4f); r.Add(tick, at, b % 4 == 3 ? 1f : 0.4f);
                }
            }
            // drohende Bläserfläche: phrygisch, mit dem Halbton über dem Grundton
            int[][] chords = { new[] { -12, -5, 0, 3 }, new[] { -11, -4, 1, 5 }, new[] { -12, -5, 0, 3 }, new[] { -14, -7, -2, 3 } };
            for (int bar = 0; bar < 8; bar++)
            {
                var pad = Pad(beat * 4f + 1f, chords[bar % chords.Length], 1100f).Drive(1.6f).Gain(0.8f);
                l.Add(pad, bar * beat * 4f, 0.75f);
                r.Add(pad.Clone().Echo(0.017f, 0f, 0.5f), bar * beat * 4f, 0.75f);
            }
            l.Reverb(0.9f, 0.28f, 1.2f); r.Reverb(0.95f, 0.28f, 1.2f);
            l.Trim(beats * beat); r.Trim(beats * beat);
            l.Normalize(0.62f); r.Normalize(0.62f);
            left = l; right = r;
        }

        static Snd WardenEnd()
        {
            Reseed(1660);
            // Auflösung: ein weiter, heller Akkord, der lange ausklingt
            var s = Pad(7f, new[] { -12, 0, 7, 12, 16, 19 }, 2400f);
            for (int i = 0; i < 4; i++) s.Add(Fm(4f, Const(Note(12 + new[] { 0, 7, 12, 16 }[i])), 3.01f, Decay(0.6f), Decay(1.4f)).Gain(0.12f), 0.3f + i * 0.45f);
            return s.Reverb(1.6f, 0.55f, 3.5f).Fade(0.6f, 2.5f).Normalize(0.6f);
        }

        // ------------------------------------------------------------ Landung

        static Snd PodImpact()
        {
            Reseed(800);
            var s = new Snd(4f);
            s.Add(Noise(0.3f, Decay(0.04f)).Hp(300f).Gain(1.2f));
            s.Add(Noise(2.6f, Decay(0.6f)).Filter(0, Glide(2600f, 120f, 0.5f), 0.8f).Gain(2.6f));
            s.Add(Sine(2f, Glide(90f, 24f, 0.35f), Decay(0.7f)).Gain(3f));
            s.Add(Clank(0.5f, 801), 0.05f, 0.8f);
            for (int i = 0; i < 16; i++)
                s.Add(Noise(0.06f, Decay(0.015f)).Bp(Rand(700f, 3500f), 4f).Gain(Rand(0.08f, 0.3f)), Rand(0.4f, 3f));
            s.Drive(2.4f).Reverb(1f, 0.4f, 2f, 0.6f);
            return s.Fade(0.0005f, 1f).Normalize(0.98f);
        }

        static Snd PodDescent()
        {
            Reseed(810);
            // Wiedereintritt: anschwellendes Dröhnen und Rütteln
            var s = Noise(5f, t => Mathf.Pow(Mathf.Clamp01(t / 5f), 1.6f) * (0.75f + 0.25f * Mathf.Sin(t * 43f)));
            s.Filter(0, Line(300f, 2200f, 5f), 1.4f);
            s.Add(Sine(5f, Line(38f, 62f, 5f), Line(0.2f, 1f, 5f)).Gain(0.9f));
            s.Add(Saw(5f, Line(70f, 150f, 5f), Line(0f, 0.5f, 5f)).Lp(500f));
            return s.Drive(1.6f).Fade(0.3f, 0.02f).Normalize(0.85f);
        }

        // ------------------------------------------------------------ Umgebung und Musik

        static Snd WindLoop(int seed, float tone, float gust)
        {
            Reseed(seed);
            float len = 14f;
            var s = Noise(len, t => 0.55f + gust * (0.3f * Mathf.Sin(t * 0.449f * 2f) + 0.2f * Mathf.Sin(t * 0.449f * 5f + 1f)));
            s.Filter(2, t => tone * (1f + 0.35f * Mathf.Sin(t * 0.449f) + 0.15f * Mathf.Sin(t * 0.449f * 3f + 2f)), 0.7f);
            s.Add(Noise(len, Const(0.3f)).Lp(180f));
            return s.Loopable(1.5f).Normalize(0.5f);
        }

        /// <summary>Stadt in der Dämmerung: fernes Summen, vereinzelt metallisches Knarren, Maschinenvögel.</summary>
        static Snd CityLoop(int seed)
        {
            Reseed(seed);
            float len = 20f;
            var s = Noise(len, Const(0.4f)).Lp(260f);
            s.Add(Sine(len, t => 58f + Mathf.Sin(t * 0.314f) * 1.5f, Const(0.25f)));
            s.Add(Sine(len, t => 116.5f, t => 0.08f + 0.05f * Mathf.Sin(t * 0.628f)));
            for (int i = 0; i < 6; i++)
            {
                float at = Rand(0.5f, len - 3f);
                float f = Rand(160f, 420f);
                s.Add(Saw(1.2f, t => f * (1f + 0.05f * Mathf.Sin(t * 9f)), Adsr(0.3f, 0.2f, 0.5f, 0.2f, 0.5f)).Bp(f * 2.5f, 8f).Gain(0.05f).Reverb(0.9f, 0.6f, 1.5f), at);
            }
            for (int i = 0; i < 9; i++)
            {
                float at = Rand(0.5f, len - 2f);
                var chirp = Beeps(seed * 13 + i, Mathf.RoundToInt(Rand(2f, 5f)), Rand(2400f, 4200f), 0.3f, 0.05f, 0.03f, 2, 0.4f).Gain(Rand(0.03f, 0.09f)).Reverb(0.8f, 0.5f, 1f);
                s.Add(chirp, at);
            }
            return s.Loopable(2f).Normalize(0.45f);
        }

        static Snd RainLoop(int seed)
        {
            Reseed(seed);
            float len = 10f;
            var s = Noise(len, t => 0.8f + 0.2f * Mathf.Sin(t * 0.628f * 2f)).Hp(1800f).Lp(9000f);
            s.Add(Noise(len, Const(0.5f)).Bp(600f, 0.8f).Gain(0.5f));
            // einzelne Tropfen auf Blech
            for (int i = 0; i < 70; i++)
                s.Add(Noise(0.02f, Decay(0.004f)).Bp(Rand(1500f, 5000f), 6f).Gain(Rand(0.3f, 0.9f)), Rand(0f, len - 0.1f));
            return s.Loopable(1f).Normalize(0.5f);
        }

        static Snd Thunder(int seed)
        {
            Reseed(seed);
            var s = new Snd(5f);
            s.Add(Noise(0.3f, Decay(0.05f)).Hp(600f).Gain(0.8f));
            s.Add(Noise(4.5f, t => Mathf.Exp(-t / 1.4f) * (0.6f + 0.4f * Mathf.Sin(t * 7f + Mathf.Sin(t * 2.3f) * 3f))).Filter(0, Glide(900f, 110f, 0.8f), 0.8f).Gain(2.4f));
            s.Add(Sine(3f, Glide(70f, 30f, 0.6f), Decay(1.1f)).Gain(1.6f));
            return s.Drive(1.8f).Reverb(1.2f, 0.5f, 2.5f, 0.6f).Fade(0.001f, 1.5f).Normalize(0.95f);
        }

        static Snd SandLoop(int seed)
        {
            Reseed(seed);
            float len = 12f;
            var s = Noise(len, t => 0.6f + 0.4f * Mathf.Sin(t * 0.5236f * 2f + Mathf.Sin(t * 0.5236f * 5f)));
            s.Filter(2, t => 1500f * (1f + 0.5f * Mathf.Sin(t * 0.5236f * 3f)), 0.6f);
            s.Add(Noise(len, Const(0.6f)).Hp(5000f).Gain(0.3f));
            s.Add(Noise(len, Const(0.5f)).Lp(140f).Gain(0.8f));
            return s.Loopable(1.5f).Normalize(0.55f);
        }

        /// <summary>WHISPERWOOD: Blätterrauschen, Knarren, Maschinenvögel und ein tiefes Summen der alten Satelliten.</summary>
        static Snd WoodLoop(int seed)
        {
            Reseed(seed);
            float len = 22f;
            var s = Noise(len, t => 0.5f + 0.3f * Mathf.Sin(t * 0.2856f * 2f)).Filter(2, t => 2600f * (1f + 0.3f * Mathf.Sin(t * 0.2856f * 3f)), 0.5f).Gain(0.5f);
            s.Add(Sine(len, Const(98f), t => 0.05f + 0.04f * Mathf.Sin(t * 0.2856f)));
            s.Add(Sine(len, Const(147.3f), t => 0.03f + 0.03f * Mathf.Sin(t * 0.2856f * 2f + 1f)));
            for (int i = 0; i < 16; i++)
            {
                var call = Beeps(seed * 7 + i, Mathf.RoundToInt(Rand(2f, 7f)), Rand(1800f, 5200f), 0.5f, Rand(0.03f, 0.09f), 0.03f, i % 3 == 0 ? 0 : 2, 0.6f).Gain(Rand(0.03f, 0.1f)).Reverb(1f, 0.6f, 1.4f);
                s.Add(call, Rand(0.3f, len - 2.5f));
            }
            for (int i = 0; i < 4; i++)
            {
                float f = Rand(70f, 130f);
                s.Add(Saw(1.4f, t => f * (1f + 0.1f * Mathf.Sin(t * 5f)), Adsr(0.4f, 0.3f, 0.4f, 0.2f, 0.5f)).Bp(f * 4f, 9f).Gain(0.06f).Reverb(1f, 0.5f, 1.2f), Rand(1f, len - 3f));
            }
            return s.Loopable(2f).Normalize(0.5f);
        }

        static Snd CoastLoop(int seed)
        {
            Reseed(seed);
            float len = 18f;
            // Brandung: Wellen in langsamen Schüben
            var s = Noise(len, t =>
            {
                float w = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 0.349f * 3f - Mathf.PI / 2f), 2.2f);
                return 0.18f + 0.82f * w;
            });
            s.Filter(0, t => 700f + 2600f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 0.349f * 3f - Mathf.PI / 2f), 2f), 0.7f);
            s.Add(Noise(len, Const(0.4f)).Lp(200f));
            for (int i = 0; i < 5; i++)
                s.Add(Sine(1.2f, Glide(Rand(900f, 1500f), Rand(600f, 800f), 0.5f), Adsr(0.2f, 0.3f, 0.5f, 0.1f, 0.5f)).Gain(0.03f).Reverb(1f, 0.6f, 1.5f), Rand(1f, len - 3f));
            return s.Loopable(2f).Normalize(0.5f);
        }

        static Snd FactoryLoop(int seed)
        {
            Reseed(seed);
            float len = 12f;
            var s = Saw(len, t => 41.2f, Const(0.5f)).Lp(260f);
            s.Add(Sine(len, Const(55f), t => 0.5f + 0.2f * Mathf.Sin(t * 0.5236f * 4f)));
            s.Add(Noise(len, Const(0.4f)).Bp(320f, 1.2f));
            // Pressen im Takt, Ventile
            for (float t = 0.2f; t < len - 0.6f; t += 1.5f)
            {
                s.Add(Clank(0.45f, seed + (int)(t * 10)).Gain(0.5f), t);
                s.Add(Noise(0.4f, Decay(0.1f)).Hp(3500f).Gain(0.2f), t + 0.75f);
            }
            return s.Drive(1.3f).Reverb(1f, 0.35f, 1.5f).Trim(len).Loopable(1f).Normalize(0.55f);
        }

        static Snd NeonLoop(int seed)
        {
            Reseed(seed);
            float len = 12f;
            // Trafosummen und flackernde Röhren
            var s = Saw(len, Const(100f), Const(0.3f)).Bp(400f, 3f);
            s.Add(Sine(len, Const(50f), Const(0.5f)));
            s.Add(Square(len, Const(200f), t => 0.05f + 0.05f * (Mathf.PerlinNoise(t * 6f, seed) > 0.62f ? 1f : 0f)).Hp(2500f));
            for (int i = 0; i < 8; i++)
                s.Add(Noise(0.08f, Decay(0.02f)).Hp(5000f).Gain(Rand(0.05f, 0.14f)), Rand(0f, len - 0.2f));
            // fernes, verstimmtes Werbejingle-Fragment
            for (int i = 0; i < 3; i++)
            {
                var jingle = Beeps(seed * 5 + i, 4, 520f, 0.5f, 0.16f, 0.05f, 2, 0f).Gain(0.035f).Reverb(1.1f, 0.7f, 2f);
                s.Add(jingle, Rand(0.5f, len - 3f));
            }
            return s.Trim(len).Loopable(1f).Normalize(0.5f);
        }

        /// <summary>Spannungsfläche für Grenzgebiete: tiefer Bordun mit schwebenden Dissonanzen.</summary>
        static void TensionMusic(out Snd left, out Snd right)
        {
            Reseed(970);
            float len = 30f;
            var l = new Snd(len); var r = new Snd(len);
            float[] freqs = { 55f, 55.4f, 82.4f, 116.5f, 155.6f };
            for (int i = 0; i < freqs.Length; i++)
            {
                float f = freqs[i];
                float rate = 0.2094f * (i + 1);
                var v = Saw(len, t => f * (1f + 0.003f * Mathf.Sin(t * rate)), t => 0.14f * (0.6f + 0.4f * Mathf.Sin(t * rate * 0.5f + i))).Filter(0, t => 500f + 300f * Mathf.Sin(t * 0.2094f * 2f + i), 1.6f);
                if (i % 2 == 0) { l.Add(v); r.Add(v, 0f, 0.6f); } else { r.Add(v); l.Add(v, 0f, 0.6f); }
            }
            // langsamer Herzschlag
            for (float t = 0f; t < len - 1f; t += 2.5f)
            {
                var beat = Sine(0.5f, Glide(70f, 38f, 0.06f), Decay(0.16f)).Gain(0.5f);
                l.Add(beat, t); r.Add(beat, t);
                l.Add(beat, t + 0.42f, 0.5f); r.Add(beat, t + 0.42f, 0.5f);
            }
            l.Reverb(1.2f, 0.4f, 2.5f); r.Reverb(1.25f, 0.4f, 2.5f);
            l.Trim(len); r.Trim(len);
            l.Loopable(2.5f); r.Loopable(2.5f);
            l.Normalize(0.5f); r.Normalize(0.5f);
            left = l; right = r;
        }

        static float Note(int semitone) => 110f * Mathf.Pow(2f, semitone / 12f);

        /// <summary>Flächenakkord für die Erkundungsmusik.</summary>
        static Snd Pad(float len, int[] notes, float bright)
        {
            var s = new Snd(len);
            foreach (int n in notes)
            {
                float f = Note(n);
                for (int k = -1; k <= 1; k++)
                {
                    float det = f * (1f + k * 0.004f);
                    s.Add(Saw(len, t => det * (1f + 0.002f * Mathf.Sin(t * (0.7f + k * 0.2f))), Adsr(len * 0.3f, len * 0.1f, 0.85f, len * 0.3f, len * 0.3f)).Gain(0.12f));
                }
                s.Add(Sine(len, Const(f * 0.5f), Adsr(len * 0.25f, 0.1f, 1f, len * 0.4f, len * 0.3f)).Gain(0.2f));
            }
            s.Filter(0, t => bright * (0.6f + 0.4f * Mathf.Sin(t / len * Mathf.PI)), 1.1f);
            return s;
        }

        static void ExploreMusic(out Snd left, out Snd right)
        {
            Reseed(900);
            // a-Moll-Farben, weit und ruhig: Am9 – Fmaj7 – Cmaj7 – Em7
            int[][] chords =
            {
                new[] { 0, 7, 12, 14, 19 }, new[] { -4, 3, 8, 12, 15 }, new[] { 3, 10, 14, 19, 22 }, new[] { -5, 2, 7, 10, 14 },
            };
            float bar = 12f;
            var l = new Snd(bar * 4f + 4f); var r = new Snd(bar * 4f + 4f);
            for (int i = 0; i < 4; i++)
            {
                var pad = Pad(bar + 3f, chords[i], 1500f);
                l.Add(pad, i * bar, 0.9f);
                r.Add(pad.Clone().Echo(0.021f, 0f, 0.5f), i * bar, 0.9f);
                // vereinzelte Glockentöne
                for (int k = 0; k < 4; k++)
                {
                    int note = chords[i][Mathf.RoundToInt(Rand(1f, 4f))] + 12;
                    float at = i * bar + Rand(1f, bar - 2f);
                    var bell = Fm(3.5f, Const(Note(note)), 3.01f, Decay(0.5f), Decay(1.1f)).Gain(0.1f);
                    if (k % 2 == 0) { l.Add(bell, at); r.Add(bell, at + 0.19f, 0.5f); }
                    else { r.Add(bell, at); l.Add(bell, at + 0.23f, 0.5f); }
                }
            }
            l.Reverb(1.2f, 0.5f, 3f, 0.4f); r.Reverb(1.25f, 0.5f, 3f, 0.42f);
            l.Trim(bar * 4f + 3f); r.Trim(bar * 4f + 3f);
            l.Loopable(3f); r.Loopable(3f);
            l.Normalize(0.5f); r.Normalize(0.5f);
            left = l; right = r;
        }

        /// <summary>Kampfschicht: treibender Puls und Schläge, liegt über der Fläche.</summary>
        static void CombatMusic(out Snd left, out Snd right)
        {
            Reseed(950);
            float bpm = 132f, beat = 60f / bpm;
            int beats = 32;
            var l = new Snd(beats * beat + 1f); var r = new Snd(beats * beat + 1f);
            int[] bass = { 0, 0, 0, 3, 0, 0, -2, 0, 0, 0, 0, 3, 5, 3, 0, -2 };
            for (int b = 0; b < beats * 2; b++)
            {
                float at = b * beat * 0.5f;
                int n = bass[b % bass.Length] - 12;
                var bs = Saw(beat * 0.45f, Const(Note(n)), Decay(0.09f)).Filter(0, Glide(1900f, 260f, 0.06f), 3f).Drive(2f).Gain(0.55f);
                l.Add(bs, at); r.Add(bs, at);
                if (b % 4 == 0)
                {
                    var kick = Sine(0.25f, Glide(160f, 42f, 0.03f), Decay(0.09f)).Drive(2.2f).Gain(1.1f);
                    l.Add(kick, at); r.Add(kick, at);
                }
                if (b % 8 == 4)
                {
                    var snare = Noise(0.18f, Decay(0.05f)).Bp(1900f, 1f).Gain(0.7f);
                    snare.Add(Clank(1.4f, 960 + b).Gain(0.25f));
                    l.Add(snare, at); r.Add(snare, at);
                }
                if (b % 2 == 1)
                {
                    var hat = Noise(0.04f, Decay(0.01f)).Hp(7000f).Gain(0.18f);
                    if (b % 4 == 1) l.Add(hat, at); else r.Add(hat, at);
                }
            }
            // Stab-Akkorde
            for (int bar = 0; bar < 8; bar++)
            {
                var stab = Pad(beat * 2f, new[] { 0, 7, 12, 15 }, 3200f).Env(Decay(0.35f)).Gain(0.9f);
                l.Add(stab, bar * beat * 4f + beat * 1.5f, 0.6f);
                r.Add(stab, bar * beat * 4f + beat * 1.5f + 0.012f, 0.6f);
            }
            l.Reverb(0.5f, 0.2f, 0.6f); r.Reverb(0.52f, 0.2f, 0.6f);
            l.Trim(beats * beat); r.Trim(beats * beat);
            l.Normalize(0.6f); r.Normalize(0.6f);
            left = l; right = r;
        }

        // ------------------------------------------------------------ Einstieg

        [MenuItem("Y2555/Klänge erzeugen")]
        public static void BuildAll()
        {
            entries.Clear();
            Forge.EnsureFolder(Folder);

            for (int v = 0; v < 3; v++) Save("Karabiner Schuss", RifleShot(v), 0.62f, 0.04f);
            for (int v = 0; v < 3; v++) Save("Geschuetz Schuss", HeavyShot(v), 0.8f, 0.05f, 220f);
            for (int v = 0; v < 3; v++) Save("Feind Schuss", EnemyShot(v), 0.7f, 0.08f, 160f);
            for (int v = 0; v < 4; v++) Save("Einschlag Metall", ImpactMetal(v), 0.5f, 0.12f, 45f);
            for (int v = 0; v < 3; v++) Save("Einschlag Stein", ImpactStone(v), 0.5f, 0.12f, 40f);
            for (int v = 0; v < 2; v++) Save("Explosion", Explosion(v), 1f, 0.1f, 320f);
            Save("Waffe leer", Click(2400f, 0.04f).Normalize(0.5f), 0.6f);
            Save("Waffe ziehen", Noise(0.25f, Adsr(0.02f, 0.05f, 0.5f, 0.05f, 0.1f)).Bp(1700f, 1.5f).Add(Click(1300f), 0.16f).Normalize(0.5f), 0.5f);
            Save("Nachladen", Reload(), 0.7f, 0.02f);

            for (int v = 0; v < 5; v++) Save("Schritt", Step(v, false), 0.42f, 0.1f);
            for (int v = 0; v < 4; v++) Save("Schritt Metall", Step(v, true), 0.45f, 0.1f);
            Save("Duese", Jet(), 0.6f, 0.06f);
            Save("Landung", Land(), 0.7f, 0.08f);
            Save("Rutschen", SlideSound(), 0.5f, 0.06f);
            for (int v = 0; v < 3; v++) Save("Treffer Spieler", PlayerHit(v), 0.8f, 0.08f);
            Save("Anzug Ausfall", SuitFail(), 0.8f, 0f);
            Save("Anzug Signal", Beeps(1200, 5, 880f, 0.05f, 0.11f, 0.05f, 0, 0.02f), 0.5f, 0.02f);

            for (int v = 0; v < 3; v++) Save("Servo", Servo(220f + v * 60f, 420f + v * 90f, 0.35f + v * 0.08f, 310 + v), 0.5f, 0.1f, 40f);
            for (int v = 0; v < 3; v++) Save("Servo schwer", Servo(70f + v * 14f, 150f + v * 20f, 0.7f + v * 0.12f, 320 + v), 0.8f, 0.08f, 90f);
            for (int v = 0; v < 3; v++) Save("Einrasten", Clank(1f + v * 0.25f, 330 + v), 0.9f, 0.08f, 90f);
            for (int v = 0; v < 2; v++) Save("Einrasten schwer", Clank(0.5f + v * 0.1f, 340 + v), 1f, 0.06f, 160f);
            for (int v = 0; v < 3; v++) Save("Funken", Sparks(350 + v), 0.5f, 0.15f, 35f);
            Save("Zischen", Hiss(1.8f), 0.8f, 0.05f, 80f);
            Save("Alarm", AlarmChirp(), 0.6f, 0.03f, 90f);

            // Stimmen: jede Figur hat ihre eigene Tonsprache
            for (int v = 0; v < 4; v++) Save("Unit7 Piep", Beeps(1000 + v, 3 + v % 3, 1250f, 0.5f, 0.07f, 0.04f, 1, 0.5f), 0.55f, 0.05f, 40f);
            Save("Unit7 Gruss", Beeps(1010, 6, 1100f, 0.45f, 0.09f, 0.05f, 1, 0.6f), 0.7f, 0f, 45f);
            for (int v = 0; v < 3; v++) Save("Roboter Piep", Beeps(1100 + v, 2 + v, 700f + v * 160f, 0.35f, 0.09f, 0.05f, 0, 0.2f), 0.4f, 0.12f, 35f);
            for (int v = 0; v < 3; v++) Save("Roboter Feind", Beeps(1150 + v, 3, 240f + v * 40f, 0.3f, 0.11f, 0.03f, 3, 0.5f), 0.6f, 0.1f, 60f);
            // SPECTER: dunkle, schnelle Datenstöße · NOVA: klare, stolze Zweiklänge · ATLAS: tiefe, langsame Töne · ECHO: weiche Glöckchen
            for (int v = 0; v < 3; v++) Save("Specter Piep", Beeps(1300 + v, 5 + v, 520f, 0.6f, 0.035f, 0.015f, 3, 0.8f), 0.5f, 0.06f, 40f);
            for (int v = 0; v < 3; v++) Save("Nova Piep", Beeps(1320 + v, 2, 1650f + v * 120f, 0.12f, 0.16f, 0.04f, 0, 0.08f), 0.5f, 0.03f, 45f);
            for (int v = 0; v < 3; v++) Save("Atlas Piep", Beeps(1340 + v, 2 + v % 2, 150f, 0.2f, 0.28f, 0.1f, 1, 0.12f), 0.75f, 0.04f, 60f);
            for (int v = 0; v < 3; v++) Save("Echo Piep", Beeps(1360 + v, 3, 2300f, 0.3f, 0.09f, 0.06f, 2, 0.15f), 0.4f, 0.05f, 35f);
            Save("Unit7 Rollen", RollLoop(), 0.35f, 0f, 30f);
            Save("Schweben", HoverLoop(92f, 720), 0.4f, 0f, 45f);
            Save("Schweben hoch", HoverLoop(210f, 721), 0.35f, 0f, 45f);

            Save("Kapsel nehmen", CapsuleTake(), 0.6f, 0.02f);
            Save("Kapsel werfen", Noise(0.3f, Adsr(0.05f, 0.08f, 0.35f, 0.04f, 0.12f)).Filter(2, Line(700f, 1900f, 0.3f), 1.4f).Add(Click(1900f, 0.03f), 0.01f, 0.5f).Normalize(0.5f), 0.55f, 0.08f);
            Save("Holo Aufbau", HoloBuild(), 0.7f, 0f, 70f);
            Save("Holo Zerfall", HoloFade(), 0.7f, 0.04f, 70f);
            Save("Geschuetz Lauf", BarrelLoop(), 0.5f, 0f, 60f);
            for (int v = 0; v < 3; v++) Save("Schild Treffer", ShieldHit(v), 0.6f, 0.1f, 60f);

            Save("Warden Ruf", WardenHorn(), 1f, 0.02f, 420f);
            for (int v = 0; v < 2; v++) Save("Moerser Abschuss", MortarThump(v), 0.9f, 0.06f, 260f);
            Save("Strahl Aufladen", BeamCharge(), 0.9f, 0f, 200f);
            Save("Strahl", BeamLoop(), 0.9f, 0f, 220f);
            Save("Warden Ende", WardenEnd(), 0.8f, 0f, 1f);
            WardenMusic(out var wl, out var wr);
            Save("Musik Warden", wl, 0.55f, 0f, 1f, wr, true);

            Save("Kapsel Einschlag", PodImpact(), 1f, 0f);
            Save("Kapsel Abstieg", PodDescent(), 0.8f, 0f);
            Save("Luke", Servo(60f, 95f, 1.6f, 820).Add(Clank(0.6f, 821), 1.5f), 0.9f, 0f, 60f);

            Save("Wind", WindLoop(830, 520f, 1f), 0.5f, 0f, 1f, WindLoop(831, 560f, 1f), true);
            Save("Wind Wueste", WindLoop(832, 900f, 1.4f), 0.55f, 0f, 1f, WindLoop(833, 980f, 1.4f), true);
            Save("Stadt", CityLoop(840), 0.5f, 0f, 1f, CityLoop(841), true);

            Save("Regen", RainLoop(850), 0.6f, 0f, 1f, RainLoop(851), true);
            Save("Sandsturm", SandLoop(852), 0.6f, 0f, 1f, SandLoop(853), true);
            for (int v = 0; v < 3; v++) Save("Donner", Thunder(854 + v), 0.9f, 0.1f);
            Save("Wald", WoodLoop(860), 0.5f, 0f, 1f, WoodLoop(861), true);
            Save("Kueste", CoastLoop(862), 0.55f, 0f, 1f, CoastLoop(863), true);
            Save("Fabrik", FactoryLoop(864), 0.55f, 0f, 1f, FactoryLoop(865), true);
            Save("Neon", NeonLoop(866), 0.45f, 0f, 1f, NeonLoop(867), true);
            TensionMusic(out var tl, out var tr);
            Save("Musik Spannung", tl, 0.5f, 0f, 1f, tr, true);

            ExploreMusic(out var ml, out var mr);
            Save("Musik Erkunden", ml, 0.55f, 0f, 1f, mr, true);
            CombatMusic(out var cl, out var cr);
            Save("Musik Kampf", cl, 0.5f, 0f, 1f, cr, true);

            BuildHomeAndDrone();

            AssetDatabase.Refresh();
            var lib = LibraryForge.Get();
            foreach (var e in entries)
            {
                var clips = new List<AudioClip>();
                foreach (var p in e.paths)
                {
                    var imp = (AudioImporter)AssetImporter.GetAtPath(p);
                    if (imp != null)
                    {
                        var st = imp.defaultSampleSettings;
                        st.loadType = e.longClip ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                        st.compressionFormat = e.longClip ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
                        st.quality = 0.6f;
                        imp.defaultSampleSettings = st;
                        imp.forceToMono = false;
                        imp.SaveAndReimport();
                    }
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
                    if (clip != null) clips.Add(clip);
                }
                lib.SetClips(e.name, clips.ToArray(), e.volume, e.pitchVar, e.range);
            }
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            Forge.Log($"{entries.Count} Klänge erzeugt");
        }
    }

    public static class LibraryForge
    {
        public const string Path = "Assets/Game/Resources/Bibliothek.asset";

        public static GameLibrary Get()
        {
            var lib = AssetDatabase.LoadAssetAtPath<GameLibrary>(Path);
            if (lib == null)
            {
                Forge.EnsureFolder("Assets/Game/Resources");
                lib = ScriptableObject.CreateInstance<GameLibrary>();
                AssetDatabase.CreateAsset(lib, Path);
            }
            return lib;
        }

        public static void Prefab(string name, GameObject prefab)
        {
            var lib = Get();
            lib.SetPrefab(name, prefab);
            EditorUtility.SetDirty(lib);
        }
    }
}
