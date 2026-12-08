using System.Collections.Generic;
using UnityEngine;
using Y2555.Core;
using Y2555.World;

namespace Y2555.EditorTools
{
    /// <summary>Stelle für ein gescanntes Requisit an einem Gebäude (Koordinaten im Gebäude).</summary>
    public struct PropSpot { public string prefab; public Vector3 pos; public Quaternion rot; public float scale; }

    /// <summary>
    /// Sockelgeschosse auf Augenhöhe: zwischen den Stützen wechseln Ladenfronten, Rolltore, Technikwände und der Hauseingang;
    /// dazu Schilder, Vordächer, Leitungen, Klimageräte, ein gepflasterter Gehweg mit Bordstein und was die Leute zurückließen.
    /// Jede Seite arbeitet in ihrem eigenen Bezugssystem: u entlang der Wand, v nach oben, w nach außen.
    /// </summary>
    public static class PodiumForge
    {
        public const float Ground = 0.28f;      // Oberkante des Gehwegs
        const float Back = -1.25f;              // Erdgeschosswand hinter den Stützen
        const float Storey = 4.5f;              // Höhe des Erdgeschosses

        const int SConcrete = BuildingForge.SConcrete, SMetal = BuildingForge.SMetal, SGlow = BuildingForge.SGlow, SLeaf = BuildingForge.SLeaf, SVine = BuildingForge.SVine;
        const int SGlass = BuildingForge.SGlass, SShutter = BuildingForge.SShutter, SPave = BuildingForge.SPave, SPaint = BuildingForge.SPaint;
        const int SSign = BuildingForge.SSign, SCurb = BuildingForge.SCurb, SVoid = BuildingForge.SVoid;

        class Wall
        {
            public MeshBuilder mb;
            public Vector3 o, t, n;
            public List<PropSpot> props;

            public Vector3 P(float u, float v, float w) => o + t * u + Vector3.up * v + n * w;

            public void Box(int slot, float u0, float v0, float w0, float u1, float v1, float w1, float bevel = 0f)
            {
                Vector3 a = P(u0, v0, w0), b = P(u1, v1, w1);
                mb.Sub(slot);
                mb.Box((a + b) * 0.5f, new Vector3(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y), Mathf.Abs(b.z - a.z)), bevel);
            }

            /// <summary>Fläche in der Wandebene, nach außen gewandt.</summary>
            public void Quad(int slot, float u0, float v0, float u1, float v1, float w, Vector4 uv)
            {
                mb.Sub(slot);
                mb.Quad(P(u0, v0, w), P(u0, v1, w), P(u1, v1, w), P(u1, v0, w), n,
                    new Vector2(uv.x, uv.y), new Vector2(uv.x, uv.y + uv.w), new Vector2(uv.x + uv.z, uv.y + uv.w), new Vector2(uv.x + uv.z, uv.y));
            }

            /// <summary>Schräge Fläche zwischen zwei Kanten (Vordach), beidseitig sichtbar.</summary>
            public void Slope(int slot, float u0, float u1, float vA, float wA, float vB, float wB)
            {
                mb.Sub(slot);
                Vector3 a = P(u0, vA, wA), b = P(u1, vA, wA), c = P(u1, vB, wB), d = P(u0, vB, wB);
                Vector3 nn = Vector3.Cross(b - a, d - a).normalized;
                if (nn.y < 0f) nn = -nn;
                mb.Quad(a, d, c, b, nn, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                mb.Quad(a, b, c, d, -nn, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
            }

            public void Pipe(int slot, float u, float w, float v0, float v1, float r)
            {
                mb.Sub(slot);
                mb.Cylinder(P(u, v0, w), r, r, v1 - v0, 8, false, false);
            }

            public void Prop(string prefab, float u, float v, float w, float yaw = 0f, float scale = 1f)
            {
                props.Add(new PropSpot { prefab = prefab, pos = P(u, v, w), rot = Quaternion.LookRotation(n, Vector3.up) * Quaternion.Euler(0f, yaw, 0f), scale = scale });
            }

            public void Sign(int tile, float u0, float v0, float u1, float v1, float w, bool alive, float seed)
            {
                var saved = mb.extra;
                mb.extra = new Vector2(alive ? 1f : 0f, seed);
                Quad(SSign, u0, v0, u1, v1, w, SignForge.TileUV(tile));
                mb.extra = saved;
            }

            public void Glow(float u0, float v0, float w0, float u1, float v1, float w1)
            {
                var saved = mb.extra;
                mb.extra = new Vector2(1f, saved.y);
                Box(SGlow, u0, v0, w0, u1, v1, w1);
                mb.extra = saved;
            }
        }

        static readonly Vector4 Full = new Vector4(0, 0, 1, 1);

        // ------------------------------------------------------------------ Gehweg

        /// <summary>Gehwegplatte um das Gebäude: Pflaster mit Bordsteinkante; reicht tief hinab, damit an Geländestufen nichts schwebt.</summary>
        public static void Sidewalk(MeshBuilder hi, MeshBuilder lo, Rect foot, float margin)
        {
            var r = Rect.MinMaxRect(foot.xMin - margin, foot.yMin - margin, foot.xMax + margin, foot.yMax + margin);
            const float curb = 0.32f;
            var inner = Rect.MinMaxRect(r.xMin + curb, r.yMin + curb, r.xMax - curb, r.yMax - curb);
            hi.color = new Color(0.25f, 0.8f, 0.5f, 0.45f);
            hi.Sub(SPave);
            hi.Box(new Vector3(inner.center.x, (-9f + Ground) * 0.5f, inner.center.y), new Vector3(inner.width, Ground + 9f, inner.height));
            // Bordsteine: vier Streifen, minimal höher, mit gebrochener Kante
            hi.color = new Color(0.5f, 0.8f, 0.4f, 0.3f);
            hi.Sub(SCurb);
            hi.Box(new Vector3(r.center.x, (-9f + Ground + 0.02f) * 0.5f, r.yMin + curb * 0.5f), new Vector3(r.width, Ground + 9.02f, curb), 0.03f);
            hi.Box(new Vector3(r.center.x, (-9f + Ground + 0.02f) * 0.5f, r.yMax - curb * 0.5f), new Vector3(r.width, Ground + 9.02f, curb), 0.03f);
            hi.Box(new Vector3(r.xMin + curb * 0.5f, (-9f + Ground + 0.02f) * 0.5f, r.center.y), new Vector3(curb, Ground + 9.02f, r.height - curb * 2f), 0.03f);
            hi.Box(new Vector3(r.xMax - curb * 0.5f, (-9f + Ground + 0.02f) * 0.5f, r.center.y), new Vector3(curb, Ground + 9.02f, r.height - curb * 2f), 0.03f);
            lo.color = new Color(0f, 0.75f, 0.5f, 0.6f);
            lo.Sub(BuildingForge.LoConcrete);
            lo.Box(new Vector3(r.center.x, (-9f + Ground) * 0.5f, r.center.y), new Vector3(r.width, Ground + 9f, r.height));
            hi.color = new Color(0, 1, 0, 0);
            lo.color = new Color(0, 1, 0, 0);
        }

        // ------------------------------------------------------------------ Sockel

        public static void Build(MeshBuilder hi, Lot lot, Rect r, float y1, List<PropSpot> props)
        {
            var rng = new Rng(lot.seed * 31 + 977);
            float g = Ground;
            float top = g + Mathf.Min(Storey, y1 - g - 1.7f);
            int entranceSide = rng.Range(0, 4);
            bool neon = lot.neon;

            for (int s = 0; s < 4; s++)
            {
                var w = new Wall { mb = hi, props = props };
                float L;
                switch (s)
                {
                    case 0: w.o = new Vector3(r.xMin, 0, r.yMin); w.t = Vector3.right; w.n = Vector3.back; L = r.width; break;
                    case 1: w.o = new Vector3(r.xMax, 0, r.yMin); w.t = Vector3.forward; w.n = Vector3.right; L = r.height; break;
                    case 2: w.o = new Vector3(r.xMax, 0, r.yMax); w.t = Vector3.left; w.n = Vector3.forward; L = r.width; break;
                    default: w.o = new Vector3(r.xMin, 0, r.yMax); w.t = Vector3.back; w.n = Vector3.left; L = r.height; break;
                }
                int nb = Mathf.Max(2, Mathf.RoundToInt(L / 6.2f));
                float bay = L / nb;

                // Stützen mit Fuß und Kämpfer
                hi.color = new Color(0.35f, 0.9f, 0.35f, 0.2f);
                for (int i = 0; i <= nb; i++)
                {
                    float uc = i * bay;
                    w.Box(SConcrete, uc - 0.5f, g, Back, uc + 0.5f, y1 - 1.3f, 0.3f, 0.05f);
                    w.Box(SConcrete, uc - 0.62f, g, Back, uc + 0.62f, g + 0.5f, 0.42f, 0.03f);
                    w.Box(SConcrete, uc - 0.62f, y1 - 1.75f, Back, uc + 0.62f, y1 - 1.3f, 0.42f, 0.03f);
                    // Fallrohr an jeder dritten Stütze
                    if (i % 3 == 1)
                    {
                        hi.color = new Color(0.5f, 0.8f, 0.7f, 0f);
                        w.Pipe(SMetal, uc + 0.36f, 0.4f, g, y1 - 1.3f, 0.06f);
                        for (float vb = g + 0.9f; vb < y1 - 1.6f; vb += 2.2f) w.Box(SMetal, uc + 0.27f, vb, 0.28f, uc + 0.45f, vb + 0.05f, 0.48f);
                        hi.color = new Color(0.35f, 0.9f, 0.35f, 0.2f);
                    }
                }
                // Sturz mit Tropfkante
                hi.color = new Color(0.3f, 0.95f, 0.45f, 0.3f);
                w.Box(SConcrete, -0.62f, y1 - 1.3f, Back, L + 0.62f, y1 + 0.35f, 0.62f, 0.04f);
                w.Box(SConcrete, -0.62f, y1 - 1.42f, 0.46f, L + 0.62f, y1 - 1.3f, 0.62f);
                if (neon)
                {
                    // Lichtband unter dem Sturz
                    w.Glow(0.7f, y1 - 1.36f, 0.2f, L - 0.7f, y1 - 1.31f, 0.3f);
                }

                for (int i = 0; i < nb; i++)
                {
                    float u0 = i * bay + 0.5f, u1 = (i + 1) * bay - 0.5f;
                    var brng = new Rng(lot.seed + s * 7919 + i * 104729);
                    // Deckenstreifen über dem Erdgeschoss
                    hi.color = new Color(0.2f, 0.75f, 0.5f, 0.1f);
                    w.Box(SConcrete, u0 - 0.5f, top, Back - 0.1f, u1 + 0.5f, top + 0.28f, Back + 0.34f);
                    hi.color = new Color(0.15f, 0.8f, 0.35f, 0f);
                    float roll = brng.Value;
                    if (s == entranceSide && i == nb / 2) Entrance(w, u0, u1, g, top, ref brng, lot);
                    else if (roll < 0.36f) Shop(w, u0, u1, g, top, ref brng, lot);
                    else if (roll < 0.6f) Shutter(w, u0, u1, g, top, ref brng, lot);
                    else if (roll < 0.82f) Service(w, u0, u1, g, top, y1, ref brng, lot);
                    else Blank(w, u0, u1, g, top, ref brng, lot);

                    // Klimagerät an der Wand über dem Erdgeschoss
                    if (y1 - 1.3f - top > 1.6f && brng.Chance(0.28f))
                        w.Prop(brng.Chance(0.6f) ? "Klimageraet rostig" : "Klimageraet", brng.Range(u0 + 0.6f, u1 - 0.6f), top + brng.Range(0.5f, 1.1f), Back + 0.24f);
                }

                // Was auf dem Gehweg liegen blieb
                Litter(w, L, g, ref rng, lot);
            }
            hi.color = new Color(0, 1, 0, 0);
        }

        // ------------------------------------------------------------------ Felder

        static void Shop(Wall w, float u0, float u1, float g, float top, ref Rng rng, Lot lot)
        {
            float gl = Back + 0.14f;
            float sill = g + 0.42f, glassTop = top - 1.05f, signBottom = top - 0.8f;
            w.Box(SConcrete, u0, g, Back, u1, sill, Back + 0.3f, 0.02f);
            w.Box(SMetal, u0, sill, Back + 0.04f, u0 + 0.09f, top, Back + 0.24f);
            w.Box(SMetal, u1 - 0.09f, sill, Back + 0.04f, u1, top, Back + 0.24f);
            int panes = Mathf.Max(2, Mathf.RoundToInt((u1 - u0) / 1.45f));
            float pw = (u1 - u0 - 0.18f) / panes;
            int door = rng.Chance(0.8f) ? rng.Range(0, panes) : -1;
            bool dead = rng.Chance(0.3f);
            for (int k = 0; k < panes; k++)
            {
                float a = u0 + 0.09f + k * pw, b = a + pw;
                bool broken = rng.Chance(dead ? 0.35f : 0.08f);
                if (k == door)
                {
                    w.Box(SPaint, a + 0.03f, g, gl - 0.02f, a + 0.11f, glassTop, gl + 0.1f);
                    w.Box(SPaint, b - 0.11f, g, gl - 0.02f, b - 0.03f, glassTop, gl + 0.1f);
                    w.Box(SPaint, a + 0.03f, glassTop - 0.09f, gl - 0.02f, b - 0.03f, glassTop, gl + 0.1f);
                    w.Box(SPaint, a + 0.11f, g, gl - 0.01f, b - 0.11f, g + 0.24f, gl + 0.07f);
                    w.Quad(SGlass, a + 0.11f, g + 0.24f, b - 0.11f, glassTop - 0.09f, gl + 0.03f, Full);
                    w.Box(SMetal, a + 0.2f, g + 1.02f, gl + 0.08f, b - 0.2f, g + 1.07f, gl + 0.13f);
                    w.Box(SMetal, a + 0.2f, g + 1.02f, gl + 0.03f, a + 0.24f, g + 1.07f, gl + 0.13f);
                    w.Box(SMetal, b - 0.24f, g + 1.02f, gl + 0.03f, b - 0.2f, g + 1.07f, gl + 0.13f);
                }
                else if (broken)
                {
                    // eingeschlagen: dunkle Öffnung, zum Teil mit Blech vernagelt
                    w.Quad(SVoid, a, sill, b, glassTop, gl - 0.5f, Full);
                    if (rng.Chance(0.6f))
                    {
                        float bh = rng.Range(0.9f, glassTop - sill - 0.2f);
                        w.Box(SShutter, a + 0.03f, sill + 0.05f, gl - 0.02f, b - 0.03f, sill + bh, gl + 0.03f);
                    }
                }
                else w.Quad(SGlass, a, sill, b, glassTop, gl, Full);
                if (k > 0) w.Box(SMetal, a - 0.035f, sill, gl - 0.03f, a + 0.035f, glassTop, gl + 0.08f);
            }
            // Kämpfer, Oberlicht oder Lüftungslamellen
            w.Box(SMetal, u0, glassTop, gl - 0.03f, u1, glassTop + 0.07f, gl + 0.09f);
            if (rng.Chance(0.5f)) w.Quad(SGlass, u0 + 0.09f, glassTop + 0.07f, u1 - 0.09f, signBottom, gl, Full);
            else
                for (float v = glassTop + 0.1f; v < signBottom - 0.04f; v += 0.07f)
                    w.Box(SMetal, u0 + 0.09f, v, gl - 0.02f, u1 - 0.09f, v + 0.03f, gl + 0.06f);
            // Schildkasten mit Leuchtschild
            w.Box(SMetal, u0 + 0.05f, signBottom, Back, u1 - 0.05f, top, Back + 0.52f, 0.02f);
            float sh = Mathf.Min(top - signBottom - 0.14f, (u1 - u0 - 0.5f) / 4f);
            float sw = sh * 4f, sc = (u0 + u1) * 0.5f;
            w.Sign(rng.Range(0, 48), sc - sw * 0.5f, signBottom + 0.07f, sc + sw * 0.5f, signBottom + 0.07f + sh, Back + 0.535f, !dead && rng.Chance(0.75f), rng.Value);
            // Markise
            if (rng.Chance(0.35f))
            {
                float drop = rng.Range(0.5f, 0.9f), reach = rng.Range(1.3f, 2.0f);
                w.Slope(SPaint, u0 + 0.1f, u1 - 0.1f, signBottom - 0.02f, Back + 0.5f, signBottom - drop, Back + 0.5f + reach);
                w.Box(SMetal, u0 + 0.1f, signBottom - drop - 0.03f, Back + 0.47f + reach, u1 - 0.1f, signBottom - drop + 0.02f, Back + 0.53f + reach);
                w.Box(SPaint, u0 + 0.1f, signBottom - drop - 0.22f, Back + 0.49f + reach, u1 - 0.1f, signBottom - drop - 0.02f, Back + 0.51f + reach);
            }
        }

        static void Shutter(Wall w, float u0, float u1, float g, float top, ref Rng rng, Lot lot)
        {
            bool ajar = rng.Chance(0.25f);
            float boxB = top - 0.62f;
            float open = g + (ajar ? rng.Range(0.6f, 1.8f) : 0.03f);
            w.Box(SConcrete, u0, boxB + 0.45f, Back, u1, top, Back + 0.25f);
            w.Box(SMetal, u0 + 0.05f, boxB, Back, u1 - 0.05f, boxB + 0.45f, Back + 0.44f, 0.03f);
            w.Box(SMetal, u0, g, Back, u0 + 0.14f, boxB, Back + 0.3f);
            w.Box(SMetal, u1 - 0.14f, g, Back, u1, boxB, Back + 0.3f);
            w.Box(SShutter, u0 + 0.14f, open, Back + 0.1f, u1 - 0.14f, boxB, Back + 0.17f);
            w.Box(SMetal, u0 + 0.14f, open, Back + 0.08f, u1 - 0.14f, open + 0.1f, Back + 0.2f);
            if (ajar) w.Quad(SVoid, u0 + 0.14f, g, u1 - 0.14f, open, Back - 0.3f, Full);
            // Schloss und Griff
            float cu = (u0 + u1) * 0.5f;
            w.Box(SMetal, cu - 0.12f, open + 0.12f, Back + 0.17f, cu + 0.12f, open + 0.26f, Back + 0.22f);
            // kleines Schild daneben oder darüber
            if (rng.Chance(0.4f)) w.Sign(rng.Range(48, 64), cu - 0.9f, boxB + 0.5f, cu + 0.9f, boxB + 0.5f + 0.45f, Back + 0.26f, rng.Chance(0.4f), rng.Value);
        }

        static void Service(Wall w, float u0, float u1, float g, float top, float y1, ref Rng rng, Lot lot)
        {
            bool clad = rng.Chance(0.4f);
            w.Box(clad ? SShutter : SConcrete, u0, g, Back - 0.05f, u1, top, Back + 0.06f);
            float width = u1 - u0;
            // Tür
            float du = rng.Chance(0.5f) ? u0 + 0.35f : u1 - 1.45f;
            w.Box(SMetal, du - 0.08f, g, Back + 0.03f, du + 1.08f, g + 2.2f, Back + 0.14f);
            w.Box(SPaint, du, g + 0.02f, Back + 0.1f, du + 1.0f, g + 2.12f, Back + 0.17f, 0.01f);
            w.Box(SMetal, du + 0.8f, g + 0.98f, Back + 0.17f, du + 0.94f, g + 1.05f, Back + 0.24f);
            w.Box(SMetal, du + 0.05f, g + 0.04f, Back + 0.17f, du + 0.95f, g + 0.32f, Back + 0.18f);
            // Lampe über der Tür
            w.Box(SMetal, du + 0.3f, g + 2.36f, Back + 0.06f, du + 0.7f, g + 2.46f, Back + 0.34f);
            w.Glow(du + 0.34f, g + 2.33f, Back + 0.1f, du + 0.66f, g + 2.36f, Back + 0.3f);
            // Warnschild
            if (rng.Chance(0.6f)) w.Sign(rng.Range(56, 60), du + 0.05f, g + 2.56f, du + 0.95f, g + 2.56f + 0.225f, Back + 0.07f, false, rng.Value);
            // Rohre auf der anderen Seite des Felds
            float pu = du < (u0 + u1) * 0.5f ? u1 - 0.9f : u0 + 0.35f;
            int pipes = rng.Range(1, 4);
            for (int k = 0; k < pipes; k++)
            {
                float r = rng.Range(0.045f, 0.09f);
                float x = pu + k * 0.24f;
                w.Pipe(SMetal, x, Back + 0.1f + r + 0.05f, g, Mathf.Min(top + 1.6f, y1 - 1.3f), r);
                for (float vb = g + 0.7f; vb < top; vb += 1.5f) w.Box(SMetal, x - r - 0.03f, vb, Back + 0.05f, x + r + 0.03f, vb + 0.05f, Back + 0.2f + r * 2f);
            }
            // Schaltschrank
            if (width > 3.4f && rng.Chance(0.75f))
            {
                float cu = (u0 + u1) * 0.5f - 0.45f;
                w.Box(rng.Chance(0.5f) ? SPaint : SMetal, cu, g + 0.12f, Back + 0.06f, cu + 0.9f, g + 1.55f, Back + 0.44f, 0.02f);
                w.Box(SVoid, cu + 0.44f, g + 0.2f, Back + 0.44f, cu + 0.46f, g + 1.47f, Back + 0.445f);
                for (int k = 0; k < 4; k++) w.Box(SVoid, cu + 0.08f, g + 1.2f + k * 0.06f, Back + 0.44f, cu + 0.38f, g + 1.225f + k * 0.06f, Back + 0.445f);
            }
            // Lüftungsgitter oben
            if (rng.Chance(0.6f))
            {
                float vu = pu < du ? u0 + 0.3f : u1 - 1.5f;
                float vv = top - 1.1f;
                w.Box(SMetal, vu, vv, Back + 0.05f, vu + 1.2f, vv + 0.7f, Back + 0.1f);
                for (float v = vv + 0.06f; v < vv + 0.66f; v += 0.08f) w.Box(SMetal, vu + 0.05f, v, Back + 0.09f, vu + 1.15f, v + 0.035f, Back + 0.14f);
            }
            if (rng.Chance(0.5f)) w.Prop(rng.Chance(0.5f) ? "Klimageraet rostig" : "Klimageraet", (u0 + u1) * 0.5f, g + 2.7f, Back + 0.24f);
        }

        static void Entrance(Wall w, float u0, float u1, float g, float top, ref Rng rng, Lot lot)
        {
            float deep = Back - 0.7f;
            float cu = (u0 + u1) * 0.5f;
            // Laibung
            w.Box(SConcrete, u0, g, deep, u0 + 0.3f, top, Back + 0.1f);
            w.Box(SConcrete, u1 - 0.3f, g, deep, u1, top, Back + 0.1f);
            // Glaswand mit Doppeltür
            float gl = deep + 0.1f, doorTop = g + 2.6f;
            w.Quad(SGlass, u0 + 0.3f, g + 0.12f, cu - 1.05f, doorTop, gl, Full);
            w.Quad(SGlass, cu + 1.05f, g + 0.12f, u1 - 0.3f, doorTop, gl, Full);
            w.Quad(SGlass, u0 + 0.3f, doorTop + 0.08f, u1 - 0.3f, top, gl, Full);
            w.Box(SPaint, u0 + 0.3f, doorTop, gl - 0.04f, u1 - 0.3f, doorTop + 0.08f, gl + 0.1f);
            w.Box(SPaint, u0 + 0.3f, g, gl - 0.04f, u1 - 0.3f, g + 0.12f, gl + 0.1f);
            for (int k = -1; k <= 1; k += 2)
            {
                float a = k < 0 ? cu - 1.0f : cu + 0.02f, b = a + 0.98f;
                w.Box(SPaint, a, g, gl, a + 0.09f, doorTop, gl + 0.09f);
                w.Box(SPaint, b - 0.09f, g, gl, b, doorTop, gl + 0.09f);
                w.Box(SPaint, a, doorTop - 0.09f, gl, b, doorTop, gl + 0.09f);
                w.Box(SPaint, a + 0.09f, g, gl + 0.01f, b - 0.09f, g + 0.3f, gl + 0.07f);
                w.Quad(SGlass, a + 0.09f, g + 0.3f, b - 0.09f, doorTop - 0.09f, gl + 0.04f, Full);
                // Griffstange senkrecht
                float hx = k < 0 ? b - 0.2f : a + 0.16f;
                w.Box(SMetal, hx, g + 0.9f, gl + 0.1f, hx + 0.04f, g + 1.7f, gl + 0.15f);
            }
            w.Box(SPaint, cu - 1.08f, g, gl - 0.03f, cu - 1.0f, doorTop, gl + 0.1f);
            w.Box(SPaint, cu + 1.0f, g, gl - 0.03f, cu + 1.08f, doorTop, gl + 0.1f);
            // Vordach mit Lichtband und zwei Stützen
            float reach = 2.5f;
            w.Box(SMetal, u0 - 0.2f, top - 0.34f, Back, u1 + 0.2f, top - 0.14f, reach, 0.03f);
            w.Glow(u0 + 0.3f, top - 0.37f, reach - 0.5f, u1 - 0.3f, top - 0.34f, reach - 0.36f);
            w.Glow(u0 + 0.3f, top - 0.37f, 0.5f, u1 - 0.3f, top - 0.34f, 0.64f);
            w.Pipe(SMetal, u0 + 0.05f, reach - 0.25f, g, top - 0.34f, 0.07f);
            w.Pipe(SMetal, u1 - 0.05f, reach - 0.25f, g, top - 0.34f, 0.07f);
            // Hausnummer und Gegensprechanlage
            w.Sign(52 + (lot.seed % 4), cu - 0.8f, top - 0.14f, cu + 0.8f, top + 0.26f, reach + 0.01f, rng.Chance(0.7f), rng.Value);
            w.Box(SMetal, u0 + 0.36f, g + 1.2f, Back + 0.1f, u0 + 0.6f, g + 1.6f, Back + 0.15f);
            w.Glow(u0 + 0.4f, g + 1.5f, Back + 0.15f, u0 + 0.56f, g + 1.56f, Back + 0.155f);
            // Pflanzkübel links und rechts
            for (int k = -1; k <= 1; k += 2)
            {
                float pu = k < 0 ? u0 - 0.1f : u1 - 0.9f;
                w.Box(SConcrete, pu, g, 0.7f, pu + 1.0f, g + 0.62f, 1.7f, 0.03f);
                Vector3 c = w.P(pu + 0.5f, g + 0.9f, 1.2f);
                BuildingForge.Canopy(w.mb, c, 0.75f, 5, ref rng, 0.9f, SLeaf, 0.95f);
            }
        }

        static void Blank(Wall w, float u0, float u1, float g, float top, ref Rng rng, Lot lot)
        {
            // Wandfeld aus Betonplatten mit Schattenfugen
            w.Box(SConcrete, u0, g, Back - 0.05f, u1, top, Back + 0.08f);
            for (float v = g + 1.1f; v < top - 0.3f; v += 1.1f) w.Box(SVoid, u0, v, Back + 0.08f, u1, v + 0.02f, Back + 0.083f);
            float roll = rng.Value;
            if (roll < 0.4f)
            {
                // Plakatwand: erloschenes Schild als altes Plakat
                float cu = (u0 + u1) * 0.5f;
                w.Box(SMetal, cu - 1.3f, g + 1.3f, Back + 0.08f, cu + 1.3f, g + 2.05f, Back + 0.13f);
                w.Sign(rng.Range(0, 48), cu - 1.24f, g + 1.36f, cu + 1.24f, g + 1.98f, Back + 0.135f, rng.Chance(0.25f), rng.Value);
            }
            else if (roll < 0.75f)
            {
                // Pflanztrog vor der Wand, Efeu hängt vom Sturz
                w.Box(SConcrete, u0 + 0.2f, g, Back + 0.1f, u1 - 0.2f, g + 0.55f, Back + 0.9f, 0.03f);
                int bushes = Mathf.Max(1, Mathf.RoundToInt((u1 - u0) / 1.8f));
                for (int k = 0; k < bushes; k++)
                    BuildingForge.Canopy(w.mb, w.P(Mathf.Lerp(u0 + 0.7f, u1 - 0.7f, (k + 0.5f) / bushes), g + 0.85f, Back + 0.5f), 0.7f, 5, ref rng, 0.85f, SLeaf, 0.9f);
                BuildingForge.VineStrip(w.mb, w.P((u0 + u1) * 0.5f + rng.Range(-1f, 1f), top + 0.1f, Back + 0.1f), w.t, w.n, rng.Range(1.6f, 2.8f), rng.Range(3.2f, top - g - 0.4f), ref rng, SVine);
            }
            else
            {
                // Wandhydrant-Nische und Leuchte
                float cu = (u0 + u1) * 0.5f;
                w.Box(SPaint, cu - 0.35f, g + 0.5f, Back + 0.08f, cu + 0.35f, g + 1.5f, Back + 0.2f, 0.02f);
                w.Box(SMetal, cu - 0.3f, top - 0.9f, Back + 0.08f, cu + 0.3f, top - 0.78f, Back + 0.36f);
                w.Glow(cu - 0.26f, top - 0.93f, Back + 0.12f, cu + 0.26f, top - 0.9f, Back + 0.32f);
            }
        }

        // ------------------------------------------------------------------ Gehweg-Unrat

        static readonly string[] Small = { "Muellsack", "Karton", "Plastikkiste", "Zementsack", "Altreifen", "Kanister", "Gasflasche", "Fass A", "Fass B", "Holzkiste", "Plastikstuhl" };

        static void Litter(Wall w, float L, float g, ref Rng rng, Lot lot)
        {
            // an der Wand: Tonnen, Säcke, Kisten in kleinen Haufen
            int heaps = Mathf.Max(1, Mathf.RoundToInt(L / 16f));
            for (int h = 0; h < heaps; h++)
            {
                float u = rng.Range(1.5f, L - 1.5f);
                int n = rng.Range(1, 5);
                for (int k = 0; k < n; k++)
                {
                    string name = k == 0 && rng.Chance(0.5f) ? "Muelltonne" : Small[rng.Range(0, Small.Length)];
                    w.Prop(name, u + rng.Range(-1.4f, 1.4f), g, rng.Range(0.75f, 1.9f), rng.Range(0f, 360f), rng.Range(0.9f, 1.1f));
                }
            }
            // am Bordstein: Hydrant, Schaltkasten, Betonsperren
            if (rng.Chance(0.5f)) w.Prop("Hydrant", rng.Range(2f, L - 2f), g, 2.85f, rng.Range(0f, 360f));
            if (rng.Chance(0.45f)) w.Prop(rng.Chance(0.5f) ? "Schaltkasten A" : "Schaltkasten B", rng.Range(2f, L - 2f), g, 0.45f, 180f);
            if (rng.Chance(0.25f))
            {
                float u = rng.Range(3f, L - 6f);
                int n = rng.Range(2, 4);
                for (int k = 0; k < n; k++) w.Prop(rng.Chance(0.5f) ? "Betonsperre A" : "Betonsperre B", u + k * 1.9f, g, 2.9f + rng.Range(-0.15f, 0.15f), 90f + rng.Range(-8f, 8f));
            }
            if (rng.Chance(0.12f)) w.Prop("Fernsprecher", rng.Range(2f, L - 2f), g, 0.5f, 180f);
            if (rng.Chance(0.1f)) w.Prop("Generator", rng.Range(2f, L - 2f), g, 1.4f, rng.Range(0f, 360f));
            if (rng.Chance(0.15f)) w.Prop("Sackkarre", rng.Range(2f, L - 2f), g, 0.7f, rng.Range(150f, 210f));
        }
    }
}
