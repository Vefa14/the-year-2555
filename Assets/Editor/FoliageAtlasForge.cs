using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Y2555.Core;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Komponiert aus gescannten Einzelblättern (ambientCG, CC0) die Pflanzen-Atlanten des Spiels:
    /// Zweige für Baumkronen, Bodenpflanzen (Gras, Farn, Kräuter, Blüten) und einen kachelbaren Efeuteppich.
    /// Jede Karte entsteht mit Farbe, Deckkraft und Normale; überlappende Blätter werfen einen Schatten aufeinander.
    /// </summary>
    public static class FoliageAtlasForge
    {
        public const int Tile = 512;
        public const int Grid = 4;
        public const int Size = Tile * Grid;

        // Kachelplätze im Laubatlas
        public const int TOak = 0, TBeech = 2, TBirch = 4, TMaple = 6, TAutumn = 7, TConifer = 8, TPine = 10, TIvy = 12, TJungle = 14;
        // Kachelplätze im Bodenatlas
        public const int GLawn = 0, GTall = 2, GSeed = 4, GDry = 5, GWild = 6, GFern = 7, GDandelion = 9, GHerb = 10, GFlowerYellow = 11, GFlowerWhite = 12, GReed = 13, GLitter = 14, GFlowerViolet = 15;

        class Source
        {
            public int w, h;
            public Color32[] color, normal;
            public byte[] alpha;
            public List<RectInt> sprites = new List<RectInt>();
        }

        class Canvas
        {
            public int w, h;
            public float[] r, g, b, a, nx, ny;
            public Canvas(int w, int h)
            {
                this.w = w; this.h = h;
                int n = w * h;
                r = new float[n]; g = new float[n]; b = new float[n]; a = new float[n]; nx = new float[n]; ny = new float[n];
            }
        }

        static readonly Dictionary<string, Source> sources = new Dictionary<string, Source>();

        static Source Load(string id)
        {
            if (sources.TryGetValue(id, out var s)) return s;
            s = new Source();
            s.color = PbrForge.RawPixels(id, "Color", false, out s.w, out s.h);
            if (s.color == null) { Forge.Fail("Blattquelle fehlt: " + id); return null; }
            var op = PbrForge.RawPixels(id, "Opacity", true, out int ow, out int oh);
            s.normal = PbrForge.RawPixels(id, "NormalGL", true, out int nw, out int nh);
            s.alpha = new byte[s.w * s.h];
            for (int i = 0; i < s.alpha.Length; i++) s.alpha[i] = op != null && ow == s.w ? op[i].r : (byte)255;
            if (s.normal != null && nw != s.w) s.normal = null;
            FindSprites(s);
            if (id == "LeafSet026")
            {
                var split = new List<RectInt>();
                foreach (var r in s.sprites)
                {
                    if (r.width > r.height * 4) { int w3 = r.width / 3; for (int k = 0; k < 3; k++) split.Add(new RectInt(r.x + k * w3, r.y, w3, r.height)); }
                    else split.Add(r);
                }
                s.sprites = split;
            }
            sources[id] = s;
            return s;
        }

        /// <summary>Zusammenhängende Flächen der Deckkraft finden – jedes Blatt wird ein Ausschnitt.</summary>
        static void FindSprites(Source s)
        {
            const int k = 4;
            int mw = s.w / k, mh = s.h / k;
            var mask = new bool[mw * mh];
            for (int y = 0; y < mh; y++)
            for (int x = 0; x < mw; x++)
                mask[y * mw + x] = s.alpha[(y * k + k / 2) * s.w + x * k + k / 2] > 90;
            // Lücken schließen, damit dünne Halme nicht zerfallen
            var grown = new bool[mw * mh];
            for (int y = 1; y < mh - 1; y++)
            for (int x = 1; x < mw - 1; x++)
            {
                bool any = false;
                for (int dy = -1; dy <= 1 && !any; dy++)
                for (int dx = -1; dx <= 1 && !any; dx++)
                    any = mask[(y + dy) * mw + x + dx];
                grown[y * mw + x] = any;
            }
            var seen = new bool[mw * mh];
            var stack = new Stack<int>();
            var found = new List<RectInt>();
            for (int i = 0; i < grown.Length; i++)
            {
                if (!grown[i] || seen[i]) continue;
                int minX = mw, minY = mh, maxX = 0, maxY = 0, area = 0;
                stack.Push(i); seen[i] = true;
                while (stack.Count > 0)
                {
                    int c = stack.Pop();
                    int cx = c % mw, cy = c / mw;
                    area++;
                    if (cx < minX) minX = cx; if (cx > maxX) maxX = cx;
                    if (cy < minY) minY = cy; if (cy > maxY) maxY = cy;
                    for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = cx + dx, ny = cy + dy;
                        if (nx < 0 || ny < 0 || nx >= mw || ny >= mh) continue;
                        int ni = ny * mw + nx;
                        if (grown[ni] && !seen[ni]) { seen[ni] = true; stack.Push(ni); }
                    }
                }
                int bw = (maxX - minX + 1) * k, bh = (maxY - minY + 1) * k;
                if (Mathf.Max(bw, bh) < s.w * 0.07f || area < 60) continue;
                found.Add(new RectInt(Mathf.Max(minX * k - 2, 0), Mathf.Max(minY * k - 2, 0), Mathf.Min(bw + 4, s.w), Mathf.Min(bh + 4, s.h)));
            }
            found.Sort((p, q) => p.y != q.y ? q.y.CompareTo(p.y) : p.x.CompareTo(q.x));
            s.sprites = found;
        }

        public enum Base { Bottom, Top, Left, Right, Center }

        /// <summary>
        /// Stempelt ein Blatt. pos: Ansatzpunkt im Zielbild, dir: Richtung zur Blattspitze, length: Länge in Pixeln.
        /// </summary>
        static void Stamp(Canvas c, RectInt clip, Source src, RectInt sp, Base anchor, Vector2 pos, Vector2 dir, float length, Color tint, bool flip, float shadow, Vector2 tilt, bool wrap = false, float grey = 0f, float widthScale = 1f)
        {
            dir.Normalize();
            Vector2 right = new Vector2(dir.y, -dir.x);
            // Quellachsen: wohin zeigt die Spitze im Quellbild, wo sitzt der Ansatz
            Vector2 sUp, sPivot;
            float sLen;
            switch (anchor)
            {
                case Base.Top: sUp = Vector2.down; sPivot = new Vector2(sp.x + sp.width * 0.5f, sp.yMax); sLen = sp.height; break;
                case Base.Left: sUp = Vector2.right; sPivot = new Vector2(sp.x, sp.y + sp.height * 0.5f); sLen = sp.width; break;
                case Base.Right: sUp = Vector2.left; sPivot = new Vector2(sp.xMax, sp.y + sp.height * 0.5f); sLen = sp.width; break;
                case Base.Center: sUp = Vector2.up; sPivot = new Vector2(sp.x + sp.width * 0.5f, sp.y + sp.height * 0.5f); sLen = sp.height; break;
                default: sUp = Vector2.up; sPivot = new Vector2(sp.x + sp.width * 0.5f, sp.y); sLen = sp.height; break;
            }
            Vector2 sRight = new Vector2(sUp.y, -sUp.x);
            float scale = length / sLen;                 // Zielpixel je Quellpixel
            float reach = Mathf.Sqrt(sp.width * sp.width + sp.height * sp.height) * scale + 6f;
            float f = (flip ? -1f : 1f) / Mathf.Max(widthScale, 0.05f);
            int x0 = Mathf.FloorToInt(pos.x - reach), x1 = Mathf.CeilToInt(pos.x + reach);
            int y0 = Mathf.FloorToInt(pos.y - reach), y1 = Mathf.CeilToInt(pos.y + reach);
            Vector2 shOff = new Vector2(3.5f, -4.5f) * Mathf.Clamp(length / 90f, 0.5f, 1.6f);
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int tx = x, ty = y;
                if (wrap) { tx = ((x - clip.x) % clip.width + clip.width) % clip.width + clip.x; ty = ((y - clip.y) % clip.height + clip.height) % clip.height + clip.y; }
                else if (x < clip.x || y < clip.y || x >= clip.xMax || y >= clip.yMax) continue;
                int di = ty * c.w + tx;
                // Schatten des Blatts auf dem, was schon da ist
                if (shadow > 0f && c.a[di] > 0.02f)
                {
                    float sa = SampleAlpha(src, sp, sPivot, sUp, sRight, x + 0.5f - pos.x - shOff.x, y + 0.5f - pos.y - shOff.y, dir, right, scale, f);
                    if (sa > 0.01f) { float k = 1f - shadow * sa; c.r[di] *= k; c.g[di] *= k; c.b[di] *= k; }
                }
                float dx = x + 0.5f - pos.x, dy = y + 0.5f - pos.y;
                float lv = (dx * dir.x + dy * dir.y) / scale, lu = (dx * right.x + dy * right.y) / scale * f;
                float sx = sPivot.x + sRight.x * lu + sUp.x * lv, sy = sPivot.y + sRight.y * lu + sUp.y * lv;
                if (sx < sp.x || sy < sp.y || sx >= sp.xMax - 1 || sy >= sp.yMax - 1) continue;
                int ix = (int)sx, iy = (int)sy;
                float fx = sx - ix, fy = sy - iy;
                int i00 = iy * src.w + ix, i10 = i00 + 1, i01 = i00 + src.w, i11 = i01 + 1;
                float w00 = (1 - fx) * (1 - fy), w10 = fx * (1 - fy), w01 = (1 - fx) * fy, w11 = fx * fy;
                float a = (src.alpha[i00] * w00 + src.alpha[i10] * w10 + src.alpha[i01] * w01 + src.alpha[i11] * w11) / 255f;
                a = Mathf.Clamp01((a - 0.35f) * 2.6f);
                if (a <= 0.003f) continue;
                float cr = (src.color[i00].r * w00 + src.color[i10].r * w10 + src.color[i01].r * w01 + src.color[i11].r * w11) / 255f;
                float cg = (src.color[i00].g * w00 + src.color[i10].g * w10 + src.color[i01].g * w01 + src.color[i11].g * w11) / 255f;
                float cb = (src.color[i00].b * w00 + src.color[i10].b * w10 + src.color[i01].b * w01 + src.color[i11].b * w11) / 255f;
                if (grey > 0f) { float l = cr * 0.3f + cg * 0.5f + cb * 0.2f; cr = Mathf.Lerp(cr, l, grey); cg = Mathf.Lerp(cg, l, grey); cb = Mathf.Lerp(cb, l, grey); }
                cr *= tint.r; cg *= tint.g; cb *= tint.b;
                float nxs = 0f, nys = 0f;
                if (src.normal != null)
                {
                    nxs = (src.normal[i00].r * w00 + src.normal[i10].r * w10 + src.normal[i01].r * w01 + src.normal[i11].r * w11) / 127.5f - 1f;
                    nys = (src.normal[i00].g * w00 + src.normal[i10].g * w10 + src.normal[i01].g * w01 + src.normal[i11].g * w11) / 127.5f - 1f;
                }
                // Quellnormale in die Lage des gestempelten Blatts drehen
                float su = nxs * sRight.x + nys * sRight.y, sv = nxs * sUp.x + nys * sUp.y;
                float dnx = su * f * right.x + sv * dir.x + tilt.x, dny = su * f * right.y + sv * dir.y + tilt.y;
                c.r[di] = Mathf.Lerp(c.r[di], cr, a);
                c.g[di] = Mathf.Lerp(c.g[di], cg, a);
                c.b[di] = Mathf.Lerp(c.b[di], cb, a);
                c.nx[di] = Mathf.Lerp(c.nx[di], dnx, a);
                c.ny[di] = Mathf.Lerp(c.ny[di], dny, a);
                c.a[di] = Mathf.Max(c.a[di], a);
            }
        }

        static float SampleAlpha(Source src, RectInt sp, Vector2 sPivot, Vector2 sUp, Vector2 sRight, float dx, float dy, Vector2 dir, Vector2 right, float scale, float f)
        {
            float lv = (dx * dir.x + dy * dir.y) / scale, lu = (dx * right.x + dy * right.y) / scale * f;
            float sx = sPivot.x + sRight.x * lu + sUp.x * lv, sy = sPivot.y + sRight.y * lu + sUp.y * lv;
            if (sx < sp.x || sy < sp.y || sx >= sp.xMax || sy >= sp.yMax) return 0f;
            return Mathf.Clamp01((src.alpha[(int)sy * src.w + (int)sx] / 255f - 0.35f) * 2.6f);
        }

        /// <summary>Zweig oder Halm als verjüngte Linie mit runder Schattierung.</summary>
        static void Line(Canvas c, RectInt clip, Vector2 p0, Vector2 p1, float r0, float r1, Color col, bool wrap = false)
        {
            float reach = Mathf.Max(r0, r1) + 2f;
            int x0 = Mathf.FloorToInt(Mathf.Min(p0.x, p1.x) - reach), x1 = Mathf.CeilToInt(Mathf.Max(p0.x, p1.x) + reach);
            int y0 = Mathf.FloorToInt(Mathf.Min(p0.y, p1.y) - reach), y1 = Mathf.CeilToInt(Mathf.Max(p0.y, p1.y) + reach);
            Vector2 d = p1 - p0;
            float len2 = Mathf.Max(d.sqrMagnitude, 1e-4f);
            Vector2 n = new Vector2(-d.y, d.x).normalized;
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int tx = x, ty = y;
                if (wrap) { tx = ((x - clip.x) % clip.width + clip.width) % clip.width + clip.x; ty = ((y - clip.y) % clip.height + clip.height) % clip.height + clip.y; }
                else if (x < clip.x || y < clip.y || x >= clip.xMax || y >= clip.yMax) continue;
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float t = Mathf.Clamp01(Vector2.Dot(p - p0, d) / len2);
                float rad = Mathf.Lerp(r0, r1, t);
                Vector2 off = p - (p0 + d * t);
                float dist = off.magnitude;
                float a = Mathf.Clamp01(rad - dist + 0.6f);
                if (a <= 0f) continue;
                float side = Vector2.Dot(off, n) / Mathf.Max(rad, 0.5f);
                float shade = 0.75f + 0.25f * Mathf.Sqrt(Mathf.Clamp01(1f - side * side)) - side * 0.12f;
                int di = ty * c.w + tx;
                c.r[di] = Mathf.Lerp(c.r[di], col.r * shade, a);
                c.g[di] = Mathf.Lerp(c.g[di], col.g * shade, a);
                c.b[di] = Mathf.Lerp(c.b[di], col.b * shade, a);
                c.nx[di] = Mathf.Lerp(c.nx[di], n.x * side * 0.8f, a);
                c.ny[di] = Mathf.Lerp(c.ny[di], n.y * side * 0.8f, a);
                c.a[di] = Mathf.Max(c.a[di], a);
            }
        }

        static RectInt TileRect(int index) => new RectInt((index % Grid) * Tile, (Grid - 1 - index / Grid) * Tile, Tile, Tile);

        /// <summary>UV-Rechteck (x, y, Breite, Höhe) einer Kachel.</summary>
        public static Vector4 TileUV(int index)
        {
            var r = TileRect(index);
            const float pad = 2f;
            return new Vector4((r.x + pad) / Size, (r.y + pad) / Size, (r.width - 2 * pad) / Size, (r.height - 2 * pad) / Size);
        }

        static Color Vary(ref Rng rng, Color baseTint, float amount)
        {
            float v = 1f + rng.Range(-amount, amount);
            float warm = rng.Range(-amount, amount) * 0.6f;
            return new Color(baseTint.r * v * (1f + warm), baseTint.g * v, baseTint.b * v * (1f - warm), 1f);
        }

        static Vector2 Tilt(ref Rng rng, float amount) => new Vector2(rng.Range(-amount, amount), rng.Range(-amount, amount));

        // ------------------------------------------------------------------ Zweige

        /// <summary>Laubzweig: Ast mit Seitenzweigen und Zweiglein, dicht und wechselständig besetzt; Ansatz unten in der Mitte.</summary>
        static void Branch(Canvas c, int tile, string id, Base anchor, int seed, float leafSize, Color tint, float density = 1f, float greyTwig = 0f)
        {
            var src = Load(id);
            if (src == null || src.sprites.Count == 0) return;
            var clip = TileRect(tile);
            var rng = new Rng(seed);
            Vector2 origin = new Vector2(clip.x + Tile * 0.5f, clip.y + 6f);
            Color twig = new Color(0.2f, 0.15f, 0.1f);
            var twigs = new List<(Vector2 a, Vector2 b, float r0, float r1)>();
            Vector2 p = origin;
            Vector2 d = new Vector2(rng.Range(-0.1f, 0.1f), 1f).normalized;
            int segs = 9;
            float segLen = Tile * 0.8f / segs;
            Vector2 Rot(Vector2 v, float ang) => new Vector2(v.x * Mathf.Cos(ang) - v.y * Mathf.Sin(ang), v.x * Mathf.Sin(ang) + v.y * Mathf.Cos(ang));
            for (int i = 0; i < segs; i++)
            {
                Vector2 q = p + d * segLen;
                float r0 = Mathf.Lerp(5.5f, 1.3f, i / (float)segs), r1 = Mathf.Lerp(5.5f, 1.3f, (i + 1) / (float)segs);
                twigs.Add((p, q, r0, r1));
                if (i >= 1)
                {
                    // Seitenzweig, zur Spitze hin kürzer; er trägt selbst wieder kurze Zweiglein
                    float sideSign = (i % 2 == 0) ? 1f : -1f;
                    Vector2 sd = Rot(d, sideSign * rng.Range(38f, 66f) * Mathf.Deg2Rad);
                    float sl = Tile * rng.Range(0.24f, 0.4f) * (1f - i / (float)segs * 0.55f);
                    Vector2 s0 = q;
                    int parts = 3;
                    for (int k = 0; k < parts; k++)
                    {
                        Vector2 s1 = s0 + sd * (sl / parts) + new Vector2(0, sl * 0.035f);
                        twigs.Add((s0, s1, Mathf.Lerp(2.4f, 1f, k / (float)parts), Mathf.Lerp(2.4f, 1f, (k + 1) / (float)parts)));
                        if (k > 0)
                        {
                            Vector2 td = Rot(sd, ((k % 2 == 0) ? 1f : -1f) * sideSign * rng.Range(35f, 60f) * Mathf.Deg2Rad);
                            twigs.Add((s0, s0 + td * sl * rng.Range(0.22f, 0.36f), 1.2f, 0.7f));
                        }
                        sd = Rot(sd, rng.Range(-0.14f, 0.14f));
                        s0 = s1;
                    }
                }
                d = (d + new Vector2(rng.Range(-0.14f, 0.14f), 0.05f)).normalized;
                p = q;
            }
            foreach (var t in twigs) Line(c, clip, t.a, t.b, t.r0, t.r1, twig);
            // Blätter: untere zuerst, damit die oberen darüber liegen
            var spots = new List<(Vector2 pos, Vector2 dir, float order)>();
            foreach (var t in twigs)
            {
                Vector2 td = (t.b - t.a).normalized;
                float len = (t.b - t.a).magnitude;
                int n = Mathf.Max(1, Mathf.RoundToInt(len / (leafSize * 0.36f) * density));
                for (int i = 0; i < n; i++)
                {
                    float u = (i + rng.Value) / n;
                    float side = rng.Chance(0.5f) ? 1f : -1f;
                    Vector2 ld = Rot(td, side * rng.Range(25f, 80f) * Mathf.Deg2Rad);
                    Vector2 lp = Vector2.Lerp(t.a, t.b, u);
                    if (lp.y - clip.y < Tile * 0.085f) continue;
                    spots.Add((lp, ld, lp.y + rng.Range(-40f, 40f)));
                }
                if (t.r1 < 1.1f) spots.Add((t.b, td, t.b.y + 30f));
            }
            spots.Add((p, d, 1e6f));
            spots.Sort((x, y) => x.order.CompareTo(y.order));
            foreach (var sp0 in spots)
            {
                var sp = src.sprites[rng.Range(0, src.sprites.Count)];
                float size = leafSize * rng.Range(0.72f, 1.2f);
                Stamp(c, clip, src, sp, anchor, sp0.pos, sp0.dir, size, Vary(ref rng, tint, 0.15f), rng.Chance(0.5f), 0.4f, Tilt(ref rng, 0.32f));
            }
        }

        /// <summary>Nadelzweig: Wedel oder Nadelbüschel fächern von einer Achse ab.</summary>
        static void Bough(Canvas c, int tile, string id, Base anchor, int seed, float size, Color tint, int count, float spread, float grey = 0f)
        {
            var src = Load(id);
            if (src == null || src.sprites.Count == 0) return;
            var clip = TileRect(tile);
            var rng = new Rng(seed);
            Vector2 origin = new Vector2(clip.x + Tile * 0.5f, clip.y + 6f);
            Vector2 tip = new Vector2(clip.x + Tile * rng.Range(0.42f, 0.58f), clip.y + Tile * 0.78f);
            Line(c, clip, origin, Vector2.Lerp(origin, tip, 0.55f), 5f, 3f, new Color(0.19f, 0.13f, 0.09f));
            Line(c, clip, Vector2.Lerp(origin, tip, 0.55f), tip, 3f, 1.2f, new Color(0.19f, 0.13f, 0.09f));
            Vector2 axis = (tip - origin).normalized;
            for (int i = 0; i < count; i++)
            {
                float u = Mathf.Pow((i + rng.Value) / count, 0.85f);
                float side = (i % 2 == 0) ? 1f : -1f;
                float ang = side * rng.Range(spread * 0.35f, spread) * Mathf.Deg2Rad * (1f - u * 0.45f);
                Vector2 dir = new Vector2(axis.x * Mathf.Cos(ang) - axis.y * Mathf.Sin(ang), axis.x * Mathf.Sin(ang) + axis.y * Mathf.Cos(ang));
                Vector2 pos = Vector2.Lerp(origin, tip, 0.12f + u * 0.9f);
                var sp = src.sprites[rng.Range(0, src.sprites.Count)];
                Stamp(c, clip, src, sp, anchor, pos, dir, size * rng.Range(0.7f, 1.1f) * (1f - u * 0.35f), Vary(ref rng, tint, 0.12f), rng.Chance(0.5f), 0.3f, Tilt(ref rng, 0.25f), false, grey);
            }
        }

        /// <summary>Efeuranke: hängt von oben herab, Blätter mit der Spitze nach unten.</summary>
        static void IvyStrand(Canvas c, int tile, int seed, Color tint)
        {
            var src = Load("LeafSet017");
            if (src == null || src.sprites.Count == 0) return;
            var clip = TileRect(tile);
            var rng = new Rng(seed);
            for (int strand = 0; strand < 3; strand++)
            {
                Vector2 p = new Vector2(clip.x + Tile * (0.26f + strand * 0.24f) + rng.Range(-18f, 18f), clip.yMax - 4f);
                float length = Tile * rng.Range(0.7f, 0.97f);
                int segs = 9;
                var pts = new List<Vector2> { p };
                for (int i = 0; i < segs; i++)
                {
                    p += new Vector2(rng.Range(-20f, 20f), -length / segs);
                    pts.Add(p);
                }
                for (int i = 0; i < segs; i++) Line(c, clip, pts[i], pts[i + 1], Mathf.Lerp(3f, 1.1f, i / (float)segs), Mathf.Lerp(3f, 1.1f, (i + 1) / (float)segs), new Color(0.2f, 0.16f, 0.1f));
                int leaves = 15;
                for (int i = 0; i < leaves; i++)
                {
                    float u = (i + rng.Value) / leaves;
                    float fi = u * segs;
                    int si = Mathf.Min((int)fi, segs - 1);
                    Vector2 pos = Vector2.Lerp(pts[si], pts[si + 1], fi - si);
                    float ang = ((i % 2 == 0) ? 1f : -1f) * rng.Range(15f, 70f) * Mathf.Deg2Rad;
                    Vector2 dir = new Vector2(Mathf.Sin(ang), -Mathf.Cos(ang));
                    var sp = src.sprites[rng.Range(0, src.sprites.Count)];
                    Stamp(c, clip, src, sp, Base.Top, pos, dir, Tile * rng.Range(0.13f, 0.22f) * (1f - u * 0.3f), Vary(ref rng, tint, 0.16f), rng.Chance(0.5f), 0.45f, Tilt(ref rng, 0.32f));
                }
            }
        }

        // ------------------------------------------------------------------ Bodenpflanzen

        /// <summary>Grasbüschel: viele schmale Halme fächern vom Fuß auf; unten dunkler (Eigenschatten).</summary>
        static void Clump(Canvas c, int tile, string id, Base anchor, int seed, int blades, float minH, float maxH, float fan, Color tint, string seedId = null, int seedHeads = 0, float baseSpread = 0.3f, float bladeWidth = 0.42f)
        {
            var src = Load(id);
            if (src == null || src.sprites.Count == 0) return;
            var clip = TileRect(tile);
            var rng = new Rng(seed);
            var list = new List<(float x, float ang, float h, int head)>();
            for (int i = 0; i < blades; i++) list.Add((rng.Range(-baseSpread, baseSpread), rng.Range(-fan, fan), Mathf.Lerp(minH, maxH, Mathf.Pow(rng.Value, 0.7f)), 0));
            for (int i = 0; i < seedHeads; i++) list.Add((rng.Range(-baseSpread * 0.6f, baseSpread * 0.6f), rng.Range(-fan * 0.45f, fan * 0.45f), rng.Range(0.82f, 0.97f), 1));
            // kürzere Halme liegen vorn
            list.Sort((p, q) => q.h.CompareTo(p.h));
            foreach (var bl in list)
            {
                float lean = bl.ang + bl.x * 40f;
                float a = lean * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                Vector2 pos = new Vector2(clip.x + Tile * (0.5f + bl.x), clip.y + 3f);
                if (bl.head == 1)
                {
                    var hs = Load(seedId);
                    if (hs == null || hs.sprites.Count == 0) continue;
                    Stamp(c, clip, hs, hs.sprites[rng.Range(0, hs.sprites.Count)], Base.Bottom, pos, dir, Tile * bl.h, new Color(0.95f, 0.9f, 0.72f), rng.Chance(0.5f), 0.2f, Tilt(ref rng, 0.15f), false, 0f, 0.7f);
                }
                else
                {
                    var sp = src.sprites[rng.Range(0, src.sprites.Count)];
                    Stamp(c, clip, src, sp, anchor, pos, dir, Tile * bl.h, Vary(ref rng, tint, 0.18f), rng.Chance(0.5f), 0.2f, Tilt(ref rng, 0.22f), false, 0f, bladeWidth * rng.Range(0.75f, 1.25f));
                }
            }
            Ground(c, clip, 0.34f, 0.55f);
        }

        /// <summary>Dunkelt den Fuß einer Pflanze ab (Eigenschatten im Dickicht).</summary>
        static void Ground(Canvas c, RectInt clip, float height, float strength)
        {
            for (int y = clip.y; y < clip.yMax; y++)
            {
                float v = (y - clip.y) / (float)Tile;
                float k = 1f - strength * (1f - Forge.Smooth(0f, height, v));
                for (int x = clip.x; x < clip.xMax; x++)
                {
                    int i = y * c.w + x;
                    c.r[i] *= k; c.g[i] *= k; c.b[i] *= k;
                }
            }
        }

        /// <summary>Farnwedel: gefiedert, von einem Punkt aus überhängend.</summary>
        static void Fern(Canvas c, int tile, int seed, Color tint)
        {
            var src = Load("LeafSet022");
            if (src == null || src.sprites.Count == 0) return;
            var clip = TileRect(tile);
            var rng = new Rng(seed);
            int fronds = 6;
            for (int fidx = 0; fidx < fronds; fidx++)
            {
                float baseAng = Mathf.Lerp(-62f, 62f, (fidx + rng.Value * 0.6f) / fronds) * Mathf.Deg2Rad;
                Vector2 p = new Vector2(clip.x + Tile * 0.5f + rng.Range(-10f, 10f), clip.y + 4f);
                Vector2 d = new Vector2(Mathf.Sin(baseAng), Mathf.Cos(baseAng));
                float length = Tile * rng.Range(0.62f, 0.92f);
                int segs = 16;
                float droop = Mathf.Sign(baseAng) * rng.Range(0.02f, 0.05f);
                for (int i = 0; i < segs; i++)
                {
                    float u = i / (float)segs;
                    Vector2 q = p + d * (length / segs);
                    Line(c, clip, p, q, Mathf.Lerp(2.6f, 0.8f, u), Mathf.Lerp(2.6f, 0.8f, u + 1f / segs), new Color(0.2f, 0.26f, 0.1f));
                    float pinna = Tile * 0.15f * Mathf.Sin(Mathf.Clamp01(u * 1.15f + 0.08f) * Mathf.PI) + 5f;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float ang = side * (72f - u * 22f) * Mathf.Deg2Rad;
                        Vector2 pd = new Vector2(d.x * Mathf.Cos(ang) - d.y * Mathf.Sin(ang), d.x * Mathf.Sin(ang) + d.y * Mathf.Cos(ang));
                        var sp = src.sprites[rng.Range(0, src.sprites.Count)];
                        Stamp(c, clip, src, sp, Base.Bottom, q, pd, pinna * rng.Range(0.85f, 1.1f), Vary(ref rng, tint, 0.1f), side > 0, 0.25f, Tilt(ref rng, 0.18f));
                    }
                    d = new Vector2(d.x + droop, d.y - Mathf.Abs(droop) * 0.9f).normalized;
                    p = q;
                }
            }
            Ground(c, clip, 0.25f, 0.5f);
        }

        /// <summary>Kraut: Blätter an Stielen, vom Fuß ausstrahlend (Löwenzahn, Storchschnabel).</summary>
        static void Herb(Canvas c, int tile, string id, Base anchor, int seed, int leaves, float minLen, float maxLen, float fan, Color tint, bool stalks)
        {
            var src = Load(id);
            if (src == null || src.sprites.Count == 0) return;
            var clip = TileRect(tile);
            var rng = new Rng(seed);
            for (int i = 0; i < leaves; i++)
            {
                float ang = Mathf.Lerp(-fan, fan, (i + rng.Value) / leaves) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Sin(ang), Mathf.Cos(ang));
                Vector2 pos = new Vector2(clip.x + Tile * 0.5f + rng.Range(-14f, 14f), clip.y + 5f);
                float len = Tile * rng.Range(minLen, maxLen);
                var sp = src.sprites[rng.Range(0, src.sprites.Count)];
                if (stalks)
                {
                    Vector2 top = pos + dir * len;
                    Line(c, clip, pos, top, 2.2f, 1.2f, new Color(0.24f, 0.32f, 0.12f));
                    Stamp(c, clip, src, sp, Base.Center, top, dir, Tile * rng.Range(0.2f, 0.3f), Vary(ref rng, tint, 0.14f), rng.Chance(0.5f), 0.35f, Tilt(ref rng, 0.35f));
                }
                else Stamp(c, clip, src, sp, anchor, pos, dir, len, Vary(ref rng, tint, 0.14f), rng.Chance(0.5f), 0.35f, Tilt(ref rng, 0.3f));
            }
            Ground(c, clip, 0.2f, 0.45f);
        }

        /// <summary>Blüten auf Stielen über einem Grasfuß.</summary>
        static void Flowers(Canvas c, int tile, int seed, Color petal, Color heart, int count, float petalLen, int petals)
        {
            var clip = TileRect(tile);
            var rng = new Rng(seed);
            var grass = Load("Foliage006");
            if (grass != null && grass.sprites.Count > 0)
                for (int i = 0; i < 9; i++)
                {
                    float a = rng.Range(-30f, 30f) * Mathf.Deg2Rad;
                    Stamp(c, clip, grass, grass.sprites[rng.Range(0, grass.sprites.Count)], Base.Bottom, new Vector2(clip.x + Tile * rng.Range(0.3f, 0.7f), clip.y + 3f), new Vector2(Mathf.Sin(a), Mathf.Cos(a)), Tile * rng.Range(0.3f, 0.55f), new Color(0.55f, 0.75f, 0.4f), rng.Chance(0.5f), 0.2f, Tilt(ref rng, 0.2f));
                }
            for (int i = 0; i < count; i++)
            {
                float a = rng.Range(-24f, 24f) * Mathf.Deg2Rad;
                Vector2 pos = new Vector2(clip.x + Tile * rng.Range(0.32f, 0.68f), clip.y + 4f);
                Vector2 dir = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                Vector2 top = pos + dir * Tile * rng.Range(0.5f, 0.86f);
                Line(c, clip, pos, top, 2.2f, 1.4f, new Color(0.22f, 0.34f, 0.12f));
                float tiltA = rng.Range(0f, Mathf.PI * 2f);
                for (int p = 0; p < petals; p++)
                {
                    float pa = tiltA + p * Mathf.PI * 2f / petals;
                    Vector2 pd = new Vector2(Mathf.Cos(pa), Mathf.Sin(pa) * 0.62f);
                    Line(c, clip, top + pd * petalLen * 0.2f, top + pd * petalLen, petalLen * 0.2f, petalLen * 0.11f, petal * rng.Range(0.88f, 1.08f));
                }
                Line(c, clip, top - new Vector2(0.5f, 0), top + new Vector2(0.5f, 0), petalLen * 0.24f, petalLen * 0.24f, heart);
            }
            Ground(c, clip, 0.22f, 0.45f);
        }

        /// <summary>Schilf: steife hohe Halme mit Kolben.</summary>
        static void Reed(Canvas c, int tile, int seed)
        {
            var clip = TileRect(tile);
            var rng = new Rng(seed);
            var src = Load("Foliage001");
            if (src == null) return;
            for (int i = 0; i < 13; i++)
            {
                float a = rng.Range(-13f, 13f) * Mathf.Deg2Rad;
                Vector2 pos = new Vector2(clip.x + Tile * rng.Range(0.22f, 0.78f), clip.y + 3f);
                Vector2 dir = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                Stamp(c, clip, src, src.sprites[rng.Range(0, src.sprites.Count)], Base.Bottom, pos, dir, Tile * rng.Range(0.66f, 0.97f), new Color(0.7f, 0.74f, 0.42f), rng.Chance(0.5f), 0.2f, Tilt(ref rng, 0.18f));
                if (i % 3 == 0)
                {
                    Vector2 top = pos + dir * Tile * rng.Range(0.7f, 0.9f);
                    Line(c, clip, pos, top, 2.4f, 1.6f, new Color(0.36f, 0.4f, 0.2f));
                    Line(c, clip, top - dir * Tile * 0.12f, top - dir * Tile * 0.02f, 6.5f, 6f, new Color(0.26f, 0.15f, 0.08f));
                }
            }
            Ground(c, clip, 0.3f, 0.5f);
        }

        /// <summary>Laubstreu: flach liegende, welke Blätter und Zweigstücke (Karte liegt auf dem Boden).</summary>
        static void Litter(Canvas c, int tile, int seed)
        {
            var clip = TileRect(tile);
            var rng = new Rng(seed);
            string[] ids = { "LeafSet027", "LeafSet016", "LeafSet014" };
            for (int i = 0; i < 26; i++)
            {
                Vector2 pos = new Vector2(clip.x + Tile * rng.Range(0.14f, 0.86f), clip.y + Tile * rng.Range(0.14f, 0.86f));
                float dist = Vector2.Distance(pos, new Vector2(clip.x + Tile * 0.5f, clip.y + Tile * 0.5f)) / Tile;
                if (dist > 0.4f) continue;
                float a = rng.Range(0f, Mathf.PI * 2f);
                var src = Load(ids[rng.Range(0, ids.Length)]);
                if (src == null || src.sprites.Count == 0) continue;
                Color tint = Color.Lerp(new Color(0.62f, 0.42f, 0.2f), new Color(0.46f, 0.3f, 0.16f), rng.Value) * rng.Range(0.7f, 1.1f);
                Stamp(c, clip, src, src.sprites[rng.Range(0, src.sprites.Count)], Base.Center, pos, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), Tile * rng.Range(0.12f, 0.2f), tint, rng.Chance(0.5f), 0.4f, Tilt(ref rng, 0.3f), false, 0.75f);
                if (i % 5 == 0)
                {
                    float ta = rng.Range(0f, Mathf.PI * 2f);
                    Line(c, clip, pos, pos + new Vector2(Mathf.Cos(ta), Mathf.Sin(ta)) * Tile * rng.Range(0.08f, 0.18f), 2.2f, 1.2f, new Color(0.2f, 0.14f, 0.09f));
                }
            }
        }

        // ------------------------------------------------------------------ Teppiche (kachelbar)

        /// <summary>Dichter, nahtlos kachelbarer Blattteppich (Efeuwand, Kronendach).</summary>
        static Canvas Carpet(int size, string[] ids, Base anchor, int seed, int count, float minLen, float maxLen, Color tint, bool hanging, float coverage)
        {
            var c = new Canvas(size, size);
            var clip = new RectInt(0, 0, size, size);
            var rng = new Rng(seed);
            // Grund: dunkles Geflecht, damit Lücken nicht leuchten
            for (int i = 0; i < c.a.Length; i++) { c.r[i] = tint.r * 0.12f; c.g[i] = tint.g * 0.16f; c.b[i] = tint.b * 0.08f; }
            for (int i = 0; i < count; i++)
            {
                var src = Load(ids[rng.Range(0, ids.Length)]);
                if (src == null || src.sprites.Count == 0) continue;
                float layer = i / (float)count;
                Vector2 pos = new Vector2(rng.Range(0f, size), rng.Range(0f, size));
                float a = hanging ? rng.Range(-55f, 55f) * Mathf.Deg2Rad : rng.Range(0f, Mathf.PI * 2f);
                Vector2 dir = hanging ? new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) : new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                // untere Lagen dunkler: Tiefe im Blattwerk
                Color t = Vary(ref rng, tint, 0.16f) * Mathf.Lerp(0.5f, 1.05f, layer);
                Stamp(c, clip, src, src.sprites[rng.Range(0, src.sprites.Count)], anchor, pos, dir, rng.Range(minLen, maxLen), t, rng.Chance(0.5f), 0.5f, Tilt(ref rng, 0.34f), true);
            }
            // Deckkraft = Höhe im Blattwerk (für Übergänge an Rändern des Bewuchses)
            for (int i = 0; i < c.a.Length; i++) c.a[i] = Mathf.Lerp(coverage, 1f, c.a[i]);
            return c;
        }

        // ------------------------------------------------------------------ Ausgabe

        /// <summary>Farbe in durchsichtige Bereiche hinein ausdehnen (keine dunklen Säume in den Mip-Stufen).</summary>
        static void Dilate(Canvas c, int passes)
        {
            int n = c.w * c.h;
            var filled = new bool[n];
            for (int i = 0; i < n; i++) filled[i] = c.a[i] > 0.04f;
            var next = new bool[n];
            for (int pass = 0; pass < passes; pass++)
            {
                System.Array.Copy(filled, next, n);
                for (int y = 1; y < c.h - 1; y++)
                for (int x = 1; x < c.w - 1; x++)
                {
                    int i = y * c.w + x;
                    if (filled[i]) continue;
                    float r = 0, g = 0, b = 0, nx = 0, ny = 0; int cnt = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        int j = k == 0 ? i - 1 : (k == 1 ? i + 1 : (k == 2 ? i - c.w : i + c.w));
                        if (!filled[j]) continue;
                        r += c.r[j]; g += c.g[j]; b += c.b[j]; nx += c.nx[j]; ny += c.ny[j]; cnt++;
                    }
                    if (cnt == 0) continue;
                    c.r[i] = r / cnt; c.g[i] = g / cnt; c.b[i] = b / cnt; c.nx[i] = nx / cnt; c.ny[i] = ny / cnt;
                    next[i] = true;
                }
                var tmp = filled; filled = next; next = tmp;
            }
            // was übrig bleibt: mittleres Grün statt Schwarz
            double mr = 0, mg = 0, mb = 0; int m = 0;
            for (int i = 0; i < n; i += 5) if (c.a[i] > 0.5f) { mr += c.r[i]; mg += c.g[i]; mb += c.b[i]; m++; }
            if (m > 0)
                for (int i = 0; i < n; i++)
                    if (!filled[i]) { c.r[i] = (float)(mr / m); c.g[i] = (float)(mg / m); c.b[i] = (float)(mb / m); }
        }

        /// <summary>Belegter Bereich jeder Kachel (x0, y0, x1, y1 in 0..1) – Karten werden darauf zugeschnitten, damit keine leeren Flächen gezeichnet werden.</summary>
        static void SaveBoxes(Canvas c, string name)
        {
            var sb = new System.Text.StringBuilder();
            for (int tile = 0; tile < Grid * Grid; tile++)
            {
                var r = TileRect(tile);
                int x0 = r.xMax, y0 = r.yMax, x1 = r.x, y1 = r.y;
                for (int y = r.y; y < r.yMax; y++)
                for (int x = r.x; x < r.xMax; x++)
                {
                    if (c.a[y * c.w + x] < 0.06f) continue;
                    if (x < x0) x0 = x; if (x > x1) x1 = x;
                    if (y < y0) y0 = y; if (y > y1) y1 = y;
                }
                if (x1 < x0) { x0 = r.x; x1 = r.xMax - 1; y0 = r.y; y1 = r.yMax - 1; }
                const float pad = 3f;
                float fx0 = Mathf.Clamp01((x0 - r.x - pad) / Tile), fy0 = Mathf.Clamp01((y0 - r.y - pad) / Tile);
                float fx1 = Mathf.Clamp01((x1 - r.x + 1 + pad) / Tile), fy1 = Mathf.Clamp01((y1 - r.y + 1 + pad) / Tile);
                sb.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:F4} {1:F4} {2:F4} {3:F4}", fx0, fy0, fx1, fy1));
            }
            File.WriteAllText($"{Forge.Textures}/{name}.kacheln.txt", sb.ToString());
        }

        static readonly Dictionary<string, Vector4[]> boxes = new Dictionary<string, Vector4[]>();

        /// <summary>Belegter Bereich einer Kachel im Atlas 'name' (x0, y0, x1, y1 in 0..1 der Kachel).</summary>
        public static Vector4 TileBox(string name, int tile)
        {
            if (!boxes.TryGetValue(name, out var arr))
            {
                arr = new Vector4[Grid * Grid];
                for (int i = 0; i < arr.Length; i++) arr[i] = new Vector4(0, 0, 1, 1);
                string path = $"{Forge.Textures}/{name}.kacheln.txt";
                if (File.Exists(path))
                {
                    var lines = File.ReadAllLines(path);
                    for (int i = 0; i < arr.Length && i < lines.Length; i++)
                    {
                        var p = lines[i].Split(' ');
                        if (p.Length == 4)
                            arr[i] = new Vector4(float.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture),
                                float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[3], System.Globalization.CultureInfo.InvariantCulture));
                    }
                }
                boxes[name] = arr;
            }
            return arr[Mathf.Clamp(tile, 0, arr.Length - 1)];
        }

        static void Save(Canvas c, string name, bool alpha, bool tiling, float normalStrength = 1f)
        {
            if (!tiling) SaveBoxes(c, name);
            if (!tiling) Dilate(c, 24);
            var col = new Color32[c.w * c.h];
            var nrm = new Color32[c.w * c.h];
            for (int i = 0; i < col.Length; i++)
            {
                col[i] = new Color32((byte)(Mathf.Clamp01(c.r[i]) * 255f), (byte)(Mathf.Clamp01(c.g[i]) * 255f), (byte)(Mathf.Clamp01(c.b[i]) * 255f), (byte)(Mathf.Clamp01(c.a[i]) * 255f));
                float nx = Mathf.Clamp(c.nx[i] * normalStrength, -0.9f, 0.9f), ny = Mathf.Clamp(c.ny[i] * normalStrength, -0.9f, 0.9f);
                float nz = Mathf.Sqrt(Mathf.Max(0.02f, 1f - nx * nx - ny * ny));
                float inv = 1f / Mathf.Sqrt(nx * nx + ny * ny + nz * nz);
                nrm[i] = new Color32((byte)((nx * inv * 0.5f + 0.5f) * 255f), (byte)((ny * inv * 0.5f + 0.5f) * 255f), (byte)((nz * inv * 0.5f + 0.5f) * 255f), 255);
            }
            var t = new Texture2D(c.w, c.h, TextureFormat.RGBA32, false);
            t.SetPixels32(col); t.Apply();
            string path = $"{Forge.Textures}/{name}.png";
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            var tn = new Texture2D(c.w, c.h, TextureFormat.RGBA32, false, true);
            tn.SetPixels32(nrm); tn.Apply();
            string npath = $"{Forge.Textures}/{name}_N.png";
            File.WriteAllBytes(npath, tn.EncodeToPNG());
            Object.DestroyImmediate(tn);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(npath, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = true;
            imp.alphaSource = TextureImporterAlphaSource.FromInput;
            imp.alphaIsTransparency = false;
            imp.mipMapsPreserveCoverage = alpha && !tiling;
            imp.alphaTestReferenceValue = 0.38f;
            imp.wrapMode = tiling ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            imp.maxTextureSize = 2048;
            imp.anisoLevel = 4;
            imp.mipmapEnabled = true;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
            var impN = (TextureImporter)AssetImporter.GetAtPath(npath);
            impN.textureType = TextureImporterType.NormalMap;
            impN.wrapMode = tiling ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            impN.maxTextureSize = 2048;
            impN.anisoLevel = 4;
            impN.mipmapEnabled = true;
            impN.textureCompression = TextureImporterCompression.Compressed;
            impN.SaveAndReimport();
        }

        static bool Exists(string name) => File.Exists($"{Forge.Textures}/{name}.png") && File.Exists($"{Forge.Textures}/{name}_N.png");

        [MenuItem("Y2555/Pflanzen-Atlanten komponieren")]
        public static void BuildAllForced() => BuildAll(true);

        public static void BuildAll() => BuildAll(false);

        public static void BuildAll(bool force)
        {
            if (!Directory.Exists(PbrForge.Source + "/LeafSet014"))
            {
                if (!Exists("Laubatlas")) Forge.Fail("Blattquellen fehlen (Tools/fetch_ambientcg.py) – Pflanzen-Atlanten können nicht erzeugt werden");
                return;
            }
            Forge.EnsureFolder(Forge.Textures);
            if (force || !Exists("Laubatlas"))
            {
                var c = new Canvas(Size, Size);
                Color fresh = new Color(0.82f, 0.9f, 0.7f);
                Branch(c, TOak, "LeafSet016", Base.Bottom, 11, 60f, fresh);
                Branch(c, TOak + 1, "LeafSet016", Base.Bottom, 12, 56f, fresh, 1.1f);
                Branch(c, TBeech, "LeafSet014", Base.Bottom, 21, 56f, new Color(0.78f, 0.86f, 0.7f));
                Branch(c, TBeech + 1, "LeafSet014", Base.Bottom, 22, 52f, new Color(0.78f, 0.86f, 0.7f), 1.1f);
                Branch(c, TBirch, "LeafSet024", Base.Bottom, 31, 44f, new Color(0.84f, 0.92f, 0.78f), 1.1f);
                Branch(c, TBirch + 1, "LeafSet024", Base.Bottom, 32, 40f, new Color(0.84f, 0.92f, 0.78f), 1.15f);
                Branch(c, TMaple, "LeafSet010", Base.Bottom, 41, 78f, new Color(0.8f, 0.86f, 0.78f), 0.85f);
                Branch(c, TAutumn, "LeafSet027", Base.Bottom, 51, 72f, new Color(1f, 0.94f, 0.9f), 0.9f);
                Bough(c, TConifer, "LeafSet019", Base.Right, 61, 230f, new Color(0.85f, 0.95f, 0.85f), 13, 62f);
                Bough(c, TConifer + 1, "LeafSet019", Base.Right, 62, 210f, new Color(0.85f, 0.95f, 0.85f), 15, 70f);
                Bough(c, TPine, "PineNeedles001", Base.Right, 71, 150f, new Color(0.34f, 0.58f, 0.3f), 64, 78f, 1f);
                Bough(c, TPine + 1, "PineNeedles001", Base.Right, 72, 138f, new Color(0.34f, 0.58f, 0.3f), 76, 84f, 1f);
                IvyStrand(c, TIvy, 81, new Color(0.62f, 0.78f, 0.6f));
                IvyStrand(c, TIvy + 1, 82, new Color(0.62f, 0.78f, 0.6f));
                Branch(c, TJungle, "LeafSet022", Base.Bottom, 91, 76f, new Color(0.7f, 0.8f, 0.62f), 0.95f);
                Branch(c, TJungle + 1, "LeafSet022", Base.Bottom, 92, 70f, new Color(0.7f, 0.8f, 0.62f), 1.05f);
                Save(c, "Laubatlas", true, false);
            }
            if (force || !Exists("Bodenatlas"))
            {
                var c = new Canvas(Size, Size);
                Color lawn = new Color(0.78f, 0.9f, 0.62f);
                Clump(c, GLawn, "Foliage006", Base.Bottom, 101, 80, 0.38f, 0.8f, 32f, lawn, null, 0, 0.34f, 0.5f);
                Clump(c, GLawn + 1, "Foliage001", Base.Bottom, 102, 70, 0.4f, 0.86f, 34f, new Color(0.72f, 0.86f, 0.6f), null, 0, 0.34f, 0.36f);
                Clump(c, GTall, "Foliage001", Base.Bottom, 103, 54, 0.55f, 0.98f, 22f, new Color(0.74f, 0.86f, 0.58f), null, 0, 0.3f, 0.36f);
                Clump(c, GTall + 1, "Foliage006", Base.Bottom, 104, 62, 0.55f, 0.98f, 20f, lawn, null, 0, 0.3f, 0.5f);
                Clump(c, GSeed, "Foliage001", Base.Bottom, 105, 40, 0.36f, 0.74f, 26f, new Color(0.76f, 0.84f, 0.56f), "Foliage002", 6, 0.3f, 0.36f);
                Clump(c, GDry, "Foliage001", Base.Bottom, 106, 56, 0.4f, 0.92f, 30f, new Color(1.25f, 1.05f, 0.62f), "Foliage002", 4, 0.3f, 0.34f);
                Clump(c, GWild, "Foliage003", Base.Bottom, 107, 7, 0.6f, 0.96f, 24f, new Color(0.95f, 1f, 0.85f), null, 0, 0.26f);
                Fern(c, GFern, 108, new Color(0.62f, 0.8f, 0.52f));
                Fern(c, GFern + 1, 109, new Color(0.58f, 0.76f, 0.5f));
                Herb(c, GDandelion, "LeafSet026", Base.Right, 110, 9, 0.5f, 0.82f, 76f, new Color(0.8f, 0.9f, 0.7f), false);
                Herb(c, GHerb, "LeafSet025", Base.Center, 111, 8, 0.3f, 0.72f, 60f, new Color(0.78f, 0.9f, 0.72f), true);
                Flowers(c, GFlowerYellow, 112, new Color(0.98f, 0.8f, 0.1f), new Color(0.8f, 0.5f, 0.06f), 5, 22f, 12);
                Flowers(c, GFlowerWhite, 113, new Color(0.96f, 0.96f, 0.9f), new Color(0.95f, 0.78f, 0.15f), 6, 19f, 9);
                Reed(c, GReed, 114);
                Litter(c, GLitter, 115);
                Flowers(c, GFlowerViolet, 116, new Color(0.62f, 0.4f, 0.9f), new Color(0.95f, 0.85f, 0.3f), 7, 16f, 6);
                Save(c, "Bodenatlas", true, false);
            }
            if (force || !Exists("Efeuwand"))
                Save(Carpet(1024, new[] { "LeafSet017" }, Base.Top, 201, 520, 70f, 128f, new Color(0.56f, 0.74f, 0.54f), true, 0f), "Efeuwand", true, true, 1.2f);
            if (force || !Exists("Kronendach"))
                Save(Carpet(1024, new[] { "LeafSet014", "LeafSet016", "LeafSet024" }, Base.Bottom, 202, 620, 60f, 110f, new Color(0.74f, 0.86f, 0.64f), false, 0f), "Kronendach", true, true, 1.2f);
            if (force || !Exists("Nadeldach"))
                Save(Carpet(1024, new[] { "LeafSet019" }, Base.Right, 203, 300, 200f, 330f, new Color(0.8f, 0.92f, 0.8f), false, 0f), "Nadeldach", true, true, 1.2f);
            sources.Clear();
            boxes.Clear();
            AssetDatabase.SaveAssets();
            Forge.Log("Pflanzen-Atlanten komponiert");
        }
    }
}
