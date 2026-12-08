using UnityEngine;
using static Y2555.EditorTools.Snd;

namespace Y2555.EditorTools
{
    /// <summary>Klänge für Zuhause und Drohne: Spiegelantrieb, Chip, Tür, Feuer, Schlaf, Triebwerk, Bordwaffen, Radio.</summary>
    public static partial class AudioForge
    {
        // ------------------------------------------------------------ Spiegelring

        static Snd MirrorStart(int v)
        {
            Reseed(1200 + v);
            var s = new Snd(1.1f);
            // Verriegelung springt auf, Hydraulik atmet aus, die Scheibe ruckt an
            s.Add(Noise(0.03f, Decay(0.007f)).Bp(2600f + v * 300f, 4f).Comb(1400f, 0.6f).Gain(0.9f));
            s.Add(Sine(0.25f, Glide(150f, 62f, 0.05f), Decay(0.08f)).Gain(1.6f), 0.01f);
            s.Add(Noise(0.7f, t => Mathf.Exp(-t / 0.22f)).Filter(2, Glide(2400f, 500f, 0.25f), 1.4f).Gain(0.7f), 0.05f);
            s.Add(Saw(0.8f, Line(38f, 70f, 0.8f), t => Mathf.Clamp01(t / 0.15f) * Mathf.Exp(-t / 0.5f)).Lp(260f).Gain(0.8f), 0.08f);
            return s.Drive(1.4f).Reverb(0.8f, 0.28f, 1.0f, 0.5f).Fade(0.001f, 0.2f).Normalize(0.9f);
        }

        static Snd MirrorDown(int v)
        {
            Reseed(1220 + v);
            var s = new Snd(1.6f);
            // tiefer Anschlag im Schacht, Stahl singt nach, Staub rieselt
            s.Add(Sine(0.6f, Glide(96f, 34f, 0.07f), Decay(0.16f)).Gain(2.2f));
            s.Add(Noise(0.12f, Decay(0.03f)).Lp(700f).Gain(1.4f));
            s.Add(Sine(1.2f, Const(212f + v * 23f), Decay(0.3f)).Gain(0.25f), 0.02f);
            s.Add(Sine(1.2f, Const(318f + v * 31f), Decay(0.2f)).Gain(0.16f), 0.02f);
            for (int i = 0; i < 12; i++) s.Add(Noise(0.03f, Decay(0.008f)).Bp(Rand(2500f, 7000f), 6f).Gain(Rand(0.04f, 0.14f)), Rand(0.15f, 1.2f));
            return s.Drive(1.5f).Reverb(1f, 0.35f, 1.4f, 0.55f).Fade(0.001f, 0.3f).Normalize(0.92f);
        }

        static Snd MirrorUp(int v)
        {
            Reseed(1240 + v);
            var s = new Snd(1.2f);
            // oben eingerastet: doppelter Riegel, die Scheibe klingt gläsern aus
            s.Add(Noise(0.025f, Decay(0.006f)).Bp(3200f, 5f).Comb(1700f + v * 120f, 0.7f));
            s.Add(Noise(0.025f, Decay(0.006f)).Bp(2600f, 5f).Comb(1300f, 0.7f).Gain(0.8f), 0.07f);
            s.Add(Sine(0.3f, Glide(130f, 70f, 0.04f), Decay(0.07f)).Gain(1.2f));
            foreach (float f in new[] { 1870f, 2790f, 4130f }) s.Add(Sine(1f, Const(f + v * 60f), Decay(0.22f)).Gain(0.09f), 0.01f);
            return s.Reverb(0.9f, 0.4f, 1.2f, 0.3f).Fade(0.001f, 0.25f).Normalize(0.85f);
        }

        static Snd MirrorLoop()
        {
            Reseed(1260);
            // schwere Antriebe: tiefes Motorgrollen, Gleiten von Stahl auf Führung, feines Sirren des Glases
            var s = Saw(4f, t => 46f + Mathf.Sin(t * 1.571f * 2f) * 1.5f, Const(0.6f)).Lp(190f);
            s.Add(Sine(4f, t => 23f, Const(0.8f)));
            s.Add(Noise(4f, t => 0.4f + 0.2f * Mathf.Sin(t * 1.571f * 4f)).Bp(900f, 0.9f).Gain(0.5f));
            s.Add(Noise(4f, t => 0.16f + 0.08f * Mathf.Sin(t * 1.571f * 6f + 1f)).Bp(5200f, 3f).Gain(0.3f));
            s.Add(Sine(4f, t => 1240f + Mathf.Sin(t * 1.571f * 3f) * 14f, Const(0.03f)));
            return s.Drive(1.3f).Loopable(0.5f).Normalize(0.6f);
        }

        static Snd ChipTone()
        {
            var s = new Snd(0.8f);
            s.Add(Fm(0.3f, Const(1174f), 2f, Decay(0.1f), Adsr(0.004f, 0.03f, 0.6f, 0.05f, 0.2f)).Gain(0.6f));
            s.Add(Fm(0.5f, Const(1760f), 2f, Decay(0.14f), Adsr(0.004f, 0.03f, 0.6f, 0.08f, 0.3f)).Gain(0.6f), 0.11f);
            return s.Reverb(0.7f, 0.35f, 1f, 0.3f).Fade(0.002f, 0.2f).Normalize(0.6f);
        }

        // ------------------------------------------------------------ Hütte

        static Snd DoorSlide(bool open)
        {
            Reseed(open ? 1300 : 1301);
            var s = new Snd(0.9f);
            s.Add(Noise(0.6f, t => Mathf.Clamp01(t / 0.05f) * Mathf.Exp(-t / 0.2f)).Filter(2, open ? Glide(700f, 2600f, 0.2f) : Glide(2600f, 700f, 0.2f), 1.6f).Gain(0.8f));
            s.Add(Sine(0.5f, open ? Line(180f, 320f, 0.4f) : Line(320f, 160f, 0.4f), t => Mathf.Clamp01(t / 0.04f) * Mathf.Exp(-t / 0.18f)).Gain(0.25f));
            s.Add(Noise(0.02f, Decay(0.005f)).Bp(1800f, 4f).Gain(0.5f), open ? 0.42f : 0.5f);
            return s.Reverb(0.4f, 0.2f, 0.5f).Fade(0.002f, 0.15f).Normalize(0.6f);
        }

        static Snd FireLoop()
        {
            Reseed(1320);
            // Kaminfeuer: ruhiges Fauchen, darüber Knistern und einzelne Knackser
            var s = Noise(6f, t => 0.3f + 0.12f * Mathf.Sin(t * 1.047f * 3f) + 0.08f * Mathf.Sin(t * 1.047f * 7f + 2f)).Lp(520f);
            s.Add(Noise(6f, t => 0.08f + 0.05f * Mathf.Sin(t * 1.047f * 5f)).Bp(2400f, 1f));
            for (int i = 0; i < 70; i++) s.Add(Noise(0.012f, Decay(0.003f)).Bp(Rand(1800f, 6500f), 5f).Gain(Rand(0.15f, 0.6f)), Rand(0.05f, 5.9f));
            for (int i = 0; i < 9; i++) s.Add(Noise(0.05f, Decay(0.012f)).Bp(Rand(700f, 1600f), 3f).Gain(Rand(0.4f, 0.9f)), Rand(0.2f, 5.8f));
            return s.Loopable(0.8f).Normalize(0.5f);
        }

        static Snd RoomLoop()
        {
            Reseed(1330);
            // Wohnraum: kaum hörbares, warmes Summen der Geräte
            var s = Sine(6f, t => 55f, Const(0.5f));
            s.Add(Sine(6f, t => 110f + Mathf.Sin(t * 1.047f * 2f) * 0.6f, Const(0.2f)));
            s.Add(Noise(6f, Const(0.12f)).Lp(300f));
            s.Add(Noise(6f, t => 0.02f + 0.015f * Mathf.Sin(t * 1.047f * 3f)).Bp(3000f, 0.7f));
            return s.Loopable(1f).Normalize(0.3f);
        }

        static Snd BedSit()
        {
            Reseed(1340);
            var s = new Snd(0.7f);
            s.Add(Noise(0.4f, t => Mathf.Clamp01(t / 0.04f) * Mathf.Exp(-t / 0.12f)).Lp(900f).Gain(1f));
            s.Add(Sine(0.2f, Glide(110f, 60f, 0.05f), Decay(0.06f)).Gain(0.5f), 0.03f);
            s.Add(Noise(0.3f, Decay(0.08f)).Bp(3200f, 1f).Gain(0.12f), 0.05f);
            return s.Fade(0.004f, 0.2f).Normalize(0.5f);
        }

        static Snd SleepPad(bool wake)
        {
            Reseed(wake ? 1351 : 1350);
            // Einschlafen: weiche Töne sinken ab; Aufwachen: dieselben steigen ins Helle
            var s = new Snd(wake ? 4f : 6f);
            float[] notes = wake ? new[] { 261.6f, 329.6f, 392f, 523.3f } : new[] { 392f, 329.6f, 261.6f, 196f };
            for (int i = 0; i < notes.Length; i++)
            {
                float at = i * (wake ? 0.45f : 0.9f);
                s.Add(Fm(2.8f, Const(notes[i]), 1f, Decay(0.8f), Adsr(0.25f, 0.4f, 0.6f, 0.6f, 1.4f)).Gain(0.5f), at);
                s.Add(Sine(2.8f, Const(notes[i] * 0.5f), Adsr(0.3f, 0.4f, 0.5f, 0.6f, 1.4f)).Gain(0.3f), at);
            }
            return s.Reverb(1.2f, 0.5f, 2.2f, 0.4f).Fade(0.05f, 1f).Normalize(0.55f);
        }

        // ------------------------------------------------------------ Drohne: Antrieb

        static Snd DroneEngineLoop()
        {
            Reseed(1400);
            // vier Hubringe: singende Läufer, leicht gegeneinander verstimmt (Schwebung), darunter Turbinenrauschen
            var s = Saw(4f, t => 118f + Mathf.Sin(t * 1.571f * 2f) * 1.2f, Const(0.34f)).Lp(900f);
            s.Add(Saw(4f, t => 119.5f, Const(0.3f)).Lp(900f));
            s.Add(Saw(4f, t => 177f + Mathf.Sin(t * 1.571f * 3f) * 1.5f, Const(0.22f)).Lp(1400f));
            s.Add(Sine(4f, t => 59f, Const(0.6f)));
            s.Add(Sine(4f, t => 236f + Mathf.Sin(t * 1.571f) * 2f, Const(0.12f)));
            s.Add(Noise(4f, t => 0.3f + 0.08f * Mathf.Sin(t * 1.571f * 8f)).Bp(2100f, 1.1f).Gain(0.45f));
            s.Add(Noise(4f, Const(0.2f)).Hp(5200f).Gain(0.3f));
            return s.Drive(1.25f).Loopable(0.5f).Normalize(0.55f);
        }

        static Snd DroneWindLoop()
        {
            Reseed(1410);
            var s = Noise(5f, t => 0.5f + 0.2f * Mathf.Sin(t * 1.257f * 2f) + 0.12f * Mathf.Sin(t * 1.257f * 5f + 1f)).Bp(620f, 0.8f);
            s.Add(Noise(5f, t => 0.25f + 0.12f * Mathf.Sin(t * 1.257f * 3f + 2f)).Bp(1900f, 1.2f));
            s.Add(Noise(5f, Const(0.3f)).Lp(180f));
            return s.Loopable(0.8f).Normalize(0.55f);
        }

        static Snd DroneSpool(bool up)
        {
            Reseed(up ? 1420 : 1421);
            var s = new Snd(2.4f);
            Curve f = up ? Line(34f, 122f, 1.9f) : Line(118f, 28f, 2.2f);
            Curve a = up ? (Curve)(t => Mathf.Clamp01(t / 0.3f) * Mathf.Clamp01((2.3f - t) / 0.5f)) : (t => Mathf.Clamp01(1f - t / 2.3f));
            s.Add(Saw(2.4f, f, a).Lp(1100f).Gain(0.6f));
            s.Add(Saw(2.4f, t => f(t) * 1.5f, a).Lp(1600f).Gain(0.35f));
            s.Add(Noise(2.4f, t => a(t) * 0.5f).Filter(2, up ? Line(500f, 2600f, 1.9f) : Line(2600f, 400f, 2.2f), 1.2f).Gain(0.6f));
            s.Add(Noise(0.03f, Decay(0.006f)).Bp(2400f, 4f).Gain(0.6f), up ? 0.02f : 2.0f);
            return s.Drive(1.2f).Reverb(0.5f, 0.2f, 0.6f).Fade(0.01f, 0.3f).Normalize(0.7f);
        }

        static Snd DroneLift()
        {
            Reseed(1430);
            var s = new Snd(1.4f);
            s.Add(Noise(1.2f, t => Mathf.Clamp01(t / 0.1f) * Mathf.Exp(-t / 0.45f)).Filter(2, Glide(500f, 2400f, 0.35f), 0.9f).Gain(1f));
            s.Add(Sine(0.5f, Glide(70f, 150f, 0.2f), Decay(0.2f)).Gain(0.8f));
            s.Add(Noise(0.04f, Decay(0.01f)).Bp(900f, 3f).Gain(0.7f));
            return s.Reverb(0.6f, 0.25f, 0.8f).Fade(0.004f, 0.3f).Normalize(0.75f);
        }

        static Snd DroneTouch()
        {
            Reseed(1440);
            var s = new Snd(1.2f);
            s.Add(Sine(0.35f, Glide(110f, 42f, 0.05f), Decay(0.1f)).Gain(1.8f));
            s.Add(Noise(0.1f, Decay(0.025f)).Lp(900f).Gain(1.2f));
            s.Add(Noise(0.8f, t => Mathf.Exp(-t / 0.25f)).Bp(3400f, 1.2f).Gain(0.35f), 0.06f);
            s.Add(Noise(0.03f, Decay(0.006f)).Bp(2100f, 5f).Comb(900f, 0.6f).Gain(0.5f), 0.04f);
            return s.Drive(1.3f).Reverb(0.5f, 0.2f, 0.6f).Fade(0.001f, 0.25f).Normalize(0.8f);
        }

        static Snd RotaryLoop()
        {
            Reseed(1450);
            var s = Saw(2f, t => 210f, Const(0.4f)).Lp(1800f);
            s.Add(Square(2f, t => 105f, Const(0.2f), 0.3f).Lp(900f));
            s.Add(Noise(2f, t => 0.3f + 0.2f * Mathf.Abs(Mathf.Sin(t * 3.1416f * 35f))).Bp(3000f, 1.5f).Gain(0.5f));
            return s.Loopable(0.3f).Normalize(0.5f);
        }

        // ------------------------------------------------------------ Drohne: Waffen

        static Snd DroneMg(int v)
        {
            Reseed(1500 + v);
            var s = new Snd(0.4f);
            // trocken und hart: kurzer Knall, Körper, Druck im Rumpf
            s.Add(Noise(0.06f, Decay(0.012f)).Hp(1200f).Gain(1.1f));
            s.Add(Noise(0.12f, Decay(0.03f)).Bp(1100f + v * 110f, 1.3f).Gain(1.6f));
            s.Add(Sine(0.12f, Glide(210f, 64f, 0.025f), Decay(0.045f)).Gain(1.5f));
            s.Add(Noise(0.02f, Decay(0.004f)).Bp(4200f, 5f).Comb(2300f, 0.5f).Gain(0.4f), 0.03f);
            return s.Drive(2.1f).Reverb(0.35f, 0.18f, 0.35f, 0.6f).Fade(0.0005f, 0.1f).Normalize(0.95f);
        }

        static Snd DroneRotor(int v)
        {
            Reseed(1520 + v);
            var s = new Snd(0.25f);
            s.Add(Noise(0.04f, Decay(0.008f)).Hp(1800f));
            s.Add(Noise(0.08f, Decay(0.02f)).Bp(1700f + v * 160f, 1.6f).Gain(1.4f));
            s.Add(Sine(0.07f, Glide(260f, 90f, 0.018f), Decay(0.03f)).Gain(1.1f));
            return s.Drive(1.9f).Reverb(0.25f, 0.14f, 0.25f, 0.6f).Fade(0.0005f, 0.06f).Normalize(0.9f);
        }

        static Snd DroneCannon(int v)
        {
            Reseed(1540 + v);
            var s = new Snd(1.1f);
            // schweres Kaliber: Schlag in der Magengrube, lange Fahne
            s.Add(Noise(0.14f, Decay(0.022f)).Hp(380f).Gain(1.2f));
            s.Add(Noise(0.5f, Decay(0.12f)).Bp(520f + v * 50f, 0.9f).Gain(2f));
            s.Add(Sine(0.5f, Glide(150f, 30f, 0.06f), Decay(0.14f)).Gain(2.4f));
            s.Add(Sine(0.3f, Glide(75f, 26f, 0.08f), Decay(0.16f)).Gain(1.6f), 0.01f);
            s.Add(Noise(0.05f, Decay(0.01f)).Bp(2200f, 4f).Comb(1000f, 0.7f).Gain(0.6f), 0.07f);
            return s.Drive(2.6f).Reverb(0.9f, 0.3f, 1f, 0.5f).Fade(0.0005f, 0.3f).Normalize(0.97f);
        }

        static Snd DroneLaser(int v)
        {
            Reseed(1560 + v);
            var s = new Snd(0.6f);
            // Impuls: singender Bolzen mit hartem Kopf und kurzem Bassstoß
            s.Add(Fm(0.3f, Glide(2900f + v * 180f, 380f, 0.05f), 1.5f, Decay(0.05f), Decay(0.07f)).Gain(1f));
            s.Add(Saw(0.22f, Glide(1500f, 190f, 0.04f), Decay(0.06f)).Filter(0, Glide(7000f, 900f, 0.06f), 2.2f).Gain(0.7f));
            s.Add(Noise(0.03f, Decay(0.006f)).Hp(3500f).Gain(0.7f));
            s.Add(Sine(0.14f, Glide(170f, 55f, 0.03f), Decay(0.05f)).Gain(1.2f));
            return s.Drive(1.5f).Reverb(0.6f, 0.3f, 0.7f, 0.3f).Fade(0.0005f, 0.15f).Normalize(0.9f);
        }

        static Snd LaserHit(int v)
        {
            Reseed(1580 + v);
            var s = new Snd(0.7f);
            s.Add(Noise(0.05f, Decay(0.01f)).Hp(2200f));
            s.Add(Noise(0.5f, Decay(0.12f)).Bp(4200f + v * 400f, 2f).Gain(0.6f));
            s.Add(Sine(0.3f, Glide(900f, 240f, 0.05f), Decay(0.06f)).Gain(0.5f));
            for (int i = 0; i < 8; i++) s.Add(Noise(0.015f, Decay(0.004f)).Bp(Rand(3000f, 8000f), 6f).Gain(Rand(0.1f, 0.4f)), Rand(0.05f, 0.5f));
            return s.Reverb(0.4f, 0.25f, 0.5f).Fade(0.0005f, 0.2f).Normalize(0.8f);
        }

        static Snd MissileLaunch(int v)
        {
            Reseed(1600 + v);
            var s = new Snd(1.3f);
            // Ausstoß: Plopp, dann zündet der Treibsatz mit fauchendem Anstieg
            s.Add(Sine(0.1f, Glide(240f, 90f, 0.02f), Decay(0.03f)).Gain(1.2f));
            s.Add(Noise(1.1f, t => Mathf.Clamp01(t / 0.07f) * Mathf.Exp(-t / 0.4f)).Filter(2, Glide(900f, 3600f + v * 300f, 0.25f), 1.1f).Gain(1.3f), 0.05f);
            s.Add(Saw(0.9f, Line(220f, 760f, 0.7f), t => Mathf.Clamp01(t / 0.05f) * Mathf.Exp(-t / 0.3f)).Lp(2600f).Gain(0.4f), 0.05f);
            return s.Drive(1.6f).Reverb(0.7f, 0.25f, 0.9f).Fade(0.001f, 0.35f).Normalize(0.9f);
        }

        static Snd MissileLoop()
        {
            Reseed(1620);
            var s = Noise(2f, t => 0.5f + 0.15f * Mathf.Sin(t * 3.1416f * 9f)).Bp(2800f, 1.2f);
            s.Add(Saw(2f, t => 640f + Mathf.Sin(t * 3.1416f * 6f) * 18f, Const(0.2f)).Lp(3000f));
            s.Add(Noise(2f, Const(0.25f)).Hp(6000f));
            return s.Loopable(0.3f).Normalize(0.5f);
        }

        static Snd LockTone()
        {
            var s = new Snd(0.3f);
            s.Add(Square(0.06f, Const(1568f), Adsr(0.002f, 0.01f, 0.7f, 0.03f, 0.02f), 0.4f).Lp(5000f).Gain(0.5f));
            s.Add(Square(0.08f, Const(2093f), Adsr(0.002f, 0.01f, 0.7f, 0.04f, 0.03f), 0.4f).Lp(5000f).Gain(0.5f), 0.09f);
            return s.Fade(0.001f, 0.03f).Normalize(0.5f);
        }

        static Snd WeaponSelect()
        {
            var s = new Snd(0.25f);
            s.Add(Noise(0.02f, Decay(0.004f)).Bp(3000f, 4f).Comb(1500f, 0.5f));
            s.Add(Fm(0.12f, Const(880f), 3f, Decay(0.04f), Adsr(0.002f, 0.02f, 0.5f, 0.02f, 0.06f)).Gain(0.5f), 0.02f);
            return s.Fade(0.001f, 0.05f).Normalize(0.55f);
        }

        // ------------------------------------------------------------ Radio

        static Snd RadioClick()
        {
            var s = new Snd(0.12f);
            s.Add(Noise(0.02f, Decay(0.004f)).Bp(2200f, 4f));
            s.Add(Sine(0.04f, Glide(400f, 160f, 0.01f), Decay(0.012f)).Gain(0.6f));
            return s.Fade(0.0005f, 0.03f).Normalize(0.5f);
        }

        static Snd RadioStatic(int v)
        {
            Reseed(1700 + v);
            var s = new Snd(0.5f);
            // Sendersuche: Rauschen, ein Pfeifen wandert durch, Fetzen von Trägerton
            s.Add(Noise(0.45f, t => 0.6f + 0.3f * Mathf.Sin(t * 60f + v)).Bp(2400f, 0.6f));
            s.Add(Sine(0.45f, Glide(3800f - v * 500f, 700f + v * 300f, 0.12f), t => 0.25f * Mathf.Abs(Mathf.Sin(t * 22f))).Gain(0.6f));
            s.Add(Noise(0.45f, t => 0.3f * Mathf.Abs(Mathf.Sin(t * 37f + 1f))).Hp(5000f));
            return s.Fade(0.004f, 0.08f).Normalize(0.5f);
        }

        static void BuildHomeAndDrone()
        {
            for (int v = 0; v < 3; v++) Save("Spiegel Anlauf", MirrorStart(v), 0.8f, 0.06f, 70f);
            for (int v = 0; v < 3; v++) Save("Spiegel Unten", MirrorDown(v), 0.9f, 0.06f, 80f);
            for (int v = 0; v < 3; v++) Save("Spiegel Oben", MirrorUp(v), 0.8f, 0.05f, 70f);
            Save("Spiegel Lauf", MirrorLoop(), 0.7f, 0f, 75f);
            Save("Chip Erkannt", ChipTone(), 0.6f, 0f);
            Save("Tuer Auf", DoorSlide(true), 0.6f, 0.04f, 18f);
            Save("Tuer Zu", DoorSlide(false), 0.6f, 0.04f, 18f);
            Save("Kaminfeuer", FireLoop(), 0.6f, 0f, 14f);
            Save("Wohnraum", RoomLoop(), 0.4f, 0f, 1f);
            Save("Bett Setzen", BedSit(), 0.6f, 0.04f, 10f);
            Save("Schlaf", SleepPad(false), 0.7f, 0f);
            Save("Aufwachen", SleepPad(true), 0.7f, 0f);
            Save("Drohne Triebwerk", DroneEngineLoop(), 0.7f, 0f, 1f);
            Save("Drohne Fahrtwind", DroneWindLoop(), 0.7f, 0f, 1f);
            Save("Drohne Start", DroneSpool(true), 0.8f, 0f);
            Save("Drohne Aus", DroneSpool(false), 0.8f, 0f);
            Save("Drohne Abheben", DroneLift(), 0.8f, 0.04f, 90f);
            Save("Drohne Aufsetzen", DroneTouch(), 0.8f, 0.05f, 70f);
            Save("Drohne Rotorlauf", RotaryLoop(), 0.5f, 0f, 1f);
            for (int v = 0; v < 4; v++) Save("Drohne MG", DroneMg(v), 0.7f, 0.04f);
            for (int v = 0; v < 4; v++) Save("Drohne Rotor", DroneRotor(v), 0.6f, 0.05f);
            for (int v = 0; v < 3; v++) Save("Drohne Kanone", DroneCannon(v), 0.9f, 0.04f);
            for (int v = 0; v < 3; v++) Save("Drohne Laser", DroneLaser(v), 0.75f, 0.03f);
            for (int v = 0; v < 3; v++) Save("Laser Einschlag", LaserHit(v), 0.7f, 0.08f, 80f);
            for (int v = 0; v < 2; v++) Save("Drohne Rakete", MissileLaunch(v), 0.85f, 0.05f);
            Save("Rakete Flug", MissileLoop(), 0.6f, 0f, 120f);
            Save("Zielton", LockTone(), 0.5f, 0f);
            Save("Drohne Waffenwahl", WeaponSelect(), 0.6f, 0f);
            Save("Radio Klick", RadioClick(), 0.5f, 0.03f);
            for (int v = 0; v < 3; v++) Save("Radio Rauschen", RadioStatic(v), 0.5f, 0.05f);
        }
    }
}
