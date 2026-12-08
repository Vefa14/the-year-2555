using System.Collections.Generic;
using UnityEngine;
using Y2555.Core;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Baut Bäume wie ein Baum wächst: Stamm mit Wurzelanlauf, Äste über mehrere Ebenen, an den Zweigen Karten mit
    /// gescannten Zweigen aus dem Laubatlas. Submesh 0 = Rinde, 1 = Laub.
    /// Vertexfarben Rinde: R Biegsamkeit, G Verdeckung, B Phase, A Moosneigung. Laub: R Biegsamkeit, G Verdeckung, B Phase, A Farbvariation.
    /// </summary>
    public static class TreeForge
    {
        public const int STrunk = 0, SLeaf = 1;

        public class Spec
        {
            public float height = 13f, heightVar = 0.12f;
            public float trunkRadius = 0.32f;
            public float crownStart = 0.34f;
            public bool leader = true;
            public bool conical;
            public int mainBranches = 10;
            public float branchAngle = 58f, branchAngleVar = 16f;
            public float branchLength = 0.45f;
            public float upCurve = 0.3f, droop = 0f;
            public int subBranches = 5;
            public float subLength = 0.55f, subAngle = 48f;
            public int twigs = 3;
            public int cardsPerTwig = 2;
            public float cardSize = 1.6f, cardSizeVar = 0.25f;
            public int[] tiles = { FoliageAtlasForge.TOak, FoliageAtlasForge.TOak + 1 };
            public float lean = 0.06f, wobble = 0.35f;
            public float barkTile = 1.6f;
            public float flare = 0.55f;
            public bool leaves = true;
            public int stems = 1;
            public float stemSpread = 0f;
            /// <summary>Abstand der Zweigkarten entlang der Äste (m); 0 = nur an den Zweigenden.</summary>
            public float leafSpacing = 0.9f;
            public float branchThickness = 0.5f;
            /// <summary>Unter dieser Höhe wächst kein Laub (Durchgangshöhe unter der Krone).</summary>
            public float clearance = 2.7f;
        }

        class Limb
        {
            public readonly List<Vector3> pts = new List<Vector3>();
            public readonly List<float> radii = new List<float>();
            public int level;
            public float phase;
            public float flex0, flex1;
            /// <summary>Nur bei ausgedünnten Ästen: Anteil jedes Stützpunkts am ursprünglichen Ast (für Biegsamkeit und Verdeckung).</summary>
            public List<float> param;
            public float Length()
            {
                float l = 0f;
                for (int i = 1; i < pts.Count; i++) l += Vector3.Distance(pts[i - 1], pts[i]);
                return l;
            }
            /// <summary>Punkt bei Anteil t der Astlänge (nach Bogenlänge, nicht nach Stützpunkten).</summary>
            public Vector3 At(float t, out Vector3 dir, out float radius)
            {
                float target = Mathf.Clamp01(t) * Length();
                float acc = 0f;
                for (int i = 0; i < pts.Count - 1; i++)
                {
                    float seg = Vector3.Distance(pts[i], pts[i + 1]);
                    if (acc + seg >= target || i == pts.Count - 2)
                    {
                        float u = seg > 1e-5f ? Mathf.Clamp01((target - acc) / seg) : 0f;
                        dir = (pts[i + 1] - pts[i]).normalized;
                        radius = Mathf.Lerp(radii[i], radii[i + 1], u);
                        return Vector3.Lerp(pts[i], pts[i + 1], u);
                    }
                    acc += seg;
                }
                dir = Vector3.up; radius = radii[0];
                return pts[0];
            }
        }

        struct Twig { public Vector3 pos, dir; public float phase; public int level; }

        static Vector3 Perp(Vector3 d)
        {
            Vector3 a = Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right;
            return Vector3.Cross(d, a).normalized;
        }

        static Limb Grow(Vector3 start, Vector3 dir, float length, float r0, float r1, int segs, int level, ref Rng rng, float upCurve, float droop, float wobble, float basePower = 1f)
        {
            var l = new Limb { level = level, phase = rng.Value };
            Vector3 p = start;
            dir.Normalize();
            for (int i = 0; i <= segs; i++)
            {
                // basePower > 1: Abschnitte am Fuß kürzer (mehr Ringe für den Wurzelanlauf)
                float t = Mathf.Pow((float)i / segs, basePower);
                float tNext = Mathf.Pow((float)(i + 1) / segs, basePower);
                l.pts.Add(p);
                l.radii.Add(Mathf.Lerp(r0, r1, Mathf.Pow(t, 0.8f)));
                Vector3 noise = rng.OnSphere * wobble * 0.3f;
                float w = (tNext - t) * segs;
                dir = (dir + (Vector3.up * upCurve / segs * (1f - t * 0.5f) + Vector3.down * droop * t / segs * 2f + noise / segs * 2.2f) * w).normalized;
                p += dir * (length * (tNext - t));
            }
            // Äste setzen im Inneren des Mutterasts an: der Anfang läuft spitz zu, damit nie ein offenes Rohrende sichtbar wird
            if (level > 0 && l.pts.Count > 2)
            {
                Vector3 d0 = (l.pts[1] - l.pts[0]).normalized;
                l.pts.Insert(1, l.pts[0] + d0 * Mathf.Min(r0 * 0.8f, Vector3.Distance(l.pts[0], l.pts[1]) * 0.5f));
                l.radii.Insert(1, l.radii[0]);
                l.radii[0] = r0 * 0.05f;
            }
            return l;
        }

        /// <summary>Derselbe Ast mit weniger Stützpunkten: Anfang, Ansatz und Ende bleiben, dazwischen jeder stride-te Punkt.</summary>
        static Limb Thin(Limb l, int stride)
        {
            var t = new Limb { level = l.level, phase = l.phase, flex0 = l.flex0, flex1 = l.flex1, param = new List<float>() };
            int n = l.pts.Count;
            int head = l.level > 0 && n > 2 ? 1 : 0;      // Äste: Punkt 1 ist der Ansatz im Mutterast
            for (int i = 0; i < n; i++)
            {
                bool keep = i <= head || i == n - 1 || (i - head) % stride == 0;
                if (!keep) continue;
                t.pts.Add(l.pts[i]); t.radii.Add(l.radii[i]); t.param.Add((float)i / (n - 1));
            }
            return t;
        }

        /// <summary>Röhre entlang eines Asts mit verdrehungsfreiem Rahmen; UV in Metern für die Rinde. slim: Radius-Faktor vereinfachter Stufen.</summary>
        static void Tube(MeshBuilder mb, Limb l, int radial, float barkTile, float flare, float aoBase, float moss, float v, float lobes, float lobePhase, float slim, float wrapRadius)
        {
            mb.Sub(STrunk);
            int n = l.pts.Count;
            Vector3 d0 = (l.pts[1] - l.pts[0]).normalized;
            Vector3 side = Perp(d0);
            float uWrap = Mathf.Max(1f, Mathf.Round(2f * Mathf.PI * wrapRadius / barkTile));
            int first = mb.VertexCount;
            for (int i = 0; i < n; i++)
            {
                Vector3 d = i == 0 ? d0 : (i == n - 1 ? (l.pts[i] - l.pts[i - 1]).normalized : (l.pts[i + 1] - l.pts[i - 1]).normalized);
                side = (side - d * Vector3.Dot(side, d)).normalized;
                Vector3 bin = Vector3.Cross(d, side);
                if (i > 0) v += Vector3.Distance(l.pts[i], l.pts[i - 1]) / barkTile;
                float t = l.param != null ? l.param[i] : (float)i / (n - 1);
                float r = l.radii[i] * slim;
                float fl = 0f;
                if (flare > 0f) fl = flare * Mathf.Exp(-Mathf.Max(l.pts[i].y, 0f) / Mathf.Max(l.radii[0] * 2.4f, 0.05f));
                for (int k = 0; k <= radial; k++)
                {
                    float a = (float)k / radial * Mathf.PI * 2f;
                    float rr = r * (1f + fl * (0.75f + 0.45f * Mathf.Sin(a * lobes + lobePhase)));
                    Vector3 nrm = side * Mathf.Cos(a) + bin * Mathf.Sin(a);
                    Vector3 pos = l.pts[i] + nrm * rr;
                    float flex = Mathf.Lerp(l.flex0, l.flex1, t);
                    float ao = Mathf.Lerp(aoBase, 1f, Mathf.Clamp01(l.level == 0 ? 0.6f + t : t * 1.5f));
                    float m = moss * (l.level == 0 ? Mathf.Clamp01(1.2f - l.pts[i].y / (l.radii[0] * 14f + 1.5f)) : 0.4f);
                    mb.Vert(pos, nrm, new Vector2((float)k / radial * uWrap, v), new Color(flex, ao, l.phase, m));
                }
            }
            int ring = radial + 1;
            for (int i = 0; i < n - 1; i++)
            for (int k = 0; k < radial; k++)
            {
                int a = first + i * ring + k, b = a + 1, c = a + ring, e = c + 1;
                mb.Tri(a, c, b);
                mb.Tri(b, c, e);
            }
        }

        /// <summary>
        /// Zweigkarte: Ansatz in pos, wächst entlang dir. Leicht gewölbt, damit sie nicht wie ein Brett wirkt.
        /// </summary>
        public static void Card(MeshBuilder mb, int slot, Vector3 pos, Vector3 dir, float size, int tile, Vector3 crownCenter, float crownRadius, float phase, float variation, float roll, float flexScale = 1f, float aoBias = 0f, bool flat = false)
        {
            mb.Sub(slot);
            dir.Normalize();
            Vector3 up = Mathf.Abs(dir.y) > 0.92f ? Vector3.forward : Vector3.up;
            Vector3 right = Vector3.Cross(up, dir).normalized;
            Vector3 face = Vector3.Cross(dir, right).normalized;      // Oberseite
            Quaternion q = Quaternion.AngleAxis(roll, dir);
            right = q * right; face = q * face;
            Vector4 uv = FoliageAtlasForge.TileUV(tile);
            // nur der belegte Teil der Kachel wird zur Fläche: gleiche Blätter, keine leer gezeichneten Ränder
            Vector4 box = FoliageAtlasForge.TileBox("Laubatlas", tile);
            int[] idx = new int[6];
            // flach (Fernstufen): nur Ansatz und Spitze, zwei Dreiecke statt vier
            int rows = flat ? 2 : 3;
            for (int row = 0; row < rows; row++)
            {
                float t = Mathf.Lerp(box.y, box.w, (float)row / (rows - 1));
                // Wölbung: Mitte hebt sich, Spitze senkt sich
                float arch = 0.07f * Mathf.Sin(t * Mathf.PI) - 0.05f * t * t;
                Vector3 c = pos + dir * (size * t) + face * (size * arch);
                for (int col = 0; col < 2; col++)
                {
                    float s = col == 0 ? box.x : box.z;
                    Vector3 p = c + right * ((s - 0.5f) * size) - face * (size * 0.035f);
                    Vector3 sphere = (p - crownCenter).normalized;
                    Vector3 n = (sphere * 0.7f + face * 0.5f + Vector3.up * 0.15f).normalized;
                    float depth = Mathf.Clamp01(Vector3.Distance(p, crownCenter) / Mathf.Max(crownRadius, 0.01f));
                    float ao = Mathf.Clamp01(0.3f + 0.7f * depth * depth + aoBias + (p.y - crownCenter.y) / Mathf.Max(crownRadius, 0.01f) * 0.18f);
                    float flex = (0.25f + 0.75f * t) * flexScale;
                    idx[row * 2 + col] = mb.Vert(p, n, new Vector2(uv.x + uv.z * s, uv.y + uv.w * t), new Color(flex, ao, phase, variation));
                }
            }
            for (int row = 0; row < rows - 1; row++)
            {
                int a = idx[row * 2], b = idx[row * 2 + 1], c2 = idx[row * 2 + 2], d = idx[row * 2 + 3];
                mb.Tri(a, c2, b);
                mb.Tri(b, c2, d);
            }
        }

        /// <summary>Besetzt einen Ast ab dem Anteil 'from' in regelmäßigen Abständen mit Zweigen, wechselständig nach beiden Seiten.</summary>
        static void Leafy(List<Twig> twigs, Limb l, Spec sp, float from, ref Rng rng)
        {
            if (!sp.leaves) return;
            float len = l.Length();
            int n = sp.leafSpacing > 0f ? Mathf.Max(1, Mathf.RoundToInt(len * (1f - from) / sp.leafSpacing)) : sp.twigs;
            for (int w = 0; w < n; w++)
            {
                float wt = Mathf.Lerp(from, 1f, (w + rng.Value) / n);
                Vector3 wp = l.At(wt, out Vector3 wdir, out _);
                Vector3 sideAxis = Vector3.Cross(wdir, Vector3.up);
                if (sideAxis.sqrMagnitude < 0.01f) sideAxis = Perp(wdir); else sideAxis.Normalize();
                Vector3 td = (wdir * 0.7f + sideAxis * ((w % 2 == 0) ? 1f : -1f) * rng.Range(0.5f, 1.1f) + Vector3.up * rng.Range(-0.1f, 0.45f)).normalized;
                twigs.Add(new Twig { pos = wp, dir = td, phase = l.phase, level = 3 });
            }
            int last = l.pts.Count - 1;
            twigs.Add(new Twig { pos = l.pts[last], dir = (l.pts[last] - l.pts[last - 1]).normalized, phase = l.phase, level = 3 });
        }

        public const int MeshLevels = 4;
        /// <summary>Stufen nur für den Schattenwurf ferner Bäume: wenige Karten in fast ursprünglicher Größe.</summary>
        public const int ShadowMid = 4, ShadowFar = 5;

        /// <summary>
        /// Baut einen Baum. Alle Stufen stammen aus demselben Gerüst – beim Umschalten bleibt die Form, es fehlen nur Feinheiten:
        /// 0: alles. 1: dasselbe Laub, Äste mit weniger Kanten und Stützpunkten. 2: jede zweite Zweigkarte (größer, flach),
        /// nur Stamm und kräftige Äste. 3: jede dritte Karte, Stamm und Hauptäste als grobe Röhren.
        /// 4 und 5 sind reine Schattenwerfer: Eine Krone besteht aus Dutzenden übereinanderliegender Karten; für die Schattenkarte
        /// zählt nur ihre gemeinsame Silhouette. Ein Drittel bzw. ein Sechstel der Karten wirft fast denselben Schatten,
        /// füllt die Schattenkarte aber nur zu einem Bruchteil.
        /// </summary>
        public static void Build(Spec sp, int seed, int lod, MeshBuilder mb, out float height, out float trunkRadius, out Vector3 crownCenter, out float crownRadius)
        {
            var rng = new Rng(seed * 7919 + 13);
            float H = sp.height * (1f + rng.Range(-sp.heightVar, sp.heightVar));
            float R = sp.trunkRadius * (H / sp.height);
            height = H; trunkRadius = R;
            var limbs = new List<Limb>();
            var twigs = new List<Twig>();

            for (int stem = 0; stem < sp.stems; stem++)
            {
                Vector3 basePos = new Vector3(0, -0.35f, 0);
                Vector3 trunkDir = new Vector3(rng.Range(-sp.lean, sp.lean), 1f, rng.Range(-sp.lean, sp.lean));
                if (sp.stems > 1)
                {
                    float a = stem * Mathf.PI * 2f / sp.stems + rng.Range(-0.4f, 0.4f);
                    float tilt = sp.stemSpread * rng.Range(0.5f, 1f);
                    trunkDir = new Vector3(Mathf.Cos(a) * tilt, 1f, Mathf.Sin(a) * tilt);
                    basePos += new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * R * 1.2f;
                }
                float stemH = (sp.leader ? H : H * 0.64f) * (sp.stems > 1 ? rng.Range(0.75f, 1f) : 1f);
                var trunk = Grow(basePos, trunkDir, stemH + 0.35f, R, sp.leader ? R * 0.08f : R * 0.12f, 16, 0, ref rng, 0.05f, 0f, sp.wobble, sp.stems > 1 ? 1f : 1.9f);
                trunk.flex0 = 0f; trunk.flex1 = sp.stems > 1 ? 0.35f : 0.06f;
                limbs.Add(trunk);

                // Hauptäste
                int main = sp.mainBranches;
                float golden = rng.Range(0f, 360f);
                for (int i = 0; i < main; i++)
                {
                    float tt = (i + rng.Range(0.1f, 0.9f)) / main;
                    float t = Mathf.Lerp(sp.crownStart, sp.leader ? 0.96f : 1f, tt);
                    Vector3 at = trunk.At(t, out Vector3 tdir, out float trad);
                    golden += 137.5f + rng.Range(-22f, 22f);
                    float ang = sp.branchAngle + rng.Range(-sp.branchAngleVar, sp.branchAngleVar);
                    if (sp.conical) ang = Mathf.Lerp(ang + 14f, ang - 26f, tt);
                    else if (!sp.leader) ang *= Mathf.Lerp(1.15f, 0.45f, tt);
                    Vector3 side = Quaternion.AngleAxis(golden, tdir) * Perp(tdir);
                    Vector3 dir = (Quaternion.AngleAxis(ang, Vector3.Cross(tdir, side)) * tdir).normalized;
                    float profile = sp.conical ? Mathf.Lerp(1f, 0.16f, Mathf.Pow(tt, 0.85f)) : (sp.leader ? Mathf.Sin(Mathf.Lerp(0.5f, 2.75f, tt)) * 0.55f + 0.5f : Mathf.Lerp(0.85f, 1.1f, rng.Value));
                    float len = H * sp.branchLength * profile * rng.Range(0.82f, 1.15f);
                    if (len < 0.5f) continue;
                    float br = Mathf.Min(trad * sp.branchThickness, R * 0.5f);
                    var b = Grow(at, dir, len, br, 0.025f, 7, 1, ref rng, sp.upCurve, sp.droop, sp.wobble);
                    b.flex0 = trunk.flex1; b.flex1 = 0.4f;
                    limbs.Add(b);

                    // Seitenäste
                    int subs = Mathf.Max(1, Mathf.RoundToInt(sp.subBranches * Mathf.Clamp01(len / (H * sp.branchLength) + 0.25f)));
                    for (int s = 0; s < subs; s++)
                    {
                        float st = Mathf.Lerp(0.28f, 0.95f, (s + rng.Value) / subs);
                        Vector3 sat = b.At(st, out Vector3 bdir, out float brad);
                        float sAng = sp.subAngle + rng.Range(-14f, 14f);
                        // wechselständig, überwiegend in der Waagerechten
                        Vector3 axis = Vector3.Cross(bdir, Vector3.up).normalized;
                        if (axis.sqrMagnitude < 0.01f) axis = Perp(bdir);
                        Vector3 sdir = Quaternion.AngleAxis((s % 2 == 0 ? 1f : -1f) * sAng, Quaternion.AngleAxis(rng.Range(-35f, 35f), bdir) * Vector3.Cross(axis, bdir).normalized) * bdir;
                        float slen = len * sp.subLength * (1f - st * 0.45f) * rng.Range(0.75f, 1.2f);
                        float sr = Mathf.Max(brad * 0.6f, 0.012f);
                        var sb = Grow(sat, sdir, Mathf.Max(slen, 0.4f), sr, 0.01f, 4, 2, ref rng, sp.upCurve * 0.6f, sp.droop * 0.7f, sp.wobble);
                        sb.flex0 = 0.3f; sb.flex1 = 0.65f;
                        limbs.Add(sb);
                        Leafy(twigs, sb, sp, 0.22f, ref rng);
                    }
                    Leafy(twigs, b, sp, sp.conical ? 0.18f : 0.5f, ref rng);
                }
                if (sp.leader)
                {
                    var top = trunk.pts[trunk.pts.Count - 1];
                    twigs.Add(new Twig { pos = top, dir = Vector3.up, phase = trunk.phase, level = 2 });
                    twigs.Add(new Twig { pos = trunk.At(0.93f, out _, out _), dir = (Vector3.up + rng.OnSphere * 0.5f).normalized, phase = trunk.phase, level = 2 });
                }
            }

            // Krone vermessen (für Kugelnormalen und Verdeckung)
            var cb = new Bounds(new Vector3(0, H * 0.6f, 0), Vector3.zero);
            bool any = false;
            foreach (var t in twigs) { if (!any) { cb = new Bounds(t.pos, Vector3.zero); any = true; } else cb.Encapsulate(t.pos); }
            crownCenter = cb.center + Vector3.down * cb.extents.y * 0.25f;
            crownRadius = Mathf.Max(cb.extents.magnitude * 0.72f, 0.5f) + sp.cardSize * 0.5f;

            // Astwerk. Vereinfachte Röhren sind etwas schlanker und liegen so ganz im Inneren der feineren: als Schattenwerfer
            // für eine feinere Stufe werfen sie keinen Schatten auf deren Oberfläche. Kahle Bäume behalten ihr Geäst länger.
            float bare = sp.leaves ? 1f : 0.45f;
            int cardLod = lod;
            if (lod == ShadowMid) lod = 2; else if (lod == ShadowFar) lod = 3;      // Astwerk der Schattenstufen wie 2 bzw. 3
            foreach (var l in limbs)
            {
                // Zufallswerte immer ziehen, auch wenn der Ast in dieser Stufe entfällt: sonst verschöbe sich die Rinde der übrigen
                float v0 = rng.Value * 3f;
                float lobes = rng.Range(3, 6), lobePhase = rng.Range(0f, 6.28f);
                float r0 = l.level == 0 ? l.radii[0] : l.radii[Mathf.Min(1, l.radii.Count - 1)];
                int radial, stride; float slim;
                if (l.level == 0)
                {
                    radial = lod <= 1 ? 12 : (lod == 2 ? 8 : 5);
                    stride = lod <= 1 ? 1 : (lod == 2 ? 2 : 4);
                    slim = lod <= 1 ? 1f : (lod == 2 ? 0.97f : 0.9f);
                }
                else if (l.level == 1)
                {
                    if (lod == 2 && r0 < 0.05f * bare) continue;
                    if (lod >= 3 && r0 < 0.14f * bare) continue;
                    radial = lod == 0 ? 7 : (lod == 1 ? 5 : (lod == 2 ? 4 : 3));
                    stride = lod == 0 ? 1 : (lod == 1 ? 2 : (lod == 2 ? 4 : 8));
                    slim = lod == 0 ? 1f : (lod == 1 ? 0.9f : (lod == 2 ? 0.8f : 0.7f));
                }
                else
                {
                    if (lod >= 3 || (lod == 2 && sp.leaves)) continue;
                    if (lod >= 1 && r0 < (lod == 1 ? 0.012f : 0.03f)) continue;
                    radial = lod == 0 ? 5 : 3;
                    stride = lod == 0 ? 1 : 4;
                    slim = lod == 0 ? 1f : 0.75f;
                }
                Tube(mb, stride > 1 ? Thin(l, stride) : l, radial, sp.barkTile, l.level == 0 ? sp.flare : 0f, l.level == 0 ? 0.62f : 0.5f, l.level == 0 ? 1f : 0.5f, v0, lobes, lobePhase, slim, l.radii[0]);
            }

            // Laub
            if (sp.leaves)
            {
                // Stufe 1 trägt dasselbe Laub wie Stufe 0; danach weniger, dafür größere Karten (gleiche Deckung)
                int step = lod <= 1 ? 1 : (lod == 2 ? 2 : 3);
                float grow = lod <= 1 ? 1f : (lod == 2 ? 1.42f : 1.68f);
                bool flat = lod >= 2;
                if (cardLod == ShadowMid) { step = 3; grow = 1.2f; }
                else if (cardLod == ShadowFar) { step = 6; grow = 1.5f; }
                // weniger Karten beschatten sich weniger: die Verdeckung gleicht das aus, damit die Stufen gleich hell bleiben
                float aoBias = lod <= 1 ? 0f : (lod == 2 ? -0.04f : -0.08f);
                var lr = new Rng(seed * 31 + 7);
                // Reihenfolge von oben nach unten: in der Schattenkarte (Sonne von oben) verwirft der Tiefentest so die meisten verdeckten Blattflächen, bevor sie berechnet werden
                twigs.Sort((x, y) => y.pos.y.CompareTo(x.pos.y));
                for (int i = 0; i < twigs.Count; i++)
                {
                    var t = twigs[i];
                    if (t.pos.y < sp.clearance) continue;
                    for (int c = 0; c < sp.cardsPerTwig; c++)
                    {
                        float size = sp.cardSize * (1f + lr.Range(-sp.cardSizeVar, sp.cardSizeVar)) * grow;
                        Vector3 outward = (t.pos - crownCenter).normalized;
                        Vector3 dir = (t.dir + outward * 0.4f + lr.OnSphere * 0.45f + Vector3.up * (sp.conical ? -0.18f : 0.12f)).normalized;
                        float roll = lr.Range(-55f, 55f);
                        int tile = sp.tiles[lr.Range(0, sp.tiles.Length)];
                        float variation = lr.Value;
                        if ((i * sp.cardsPerTwig + c) % step != 0) continue;
                        Card(mb, SLeaf, t.pos - dir * size * 0.08f, dir, size, tile, crownCenter, crownRadius, t.phase, variation, roll, 1f, aoBias, flat);
                    }
                }
            }
        }

        /// <summary>
        /// Fernstufe: zwei gekreuzte Tafeln mit dem gebackenen Bild des Baums (siehe TreeBaker). uvA/uvB: Kachel der Ansicht von vorn bzw. von der Seite.
        /// </summary>
        public static void Billboard(MeshBuilder mb, Bounds b, Vector4 uvA, Vector4 uvB)
        {
            mb.Sub(0);
            Vector3 c = new Vector3(b.center.x, 0f, b.center.z);
            float half = Mathf.Max(b.extents.x, b.extents.z);
            float y0 = b.min.y, y1 = b.max.y;
            Vector3 crown = new Vector3(c.x, Mathf.Lerp(y0, y1, 0.62f), c.z);
            for (int k = 0; k < 2; k++)
            {
                Vector3 right = k == 0 ? Vector3.right : Vector3.forward;
                Vector4 uv = k == 0 ? uvA : uvB;
                Vector3[] p = { c - right * half + Vector3.up * y0, c - right * half + Vector3.up * y1, c + right * half + Vector3.up * y1, c + right * half + Vector3.up * y0 };
                Vector2[] t = { new Vector2(uv.x, uv.y), new Vector2(uv.x, uv.y + uv.w), new Vector2(uv.x + uv.z, uv.y + uv.w), new Vector2(uv.x + uv.z, uv.y) };
                int[] idx = new int[4];
                for (int i = 0; i < 4; i++)
                {
                    Vector3 n = ((p[i] - crown).normalized * 0.45f + Vector3.up).normalized;
                    float shade = i == 0 || i == 3 ? 0.55f : 1f;
                    idx[i] = mb.Vert(p[i], n, t[i], new Color(0f, shade, 0f, 0f));
                }
                mb.Tri(idx[0], idx[1], idx[2]);
                mb.Tri(idx[0], idx[2], idx[3]);
            }
        }
    }
}
