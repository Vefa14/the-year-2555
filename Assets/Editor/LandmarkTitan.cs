using System.Collections.Generic;
using UnityEngine;
using Y2555.Core;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Der Körper des Titanen: tragendes Gerippe, darüber einzelne Panzerplatten mit Fugen und Lücken,
    /// Gelenke mit Zahnkränzen und Hydraulik, Kopf, Hände, Füße, herabhängende Kabel und Ranken.
    /// Maße in Metern; der Koloss liegt auf dem Rücken, Kopf Richtung +Z.
    /// </summary>
    public static partial class LandmarkForge
    {
        struct TFrame { public Vector3 p, n, b; public float r; }

        class TitanParts
        {
            public MeshBuilder armor = new MeshBuilder(), band = new MeshBuilder(), inner = new MeshBuilder(), mech = new MeshBuilder(), vines = new MeshBuilder(), marks = new MeshBuilder();
            public TitanParts()
            {
                armor.color = new Color(0.22f, 1f, 0.45f, 0.1f);
                band.color = new Color(0.22f, 1f, 0.45f, 0.08f);
                inner.color = new Color(0.4f, 0.75f, 0.75f, 0.2f);
                mech.color = new Color(0.3f, 1f, 0.35f, 0f);
            }
        }

        /// <summary>Glättet einen Pfad und legt an jedem Punkt ein Querschnittskreuz an; n zeigt möglichst nach oben.</summary>
        static List<TFrame> TitanFrames(IList<Vector3> path, float r0, float r1, float step)
        {
            var pts = new List<Vector3>();
            for (int i = 0; i < path.Count - 1; i++)
            {
                Vector3 p0 = path[Mathf.Max(i - 1, 0)], p1 = path[i], p2 = path[i + 1], p3 = path[Mathf.Min(i + 2, path.Count - 1)];
                int n = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(p1, p2) / step));
                for (int k = 0; k < n; k++)
                {
                    float t = (float)k / n, t2 = t * t, t3 = t2 * t;
                    pts.Add(0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            }
            pts.Add(path[path.Count - 1]);
            var frames = new List<TFrame>();
            Vector3 prevN = Vector3.up;
            for (int i = 0; i < pts.Count; i++)
            {
                Vector3 tan = (pts[Mathf.Min(i + 1, pts.Count - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 n = Vector3.ProjectOnPlane(i == 0 ? Vector3.up : prevN, tan);
                if (n.sqrMagnitude < 1e-4f) n = Vector3.ProjectOnPlane(Vector3.forward, tan);
                n.Normalize();
                prevN = n;
                frames.Add(new TFrame { p = pts[i], n = n, b = Vector3.Cross(tan, n).normalized, r = Mathf.Lerp(r0, r1, (float)i / (pts.Count - 1)) });
            }
            return frames;
        }

        static void QuadFacing(MeshBuilder mb, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, d - a), n) < 0f) mb.Quad(a, d, c, b, n, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
            else mb.Quad(a, b, c, d, n, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
        }

        /// <summary>Gebogene Panzerplatte auf einem Glied: Außenfläche, vier Stirnflächen (blank gescheuert), Innenfläche.</summary>
        static void CurvedPlate(MeshBuilder mb, List<TFrame> f, int i0, int i1, float a0, float a1, float lift, float thick)
        {
            int cols = Mathf.Max(2, Mathf.CeilToInt((a1 - a0) / 0.22f));
            Vector3 P(int i, float a, float extra) => f[i].p + (f[i].n * Mathf.Cos(a) + f[i].b * Mathf.Sin(a)) * (f[i].r + lift + extra);
            Vector3 N(int i, float a) => (f[i].n * Mathf.Cos(a) + f[i].b * Mathf.Sin(a)).normalized;
            float savedWear = mb.color.r;
            for (int i = i0; i < i1; i++)
                for (int c = 0; c < cols; c++)
                {
                    float u0 = Mathf.Lerp(a0, a1, (float)c / cols), u1 = Mathf.Lerp(a0, a1, (float)(c + 1) / cols);
                    Vector3 n = (N(i, u0) + N(i + 1, u1)).normalized;
                    // Ränder der Platte stärker abgewetzt
                    bool edge = i == i0 || i == i1 - 1 || c == 0 || c == cols - 1;
                    mb.color.r = edge ? Mathf.Max(savedWear, 0.5f) : savedWear;
                    QuadFacing(mb, P(i, u0, 0), P(i + 1, u0, 0), P(i + 1, u1, 0), P(i, u1, 0), n);
                    QuadFacing(mb, P(i, u0, -thick), P(i, u1, -thick), P(i + 1, u1, -thick), P(i + 1, u0, -thick), -n);
                }
            mb.color.r = 1f;
            for (int i = i0; i < i1; i++)
            {
                Vector3 s0 = Vector3.Cross(N(i, a0), f[i + 1].p - f[i].p).normalized, s1 = -Vector3.Cross(N(i, a1), f[i + 1].p - f[i].p).normalized;
                QuadFacing(mb, P(i, a0, 0), P(i + 1, a0, 0), P(i + 1, a0, -thick), P(i, a0, -thick), Vector3.Dot(s0, N(i, a0 - 0.5f)) > 0 ? s0 : -s0);
                QuadFacing(mb, P(i, a1, 0), P(i + 1, a1, 0), P(i + 1, a1, -thick), P(i, a1, -thick), Vector3.Dot(s1, N(i, a1 + 0.5f)) > 0 ? s1 : -s1);
            }
            Vector3 back = (f[i0].p - f[Mathf.Min(i0 + 1, f.Count - 1)].p).normalized, front = (f[i1].p - f[Mathf.Max(i1 - 1, 0)].p).normalized;
            for (int c = 0; c < cols; c++)
            {
                float u0 = Mathf.Lerp(a0, a1, (float)c / cols), u1 = Mathf.Lerp(a0, a1, (float)(c + 1) / cols);
                QuadFacing(mb, P(i0, u0, 0), P(i0, u1, 0), P(i0, u1, -thick), P(i0, u0, -thick), back);
                QuadFacing(mb, P(i1, u0, 0), P(i1, u1, 0), P(i1, u1, -thick), P(i1, u0, -thick), front);
            }
            mb.color.r = savedWear;
        }

        /// <summary>Gepanzertes Glied entlang eines Pfades: Kernrohr mit Ringspanten, Platten in Ringen, Leitungen, Lücken mit Kabeln.</summary>
        static List<TFrame> TitanLimb(TitanParts tp, IList<Vector3> path, float r0, float r1, ref Rng rng, float missing, int around, float plateLen, bool bands)
        {
            var f = TitanFrames(path, r0, r1, 2.2f);
            // Kern
            var core = new List<Vector3>();
            foreach (var fr in f) core.Add(fr.p);
            float rr0 = r0, rr1 = r1;
            tp.inner.Tube(core, 1f, 14, t => Mathf.Lerp(rr0, rr1, t) * 0.8f, true);
            int per = Mathf.Max(2, Mathf.RoundToInt(plateLen / 2.2f));
            int ringIndex = 0;
            for (int i = 0; i + 1 < f.Count; i += per, ringIndex++)
            {
                int i1 = Mathf.Min(i + per, f.Count - 1);
                if (i1 - i < 2) break;
                // Ringspant an der Plattenfuge
                var ring = new List<Vector3>();
                for (int k = 0; k <= 16; k++)
                {
                    float a = k * Mathf.PI / 8f;
                    ring.Add(f[i].p + (f[i].n * Mathf.Cos(a) + f[i].b * Mathf.Sin(a)) * f[i].r * 0.9f);
                }
                tp.inner.Tube(ring, f[i].r * 0.07f, 6, null, false);
                bool colored = bands && ringIndex % 3 == 1;
                float offset = rng.Range(0f, 0.5f);
                for (int j = 0; j < around; j++)
                {
                    float a0 = (j + offset) * Mathf.PI * 2f / around, a1 = a0 + Mathf.PI * 2f / around;
                    float gap = 0.35f / Mathf.Max(f[i].r, 1f);
                    if (rng.Chance(missing))
                    {
                        // fehlende Platte: Kabel hängen aus der Öffnung
                        if (rng.Chance(0.5f))
                        {
                            float am = (a0 + a1) * 0.5f;
                            Vector3 dir = f[i].n * Mathf.Cos(am) + f[i].b * Mathf.Sin(am);
                            if (dir.y > -0.2f) continue;
                            Vector3 start = Vector3.Lerp(f[i].p, f[i1].p, rng.Range(0.2f, 0.8f)) + dir * f[i].r * 0.8f;
                            float len = rng.Range(3f, 9f);
                            tp.inner.Tube(new List<Vector3> { start, start + dir * 1.2f + Vector3.down * len * 0.4f, start + dir * 0.6f + Vector3.down * len }, rng.Range(0.12f, 0.28f), 5, null, true);
                        }
                        continue;
                    }
                    float lift = rng.Range(0f, 0.35f);
                    int trim = rng.Chance(0.25f) ? 1 : 0;
                    CurvedPlate(colored ? tp.band : tp.armor, f, i, i1 - trim, a0 + gap, a1 - gap, lift, f[i].r * 0.11f);
                }
            }
            // Leitungen längs: zwei Rohre knapp über dem Kern
            for (int s = 0; s < 2; s++)
            {
                float a = 1.9f + s * 2.6f;
                var pipe = new List<Vector3>();
                for (int i = 0; i < f.Count; i += 2) pipe.Add(f[i].p + (f[i].n * Mathf.Cos(a) + f[i].b * Mathf.Sin(a)) * f[i].r * 0.86f);
                tp.mech.Tube(pipe, Mathf.Max(0.35f, r0 * 0.035f), 6, null, true);
            }
            return f;
        }

        /// <summary>Gelenk: Kugel im Gerippe, zwei Gelenkscheiben mit Schraubenkranz quer zur Achse, Zahnkranz.</summary>
        static void TitanJoint(TitanParts tp, Vector3 center, Vector3 axis, float radius)
        {
            axis.Normalize();
            tp.inner.Sphere(center, Vector3.one * radius * 0.92f, 18, 12);
            var q = Quaternion.FromToRotation(Vector3.up, axis);
            for (int s = -1; s <= 1; s += 2)
            {
                tp.armor.Push(); tp.armor.Translate(center + axis * s * radius * 0.74f); tp.armor.Rotate(q);
                tp.armor.Cylinder(new Vector3(0, -radius * 0.14f, 0), radius * 0.82f, radius * 0.82f, radius * 0.28f, 22);
                tp.armor.Pop();
                tp.mech.Push(); tp.mech.Translate(center + axis * s * radius * 0.9f); tp.mech.Rotate(q);
                tp.mech.Cylinder(new Vector3(0, -radius * 0.05f, 0), radius * 0.36f, radius * 0.36f, radius * 0.1f, 14);
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.PI / 6f;
                    tp.mech.Cylinder(new Vector3(Mathf.Cos(a) * radius * 0.66f, s > 0 ? 0f : -radius * 0.06f, Mathf.Sin(a) * radius * 0.66f), radius * 0.05f, radius * 0.05f, radius * 0.06f, 6);
                }
                tp.mech.Pop();
            }
            // Zahnkranz um die Gelenkmitte
            tp.mech.Push(); tp.mech.Translate(center); tp.mech.Rotate(q);
            tp.mech.Cylinder(new Vector3(0, -radius * 0.1f, 0), radius * 0.99f, radius * 0.99f, radius * 0.2f, 28, false, false);
            for (int i = 0; i < 28; i++)
            {
                tp.mech.Push(); tp.mech.Rotate(0, i * 360f / 28f, 0);
                tp.mech.Box(new Vector3(radius * 1.03f, 0, 0), new Vector3(radius * 0.09f, radius * 0.2f, radius * 0.11f));
                tp.mech.Pop();
            }
            tp.mech.Pop();
        }

        /// <summary>Hydraulikzylinder zwischen zwei Punkten: Rohr, Flansche, blanke Stange.</summary>
        static void TitanRam(TitanParts tp, Vector3 a, Vector3 b, float r)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            var q = Quaternion.FromToRotation(Vector3.up, d / len);
            tp.inner.Push(); tp.inner.Translate(a); tp.inner.Rotate(q);
            tp.inner.Cylinder(Vector3.zero, r, r, len * 0.58f, 12);
            tp.inner.Pop();
            tp.mech.Push(); tp.mech.Translate(a); tp.mech.Rotate(q);
            tp.mech.Cylinder(new Vector3(0, len * 0.58f, 0), r * 0.55f, r * 0.55f, len * 0.42f, 10);
            tp.mech.Cylinder(new Vector3(0, len * 0.54f, 0), r * 1.2f, r * 1.2f, r * 0.7f, 12);
            tp.mech.Cylinder(new Vector3(0, -r * 0.2f, 0), r * 1.2f, r * 1.2f, r * 0.6f, 12);
            tp.mech.Sphere(Vector3.zero, Vector3.one * r * 1.1f, 10, 8);
            tp.mech.Sphere(new Vector3(0, len, 0), Vector3.one * r * 0.9f, 10, 8);
            tp.mech.Pop();
        }

        /// <summary>Kugelschalen-Panzer (Schulter, Schädel): Felder nach Länge und Breite, mit Fugen und Lücken.</summary>
        static void TitanShell(MeshBuilder mb, Vector3 center, Quaternion rot, Vector3 radii, float pitch0, float pitch1, int rows, int cols, float thick, float missing, ref Rng rng)
        {
            Vector3 P(float yaw, float pitch, float extra)
            {
                float y = yaw * Mathf.Deg2Rad, p = pitch * Mathf.Deg2Rad;
                Vector3 d = new Vector3(Mathf.Sin(y) * Mathf.Cos(p), Mathf.Sin(p), Mathf.Cos(y) * Mathf.Cos(p));
                return center + rot * Vector3.Scale(d, radii + Vector3.one * extra);
            }
            float savedWear = mb.color.r;
            for (int r = 0; r < rows; r++)
            {
                float p0 = Mathf.Lerp(pitch0, pitch1, (float)r / rows) + 1.2f, p1 = Mathf.Lerp(pitch0, pitch1, (float)(r + 1) / rows) - 1.2f;
                float off = rng.Range(0f, 360f / cols);
                for (int c = 0; c < cols; c++)
                {
                    if (rng.Chance(missing)) continue;
                    float y0 = off + c * 360f / cols + 1.5f, y1 = off + (c + 1) * 360f / cols - 1.5f;
                    float lift = rng.Range(0f, 0.4f);
                    const int sub = 4;
                    for (int a = 0; a < sub; a++)
                    for (int b = 0; b < sub; b++)
                    {
                        float ya = Mathf.Lerp(y0, y1, (float)a / sub), yb = Mathf.Lerp(y0, y1, (float)(a + 1) / sub);
                        float pa = Mathf.Lerp(p0, p1, (float)b / sub), pb = Mathf.Lerp(p0, p1, (float)(b + 1) / sub);
                        Vector3 n = (P((ya + yb) * 0.5f, (pa + pb) * 0.5f, 1f) - P((ya + yb) * 0.5f, (pa + pb) * 0.5f, 0f)).normalized;
                        bool edge = a == 0 || b == 0 || a == sub - 1 || b == sub - 1;
                        mb.color.r = edge ? Mathf.Max(savedWear, 0.5f) : savedWear;
                        QuadFacing(mb, P(ya, pa, lift), P(ya, pb, lift), P(yb, pb, lift), P(yb, pa, lift), n);
                    }
                    // Stirnflächen
                    mb.color.r = 1f;
                    for (int a = 0; a < sub; a++)
                    {
                        float ya = Mathf.Lerp(y0, y1, (float)a / sub), yb = Mathf.Lerp(y0, y1, (float)(a + 1) / sub);
                        QuadFacing(mb, P(ya, p0, lift), P(yb, p0, lift), P(yb, p0, lift - thick), P(ya, p0, lift - thick), P(ya, p0 - 20f, 0) - P(ya, p0, 0));
                        QuadFacing(mb, P(ya, p1, lift), P(yb, p1, lift), P(yb, p1, lift - thick), P(ya, p1, lift - thick), P(ya, p1 + 20f, 0) - P(ya, p1, 0));
                        float pa = Mathf.Lerp(p0, p1, (float)a / sub), pb = Mathf.Lerp(p0, p1, (float)(a + 1) / sub);
                        QuadFacing(mb, P(y0, pa, lift), P(y0, pb, lift), P(y0, pb, lift - thick), P(y0, pa, lift - thick), P(y0 - 20f, pa, 0) - P(y0, pa, 0));
                        QuadFacing(mb, P(y1, pa, lift), P(y1, pb, lift), P(y1, pb, lift - thick), P(y1, pa, lift - thick), P(y1 + 20f, pa, 0) - P(y1, pa, 0));
                    }
                }
            }
            mb.color.r = savedWear;
        }

        /// <summary>Fingerglied oder Zehe: Kasten entlang einer Richtung mit Gelenktrommel am Ansatz.</summary>
        static Vector3 TitanDigit(TitanParts tp, Vector3 from, Vector3 dir, Vector3 hinge, float len, float w, float h, bool colored)
        {
            dir.Normalize();
            var q = Quaternion.LookRotation(dir, Vector3.Cross(dir, hinge).normalized);
            var mb = colored ? tp.band : tp.armor;
            mb.Push(); mb.Translate(from); mb.Rotate(q);
            mb.Box(new Vector3(0, 0, len * 0.52f), new Vector3(w, h, len * 0.86f), Mathf.Min(w, h) * 0.16f);
            mb.Pop();
            tp.inner.Push(); tp.inner.Translate(from); tp.inner.Rotate(q);
            tp.inner.Box(new Vector3(0, 0, len * 0.5f), new Vector3(w * 0.7f, h * 0.7f, len), 0.2f);
            tp.inner.Pop();
            // Gelenktrommel mit Deckeln und Schraubenkranz, Sehnenkabel an der Unterseite
            tp.inner.Push(); tp.inner.Translate(from); tp.inner.Rotate(Quaternion.FromToRotation(Vector3.up, hinge.normalized));
            tp.inner.Cylinder(new Vector3(0, -w * 0.5f, 0), h * 0.56f, h * 0.56f, w, 16);
            tp.inner.Pop();
            tp.mech.Push(); tp.mech.Translate(from); tp.mech.Rotate(Quaternion.FromToRotation(Vector3.up, hinge.normalized));
            for (int s = -1; s <= 1; s += 2)
            {
                tp.mech.Cylinder(new Vector3(0, s > 0 ? w * 0.5f : -w * 0.5f - w * 0.07f, 0), h * 0.46f, h * 0.46f, w * 0.07f, 14);
                tp.mech.Cylinder(new Vector3(0, s > 0 ? w * 0.57f : -w * 0.5f - w * 0.14f, 0), h * 0.16f, h * 0.16f, w * 0.07f, 8);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI * 0.25f;
                    tp.mech.Cylinder(new Vector3(Mathf.Cos(a) * h * 0.34f, s > 0 ? w * 0.57f : -w * 0.5f - w * 0.11f, Mathf.Sin(a) * h * 0.34f), h * 0.04f, h * 0.04f, w * 0.04f, 6);
                }
            }
            tp.mech.Pop();
            Vector3 under = -Vector3.Cross(dir, hinge).normalized;
            if (under.y > 0f) under = -under;
            for (int s = -1; s <= 1; s += 2)
                tp.inner.Tube(new List<Vector3> { from + under * h * 0.5f + hinge.normalized * s * w * 0.22f, from + dir * len * 0.5f + under * h * 0.62f + hinge.normalized * s * w * 0.22f, from + dir * len + under * h * 0.5f + hinge.normalized * s * w * 0.22f }, h * 0.07f, 6, null, false);
            return from + dir * len;
        }

        static void TitanBody(Transform root, MeshBuilder core, ref Rng rng)
        {
            const float chestL = 110f, chestW = 38f, ribH = 46f;
            var tp = new TitanParts();

            // ---------------- Rückenwanne und Rückgrat: darauf steht die Siedlung
            tp.inner.Box(new Vector3(0, 2.5f, 0), new Vector3(chestW * 1.7f, 7f, chestL), 2.5f);
            tp.inner.Box(new Vector3(0, 8f, 0), new Vector3(16f, 6f, chestL * 1.06f), 2f);
            for (int i = 0; i < 12; i++)
            {
                // Wirbel entlang des Rückgrats
                float z = Mathf.Lerp(-chestL * 0.5f, chestL * 0.5f, (i + 0.5f) / 12f);
                tp.mech.Box(new Vector3(0, 11.06f, z), new Vector3(13f, 0.3f, 5.4f), 0.1f);
                for (int s = -1; s <= 1; s += 2) tp.mech.Cylinder(new Vector3(s * 5.6f, 11.1f, z), 0.5f, 0.5f, 0.35f, 8);
            }

            // ---------------- Rippen als Kastenträger; Flanken zwischen den unteren Rippenbögen gepanzert
            int ribCount = 9;
            var ribArc = new System.Func<int, int, float, Vector3>((i, s, t) =>
            {
                float z = Mathf.Lerp(-chestL * 0.46f, chestL * 0.46f, (float)i / (ribCount - 1));
                float scale = 1f - Mathf.Abs((float)i / (ribCount - 1) - 0.5f) * 0.5f;
                float a = t * Mathf.PI * 0.5f;
                return new Vector3(s * chestW * scale * Mathf.Cos(a) * 1.02f, 4f + ribH * scale * Mathf.Sin(a), z + Mathf.Sin(t * 3f) * 1.5f);
            });
            var reach = new float[ribCount, 2];
            for (int i = 0; i < ribCount; i++)
                for (int si = 0; si < 2; si++)
                {
                    int s = si == 0 ? -1 : 1;
                    bool broken = rng.Chance(0.3f);
                    reach[i, si] = broken ? rng.Range(0.45f, 0.75f) : 1f;
                    const int n = 12;
                    for (int j = 0; j < n; j++)
                    {
                        float t0 = (float)j / n * reach[i, si], t1 = (float)(j + 1) / n * reach[i, si];
                        Vector3 a = ribArc(i, s, t0), b = ribArc(i, s, t1);
                        Vector3 dir = (b - a).normalized;
                        Vector3 outward = Vector3.Cross(dir, Vector3.forward).normalized * -s;
                        float taper = 1f - t0 * 0.42f;
                        var q = Quaternion.LookRotation(dir, outward);
                        float len = Vector3.Distance(a, b) * 1.03f;
                        // Steg, zwei Gurte, Schott an jedem Stoß
                        tp.inner.Push(); tp.inner.Translate((a + b) * 0.5f); tp.inner.Rotate(q);
                        tp.inner.Box(Vector3.zero, new Vector3(1.5f * taper, 5.6f * taper, len));
                        tp.inner.Box(new Vector3(0, 0, -len * 0.5f), new Vector3(5.2f * taper, 5.8f * taper, 0.5f));
                        tp.inner.Pop();
                        tp.armor.Push(); tp.armor.Translate((a + b) * 0.5f); tp.armor.Rotate(q);
                        tp.armor.Box(new Vector3(0, 3.1f * taper, 0), new Vector3(6f * taper, 0.9f, len), 0.3f);
                        tp.armor.Pop();
                        tp.mech.Push(); tp.mech.Translate((a + b) * 0.5f); tp.mech.Rotate(q);
                        tp.mech.Box(new Vector3(0, -3.0f * taper, 0), new Vector3(4.6f * taper, 0.7f, len), 0.2f);
                        tp.mech.Pop();
                    }
                    if (broken)
                    {
                        // abgerissenes Ende: Kabel und Bewehrung hängen heraus
                        Vector3 tip = ribArc(i, s, reach[i, si]);
                        for (int c = 0; c < 4; c++)
                        {
                            Vector3 o = new Vector3(rng.Range(-1.5f, 1.5f), rng.Range(-1f, 1f), rng.Range(-1.5f, 1.5f));
                            float len = rng.Range(5f, 16f);
                            tp.inner.Tube(new List<Vector3> { tip + o, tip + o + new Vector3(-s * 2f, -len * 0.4f, rng.Range(-2f, 2f)), tip + o + new Vector3(-s * rng.Range(1f, 4f), -len, rng.Range(-3f, 3f)) }, rng.Range(0.15f, 0.35f), 5, null, true);
                        }
                        tp.vines.Sub(0);
                        BuildingForge.VineStrip(tp.vines, tip + Vector3.up * 1.5f, Vector3.forward, new Vector3(-s, 0, 0), 5f, rng.Range(9f, 18f), ref rng, 0);
                    }
                }
            // Flankenpanzer: gebogene Felder außen vor den Rippen
            for (int i = 0; i < ribCount - 1; i++)
                for (int si = 0; si < 2; si++)
                {
                    int s = si == 0 ? -1 : 1;
                    if (rng.Chance(0.22f)) continue;
                    float tTop = rng.Range(0.3f, 0.46f) * Mathf.Min(1f, Mathf.Min(reach[i, si], reach[i + 1, si]) + 0.3f);
                    const int rows = 6, cols = 4;
                    var mb = i % 3 == 1 ? tp.band : tp.armor;
                    float savedWear = mb.color.r;
                    Vector3 Pt(int r, int c, float extra)
                    {
                        float t = Mathf.Lerp(0.03f, tTop, (float)r / rows), u = Mathf.Lerp(0.06f, 0.94f, (float)c / cols);
                        Vector3 a = ribArc(i, s, t), b = ribArc(i + 1, s, t);
                        Vector3 p = Vector3.Lerp(a, b, u);
                        float ang = t * Mathf.PI * 0.5f;
                        Vector3 outw = new Vector3(s * Mathf.Cos(ang), Mathf.Sin(ang), 0);
                        return p + outw * (3.4f + extra);
                    }
                    for (int r = 0; r < rows; r++)
                        for (int c = 0; c < cols; c++)
                        {
                            Vector3 n = (Pt(r, c, 1f) - Pt(r, c, 0f)).normalized;
                            mb.color.r = r == 0 || c == 0 || r == rows - 1 || c == cols - 1 ? 0.5f : savedWear;
                            QuadFacing(mb, Pt(r, c, 0), Pt(r + 1, c, 0), Pt(r + 1, c + 1, 0), Pt(r, c + 1, 0), n);
                            QuadFacing(mb, Pt(r, c, -1.1f), Pt(r, c + 1, -1.1f), Pt(r + 1, c + 1, -1.1f), Pt(r + 1, c, -1.1f), -n);
                        }
                    mb.color.r = 1f;
                    for (int c = 0; c < cols; c++) QuadFacing(mb, Pt(rows, c, 0), Pt(rows, c + 1, 0), Pt(rows, c + 1, -1.1f), Pt(rows, c, -1.1f), Vector3.up);
                    for (int r = 0; r < rows; r++)
                    {
                        QuadFacing(mb, Pt(r, 0, 0), Pt(r + 1, 0, 0), Pt(r + 1, 0, -1.1f), Pt(r, 0, -1.1f), Vector3.back);
                        QuadFacing(mb, Pt(r, cols, 0), Pt(r + 1, cols, 0), Pt(r + 1, cols, -1.1f), Pt(r, cols, -1.1f), Vector3.forward);
                    }
                    mb.color.r = savedWear;
                    if (rng.Chance(0.5f))
                    {
                        tp.vines.Sub(0);
                        Vector3 top = Pt(rows, cols / 2, 0.3f);
                        BuildingForge.VineStrip(tp.vines, top, Vector3.forward, new Vector3(s, 0, 0), rng.Range(5f, 9f), rng.Range(8f, 16f), ref rng, 0);
                    }
                }

            // ---------------- Brustplatten: teils aufliegend, teils verrutscht; die Mitte ist offen
            for (int i = 0; i < 5; i++)
            {
                float z = Mathf.Lerp(-chestL * 0.38f, chestL * 0.38f, i / 4f);
                if (i == 2) continue;
                var mb = i == 1 ? tp.band : tp.armor;
                mb.Push();
                mb.Translate(rng.Range(-6f, 6f), ribH * 0.94f + rng.Range(-3f, 2f), z);
                mb.Rotate(rng.Range(-9f, 9f), rng.Range(-6f, 6f), rng.Range(-12f, 12f));
                mb.Box(Vector3.zero, new Vector3(chestW * 1.3f, 3.2f, 19f), 1.1f);
                // aufgesetzte Felder und Lüftungsschlitze
                for (int sx = -1; sx <= 1; sx += 2) mb.Box(new Vector3(sx * chestW * 0.36f, 1.8f, 0), new Vector3(chestW * 0.44f, 0.6f, 14f), 0.25f);
                mb.Pop();
            }

            // ---------------- Schultern: Gelenkkugel im Gerippe, darüber Panzerschalen
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 sc = new Vector3(s * 48f, 22f, chestL * 0.5f - 6f);
                TitanJoint(tp, sc, new Vector3(0.2f * s, 0.3f, 1f), 19f);
                TitanShell(s < 0 ? tp.band : tp.armor, sc, Quaternion.Euler(0, 0, s * -28f), new Vector3(25f, 23f, 25f), 12f, 86f, 3, 6, 1.6f, 0.14f, ref rng);
                tp.vines.Sub(0);
                BuildingForge.VineStrip(tp.vines, sc + new Vector3(s * 14f, 16f, 6f), Vector3.forward, new Vector3(s, 0, 0), 8f, 20f, ref rng, 0);
            }

            // ---------------- Hals und Kopf
            {
                Vector3 neck0 = new Vector3(0, 15f, chestL * 0.5f - 2f), neck1 = new Vector3(0, 15f, chestL * 0.5f + 22f);
                TitanLimb(tp, new List<Vector3> { neck0, (neck0 + neck1) * 0.5f, neck1 }, 12.5f, 11f, ref rng, 0.3f, 7, 7f, false);
                for (int i = 0; i < 4; i++)
                {
                    float a = (i + 0.5f) * Mathf.PI * 0.5f;
                    Vector3 o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 13.5f;
                    TitanRam(tp, neck0 + o * 1.05f + Vector3.back * 3f, neck1 + o * 0.9f + Vector3.forward * 5f, 1.3f);
                }
                Vector3 hc = new Vector3(0, 16f, chestL * 0.5f + 44f);
                var hq = Quaternion.Euler(-18f, 12f, 8f);
                // Schädelkern, darüber Helmschalen; Hinterkopf liegt im Sand
                tp.inner.Push(); tp.inner.Translate(hc); tp.inner.Rotate(hq);
                tp.inner.Sphere(Vector3.zero, new Vector3(24f, 28f, 30f), 20, 12);
                tp.inner.Pop();
                TitanShell(tp.armor, hc, hq, new Vector3(26f, 30f, 32f), -30f, 52f, 4, 7, 1.8f, 0.16f, ref rng);
                // Gesichtsplatte blickt nach oben: Augenhöhlen, Nasenschild, Kiefergitter
                tp.armor.Push(); tp.armor.Translate(hc); tp.armor.Rotate(hq);
                tp.armor.Box(new Vector3(0, 27f, 4f), new Vector3(34f, 5f, 38f), 2f);
                tp.armor.Box(new Vector3(0, 30.5f, 16f), new Vector3(9f, 3f, 14f), 1f);
                tp.armor.Pop();
                tp.band.Push(); tp.band.Translate(hc); tp.band.Rotate(hq);
                tp.band.Box(new Vector3(0, 29.5f, -8f), new Vector3(8f, 6f, 46f), 1.6f);                    // Scheitelkamm
                tp.band.Box(new Vector3(0, -12f, 6f) + new Vector3(9f, -3f, 18f), new Vector3(40f, 12f, 30f), 3f);   // Kiefer, ausgerenkt
                tp.band.Pop();
                tp.inner.Push(); tp.inner.Translate(hc); tp.inner.Rotate(hq);
                for (int e = -1; e <= 1; e += 2)
                {
                    tp.inner.Cylinder(new Vector3(e * 9.5f, 27.5f, 12f), 6.4f, 6.4f, 2.8f, 18);
                    tp.inner.Cylinder(new Vector3(e * 9.5f, 29.6f, 12f), 7.2f, 6.6f, 1f, 18, false, false);
                }
                for (int i = 0; i < 7; i++) tp.inner.Box(new Vector3(0, 28.6f, -3f - i * 2.1f), new Vector3(20f, 2.6f, 0.8f));      // Mundgitter
                tp.inner.Pop();
                tp.mech.Push(); tp.mech.Translate(hc); tp.mech.Rotate(hq);
                for (int e = -1; e <= 1; e += 2)
                {
                    tp.mech.Cylinder(new Vector3(e * 9.5f, 30.1f, 12f), 7.6f, 7.6f, 0.6f, 18, false, false);
                    // Antennenhorn an der Schläfe
                    tp.mech.Tube(new List<Vector3> { new Vector3(e * 24f, 10f, 0f), new Vector3(e * 33f, 22f, -6f), new Vector3(e * 36f, 40f, -16f) }, 1.3f, 8, t => 1f - t * 0.6f, true);
                }
                tp.mech.Pop();
                // letzte Glut in einer Augenhöhle
                Vector3 eye = hc + hq * new Vector3(-9.5f, 29.4f, 12f);
                core.Sphere(eye, new Vector3(5.2f, 1.6f, 5.2f), 14, 8);
                tp.vines.Sub(0);
                BuildingForge.VineStrip(tp.vines, hc + hq * new Vector3(20f, 22f, 8f), hq * Vector3.forward, hq * Vector3.right, 9f, 18f, ref rng, 0);
                BuildingForge.VineStrip(tp.vines, hc + hq * new Vector3(-22f, 20f, -10f), hq * Vector3.forward, hq * Vector3.left, 7f, 15f, ref rng, 0);
            }

            // ---------------- Arme
            {
                // links: ausgestreckt, die Hand offen
                Vector3 sh = new Vector3(-52f, 20f, chestL * 0.5f - 8f), el = new Vector3(-96f, 10f, 30f), wr = new Vector3(-150f, 8f, 2f);
                TitanLimb(tp, new List<Vector3> { sh + (el - sh).normalized * 16f, Vector3.Lerp(sh, el, 0.6f) + Vector3.up * 1f, el - (el - sh).normalized * 13f }, 13f, 12f, ref rng, 0.16f, 8, 11f, true);
                TitanJoint(tp, el, Vector3.up + Vector3.forward * 0.2f, 14.5f);
                TitanLimb(tp, new List<Vector3> { el + (wr - el).normalized * 13f, Vector3.Lerp(el, wr, 0.5f), wr - (wr - el).normalized * 8f }, 12f, 9.5f, ref rng, 0.2f, 8, 10f, false);
                TitanRam(tp, Vector3.Lerp(sh, el, 0.45f) + Vector3.up * 14f, el + (wr - el).normalized * 20f + Vector3.up * 12.5f, 1.5f);
                TitanJoint(tp, wr, Vector3.up, 9.5f);
                Vector3 hand = wr + (wr - el).normalized * 19f + Vector3.down * 1f;
                Vector3 fwd = (wr - el).normalized, side = Vector3.Cross(Vector3.up, fwd).normalized;
                tp.inner.Push(); tp.inner.Translate(hand); tp.inner.Rotate(Quaternion.LookRotation(fwd, Vector3.up));
                tp.inner.Box(Vector3.zero, new Vector3(22f, 7f, 24f), 2f);
                tp.inner.Pop();
                tp.armor.Push(); tp.armor.Translate(hand); tp.armor.Rotate(Quaternion.LookRotation(fwd, Vector3.up));
                tp.armor.Box(new Vector3(0, 4.2f, -2f), new Vector3(23f, 2.2f, 19f), 0.8f);
                for (int k = 0; k < 4; k++) tp.armor.Box(new Vector3(-9f + k * 6f, 4.6f, 9.5f), new Vector3(5f, 2.6f, 4.4f), 0.8f);
                tp.armor.Pop();
                for (int fi = 0; fi < 4; fi++)
                {
                    Vector3 p = hand + fwd * 12f + side * (-9f + fi * 6f) + Vector3.up * 1f;
                    float curl = 0.25f + fi * 0.09f;
                    Vector3 d0 = (fwd + Vector3.up * curl).normalized;
                    p = TitanDigit(tp, p, d0, side, 9.5f, 4.6f, 4.2f, false);
                    Vector3 d1 = (fwd * 0.75f + Vector3.up * (0.5f + curl)).normalized;
                    p = TitanDigit(tp, p, d1, side, 7.5f, 4.2f, 3.8f, fi % 2 == 0);
                    Vector3 d2 = (fwd * 0.3f + Vector3.up).normalized;
                    TitanDigit(tp, p, d2, side, 6f, 3.8f, 3.4f, false);
                }
                // Daumen
                {
                    Vector3 p = hand - side * 12f + fwd * 2f + Vector3.up * 1f;
                    p = TitanDigit(tp, p, (-side * 0.8f + fwd * 0.5f + Vector3.up * 0.4f).normalized, fwd, 8.5f, 4.8f, 4.4f, true);
                    TitanDigit(tp, p, (-side * 0.3f + fwd * 0.6f + Vector3.up * 0.9f).normalized, fwd, 7f, 4.2f, 3.8f, false);
                }
                // rechts: angewinkelt, der Unterarm versinkt im Sand
                Vector3 sh2 = new Vector3(52f, 20f, chestL * 0.5f - 8f), el2 = new Vector3(86f, 30f, 8f), wr2 = new Vector3(62f, -5f, -66f);
                TitanLimb(tp, new List<Vector3> { sh2 + (el2 - sh2).normalized * 16f, Vector3.Lerp(sh2, el2, 0.55f), el2 - (el2 - sh2).normalized * 13f }, 13f, 12f, ref rng, 0.2f, 8, 11f, false);
                TitanJoint(tp, el2, new Vector3(1f, 0.2f, 0.3f), 14.5f);
                TitanLimb(tp, new List<Vector3> { el2 + (wr2 - el2).normalized * 13f, Vector3.Lerp(el2, wr2, 0.5f) + Vector3.right * 4f, wr2 }, 12f, 10f, ref rng, 0.24f, 8, 10f, true);
                TitanRam(tp, Vector3.Lerp(sh2, el2, 0.4f) + new Vector3(8f, 10f, 0), el2 + (wr2 - el2).normalized * 22f + new Vector3(9f, 7f, 0), 1.5f);
            }

            // ---------------- Becken
            {
                Vector3 pc = new Vector3(0, 12f, -chestL * 0.5f - 16f);
                tp.inner.Box(pc, new Vector3(66f, 24f, 34f), 6f);
                tp.armor.Box(pc + new Vector3(0, 12.6f, 0), new Vector3(58f, 2.4f, 30f), 1f);
                for (int s = -1; s <= 1; s += 2)
                {
                    tp.band.Push(); tp.band.Translate(pc + new Vector3(s * 34.5f, 3f, 0)); tp.band.Rotate(0, 0, s * -8f);
                    tp.band.Box(Vector3.zero, new Vector3(2.6f, 22f, 30f), 1f);
                    tp.band.Pop();
                    tp.armor.Push(); tp.armor.Translate(pc + new Vector3(s * 20f, 6f, -18.4f)); tp.armor.Rotate(6f, 0, 0);
                    tp.armor.Box(Vector3.zero, new Vector3(22f, 18f, 2.4f), 1f);
                    tp.armor.Pop();
                }
                // Lendenschurz aus Lamellen
                for (int k = 0; k < 5; k++)
                {
                    tp.armor.Push(); tp.armor.Translate(pc + new Vector3(-16f + k * 8f, 14f + (k % 2) * 0.8f, 4f)); tp.armor.Rotate(rng.Range(-4f, 4f), 0, rng.Range(-3f, 3f));
                    tp.armor.Box(Vector3.zero, new Vector3(7.2f, 1.2f, 24f), 0.5f);
                    tp.armor.Pop();
                }
            }

            // ---------------- Beine
            {
                float z0 = -chestL * 0.5f;
                // links: gestreckt, der Fuß steht aufrecht
                Vector3 hip = new Vector3(-22f, 14f, z0 - 30f), knee = new Vector3(-30f, 13f, z0 - 100f), ankle = new Vector3(-36f, 10f, z0 - 166f);
                TitanJoint(tp, hip, Vector3.right, 19f);
                TitanLimb(tp, new List<Vector3> { hip + (knee - hip).normalized * 18f, Vector3.Lerp(hip, knee, 0.5f) + Vector3.up * 1.5f, knee - (knee - hip).normalized * 17f }, 17f, 15.5f, ref rng, 0.15f, 9, 12f, true);
                TitanJoint(tp, knee, Vector3.right, 17f);
                TitanLimb(tp, new List<Vector3> { knee + (ankle - knee).normalized * 17f, Vector3.Lerp(knee, ankle, 0.5f), ankle - (ankle - knee).normalized * 10f }, 15f, 12.5f, ref rng, 0.18f, 9, 12f, false);
                for (int s = -1; s <= 1; s += 2)
                    TitanRam(tp, Vector3.Lerp(hip, knee, 0.5f) + new Vector3(s * 9f, 17.5f, 0), knee + (ankle - knee).normalized * 26f + new Vector3(s * 8f, 15.5f, 0), 1.7f);
                TitanJoint(tp, ankle, Vector3.right, 12f);
                TitanFoot(tp, ankle + new Vector3(0, 8f, -13f), Quaternion.Euler(-82f, 4f, 0), ref rng);
                // rechts: Knie aufgestellt
                Vector3 hip2 = new Vector3(22f, 14f, z0 - 30f), knee2 = new Vector3(34f, 74f, z0 - 82f), ankle2 = new Vector3(40f, 12f, z0 - 132f);
                TitanJoint(tp, hip2, Vector3.right, 19f);
                TitanLimb(tp, new List<Vector3> { hip2 + (knee2 - hip2).normalized * 18f, Vector3.Lerp(hip2, knee2, 0.5f), knee2 - (knee2 - hip2).normalized * 18f }, 17f, 15.5f, ref rng, 0.15f, 9, 12f, false);
                TitanJoint(tp, knee2, Vector3.right, 18f);
                // Kniescheibe
                tp.band.Push(); tp.band.Translate(knee2 + new Vector3(0, 15f, 8f)); tp.band.Rotate(-40f, 0, 0);
                tp.band.Box(Vector3.zero, new Vector3(26f, 4f, 24f), 2f);
                tp.band.Pop();
                TitanLimb(tp, new List<Vector3> { knee2 + (ankle2 - knee2).normalized * 18f, Vector3.Lerp(knee2, ankle2, 0.5f), ankle2 - (ankle2 - knee2).normalized * 9f }, 15f, 12.5f, ref rng, 0.18f, 9, 12f, true);
                for (int s = -1; s <= 1; s += 2)
                    TitanRam(tp, Vector3.Lerp(hip2, knee2, 0.45f) + new Vector3(s * 10f, -6f, -16f), knee2 + (ankle2 - knee2).normalized * 30f + new Vector3(s * 9f, -2f, -15f), 1.7f);
                TitanJoint(tp, ankle2, Vector3.right, 12f);
                TitanFoot(tp, ankle2 + new Vector3(0, -3f, -10f), Quaternion.Euler(-8f, -6f, 0), ref rng);
                tp.vines.Sub(0);
                BuildingForge.VineStrip(tp.vines, knee2 + new Vector3(-14f, 6f, 0), Vector3.forward, Vector3.left, 9f, 26f, ref rng, 0);
                BuildingForge.VineStrip(tp.vines, knee2 + new Vector3(14f, 4f, -6f), Vector3.forward, Vector3.right, 8f, 22f, ref rng, 0);
            }

            // ---------------- Kennung, vom Wetter fast gelöscht
            RobotParts.Decal(tp.marks, new Vector3(-74f, 31.5f, 42f), new Vector3(-0.2f, 1f, 0.1f).normalized, new Vector3(0.75f, 0.1f, -0.65f).normalized, 9f, "TITAN", new Color(0.08f, 0.08f, 0.09f));
            RobotParts.Decal(tp.marks, new Vector3(-27f, 33f, -chestL * 0.5f - 66f), new Vector3(0.1f, 1f, 0f).normalized, new Vector3(0, 0, -1f), 11f, "07", new Color(0.08f, 0.08f, 0.09f));

            Emit(root, "Titan Panzer", tp.armor, Forge.LoadMat("Titanpanzer"));
            Emit(root, "Titan Panzer Farbe", tp.band, Forge.LoadMat("TitanpanzerRot"));
            Emit(root, "Titan Gerippe", tp.inner, Forge.LoadMat("Titangerippe"));
            Emit(root, "Titan Mechanik", tp.mech, Forge.LoadMat("Titanstahl"));
            // Decksplatten auf der Rückenwanne: darauf steht die Siedlung
            var deck = new MeshBuilder();
            deck.color = new Color(0.3f, 0.9f, 0.7f, 0f);
            for (int s = -1; s <= 1; s += 2)
                deck.Box(new Vector3(s * (8f + (chestW * 0.85f - 8f) * 0.5f), 6.02f, 0), new Vector3(chestW * 0.85f - 8.2f, 0.08f, chestL * 0.985f));
            Emit(root, "Titan Deck", deck, Forge.LoadMat("Titandeck"));
            if (tp.vines.VertexCount > 0) EmitGlow(root, "Titan Ranken", tp.vines, Forge.LoadMat("Ranke"));
            if (tp.marks.VertexCount > 0) EmitGlow(root, "Titan Kennung", tp.marks, Forge.LoadMat("RoboSchrift"));
        }

        /// <summary>Fuß: Sohle mit Profilrippen, Spann, drei Zehen, Ferse. Lokal: +Z nach vorn (Zehen), +Y Fußrücken.</summary>
        static void TitanFoot(TitanParts tp, Vector3 pos, Quaternion rot, ref Rng rng)
        {
            void At(MeshBuilder mb) { mb.Push(); mb.Translate(pos); mb.Rotate(rot); }
            At(tp.inner);
            tp.inner.Box(new Vector3(0, 5f, 6f), new Vector3(26f, 10f, 40f), 2f);
            for (int i = 0; i < 9; i++) tp.inner.Box(new Vector3(0, -0.6f, -11f + i * 4.4f), new Vector3(27f, 1.4f, 2.2f), 0.3f);    // Sohlenprofil
            tp.inner.Pop();
            At(tp.armor);
            tp.armor.Box(new Vector3(0, 11f, 0f), new Vector3(27f, 3f, 26f), 1.2f);
            for (int s = -1; s <= 1; s += 2) tp.armor.Box(new Vector3(s * 14f, 5.5f, 4f), new Vector3(2.4f, 9f, 34f), 1f);
            tp.armor.Box(new Vector3(0, 6f, -15.5f), new Vector3(24f, 11f, 3f), 1.2f);
            tp.armor.Pop();
            At(tp.band);
            for (int k = -1; k <= 1; k++) tp.band.Box(new Vector3(k * 9f, 7f, 27f + (k == 0 ? 2f : 0f)), new Vector3(8f, 8f, 12f), 1.6f);
            tp.band.Pop();
            At(tp.mech);
            for (int k = -1; k <= 1; k++)
            {
                tp.mech.Push(); tp.mech.Translate(k * 9f, 7f, 20.5f); tp.mech.Rotate(0, 0, 90f);
                tp.mech.Cylinder(new Vector3(0, -4.4f, 0), 3.4f, 3.4f, 8.8f, 14);
                tp.mech.Pop();
            }
            tp.mech.Pop();
        }
    }
}
