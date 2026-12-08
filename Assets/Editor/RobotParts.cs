using System.Collections.Generic;
using UnityEngine;
using Y2555.Core;
using static Y2555.EditorTools.RobotKit;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Feinteile für Roboter: aufgesetzte Platten, Lüftungen, Klappen, Hydraulik, Schläuche, Griffe, Lampen,
    /// dazu Beine, Füße, Triebwerke und Kettenlaufwerke. Flächenteile werden im Flächenraum gezeichnet:
    /// XY liegt auf der Fläche, +Z zeigt nach außen (siehe <see cref="Face"/>).
    /// </summary>
    public static class RobotParts
    {
        // ------------------------------------------------------------------ Flächenraum

        /// <summary>Wechselt in den Flächenraum: Ursprung pos, +Z = normal, +Y = up.</summary>
        public static void Face(MeshBuilder mb, Vector3 pos, Vector3 normal, Vector3 up)
        {
            mb.Push(); mb.Translate(pos); mb.Rotate(Quaternion.LookRotation(normal, up));
        }

        /// <summary>Schraubenkopf mit Scheibe, Achse +Z.</summary>
        public static void BoltZ(MeshBuilder mb, float x, float y, float z, float r)
        {
            mb.Sub(Metal);
            mb.Push(); mb.Translate(x, y, z); mb.Rotate(90f, 0, 0);
            mb.Cylinder(Vector3.zero, r * 1.35f, r * 1.35f, r * 0.2f, 8);
            mb.Cylinder(new Vector3(0, r * 0.2f, 0), r, r * 0.9f, r * 0.6f, 6);
            mb.Pop();
        }

        /// <summary>Aufgesetzte Platte mit gefasten Kanten und Eckschrauben.</summary>
        public static void Plate(MeshBuilder mb, float w, float h, float t, int slot, float boltR = 0.006f)
        {
            mb.Sub(slot);
            mb.Box(new Vector3(0, 0, t * 0.5f), new Vector3(w, h, t), Mathf.Min(t * 0.45f, Mathf.Min(w, h) * 0.2f));
            if (boltR <= 0f) return;
            float m = Mathf.Min(w, h) * 0.1f + boltR * 1.6f;
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
                BoltZ(mb, sx * (w * 0.5f - m), sy * (h * 0.5f - m), t, boltR);
        }

        /// <summary>Lüftungsgitter: Rahmen, dunkler Grund, schräg gestellte Lamellen.</summary>
        public static void Vent(MeshBuilder mb, float w, float h, int slats, float k)
        {
            float t = 0.012f * k, fr = Mathf.Min(0.012f * k, Mathf.Min(w, h) * 0.16f);
            mb.Sub(Frame);
            mb.Box(new Vector3(0, h / 2 - fr / 2, t / 2), new Vector3(w, fr, t), fr * 0.25f);
            mb.Box(new Vector3(0, -h / 2 + fr / 2, t / 2), new Vector3(w, fr, t), fr * 0.25f);
            mb.Box(new Vector3(-w / 2 + fr / 2, 0, t / 2), new Vector3(fr, h - 2 * fr, t), fr * 0.25f);
            mb.Box(new Vector3(w / 2 - fr / 2, 0, t / 2), new Vector3(fr, h - 2 * fr, t), fr * 0.25f);
            var saved = mb.color;
            mb.Ao(0.25f);
            mb.Box(new Vector3(0, 0, 0.0012f * k), new Vector3(w - fr, h - fr, 0.002f * k));
            mb.color = saved;
            mb.Sub(Metal);
            float step = (h - 2 * fr) / slats;
            for (int i = 0; i < slats; i++)
            {
                float y = -h / 2 + fr + (i + 0.5f) * step;
                mb.Push(); mb.Translate(0, y, t * 0.5f); mb.Rotate(-34f, 0, 0);
                mb.Box(Vector3.zero, new Vector3(w - 2 * fr, step * 0.78f, 0.0026f * k));
                mb.Pop();
            }
        }

        /// <summary>Wartungsklappe: Deckel, Dichtung, zwei Scharniere, Riegel.</summary>
        public static void Hatch(MeshBuilder mb, float w, float h, int slot, float k)
        {
            float t = 0.008f * k;
            mb.Sub(Rubber);
            mb.Box(new Vector3(0, 0, 0.0016f * k), new Vector3(w + 0.01f * k, h + 0.01f * k, 0.0032f * k));
            mb.Sub(slot);
            mb.Box(new Vector3(0, 0, t / 2), new Vector3(w, h, t), t * 0.4f);
            mb.Sub(Metal);
            for (int i = -1; i <= 1; i += 2)
            {
                mb.Cylinder(new Vector3(-w / 2 - 0.004f * k, i * h * 0.28f - 0.02f * k, t), 0.0065f * k, 0.0065f * k, 0.04f * k, 8);
                mb.Box(new Vector3(-w / 2 + 0.012f * k, i * h * 0.28f, t + 0.0015f * k), new Vector3(0.026f * k, 0.03f * k, 0.003f * k));
            }
            mb.Box(new Vector3(w / 2 - 0.016f * k, 0, t + 0.004f * k), new Vector3(0.02f * k, 0.05f * k, 0.008f * k), 0.002f * k);
            BoltZ(mb, w / 2 - 0.016f * k, 0.014f * k, t + 0.008f * k, 0.004f * k);
            BoltZ(mb, w / 2 - 0.016f * k, -0.014f * k, t + 0.008f * k, 0.004f * k);
        }

        /// <summary>Kühlrippen: Grundplatte, darauf Rippen über die Breite verteilt.</summary>
        public static void Fins(MeshBuilder mb, float w, float h, float depth, int count, int slot = Metal)
        {
            mb.Sub(Frame);
            mb.Box(new Vector3(0, 0, depth * 0.14f), new Vector3(w, h, depth * 0.28f), depth * 0.04f);
            mb.Sub(slot);
            for (int i = 0; i < count; i++)
            {
                float x = -w / 2 + (i + 0.5f) * w / count;
                mb.Box(new Vector3(x, 0, depth * 0.62f), new Vector3(w / count * 0.36f, h * 0.92f, depth * 0.76f));
            }
        }

        /// <summary>Scheinwerfer oder Anzeige: Gehäuse, Zierring, Streuscheibe (leuchtend oder dunkles Glas).</summary>
        public static void Lamp(MeshBuilder mb, float r, bool lit = true)
        {
            mb.Push(); mb.Rotate(90f, 0, 0);
            mb.Sub(Frame); mb.Cylinder(new Vector3(0, -r * 0.5f, 0), r * 0.85f, r * 1.05f, r * 0.62f, 14);
            mb.Sub(Metal); mb.Cylinder(new Vector3(0, r * 0.12f, 0), r * 1.14f, r * 1.1f, r * 0.14f, 14, false, false);
            mb.Lathe(new List<Vector2> { new Vector2(r * 1.14f, r * 0.26f), new Vector2(r * 0.92f, r * 0.3f), new Vector2(r * 0.9f, r * 0.18f) }, 14, false);
            mb.Pop();
            mb.Sub(lit ? Led : Glass);
            mb.Push(); mb.Translate(0, 0, r * 0.19f); Disc(mb, r * 0.92f, 14); mb.Pop();
        }

        /// <summary>Reihe kleiner Leuchtdioden in gefasster Leiste.</summary>
        public static void LedRow(MeshBuilder mb, float w, int count, float size)
        {
            mb.Sub(Frame);
            mb.Box(new Vector3(0, 0, size * 0.2f), new Vector3(w + size * 1.6f, size * 2.2f, size * 0.4f), size * 0.12f);
            mb.Sub(Led);
            for (int i = 0; i < count; i++)
            {
                float x = count == 1 ? 0f : -w / 2 + i * w / (count - 1);
                mb.Box(new Vector3(x, 0, size * 0.48f), new Vector3(size, size, size * 0.3f));
            }
        }

        /// <summary>Warnstreifen als flaches Band.</summary>
        public static void Stripe(MeshBuilder mb, float w, float h, float lift)
        {
            mb.Sub(Hazard);
            mb.Box(new Vector3(0, 0, lift * 0.5f), new Vector3(w, h, lift));
        }

        // ------------------------------------------------------------------ Raumteile

        /// <summary>Hydraulikzylinder zwischen zwei festen Punkten: Rohr, Stopfbuchse, verchromte Stange, Gelenkaugen.</summary>
        public static void Piston(MeshBuilder mb, Vector3 a, Vector3 b, float r, float extend = 0.42f)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 1e-4f) return;
            mb.Push(); mb.Translate(a); mb.Rotate(Quaternion.FromToRotation(Vector3.up, d / len));
            float body = len * (1f - extend);
            mb.Sub(Frame); mb.Cylinder(new Vector3(0, r * 0.4f, 0), r, r, body - r * 0.4f, 10);
            mb.Sub(Metal);
            mb.Cylinder(new Vector3(0, body - r * 0.5f, 0), r * 1.2f, r * 1.2f, r * 0.7f, 10);
            mb.Cylinder(new Vector3(0, r * 0.1f, 0), r * 1.16f, r * 1.16f, r * 0.6f, 10);
            mb.Sphere(Vector3.zero, Vector3.one * r * 0.95f, 8, 6);
            mb.Sphere(new Vector3(0, len, 0), Vector3.one * r * 0.85f, 8, 6);
            mb.Sub(Chrome); mb.Cylinder(new Vector3(0, body, 0), r * 0.48f, r * 0.48f, len - body, 8, false, false);
            mb.Pop();
        }

        /// <summary>Zylinderhälfte eines beweglichen Kolbens, entlang +Z ab dem Ursprung (siehe RobotPistons).</summary>
        public static void PistonBarrel(MeshBuilder mb, float length, float r)
        {
            mb.Push(); mb.Rotate(90f, 0, 0);
            mb.Sub(Metal);
            mb.Sphere(Vector3.zero, Vector3.one * r * 1.0f, 8, 6);
            mb.Cylinder(new Vector3(0, r * 0.5f, 0), r * 1.18f, r * 1.18f, r * 0.6f, 10);
            mb.Cylinder(new Vector3(0, length - r * 0.7f, 0), r * 1.22f, r * 1.22f, r * 0.7f, 10);
            mb.Sub(Frame); mb.Cylinder(new Vector3(0, r * 1.0f, 0), r, r, length - r * 1.6f, 10, false, false);
            mb.Pop();
        }

        /// <summary>Stangenhälfte eines beweglichen Kolbens, entlang +Z ab dem Ursprung.</summary>
        public static void PistonRod(MeshBuilder mb, float length, float r)
        {
            mb.Push(); mb.Rotate(90f, 0, 0);
            mb.Sub(Metal);
            mb.Sphere(Vector3.zero, Vector3.one * r * 0.95f, 8, 6);
            mb.Cylinder(new Vector3(0, r * 0.4f, 0), r * 0.8f, r * 0.62f, r * 1.2f, 8);
            mb.Sub(Chrome); mb.Cylinder(new Vector3(0, r * 1.2f, 0), r * 0.5f, r * 0.5f, length - r * 1.2f, 8, false, true);
            mb.Pop();
        }

        /// <summary>Schlauch mit Verschraubungen, hängt über einen Versatz durch.</summary>
        public static void Hose(MeshBuilder mb, Vector3 a, Vector3 b, Vector3 sag, float r, int slot = Rubber)
        {
            var pts = new List<Vector3>();
            for (int i = 0; i <= 9; i++)
            {
                float t = i / 9f;
                pts.Add(Vector3.Lerp(a, b, t) + sag * Mathf.Sin(t * Mathf.PI));
            }
            mb.Sub(slot);
            mb.Tube(pts, r, 7, null, false);
            for (int e = 0; e < 2; e++)
            {
                Vector3 p = e == 0 ? pts[0] : pts[9];
                Vector3 d = e == 0 ? pts[1] - pts[0] : pts[8] - pts[9];
                if (d.sqrMagnitude < 1e-8f) continue;
                mb.Push(); mb.Translate(p); mb.Rotate(Quaternion.FromToRotation(Vector3.up, d.normalized));
                mb.Sub(Copper); mb.Cylinder(new Vector3(0, -r * 0.3f, 0), r * 1.5f, r * 1.5f, r * 1.3f, 6);
                mb.Sub(Metal); mb.Cylinder(new Vector3(0, r * 1.0f, 0), r * 1.25f, r * 1.1f, r * 1.4f, 8);
                mb.Pop();
            }
        }

        /// <summary>Bügelgriff zwischen zwei Fußpunkten.</summary>
        public static void Handle(MeshBuilder mb, Vector3 a, Vector3 b, Vector3 outDir, float height, float r)
        {
            Vector3 along = (b - a).normalized;
            float round = Mathf.Min(height * 0.5f, Vector3.Distance(a, b) * 0.2f);
            var pts = new List<Vector3>
            {
                a, a + outDir * (height - round), a + outDir * (height - round * 0.3f) + along * round * 0.3f, a + outDir * height + along * round,
                b + outDir * height - along * round, b + outDir * (height - round * 0.3f) - along * round * 0.3f, b + outDir * (height - round), b,
            };
            mb.Sub(Metal);
            mb.Tube(pts, r, 6, null, false);
            for (int e = 0; e < 2; e++)
            {
                mb.Push(); mb.Translate(e == 0 ? a : b); mb.Rotate(Quaternion.FromToRotation(Vector3.up, outDir));
                mb.Cylinder(Vector3.zero, r * 2f, r * 1.7f, r * 0.9f, 8);
                mb.Pop();
            }
        }

        /// <summary>Ring (Zurröse, Schutzbügel) um eine Achse.</summary>
        public static void Torus(MeshBuilder mb, Vector3 c, Vector3 axis, float R, float r, int seg = 14, int slot = Metal)
        {
            var q = Quaternion.FromToRotation(Vector3.up, axis);
            var pts = new List<Vector3>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                pts.Add(c + q * new Vector3(Mathf.Cos(a) * R, 0, Mathf.Sin(a) * R));
            }
            mb.Sub(slot);
            mb.Tube(pts, r, 6, null, false);
        }

        /// <summary>Schraubenfeder zwischen zwei Punkten.</summary>
        public static void Spring(MeshBuilder mb, Vector3 a, Vector3 b, float radius, float wire, int turns)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 1e-5f) return;
            var q = Quaternion.FromToRotation(Vector3.up, d / len);
            var pts = new List<Vector3>();
            int n = turns * 8;
            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n, ang = t * turns * Mathf.PI * 2f;
                pts.Add(a + q * new Vector3(Mathf.Cos(ang) * radius, t * len, Mathf.Sin(ang) * radius));
            }
            mb.Tube(pts, wire, 5, null, true);
        }

        /// <summary>Druckflasche entlang +Y mit Ventil und Spannbändern.</summary>
        public static void Tank(MeshBuilder mb, Vector3 basePos, float r, float h, int slot)
        {
            mb.Push(); mb.Translate(basePos);
            mb.Sub(slot);
            mb.Lathe(new List<Vector2>
            {
                new Vector2(0, 0), new Vector2(r * 0.6f, 0.02f * r), new Vector2(r * 0.93f, r * 0.14f), new Vector2(r, r * 0.4f), new Vector2(r, h - r * 0.55f),
                new Vector2(r * 0.88f, h - r * 0.22f), new Vector2(r * 0.56f, h - r * 0.04f), new Vector2(r * 0.3f, h),
            }, 14);
            mb.Sub(Copper);
            mb.Cylinder(new Vector3(0, h, 0), r * 0.26f, r * 0.2f, r * 0.34f, 8);
            mb.Sub(Metal);
            mb.Cylinder(new Vector3(0, h + r * 0.34f, 0), r * 0.42f, r * 0.42f, r * 0.09f, 8);
            for (int i = 0; i < 2; i++) mb.Cylinder(new Vector3(0, h * (0.26f + i * 0.42f), 0), r * 1.035f, r * 1.035f, r * 0.16f, 14, false, false);
            mb.Pop();
        }

        /// <summary>Faltenbalg entlang +Y (Hals, Gelenkschutz).</summary>
        public static void Bellows(MeshBuilder mb, Vector3 basePos, float r, float h, int folds)
        {
            var prof = new List<Vector2>();
            for (int i = 0; i <= folds * 2; i++)
            {
                float t = (float)i / (folds * 2);
                prof.Add(new Vector2(r * (i % 2 == 0 ? 0.82f : 1.06f), t * h));
            }
            mb.Push(); mb.Translate(basePos);
            mb.Sub(Rubber);
            mb.Lathe(prof, 12, false);
            mb.Pop();
        }

        // ------------------------------------------------------------------ Beine

        /// <summary>Oberschenkel entlang +Z, Gelenkachse Y, +X ist die Knieseite.</summary>
        public static void Thigh(MeshBuilder mb, float len, float w, int slot, int slot2)
        {
            Hub(mb, Vector3.zero, w * 0.62f, w * 1.28f);
            // Wangen und Kernrohr
            mb.Sub(Frame);
            for (int s = -1; s <= 1; s += 2) mb.Box(new Vector3(0, s * w * 0.42f, len * 0.5f), new Vector3(w * 0.64f, w * 0.12f, len), w * 0.03f);
            mb.Sub(Metal);
            mb.Push(); mb.Rotate(90f, 0, 0); mb.Cylinder(new Vector3(0, len * 0.08f, 0), w * 0.2f, w * 0.16f, len * 0.84f, 8); mb.Pop();
            for (int i = 0; i < 3; i++) mb.Box(new Vector3(0, 0, len * (0.3f + i * 0.2f)), new Vector3(w * 0.5f, w * 0.72f, w * 0.06f));
            // Panzerschale vorn: zwei Platten mit Fuge
            mb.Sub(slot);
            mb.Box(new Vector3(w * 0.4f, 0, len * 0.33f), new Vector3(w * 0.32f, w * 1.14f, len * 0.4f), w * 0.08f);
            mb.Box(new Vector3(w * 0.37f, 0, len * 0.68f), new Vector3(w * 0.26f, w * 1.02f, len * 0.24f), w * 0.07f);
            // seitliche Blenden
            mb.Sub(slot2);
            for (int s = -1; s <= 1; s += 2) mb.Box(new Vector3(w * 0.06f, s * w * 0.5f, len * 0.44f), new Vector3(w * 0.5f, w * 0.06f, len * 0.44f), w * 0.02f);
            for (int s = -1; s <= 1; s += 2)
            {
                Bolt(mb, new Vector3(w * 0.06f, s * w * 0.53f, len * 0.27f), Vector3.up * s, w * 0.05f);
                Bolt(mb, new Vector3(w * 0.06f, s * w * 0.53f, len * 0.61f), Vector3.up * s, w * 0.05f);
            }
            // Knieohren
            mb.Sub(Frame);
            mb.Cylinder(new Vector3(0, w * 0.36f, len), w * 0.46f, w * 0.46f, w * 0.14f, 14);
            mb.Cylinder(new Vector3(0, -w * 0.5f, len), w * 0.46f, w * 0.46f, w * 0.14f, 14);
            // Leitung an der Rückseite
            Hose(mb, new Vector3(-w * 0.36f, w * 0.2f, len * 0.1f), new Vector3(-w * 0.34f, w * 0.2f, len * 0.86f), new Vector3(-w * 0.1f, 0, 0), w * 0.055f);
        }

        /// <summary>Unterschenkel entlang +Z: Knienabe, verjüngter Schaft, Schienbeinschale, Kniescheibe, Knöchel.</summary>
        public static void Shin(MeshBuilder mb, float len, float w, int slot, int slot2)
        {
            Hub(mb, Vector3.zero, w * 0.4f, w * 0.7f);
            mb.Sub(Chrome); mb.Cylinder(new Vector3(0, -w * 0.66f, 0), w * 0.11f, w * 0.11f, w * 1.32f, 8);
            mb.Sub(Metal);
            mb.Cylinder(new Vector3(0, w * 0.52f, 0), w * 0.2f, w * 0.2f, w * 0.09f, 6);
            mb.Cylinder(new Vector3(0, -w * 0.61f, 0), w * 0.2f, w * 0.2f, w * 0.09f, 6);
            // Schaft
            mb.Sub(Frame);
            mb.Push(); mb.Rotate(90f, 0, 0);
            mb.Lathe(new List<Vector2> { new Vector2(w * 0.3f, len * 0.04f), new Vector2(w * 0.33f, len * 0.3f), new Vector2(w * 0.2f, len * 0.82f), new Vector2(w * 0.2f, len * 0.97f) }, 8, false);
            mb.Pop();
            // Schienbeinschale
            mb.Sub(slot);
            mb.Box(new Vector3(w * 0.27f, 0, len * 0.37f), new Vector3(w * 0.3f, w * 0.84f, len * 0.46f), w * 0.08f);
            mb.Sub(slot2);
            mb.Box(new Vector3(w * 0.2f, 0, len * 0.72f), new Vector3(w * 0.22f, w * 0.6f, len * 0.18f), w * 0.05f);
            // Kniescheibe
            mb.Push(); mb.Translate(w * 0.5f, 0, -w * 0.02f); mb.Rotate(0, -14f, 0);
            mb.Box(Vector3.zero, new Vector3(w * 0.16f, w * 0.84f, w * 0.92f), w * 0.07f);
            mb.Pop();
            // Kühlrippen an der Wade
            mb.Sub(Metal);
            for (int i = 0; i < 5; i++) mb.Box(new Vector3(-w * 0.3f, 0, len * (0.2f + i * 0.055f)), new Vector3(w * 0.2f, w * 0.56f, len * 0.02f));
            // Knöchel
            Hub(mb, new Vector3(0, 0, len), w * 0.3f, w * 0.72f);
        }

        /// <summary>Zweibeiner-Fuß: Knöchel im Ursprung, Sohle 0,07·k darunter, zwei Zehen, Fersensporn.</summary>
        public static void FootBiped(MeshBuilder mb, float w, float k, int slot, int slot2)
        {
            float h = 0.07f * k;
            Joint(mb, Vector3.zero, w * 0.3f, w * 1.14f);
            mb.Sub(Frame);
            mb.Box(new Vector3(0, -h * 0.42f, 0.0f), new Vector3(w * 0.9f, h * 0.5f, 0.11f * k), 0.012f * k);
            mb.Box(new Vector3(0, -h * 0.7f, 0.02f * k), new Vector3(w * 1.22f, h * 0.3f, 0.19f * k), 0.012f * k);
            for (int s = -1; s <= 1; s += 2)
            {
                mb.Push(); mb.Translate(s * w * 0.36f, -h * 0.64f, 0.105f * k); mb.Rotate(0, s * 11f, 0);
                mb.Sub(slot); mb.Box(new Vector3(0, 0.003f * k, 0.07f * k), new Vector3(w * 0.54f, h * 0.44f, 0.15f * k), 0.013f * k);
                mb.Sub(slot2); mb.Box(new Vector3(0, h * 0.2f, 0.035f * k), new Vector3(w * 0.36f, h * 0.2f, 0.06f * k), 0.006f * k);
                mb.Sub(Rubber); mb.Box(new Vector3(0, -h * 0.27f, 0.07f * k), new Vector3(w * 0.5f, h * 0.16f, 0.142f * k), 0.004f * k);
                mb.Pop();
            }
            // Ferse
            mb.Push(); mb.Translate(0, -h * 0.58f, -0.095f * k); mb.Rotate(-20f, 0, 0);
            mb.Sub(slot2); mb.Box(Vector3.zero, new Vector3(w * 0.62f, h * 0.36f, 0.09f * k), 0.01f * k);
            mb.Pop();
            mb.Sub(Rubber);
            mb.Box(new Vector3(0, -h * 0.92f, -0.02f * k), new Vector3(w * 1.12f, h * 0.16f, 0.17f * k), 0.004f * k);
            // Stoßdämpfer zwischen Sohle und Knöchel
            for (int s = -1; s <= 1; s += 2)
                Piston(mb, new Vector3(s * w * 0.42f, -h * 0.5f, 0.1f * k), new Vector3(s * w * 0.42f, h * 0.18f, 0.012f * k), 0.009f * k, 0.5f);
        }

        /// <summary>Tellerfuß mit Kugelgelenk und drei Krallen (Vierbeiner).</summary>
        public static void FootPad(MeshBuilder mb, float k, int slot)
        {
            float h = 0.07f * k;
            mb.Sub(Metal); mb.Sphere(Vector3.zero, Vector3.one * 0.03f * k, 10, 8);
            mb.Sub(Frame); mb.Cylinder(new Vector3(0, -h * 0.66f, 0), 0.06f * k, 0.034f * k, h * 0.5f, 12);
            mb.Sub(slot); mb.Cylinder(new Vector3(0, -h * 0.82f, 0), 0.076f * k, 0.066f * k, h * 0.18f, 14);
            mb.Sub(Rubber); mb.Cylinder(new Vector3(0, -h, 0), 0.07f * k, 0.076f * k, h * 0.18f, 14);
            for (int i = 0; i < 3; i++)
            {
                mb.Push(); mb.Rotate(0, i * 120f, 0); mb.Translate(0, -h * 0.78f, 0.074f * k); mb.Rotate(14f, 0, 0);
                mb.Sub(Metal); mb.Box(new Vector3(0, 0, 0.012f * k), new Vector3(0.026f * k, h * 0.22f, 0.05f * k), 0.005f * k);
                mb.Pop();
            }
        }

        /// <summary>Spitzer Stelzfuß mit Gummikappe (Sechsbeiner).</summary>
        public static void FootSpike(MeshBuilder mb, float k)
        {
            float h = 0.07f * k;
            mb.Sub(Metal); mb.Sphere(Vector3.zero, Vector3.one * 0.026f * k, 8, 6);
            mb.Sub(Frame); mb.Cylinder(new Vector3(0, -h * 0.92f, 0), 0.011f * k, 0.03f * k, h * 0.9f, 8);
            mb.Sub(Rubber); mb.Sphere(new Vector3(0, -h * 0.9f, 0), new Vector3(0.017f, 0.02f, 0.017f) * k, 8, 6);
        }

        // ------------------------------------------------------------------ Schweben und Ketten

        /// <summary>Mantelring eines Hubtriebwerks um die Y-Achse mit Leitstegen, Nabe und Schutzgitter.</summary>
        public static void Duct(MeshBuilder mb, float r, float h, int slot)
        {
            mb.Sub(slot);
            mb.Lathe(new List<Vector2>
            {
                new Vector2(r * 0.94f, -h * 0.5f), new Vector2(r * 1.08f, -h * 0.34f), new Vector2(r * 1.15f, 0), new Vector2(r * 1.1f, h * 0.36f), new Vector2(r * 1.0f, h * 0.5f),
                new Vector2(r * 0.93f, h * 0.36f), new Vector2(r * 0.9f, 0), new Vector2(r * 0.92f, -h * 0.36f), new Vector2(r * 0.94f, -h * 0.5f),
            }, 18);
            mb.Sub(Hazard);
            mb.Cylinder(new Vector3(0, h * 0.14f, 0), r * 1.142f, r * 1.12f, h * 0.12f, 18, false, false);
            mb.Sub(Frame);
            for (int i = 0; i < 3; i++)
            {
                mb.Push(); mb.Rotate(0, i * 120f + 30f, 0);
                mb.Box(new Vector3(r * 0.5f, -h * 0.26f, 0), new Vector3(r * 0.9f, h * 0.2f, r * 0.05f));
                mb.Pop();
            }
            mb.Sub(Metal);
            mb.Cylinder(new Vector3(0, -h * 0.42f, 0), r * 0.16f, r * 0.2f, h * 0.36f, 10);
            // Schutzgitter oben
            Torus(mb, new Vector3(0, h * 0.5f, 0), Vector3.up, r * 0.62f, r * 0.012f, 14);
            Torus(mb, new Vector3(0, h * 0.5f, 0), Vector3.up, r * 0.32f, r * 0.012f, 10);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + 0.4f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                mb.Tube(new List<Vector3> { d * r * 0.1f + Vector3.up * h * 0.5f, d * r * 0.98f + Vector3.up * h * 0.5f }, r * 0.012f, 5, null, false);
            }
        }

        /// <summary>Luftschraube um die Y-Achse (dreht sich über Spinner).</summary>
        public static void Rotor(MeshBuilder mb, float r, int blades)
        {
            mb.Sub(Metal);
            mb.Cylinder(new Vector3(0, -r * 0.05f, 0), r * 0.17f, r * 0.12f, r * 0.14f, 10);
            mb.Sub(Frame);
            for (int i = 0; i < blades; i++)
            {
                mb.Push(); mb.Rotate(0, i * 360f / blades, 0); mb.Translate(r * 0.52f, 0, 0); mb.Rotate(24f, 0, 0);
                mb.Box(Vector3.zero, new Vector3(r * 0.74f, r * 0.012f, r * 0.2f), r * 0.004f);
                mb.Pop();
            }
        }

        /// <summary>Kettenlaufwerk einer Seite in der YZ-Ebene: Kette aus Gliedern, Seitenschild. Laufrollen kommen einzeln dazu.</summary>
        public static void Track(MeshBuilder mb, float length, float height, float width, float k)
        {
            float r = height * 0.5f;
            float straight = Mathf.Max(length - height, 0.01f);
            float perimeter = straight * 2f + Mathf.PI * 2f * r;
            int links = Mathf.Max(18, Mathf.RoundToInt(perimeter / (0.045f * k)));
            mb.Sub(Rubber);
            for (int i = 0; i < links; i++)
            {
                float d = (float)i / links * perimeter;
                Vector3 p; float ang;
                if (d < straight) { p = new Vector3(0, -r, -straight / 2 + d); ang = 0f; }
                else if (d < straight + Mathf.PI * r) { float a = (d - straight) / r; p = new Vector3(0, -Mathf.Cos(a) * r, straight / 2 + Mathf.Sin(a) * r); ang = -a * Mathf.Rad2Deg; }
                else if (d < straight * 2 + Mathf.PI * r) { p = new Vector3(0, r, straight / 2 - (d - straight - Mathf.PI * r)); ang = 180f; }
                else { float a = (d - straight * 2 - Mathf.PI * r) / r; p = new Vector3(0, Mathf.Cos(a) * r, -straight / 2 - Mathf.Sin(a) * r); ang = 180f - a * Mathf.Rad2Deg; }
                mb.Push(); mb.Translate(p); mb.Rotate(ang, 0, 0);
                mb.Box(Vector3.zero, new Vector3(width, 0.014f * k, perimeter / links * 0.86f), 0.003f * k);
                // Stollen außen
                mb.Box(new Vector3(0, -0.011f * k, 0), new Vector3(width * 0.84f, 0.01f * k, perimeter / links * 0.34f));
                mb.Pop();
            }
            // Führungszähne innen als durchgehender Steg
            mb.Sub(Frame);
            mb.Box(new Vector3(0, 0, 0), new Vector3(width * 0.3f, height * 0.5f, straight), 0.01f * k);
        }

        /// <summary>Laufrolle eines Kettenlaufwerks, Achse X.</summary>
        public static void RoadWheel(MeshBuilder mb, float radius, float width, bool sprocket)
        {
            mb.Push(); mb.Rotate(0, 0, 90f);
            float hw = width / 2f;
            mb.Sub(sprocket ? Metal : Rubber);
            mb.Cylinder(new Vector3(0, -hw, 0), radius, radius, width, 14);
            if (sprocket)
                for (int i = 0; i < 10; i++)
                {
                    mb.Push(); mb.Rotate(0, i * 36f, 0);
                    mb.Box(new Vector3(radius * 1.04f, 0, 0), new Vector3(radius * 0.16f, width * 0.5f, radius * 0.2f), radius * 0.02f);
                    mb.Pop();
                }
            mb.Sub(Metal);
            mb.Cylinder(new Vector3(0, -hw - 0.002f, 0), radius * 0.74f, radius * 0.74f, width + 0.004f, 12);
            mb.Sub(Frame);
            for (int s = -1; s <= 1; s += 2)
            {
                mb.Cylinder(new Vector3(0, s > 0 ? hw + 0.002f : -hw - 0.002f - radius * 0.08f, 0), radius * 0.3f, radius * 0.3f, radius * 0.08f, 8);
                for (int i = 0; i < 5; i++)
                {
                    float a = i * Mathf.PI * 0.4f;
                    mb.Cylinder(new Vector3(Mathf.Cos(a) * radius * 0.52f, s > 0 ? hw + 0.002f : -hw - 0.002f - radius * 0.04f, Mathf.Sin(a) * radius * 0.52f), radius * 0.1f, radius * 0.1f, radius * 0.04f, 6);
                }
            }
            mb.Pop();
        }

        // ------------------------------------------------------------------ Beschriftung

        /// <summary>Schablonenschrift oder Zeichen aus dem Markierungs-Atlas, liegt knapp über der Fläche.</summary>
        public static void Decal(MeshBuilder decals, Vector3 pos, Vector3 normal, Vector3 up, float height, string mark, Color tint)
        {
            if (decals == null) return;
            Vector4 uv = MarkForge.Tile(mark, out float aspect);
            float w = height * aspect;
            // von außen betrachtet läuft die Schrift nach rechts
            Vector3 right = Vector3.Cross(normal, up).normalized;
            Vector3 u = Vector3.Cross(right, normal).normalized;
            Vector3 c = pos + normal * 0.0015f;
            Vector3 a = c - right * w * 0.5f - u * height * 0.5f, b = c - right * w * 0.5f + u * height * 0.5f;
            Vector3 cc = c + right * w * 0.5f + u * height * 0.5f, d = c + right * w * 0.5f - u * height * 0.5f;
            var saved = decals.color;
            decals.color = tint;
            decals.Quad(a, b, cc, d, normal, new Vector2(uv.x, uv.y), new Vector2(uv.x, uv.y + uv.w), new Vector2(uv.x + uv.z, uv.y + uv.w), new Vector2(uv.x + uv.z, uv.y));
            decals.color = saved;
        }
    }
}
