using System.Collections.Generic;
using UnityEngine;
using Y2555.Core;
using static Y2555.EditorTools.RobotKit;
using static Y2555.EditorTools.RobotParts;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Rümpfe und Köpfe der Baukasten-Roboter. Jeder Rumpf besteht aus dunklem Tragrahmen, aufgesetzten Lackschalen
    /// mit Fugen und den Anbauten, die eine Maschine glaubhaft machen: Lüftung, Klappen, Griffe, Tanks, Lampen, Schrift.
    /// </summary>
    public static class RobotBodies
    {
        static readonly Color White = new Color(0.86f, 0.85f, 0.8f), Black = new Color(0.07f, 0.07f, 0.08f), Yellow = new Color(0.85f, 0.66f, 0.1f), Red = new Color(0.62f, 0.1f, 0.07f);

        /// <summary>Schriftfarbe, die sich vom Lack abhebt.</summary>
        static Color Ink(string paint)
        {
            switch (paint)
            {
                case "RoboWeiss": case "RoboGelb": case "RoboCreme": case "RoboOrange": return Black;
                default: return White;
            }
        }

        static string Serial(ref Rng rng) => rng.Pick("SN 4471-B", "SN 0093-K", "SN 7715-A");
        static string Year(ref Rng rng) => rng.Pick("BJ 2388", "BJ 2402", "GEPRÜFT 2391");
        static string Number(ref Rng rng) => rng.Pick("01", "02", "03", "04", "05", "07", "09", "11", "12", "17", "23", "40");

        // ------------------------------------------------------------------ Rümpfe

        public static void Torso(MeshBuilder mb, MeshBuilder decals, RobotSpec s, float tw, float th, float tl, float k, ref Rng rng)
        {
            string name = s.designation ?? s.name.ToUpperInvariant();
            Color ink = Ink(s.feral ? "RoboFeind" : s.main), ink2 = Ink(s.second);
            switch (s.torso)
            {
                case TorsoKind.Barrel: Barrel(mb, decals, name, ink, tw, th, k, ref rng); break;
                case TorsoKind.Wedge: Wedge(mb, decals, name, ink, ink2, tw, th, tl, k, ref rng); break;
                case TorsoKind.Pod: Pod(mb, decals, name, ink, tw, th, tl, k, ref rng); break;
                case TorsoKind.Slab: Slab(mb, decals, name, ink, tw, th, tl, k, ref rng); break;
                case TorsoKind.Disc: Saucer(mb, decals, name, ink, tw, th, k, ref rng); break;
                default: Cabinet(mb, decals, name, ink, ink2, tw, th, tl, k, ref rng); break;
            }
        }

        /// <summary>Gerätekasten: Deckel, geteilte Seitenplatten, Stirn mit Lüftung und Lampen, Heck mit Kühlrippen.</summary>
        static void Cabinet(MeshBuilder mb, MeshBuilder decals, string name, Color ink, Color ink2, float tw, float th, float tl, float k, ref Rng rng)
        {
            float hx = tw * 0.5f, hy = th * 0.5f, hz = tl * 0.5f;
            mb.Sub(Frame);
            mb.Box(Vector3.zero, new Vector3(tw * 0.86f, th * 0.88f, tl * 0.9f), 0.03f * k);
            // Deckel
            mb.Sub(Main);
            mb.Box(new Vector3(0, hy * 0.7f, 0), new Vector3(tw, th * 0.3f, tl * 0.97f), 0.035f * k);
            // Seitenplatten, vorn und hinten getrennt
            for (int sx = -1; sx <= 1; sx += 2)
            {
                mb.Sub(Main);
                mb.Box(new Vector3(sx * (hx - 0.022f * k), -hy * 0.16f, hz * 0.46f), new Vector3(0.044f * k, th * 0.5f, tl * 0.44f), 0.014f * k);
                mb.Sub(Second);
                mb.Box(new Vector3(sx * (hx - 0.024f * k), -hy * 0.16f, -hz * 0.47f), new Vector3(0.04f * k, th * 0.5f, tl * 0.42f), 0.014f * k);
                for (int i = 0; i < 4; i++)
                    Bolt(mb, new Vector3(sx * hx, -hy * 0.16f + (i / 2 == 0 ? -1 : 1) * th * 0.2f, hz * 0.46f + (i % 2 == 0 ? -1 : 1) * tl * 0.17f), Vector3.right * sx, 0.0065f * k);
                // Griffstange oben
                Handle(mb, new Vector3(sx * hx * 0.74f, hy, -hz * 0.56f), new Vector3(sx * hx * 0.74f, hy, hz * 0.1f), Vector3.up, 0.034f * k, 0.0065f * k);
            }
            // Sockelschürze mit Stoßleiste
            mb.Sub(Second);
            mb.Box(new Vector3(0, -hy * 0.76f, 0), new Vector3(tw * 0.97f, th * 0.2f, tl * 0.99f), 0.025f * k);
            mb.Sub(Rubber);
            mb.Box(new Vector3(0, -hy * 0.78f, hz), new Vector3(tw * 0.9f, 0.045f * k, 0.03f * k), 0.01f * k);
            Face(mb, new Vector3(0, -hy * 0.78f, hz + 0.015f * k), Vector3.forward, Vector3.up); Stripe(mb, tw * 0.5f, 0.026f * k, 0.002f * k); mb.Pop();
            // Stirn: Lüftung, Lampen, Anzeigeleiste
            Face(mb, new Vector3(0, -hy * 0.14f, hz * 0.9f), Vector3.forward, Vector3.up);
            mb.Sub(Frame); mb.Box(new Vector3(0, 0, 0.012f * k), new Vector3(tw * 0.8f, th * 0.44f, 0.024f * k), 0.008f * k);
            mb.Push(); mb.Translate(0, -th * 0.06f, 0.024f * k); Vent(mb, tw * 0.42f, th * 0.2f, 5, k); mb.Pop();
            for (int sx = -1; sx <= 1; sx += 2) { mb.Push(); mb.Translate(sx * tw * 0.3f, -th * 0.06f, 0.024f * k); Lamp(mb, 0.03f * k); mb.Pop(); }
            mb.Push(); mb.Translate(0, th * 0.14f, 0.024f * k); LedRow(mb, tw * 0.3f, 5, 0.008f * k); mb.Pop();
            mb.Pop();
            // Deckelklappe und Warnzeichen
            Face(mb, new Vector3(0, hy * 0.98f, hz * 0.3f), Vector3.up, Vector3.forward);
            Hatch(mb, tw * 0.44f, tl * 0.3f, Second, k);
            mb.Pop();
            Decal(decals, new Vector3(-hx * 0.5f, hy + 0.001f, -hz * 0.42f), Vector3.up, Vector3.forward, 0.05f * k, MarkForge.Triangle, ink);
            // Heck: Kühlrippen, Akkufach, Abluft
            Face(mb, new Vector3(0, -hy * 0.1f, -hz * 0.9f), Vector3.back, Vector3.up);
            mb.Push(); mb.Translate(-tw * 0.16f, 0, 0); Fins(mb, tw * 0.4f, th * 0.42f, 0.05f * k, 9); mb.Pop();
            mb.Push(); mb.Translate(tw * 0.24f, 0, 0); Plate(mb, tw * 0.26f, th * 0.42f, 0.03f * k, Accent, 0.005f * k); mb.Pop();
            mb.Push(); mb.Translate(tw * 0.24f, th * 0.1f, 0.03f * k); LedRow(mb, tw * 0.12f, 3, 0.007f * k); mb.Pop();
            mb.Pop();
            Decal(decals, new Vector3(-tw * 0.24f, -hy * 0.26f, -hz * 0.9f - 0.031f * k), Vector3.back, Vector3.up, 0.03f * k, "400 V", Ink("RoboTeal"));
            // Kabelbaum vom Heck auf den Deckel, Zurrösen
            Hose(mb, new Vector3(hx * 0.3f, hy * 0.4f, -hz * 0.92f), new Vector3(hx * 0.34f, hy * 0.99f, -hz * 0.5f), new Vector3(0, 0.02f * k, -0.05f * k), 0.011f * k);
            Hose(mb, new Vector3(hx * 0.42f, hy * 0.4f, -hz * 0.92f), new Vector3(hx * 0.52f, hy * 0.99f, -hz * 0.42f), new Vector3(0, 0.03f * k, -0.04f * k), 0.008f * k, Copper);
            for (int sx = -1; sx <= 1; sx += 2) Torus(mb, new Vector3(sx * hx * 0.84f, hy + 0.012f * k, -hz * 0.84f), Vector3.right, 0.016f * k, 0.004f * k, 10);
            // seitlicher Anbau: Druckflasche oder Werkzeugkasten
            if (rng.Chance(0.5f))
            {
                mb.Push(); mb.Translate(-hx - 0.05f * k, -hy * 0.2f, -hz * 0.76f); mb.Rotate(90f, 0, 0);
                Tank(mb, Vector3.zero, 0.042f * k, tl * 0.6f, Accent);
                mb.Pop();
                Hose(mb, new Vector3(-hx - 0.05f * k, -hy * 0.2f, hz * 0.46f), new Vector3(-hx * 0.6f, hy * 0.42f, hz * 0.84f), new Vector3(-0.02f * k, 0.03f * k, 0.03f * k), 0.007f * k);
            }
            else
            {
                mb.Sub(Accent);
                mb.Box(new Vector3(-hx - 0.03f * k, -hy * 0.5f, -hz * 0.2f), new Vector3(0.07f * k, th * 0.2f, tl * 0.36f), 0.01f * k);
                mb.Sub(Metal);
                mb.Box(new Vector3(-hx - 0.066f * k, -hy * 0.46f, -hz * 0.2f), new Vector3(0.006f * k, 0.03f * k, 0.06f * k));
            }
            // Beschriftung
            Decal(decals, new Vector3(hx + 0.001f, -hy * 0.1f, hz * 0.46f), Vector3.right, Vector3.up, 0.052f * k, name, ink);
            Decal(decals, new Vector3(hx + 0.001f, -hy * 0.42f, hz * 0.46f), Vector3.right, Vector3.up, 0.02f * k, Serial(ref rng), ink);
            Decal(decals, new Vector3(-hx - 0.001f, -hy * 0.1f, hz * 0.46f), Vector3.left, Vector3.up, 0.07f * k, Number(ref rng), ink);
            Decal(decals, new Vector3(hx - 0.003f * k, -hy * 0.3f, -hz * 0.47f), Vector3.right, Vector3.up, 0.022f * k, Year(ref rng), ink2);
        }

        /// <summary>Tonne: gestufter Drehkörper mit Fugenringen, Spannbändern, Bedienkasten und angeflanschter Flasche.</summary>
        static void Barrel(MeshBuilder mb, MeshBuilder decals, string name, Color ink, float tw, float th, float k, ref Rng rng)
        {
            float R = tw * 0.5f, H = th;
            mb.Sub(Frame);
            mb.Cylinder(new Vector3(0, -H * 0.5f, 0), R * 0.86f, R * 0.86f, H * 0.96f, 18);
            mb.Lathe(new List<Vector2> { new Vector2(R * 0.74f, -H * 0.5f), new Vector2(R * 0.92f, -H * 0.46f), new Vector2(R * 0.94f, -H * 0.31f), new Vector2(R * 0.86f, -H * 0.3f) }, 20);
            mb.Sub(Main);
            mb.Lathe(new List<Vector2> { new Vector2(R * 0.86f, -H * 0.27f), new Vector2(R * 1.0f, -H * 0.255f), new Vector2(R * 1.02f, -H * 0.05f), new Vector2(R * 1.02f, H * 0.05f), new Vector2(R * 1.0f, H * 0.135f), new Vector2(R * 0.88f, H * 0.15f) }, 22);
            mb.Sub(Second);
            mb.Lathe(new List<Vector2> { new Vector2(R * 0.88f, H * 0.17f), new Vector2(R * 0.98f, H * 0.185f), new Vector2(R * 0.92f, H * 0.33f), new Vector2(R * 0.74f, H * 0.43f), new Vector2(R * 0.5f, H * 0.49f), new Vector2(0, H * 0.5f) }, 22);
            // Zierring und Spannbänder
            mb.Sub(Accent);
            mb.Cylinder(new Vector3(0, H * 0.085f, 0), R * 1.032f, R * 1.03f, H * 0.035f, 22, false, false);
            mb.Sub(Metal);
            mb.Cylinder(new Vector3(0, -H * 0.2f, 0), R * 1.03f, R * 1.034f, H * 0.022f, 22, false, false);
            mb.Cylinder(new Vector3(0, -H * 0.02f, 0), R * 1.034f, R * 1.034f, H * 0.022f, 22, false, false);
            // Schraubenkranz an der Schulter, Nahtleisten
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Bolt(mb, d * R * 0.985f + Vector3.up * H * 0.2f, (d + Vector3.up * 0.3f).normalized, 0.006f * k);
            }
            mb.Sub(Frame);
            for (int i = 0; i < 4; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 0.5f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Face(mb, d * R * 1.012f + Vector3.up * -H * 0.06f, d, Vector3.up);
                mb.Box(new Vector3(0, 0, 0.003f * k), new Vector3(0.016f * k, H * 0.38f, 0.008f * k), 0.002f * k);
                mb.Pop();
            }
            // Bedienkasten an der Brust
            Face(mb, new Vector3(0, -H * 0.04f, R * 0.97f), Vector3.forward, Vector3.up);
            mb.Sub(Accent); mb.Box(new Vector3(0, 0, 0.02f * k), new Vector3(R * 0.62f, H * 0.2f, 0.05f * k), 0.012f * k);
            mb.Push(); mb.Translate(-R * 0.14f, H * 0.03f, 0.045f * k); Lamp(mb, 0.022f * k, false); mb.Pop();
            mb.Push(); mb.Translate(R * 0.12f, H * 0.05f, 0.045f * k); LedRow(mb, R * 0.2f, 3, 0.007f * k); mb.Pop();
            mb.Sub(Metal);
            mb.Push(); mb.Translate(R * 0.12f, -H * 0.03f, 0.045f * k); mb.Rotate(90f, 0, 0); mb.Cylinder(Vector3.zero, 0.014f * k, 0.012f * k, 0.014f * k, 8); mb.Pop();
            mb.Pop();
            // Lüftung links und rechts, Kühlrippen hinten
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Face(mb, new Vector3(sx * R * 0.985f, -H * 0.12f, 0), Vector3.right * sx, Vector3.up);
                Vent(mb, R * 0.42f, H * 0.2f, 6, k);
                mb.Pop();
                Handle(mb, new Vector3(sx * R * 0.72f, H * 0.3f, R * 0.52f), new Vector3(sx * R * 0.72f, H * 0.3f, -R * 0.52f), new Vector3(sx * 0.6f, 0.8f, 0).normalized, 0.04f * k, 0.0065f * k);
            }
            Face(mb, new Vector3(0, -H * 0.06f, -R * 0.97f), Vector3.back, Vector3.up);
            Fins(mb, R * 0.5f, H * 0.3f, 0.05f * k, 7);
            mb.Pop();
            // angeflanschte Druckflasche mit Leitung
            float ta = rng.Range(120f, 150f) * Mathf.Deg2Rad;
            Vector3 td = new Vector3(Mathf.Cos(ta), 0, -Mathf.Abs(Mathf.Sin(ta)));
            Tank(mb, td * (R + 0.05f * k) + Vector3.up * -H * 0.4f, 0.045f * k, H * 0.56f, Accent);
            Hose(mb, td * (R + 0.05f * k) + Vector3.up * H * 0.2f, td * R * 0.8f + Vector3.up * H * 0.38f, Vector3.up * 0.03f * k, 0.007f * k);
            mb.Sub(Metal);
            mb.Box(td * (R + 0.02f * k) + Vector3.up * -H * 0.1f, new Vector3(0.05f * k, 0.02f * k, 0.05f * k));
            // Schrift
            Decal(decals, new Vector3(0, -H * 0.2f, R * 1.022f), Vector3.forward, Vector3.up, 0.04f * k, name, ink);
            float sa = 50f * Mathf.Deg2Rad;
            Vector3 sd = new Vector3(Mathf.Cos(sa), 0, Mathf.Sin(sa));
            Decal(decals, sd * R * 1.022f + Vector3.up * -H * 0.14f, sd, Vector3.up, 0.02f * k, Serial(ref rng), ink);
        }

        /// <summary>Keilrumpf: geneigter Bug, Seitenschürzen, Motordeck mit Abgasrohren.</summary>
        static void Wedge(MeshBuilder mb, MeshBuilder decals, string name, Color ink, Color ink2, float tw, float th, float tl, float k, ref Rng rng)
        {
            float hx = tw * 0.5f, hy = th * 0.5f, hz = tl * 0.5f;
            mb.Sub(Frame);
            mb.Box(new Vector3(0, -hy * 0.04f, -hz * 0.06f), new Vector3(tw * 0.82f, th * 0.8f, tl * 0.9f), 0.04f * k);
            // Bugplatte oben, darauf die Lüftung
            mb.Push(); mb.Translate(0, hy * 0.24f, hz * 0.42f); mb.Rotate(-19f, 0, 0);
            mb.Sub(Main); mb.Box(Vector3.zero, new Vector3(tw, th * 0.46f, tl * 0.6f), 0.045f * k);
            mb.Push(); mb.Translate(0, th * 0.23f, tl * 0.06f); mb.Rotate(-90f, 0, 0); Vent(mb, tw * 0.5f, tl * 0.2f, 5, k); mb.Pop();
            mb.Push(); mb.Translate(0, th * 0.232f, -tl * 0.13f); mb.Rotate(-90f, 0, 0); Stripe(mb, tw * 0.8f, 0.022f * k, 0.002f * k); mb.Pop();
            mb.Pop();
            // Bug unten
            mb.Push(); mb.Translate(0, -hy * 0.34f, hz * 0.5f); mb.Rotate(25f, 0, 0);
            mb.Sub(Second); mb.Box(Vector3.zero, new Vector3(tw * 0.88f, th * 0.3f, tl * 0.48f), 0.035f * k);
            for (int sx = -1; sx <= 1; sx += 2) { mb.Push(); mb.Translate(sx * tw * 0.3f, th * 0.02f, tl * 0.24f); Lamp(mb, 0.03f * k); mb.Pop(); }
            mb.Pop();
            // Motordeck
            mb.Sub(Main);
            mb.Box(new Vector3(0, hy * 0.42f, -hz * 0.44f), new Vector3(tw * 0.94f, th * 0.3f, tl * 0.44f), 0.035f * k);
            Face(mb, new Vector3(0, hy * 0.42f + th * 0.15f, -hz * 0.44f), Vector3.up, Vector3.forward);
            Hatch(mb, tw * 0.4f, tl * 0.26f, Second, k);
            mb.Pop();
            // Seitenschürzen
            for (int sx = -1; sx <= 1; sx += 2)
            {
                mb.Sub(Second);
                mb.Box(new Vector3(sx * (hx - 0.01f * k), -hy * 0.14f, -hz * 0.1f), new Vector3(0.045f * k, th * 0.52f, tl * 0.8f), 0.014f * k);
                mb.Sub(Accent);
                mb.Box(new Vector3(sx * (hx + 0.006f * k), hy * 0.04f, -hz * 0.1f), new Vector3(0.012f * k, th * 0.07f, tl * 0.7f), 0.003f * k);
                for (int i = 0; i < 3; i++) Bolt(mb, new Vector3(sx * (hx + 0.013f * k), -hy * 0.44f, -hz * 0.1f + (i - 1) * tl * 0.3f), Vector3.right * sx, 0.007f * k);
                // Abgasrohr
                mb.Sub(Metal);
                mb.Tube(new List<Vector3> { new Vector3(sx * hx * 0.5f, hy * 0.5f, -hz * 0.82f), new Vector3(sx * hx * 0.5f, hy * 0.86f, -hz * 0.9f), new Vector3(sx * hx * 0.52f, hy * 1.18f, -hz * 1.08f) }, 0.022f * k, 8, null, true);
                Handle(mb, new Vector3(sx * hx * 0.78f, hy * 0.72f, -hz * 0.74f), new Vector3(sx * hx * 0.78f, hy * 0.72f, -hz * 0.16f), Vector3.up, 0.03f * k, 0.006f * k);
            }
            // Heck
            Face(mb, new Vector3(0, -hy * 0.04f, -hz * 0.96f), Vector3.back, Vector3.up);
            Fins(mb, tw * 0.56f, th * 0.4f, 0.05f * k, 10);
            mb.Pop();
            Torus(mb, new Vector3(0, -hy * 0.62f, -hz * 0.98f), Vector3.up, 0.022f * k, 0.006f * k, 10);
            Hose(mb, new Vector3(-hx * 0.3f, hy * 0.72f, -hz * 0.12f), new Vector3(-hx * 0.36f, hy * 0.6f, hz * 0.2f), Vector3.up * 0.03f * k, 0.009f * k);
            // Schrift
            Decal(decals, new Vector3(hx + 0.014f * k, -hy * 0.2f, -hz * 0.1f), Vector3.right, Vector3.up, 0.05f * k, name, ink2);
            Decal(decals, new Vector3(-hx - 0.014f * k, -hy * 0.2f, -hz * 0.1f), Vector3.left, Vector3.up, 0.05f * k, name, ink2);
            Decal(decals, new Vector3(hx * 0.5f, hy * 0.42f + th * 0.151f, -hz * 0.74f), Vector3.up, Vector3.forward, 0.022f * k, "ABGAS", ink);
            Decal(decals, new Vector3(-hx * 0.56f, hy * 0.42f + th * 0.151f, -hz * 0.2f), Vector3.up, Vector3.forward, 0.045f * k, MarkForge.Triangle, ink);
        }

        static Vector3 Ell(Vector3 radii, float yawDeg, float pitchDeg, out Vector3 normal)
        {
            float y = yawDeg * Mathf.Deg2Rad, p = pitchDeg * Mathf.Deg2Rad;
            Vector3 d = new Vector3(Mathf.Sin(y) * Mathf.Cos(p), Mathf.Sin(p), Mathf.Cos(y) * Mathf.Cos(p));
            Vector3 pos = Vector3.Scale(d, radii);
            normal = new Vector3(pos.x / (radii.x * radii.x), pos.y / (radii.y * radii.y), pos.z / (radii.z * radii.z)).normalized;
            return pos;
        }

        /// <summary>Ei-Rumpf: zwei Schalen mit Äquatorfuge und Schraubenkranz, Sensorfenster, Akkukasten am Heck.</summary>
        static void Pod(MeshBuilder mb, MeshBuilder decals, string name, Color ink, float tw, float th, float tl, float k, ref Rng rng)
        {
            Vector3 rad = new Vector3(tw * 0.5f, th * 0.5f, tl * 0.5f);
            List<Vector2> Arc(float from, float to, float scale)
            {
                var l = new List<Vector2>();
                for (int i = 0; i <= 8; i++)
                {
                    float a = Mathf.Lerp(from, to, i / 8f) * Mathf.Deg2Rad;
                    l.Add(new Vector2(Mathf.Cos(a) * scale, Mathf.Sin(a) * scale));
                }
                return l;
            }
            mb.Push(); mb.Scale(rad);
            mb.Sub(Second); mb.Lathe(Arc(-90f, -9f, 1f), 22);
            mb.Sub(Frame); mb.Lathe(Arc(-12f, 2f, 0.95f), 22);
            mb.Sub(Main); mb.Lathe(Arc(-2f, 62f, 1f), 22);
            mb.Sub(Accent); mb.Lathe(Arc(60f, 90f, 1.012f), 22);
            mb.Pop();
            // Schraubenkranz über der Fuge
            for (int i = 0; i < 14; i++)
            {
                Vector3 p = Ell(rad, i * 360f / 14f + 8f, 3f, out Vector3 n);
                Bolt(mb, p, n, 0.006f * k);
            }
            // Stirnfenster: dunkle Blende mit drei Sensoraugen
            {
                Vector3 p = Ell(rad, 0f, -24f, out Vector3 n);
                Face(mb, p - n * 0.012f * k, n, Vector3.up);
                mb.Sub(Frame); mb.Box(new Vector3(0, 0, 0.006f * k), new Vector3(tw * 0.5f, th * 0.16f, 0.03f * k), 0.012f * k);
                for (int i = -1; i <= 1; i++) { mb.Push(); mb.Translate(i * tw * 0.15f, 0, 0.022f * k); Lamp(mb, 0.018f * k, i == 0); mb.Pop(); }
                mb.Pop();
            }
            // Bullaugen an den Flanken
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Vector3 p = Ell(rad, sx * 78f, 22f, out Vector3 n);
                Face(mb, p - n * 0.006f * k, n, Vector3.up); Lamp(mb, 0.03f * k, false); mb.Pop();
                Vector3 p2 = Ell(rad, sx * 96f, -30f, out Vector3 n2);
                Face(mb, p2 - n2 * 0.004f * k, n2, Vector3.up); Vent(mb, tl * 0.2f, th * 0.12f, 4, k); mb.Pop();
            }
            // Tragebügel über dem Scheitel
            {
                Vector3 a = Ell(rad, 0f, 62f, out _), b = Ell(rad, 180f, 62f, out _);
                Handle(mb, a, b, Vector3.up, th * 0.14f, 0.008f * k);
            }
            // Akkukasten am Heck
            {
                Vector3 p = Ell(rad, 180f, -14f, out Vector3 n);
                Face(mb, p - n * 0.03f * k, n, Vector3.up);
                mb.Sub(Accent); mb.Box(new Vector3(0, 0, 0.03f * k), new Vector3(tw * 0.46f, th * 0.3f, 0.07f * k), 0.014f * k);
                mb.Push(); mb.Translate(0, 0, 0.065f * k); Fins(mb, tw * 0.3f, th * 0.18f, 0.03f * k, 6); mb.Pop();
                mb.Push(); mb.Translate(tw * 0.17f, th * 0.1f, 0.066f * k); LedRow(mb, 0.02f * k, 2, 0.006f * k); mb.Pop();
                mb.Pop();
                Vector3 top = Ell(rad, 160f, 40f, out _);
                Hose(mb, p + n * 0.04f * k + Vector3.up * th * 0.12f, top, n * 0.04f * k, 0.008f * k);
            }
            // Schrift auf der oberen Schale
            {
                Vector3 p = Ell(rad, 62f, 18f, out Vector3 n);
                Decal(decals, p + n * 0.002f, n, Vector3.up, 0.042f * k, name, ink);
                Vector3 p2 = Ell(rad, -62f, 18f, out Vector3 n2);
                Decal(decals, p2 + n2 * 0.002f, n2, Vector3.up, 0.06f * k, Number(ref rng), ink);
                Vector3 p3 = Ell(rad, 0f, 58f, out Vector3 n3);
                Decal(decals, p3 + n3 * 0.004f, n3, Vector3.forward, 0.02f * k, Serial(ref rng), ink);
            }
        }

        /// <summary>Pritsche: Leiterrahmen, Riffelblech-Deck mit Reling und Zurrösen, Stoßfänger mit Lampen, Akkukästen darunter.</summary>
        static void Slab(MeshBuilder mb, MeshBuilder decals, string name, Color ink, float tw, float th, float tl, float k, ref Rng rng)
        {
            float hx = tw * 0.5f, hy = th * 0.5f, hz = tl * 0.5f;
            // Leiterrahmen
            mb.Sub(Frame);
            for (int sx = -1; sx <= 1; sx += 2) mb.Box(new Vector3(sx * hx * 0.62f, -hy * 0.1f, 0), new Vector3(0.06f * k, th * 0.62f, tl * 0.96f), 0.012f * k);
            for (int i = 0; i < 5; i++) mb.Box(new Vector3(0, -hy * 0.1f, -hz * 0.84f + i * tl * 0.21f), new Vector3(tw * 0.62f, th * 0.4f, 0.04f * k), 0.008f * k);
            // Deck
            mb.Sub(Metal);
            mb.Box(new Vector3(0, hy * 0.72f, 0), new Vector3(tw * 0.98f, th * 0.2f, tl * 0.98f), 0.012f * k);
            // Seitenwangen
            for (int sx = -1; sx <= 1; sx += 2)
            {
                mb.Sub(Main);
                mb.Box(new Vector3(sx * (hx + 0.012f * k), 0, 0), new Vector3(0.05f * k, th * 0.74f, tl * 0.9f), 0.016f * k);
                mb.Sub(Rubber);
                mb.Box(new Vector3(sx * (hx + 0.04f * k), -hy * 0.2f, 0), new Vector3(0.016f * k, th * 0.26f, tl * 0.8f), 0.006f * k);
                for (int e = -1; e <= 1; e += 2)
                {
                    Face(mb, new Vector3(sx * (hx + 0.038f * k), hy * 0.36f, e * hz * 0.74f), Vector3.right * sx, Vector3.up);
                    Stripe(mb, tl * 0.14f, th * 0.2f, 0.002f * k);
                    mb.Pop();
                }
                // Reling
                mb.Sub(Metal);
                var rail = new List<Vector3> { new Vector3(sx * hx * 0.92f, hy * 0.92f, -hz * 0.9f), new Vector3(sx * hx * 0.92f, hy + 0.1f * k, -hz * 0.86f), new Vector3(sx * hx * 0.92f, hy + 0.1f * k, hz * 0.5f), new Vector3(sx * hx * 0.92f, hy * 0.92f, hz * 0.56f) };
                mb.Tube(rail, 0.009f * k, 6, null, false);
                for (int i = 0; i < 3; i++) mb.Cylinder(new Vector3(sx * hx * 0.92f, hy * 0.9f, -hz * 0.5f + i * tl * 0.24f), 0.007f * k, 0.007f * k, 0.1f * k + hy * 0.1f, 6);
                // Zurrösen
                for (int e = -1; e <= 1; e += 2) Torus(mb, new Vector3(sx * hx * 0.72f, hy + 0.012f * k, e * hz * 0.84f), Vector3.forward, 0.018f * k, 0.0045f * k, 10);
                // Akkukasten unter dem Rahmen
                mb.Sub(Second);
                mb.Box(new Vector3(sx * hx * 0.3f, -hy * 0.7f, -hz * 0.1f), new Vector3(tw * 0.24f, th * 0.5f, tl * 0.4f), 0.014f * k);
                Face(mb, new Vector3(sx * hx * 0.3f, -hy * 0.7f, -hz * 0.1f + tl * 0.2f), Vector3.forward, Vector3.up);
                Fins(mb, tw * 0.18f, th * 0.34f, 0.03f * k, 5);
                mb.Pop();
            }
            // Stoßfänger vorn mit Lampen und Sensorleiste
            mb.Sub(Second);
            mb.Box(new Vector3(0, -hy * 0.08f, hz + 0.01f * k), new Vector3(tw * 1.02f, th * 0.6f, 0.06f * k), 0.018f * k);
            Face(mb, new Vector3(0, -hy * 0.08f, hz + 0.04f * k), Vector3.forward, Vector3.up);
            for (int sx = -1; sx <= 1; sx += 2) { mb.Push(); mb.Translate(sx * tw * 0.38f, 0, 0); Lamp(mb, 0.032f * k); mb.Pop(); }
            mb.Push(); mb.Translate(0, 0, 0); LedRow(mb, tw * 0.3f, 6, 0.008f * k); mb.Pop();
            mb.Pop();
            mb.Sub(Rubber);
            mb.Box(new Vector3(0, -hy * 0.5f, hz + 0.036f * k), new Vector3(tw * 0.96f, 0.03f * k, 0.03f * k), 0.008f * k);
            // Heck: Abschlussträger, Schlusslichter, Abschleppöse
            mb.Sub(Main);
            mb.Box(new Vector3(0, -hy * 0.08f, -hz - 0.006f * k), new Vector3(tw * 1.0f, th * 0.56f, 0.05f * k), 0.016f * k);
            Face(mb, new Vector3(0, -hy * 0.08f, -hz - 0.031f * k), Vector3.back, Vector3.up);
            for (int sx = -1; sx <= 1; sx += 2) { mb.Push(); mb.Translate(sx * tw * 0.4f, 0, 0); LedRow(mb, 0.03f * k, 3, 0.008f * k); mb.Pop(); }
            mb.Pop();
            Torus(mb, new Vector3(0, -hy * 0.5f, -hz - 0.04f * k), Vector3.up, 0.024f * k, 0.007f * k, 10);
            // Leitungen entlang des Rahmens
            Hose(mb, new Vector3(-hx * 0.5f, -hy * 0.4f, -hz * 0.5f), new Vector3(-hx * 0.5f, -hy * 0.4f, hz * 0.7f), Vector3.down * 0.02f * k, 0.01f * k);
            Hose(mb, new Vector3(hx * 0.5f, -hy * 0.3f, -hz * 0.4f), new Vector3(hx * 0.5f, -hy * 0.3f, hz * 0.8f), Vector3.down * 0.015f * k, 0.007f * k, Copper);
            // Schrift
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Decal(decals, new Vector3(sx * (hx + 0.038f * k), hy * 0.3f, 0), Vector3.right * sx, Vector3.up, 0.05f * k, name, ink);
                Decal(decals, new Vector3(sx * (hx + 0.038f * k), hy * 0.3f, sx * -hz * 0.42f), Vector3.right * sx, Vector3.up, 0.022f * k, "NUTZLAST 400 KG", ink);
            }
            Decal(decals, new Vector3(0, -hy * 0.08f, -hz - 0.032f * k), Vector3.back, Vector3.up, 0.04f * k, Number(ref rng), ink);
        }

        /// <summary>Flache Scheibe: gestufter Drehkörper, Gummistoßring, Lichterkranz, Lüftungsschlitze, Sensormast.</summary>
        static void Saucer(MeshBuilder mb, MeshBuilder decals, string name, Color ink, float tw, float th, float k, ref Rng rng)
        {
            float R = tw * 0.5f, H = th;
            mb.Sub(Frame);
            mb.Lathe(new List<Vector2> { new Vector2(0, -H * 0.62f), new Vector2(R * 0.5f, -H * 0.6f), new Vector2(R * 0.82f, -H * 0.3f), new Vector2(R * 0.9f, -H * 0.12f) }, 24);
            mb.Sub(Rubber);
            mb.Lathe(new List<Vector2> { new Vector2(R * 0.9f, -H * 0.14f), new Vector2(R * 1.0f, -H * 0.1f), new Vector2(R * 1.02f, H * 0.02f), new Vector2(R * 1.0f, H * 0.14f), new Vector2(R * 0.92f, H * 0.18f) }, 24);
            mb.Sub(Main);
            mb.Lathe(new List<Vector2> { new Vector2(R * 0.93f, H * 0.16f), new Vector2(R * 0.9f, H * 0.3f), new Vector2(R * 0.62f, H * 0.5f), new Vector2(R * 0.6f, H * 0.44f) }, 24);
            mb.Sub(Frame);
            mb.Lathe(new List<Vector2> { new Vector2(R * 0.6f, H * 0.44f), new Vector2(R * 0.56f, H * 0.44f), new Vector2(R * 0.56f, H * 0.52f) }, 24, false);
            mb.Sub(Second);
            mb.Lathe(new List<Vector2> { new Vector2(R * 0.56f, H * 0.5f), new Vector2(R * 0.52f, H * 0.7f), new Vector2(R * 0.3f, H * 0.84f), new Vector2(0, H * 0.86f) }, 20);
            mb.Sub(Accent);
            mb.Cylinder(new Vector3(0, H * 0.22f, 0), R * 0.925f, R * 0.905f, H * 0.07f, 24, false, false);
            // Lichterkranz und Schrauben
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI * 0.2f + 0.31f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                if (i % 2 == 0)
                {
                    Face(mb, d * R * 0.9f + Vector3.up * H * 0.36f, (d + Vector3.up * 1.2f).normalized, Vector3.up);
                    mb.Sub(Led); mb.Box(new Vector3(0, 0, 0.002f * k), new Vector3(0.022f * k, 0.01f * k, 0.004f * k));
                    mb.Pop();
                }
                else Bolt(mb, d * R * 0.8f + Vector3.up * H * 0.385f, (d * 0.5f + Vector3.up).normalized, 0.006f * k);
            }
            // Lüftungsschlitze auf dem Rücken
            mb.Sub(Frame);
            for (int i = 0; i < 6; i++)
            {
                mb.Push(); mb.Rotate(0, 150f + i * 12f, 0); mb.Translate(0, H * 0.42f, R * 0.76f); mb.Rotate(-52f, 0, 0);
                mb.Box(Vector3.zero, new Vector3(0.012f * k, 0.004f * k, R * 0.26f));
                mb.Pop();
            }
            // Stirn: Lampenpaar, Sensormast
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float a = (90f + sx * 22f) * Mathf.Deg2Rad;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Face(mb, d * R * 1.0f, d, Vector3.up); Lamp(mb, 0.02f * k); mb.Pop();
            }
            mb.Sub(Metal);
            mb.Cylinder(new Vector3(0, H * 0.84f, -R * 0.2f), 0.012f * k, 0.008f * k, 0.09f * k, 8);
            mb.Sub(Led);
            mb.Sphere(new Vector3(0, H * 0.84f + 0.095f * k, -R * 0.2f), Vector3.one * 0.011f * k, 8, 6);
            // Kehrbürsten unter dem Rand
            mb.Sub(Rubber);
            for (int i = 0; i < 16; i++)
            {
                mb.Push(); mb.Rotate(0, i * 22.5f, 0); mb.Translate(0, -H * 0.62f, R * 0.6f);
                mb.Box(new Vector3(0, -0.012f * k, 0), new Vector3(0.05f * k, 0.03f * k, 0.012f * k));
                mb.Pop();
            }
            // Schrift
            Decal(decals, new Vector3(0, H * 0.862f, R * 0.02f), Vector3.up, Vector3.forward, 0.03f * k, name, ink);
            float sa = 200f * Mathf.Deg2Rad;
            Vector3 sd = new Vector3(Mathf.Cos(sa), 0, Mathf.Sin(sa));
            Decal(decals, sd * R * 0.76f + Vector3.up * H * 0.415f, (sd * 0.55f + Vector3.up).normalized, Vector3.up, 0.02f * k, Serial(ref rng), ink);
        }

        // ------------------------------------------------------------------ Köpfe

        /// <summary>Baut die Kopfschale; das leuchtende Auge setzt der Zusammenbau davor.</summary>
        public static void Head(MeshBuilder hm, MeshBuilder decals, RobotSpec s, float hs, float k, ref Rng rng)
        {
            // Hals: Faltenbalg mit Stellstangen
            hm.Sub(Metal);
            hm.Cylinder(new Vector3(0, -0.118f * k, 0), 0.056f * k, 0.052f * k, 0.012f * k, 12);
            Bellows(hm, new Vector3(0, -0.108f * k, 0), 0.042f * k, 0.1f * k, 4);
            for (int sx = -1; sx <= 1; sx += 2) Piston(hm, new Vector3(sx * 0.04f * k, -0.1f * k, -0.03f * k), new Vector3(sx * 0.05f * k, 0.0f, -0.045f * k), 0.006f * k, 0.5f);
            switch (s.head)
            {
                case HeadKind.Camera:
                {
                    // Kameragehäuse in einer Gabel, Sonnenblende, Objektiv
                    hm.Sub(Frame);
                    for (int sx = -1; sx <= 1; sx += 2) hm.Box(new Vector3(sx * hs * 0.56f, hs * 0.08f, -hs * 0.05f), new Vector3(hs * 0.07f, hs * 0.5f, hs * 0.26f), hs * 0.02f);
                    hm.Box(new Vector3(0, -hs * 0.19f, -hs * 0.05f), new Vector3(hs * 1.19f, hs * 0.07f, hs * 0.26f), hs * 0.02f);
                    Joint(hm, new Vector3(0, hs * 0.2f, -hs * 0.05f), hs * 0.14f, hs * 1.26f);
                    hm.Sub(Second);
                    hm.Box(new Vector3(0, hs * 0.2f, 0), new Vector3(hs, hs * 0.7f, hs * 0.95f), hs * 0.1f);
                    hm.Sub(Main);
                    hm.Box(new Vector3(0, hs * 0.59f, hs * 0.1f), new Vector3(hs * 0.9f, hs * 0.1f, hs * 1.16f), hs * 0.04f);
                    for (int sx = -1; sx <= 1; sx += 2) hm.Box(new Vector3(sx * hs * 0.43f, hs * 0.44f, hs * 0.5f), new Vector3(hs * 0.04f, hs * 0.26f, hs * 0.34f), hs * 0.012f);
                    LensBarrel(hm, new Vector3(0, hs * 0.2f, hs * 0.45f), hs * 0.3f, hs * 0.4f);
                    // Stellmotor, Nebensensor, Lüftungsschlitze
                    hm.Sub(Metal);
                    hm.Push(); hm.Translate(hs * 0.34f, hs * 0.02f, hs * 0.52f); hm.Rotate(90f, 0, 0); hm.Cylinder(Vector3.zero, hs * 0.07f, hs * 0.07f, hs * 0.16f, 8); hm.Pop();
                    Face(hm, new Vector3(-hs * 0.34f, hs * 0.0f, hs * 0.478f), Vector3.forward, Vector3.up); Lamp(hm, hs * 0.07f, false); hm.Pop();
                    hm.Sub(Frame);
                    for (int i = 0; i < 3; i++)
                        for (int sx = -1; sx <= 1; sx += 2) hm.Box(new Vector3(sx * hs * 0.502f, hs * (0.08f + i * 0.1f), -hs * 0.18f), new Vector3(hs * 0.012f, hs * 0.04f, hs * 0.3f));
                    // Heck: Anschlussdose und Kabel in den Hals
                    hm.Sub(Accent);
                    hm.Box(new Vector3(0, hs * 0.24f, -hs * 0.5f), new Vector3(hs * 0.5f, hs * 0.36f, hs * 0.08f), hs * 0.02f);
                    Hose(hm, new Vector3(hs * 0.12f, hs * 0.14f, -hs * 0.54f), new Vector3(0.02f * k, -0.1f * k, -0.045f * k), new Vector3(0, 0, -hs * 0.2f), hs * 0.035f);
                    Face(hm, new Vector3(-hs * 0.12f, hs * 0.3f, -hs * 0.542f), Vector3.back, Vector3.up); LedRow(hm, hs * 0.12f, 2, hs * 0.03f); hm.Pop();
                    Decal(decals, new Vector3(hs * 0.502f, hs * 0.2f, hs * 0.2f), Vector3.right, Vector3.up, hs * 0.14f, Number(ref rng), Ink(s.second));
                    break;
                }
                case HeadKind.Visor:
                {
                    // Helm mit Stirnwulst, Sehschlitz, Wangenplatten und Kinnlüftung
                    hm.Sub(Main);
                    hm.Box(new Vector3(0, hs * 0.3f, -hs * 0.02f), new Vector3(hs * 1.05f, hs * 0.72f, hs * 1.0f), hs * 0.2f);
                    hm.Sub(Frame);
                    hm.Box(new Vector3(0, hs * 0.28f, hs * 0.44f), new Vector3(hs * 0.96f, hs * 0.26f, hs * 0.18f), hs * 0.04f);
                    hm.Box(new Vector3(0, -hs * 0.02f, hs * 0.1f), new Vector3(hs * 0.8f, hs * 0.24f, hs * 0.74f), hs * 0.06f);
                    hm.Sub(Second);
                    hm.Box(new Vector3(0, hs * 0.5f, hs * 0.4f), new Vector3(hs * 1.08f, hs * 0.16f, hs * 0.3f), hs * 0.05f);
                    hm.Box(new Vector3(0, hs * 0.7f, -hs * 0.1f), new Vector3(hs * 0.3f, hs * 0.12f, hs * 0.8f), hs * 0.04f);
                    for (int sx = -1; sx <= 1; sx += 2)
                    {
                        hm.Sub(Second);
                        hm.Box(new Vector3(sx * hs * 0.52f, hs * 0.16f, hs * 0.12f), new Vector3(hs * 0.08f, hs * 0.4f, hs * 0.6f), hs * 0.03f);
                        Bolt(hm, new Vector3(sx * hs * 0.565f, hs * 0.28f, hs * 0.32f), Vector3.right * sx, hs * 0.03f);
                        Bolt(hm, new Vector3(sx * hs * 0.565f, hs * 0.04f, -hs * 0.08f), Vector3.right * sx, hs * 0.03f);
                        Joint(hm, new Vector3(sx * hs * 0.56f, hs * 0.34f, -hs * 0.26f), hs * 0.14f, hs * 0.08f, Accent);
                    }
                    Face(hm, new Vector3(0, hs * 0.04f, hs * 0.47f), Vector3.forward, Vector3.up); Vent(hm, hs * 0.5f, hs * 0.14f, 3, k * 0.6f); hm.Pop();
                    Hose(hm, new Vector3(hs * 0.2f, hs * 0.0f, -hs * 0.3f), new Vector3(0.02f * k, -0.1f * k, -0.045f * k), new Vector3(0, 0, -hs * 0.25f), hs * 0.035f);
                    Decal(decals, new Vector3(0, hs * 0.5f, hs * 0.552f), Vector3.forward, Vector3.up, hs * 0.1f, Number(ref rng), Ink(s.second));
                    break;
                }
                case HeadKind.Dome:
                {
                    // Kragen mit Schraubenkranz, darin die Abtastmechanik; die Glaskuppel kommt als eigenes Teil
                    hm.Sub(Frame);
                    hm.Cylinder(new Vector3(0, -0.02f * k, 0), hs * 0.66f, hs * 0.62f, hs * 0.2f, 18);
                    hm.Sub(Second);
                    hm.Lathe(new List<Vector2> { new Vector2(hs * 0.66f, hs * 0.08f), new Vector2(hs * 0.7f, hs * 0.14f), new Vector2(hs * 0.62f, hs * 0.22f), new Vector2(hs * 0.56f, hs * 0.22f) }, 18);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI * 0.25f;
                        Bolt(hm, new Vector3(Mathf.Cos(a) * hs * 0.66f, hs * 0.02f, Mathf.Sin(a) * hs * 0.66f), new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), hs * 0.03f);
                    }
                    hm.Sub(Metal);
                    hm.Cylinder(new Vector3(0, hs * 0.2f, 0), hs * 0.12f, hs * 0.1f, hs * 0.2f, 10);
                    hm.Sub(Frame);
                    hm.Box(new Vector3(0, hs * 0.44f, 0), new Vector3(hs * 0.5f, hs * 0.16f, hs * 0.3f), hs * 0.03f);
                    Face(hm, new Vector3(0, hs * 0.44f, hs * 0.15f), Vector3.forward, Vector3.up); Lamp(hm, hs * 0.07f, false); hm.Pop();
                    hm.Sub(Copper);
                    hm.Cylinder(new Vector3(hs * 0.2f, hs * 0.2f, -hs * 0.1f), hs * 0.06f, hs * 0.06f, hs * 0.14f, 8);
                    hm.Sub(Accent);
                    hm.Cylinder(new Vector3(0, hs * 0.14f, 0), hs * 0.6f, hs * 0.6f, hs * 0.05f, 16);
                    break;
                }
                default:
                {
                    // Sensorträger: drei Objektive verschiedener Brennweite, Deckblech, Schüssel
                    hm.Sub(Frame);
                    hm.Box(new Vector3(0, hs * 0.2f, 0), new Vector3(hs * 0.9f, hs * 0.6f, hs * 0.8f), hs * 0.1f);
                    hm.Sub(Main);
                    hm.Box(new Vector3(0, hs * 0.55f, 0.02f * k), new Vector3(hs * 1.02f, hs * 0.14f, hs * 0.98f), hs * 0.045f);
                    hm.Sub(Second);
                    for (int sx = -1; sx <= 1; sx += 2) hm.Box(new Vector3(sx * hs * 0.47f, hs * 0.18f, -hs * 0.04f), new Vector3(hs * 0.07f, hs * 0.46f, hs * 0.6f), hs * 0.025f);
                    for (int i = -1; i <= 1; i++) LensBarrel(hm, new Vector3(i * hs * 0.28f, hs * (0.2f + (i == 0 ? 0.1f : 0f)), hs * 0.38f), hs * 0.11f, hs * 0.2f);
                    Face(hm, new Vector3(0, hs * 0.03f, hs * 0.402f), Vector3.forward, Vector3.up); LedRow(hm, hs * 0.2f, 4, hs * 0.028f); hm.Pop();
                    // Schüssel
                    hm.Push(); hm.Translate(hs * 0.26f, hs * 0.62f, -hs * 0.22f);
                    hm.Sub(Metal); hm.Cylinder(Vector3.zero, hs * 0.03f, hs * 0.03f, hs * 0.14f, 6);
                    hm.Translate(0, hs * 0.16f, 0); hm.Rotate(-58f, 0, 0);
                    hm.Sub(Second);
                    hm.Lathe(new List<Vector2> { new Vector2(0, 0), new Vector2(hs * 0.1f, hs * 0.012f), new Vector2(hs * 0.19f, hs * 0.05f), new Vector2(hs * 0.24f, hs * 0.1f) }, 14);
                    hm.Lathe(new List<Vector2> { new Vector2(hs * 0.24f, hs * 0.1f), new Vector2(hs * 0.18f, hs * 0.058f), new Vector2(hs * 0.1f, hs * 0.02f), new Vector2(0, hs * 0.008f) }, 14);
                    hm.Sub(Metal); hm.Cylinder(Vector3.zero, hs * 0.012f, hs * 0.012f, hs * 0.16f, 5);
                    hm.Pop();
                    Hose(hm, new Vector3(-hs * 0.2f, hs * 0.1f, -hs * 0.42f), new Vector3(-0.02f * k, -0.1f * k, -0.045f * k), new Vector3(0, 0, -hs * 0.2f), hs * 0.035f);
                    break;
                }
            }
        }
    }
}
