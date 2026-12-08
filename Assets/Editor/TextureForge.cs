using UnityEditor;
using UnityEngine;
using Y2555.Core;

namespace Y2555.EditorTools
{
    /// <summary>Erzeugt alle prozeduralen Texturen (Rauschen, Blattwerk, Partikel).</summary>
    public static class TextureForge
    {
        // ------------------------------------------------------------ kachelbares Rauschen

        static int Mod(int a, int n) => ((a % n) + n) % n;

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 2147483647);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        static float Perlin(float x, float y, int period, int seed)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float xf = x - xi, yf = y - yi;
            float u = xf * xf * xf * (xf * (xf * 6f - 15f) + 10f);
            float v = yf * yf * yf * (yf * (yf * 6f - 15f) + 10f);
            float G(int ix, int iy, float dx, float dy)
            {
                float a = Hash(Mod(ix, period), Mod(iy, period), seed) * Mathf.PI * 2f;
                return Mathf.Cos(a) * dx + Mathf.Sin(a) * dy;
            }
            float n00 = G(xi, yi, xf, yf), n10 = G(xi + 1, yi, xf - 1f, yf);
            float n01 = G(xi, yi + 1, xf, yf - 1f), n11 = G(xi + 1, yi + 1, xf - 1f, yf - 1f);
            return Mathf.Lerp(Mathf.Lerp(n00, n10, u), Mathf.Lerp(n01, n11, u), v) * 0.7071f + 0.5f;
        }

        public static float Fbm(float u, float v, int basePeriod, int octaves, int seed, float gain = 0.5f)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            int period = basePeriod;
            for (int o = 0; o < octaves; o++)
            {
                sum += amp * Perlin(u * period, v * period, period, seed + o * 17);
                norm += amp;
                amp *= gain;
                period *= 2;
            }
            return sum / norm;
        }

        public static float Worley(float u, float v, int period, int seed)
        {
            float x = u * period, y = v * period;
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float best = 9f;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int cx = xi + dx, cy = yi + dy;
                float px = cx + Hash(Mod(cx, period), Mod(cy, period), seed);
                float py = cy + Hash(Mod(cx, period), Mod(cy, period), seed + 91);
                float d = (px - x) * (px - x) + (py - y) * (py - y);
                if (d < best) best = d;
            }
            return Mathf.Clamp01(1f - Mathf.Sqrt(best));
        }

        public static void BuildNoise()
        {
            const int size = 512;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                float r = Fbm(u, v, 4, 6, 11);
                r = Mathf.Clamp01((r - 0.5f) * 2.1f + 0.5f);
                float g = Worley(u, v, 8, 23) * 0.65f + Worley(u, v, 19, 57) * 0.35f;
                float b = Fbm(u, v, 32, 4, 71);
                b = Mathf.Clamp01((b - 0.5f) * 2.4f + 0.5f);
                float a = Fbm(u, v, 2, 4, 5);
                a = Forge.Smooth(0.36f, 0.66f, a);
                px[y * size + x] = new Color(r, g, b, a);
            }
            tex.SetPixels(px);
            tex.Apply();
            Forge.SavePng(tex, "Rauschen", true, true);
        }

        // ------------------------------------------------------------ Blattwerk

        static void StampLeaf(Color[] px, int size, Vector2 pos, float angle, float len, float width, float shade)
        {
            float ca = Mathf.Cos(angle), sa = Mathf.Sin(angle);
            int r = Mathf.CeilToInt(len);
            int cx = Mathf.RoundToInt(pos.x), cy = Mathf.RoundToInt(pos.y);
            for (int y = cy - r; y <= cy + r; y++)
            for (int x = cx - r; x <= cx + r; x++)
            {
                if (x < 1 || y < 1 || x >= size - 1 || y >= size - 1) continue;
                float dx = x - pos.x, dy = y - pos.y;
                float lx = (dx * ca + dy * sa) / len;       // 0..1 entlang des Blatts
                float ly = (-dx * sa + dy * ca) / width;
                if (lx < 0f || lx > 1f) continue;
                float profile = Mathf.Pow(Mathf.Sin(lx * Mathf.PI), 0.75f) * (1f - lx * 0.35f);
                float edge = profile - Mathf.Abs(ly);
                if (edge <= 0f) continue;
                float a = Mathf.Clamp01(edge * width * 1.2f);
                float rib = Mathf.Exp(-ly * ly * 60f) * 0.25f;
                float grad = 0.55f + 0.45f * lx;
                int i = y * size + x;
                Color c = px[i];
                if (a >= c.a * 0.6f)
                {
                    c.r = shade;
                    c.g = Mathf.Clamp01(grad + rib - Mathf.Abs(ly) * 0.25f);
                    c.b = lx;
                }
                c.a = Mathf.Max(c.a, a);
                px[i] = c;
            }
        }

        static void Dilate(Color[] px, int size, int passes)
        {
            // Farbe in transparente Nachbarn ziehen, damit Mipmaps keine dunklen Ränder bekommen
            for (int p = 0; p < passes; p++)
            {
                var src = (Color[])px.Clone();
                for (int y = 1; y < size - 1; y++)
                for (int x = 1; x < size - 1; x++)
                {
                    int i = y * size + x;
                    if (src[i].a > 0.01f) continue;
                    Color sum = Color.clear; int n = 0;
                    for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        Color c = src[(y + dy) * size + x + dx];
                        if (c.a > 0.01f || c.r + c.g > 0.01f) { sum += c; n++; }
                    }
                    if (n > 0) { sum /= n; px[i] = new Color(sum.r, sum.g, sum.b, 0f); }
                }
            }
        }

        public static void BuildLeaves()
        {
            const int size = 512;
            // Büschel: Blätter strahlen aus der Mitte
            {
                var px = new Color[size * size];
                var rng = new Rng(77);
                for (int i = 0; i < 130; i++)
                {
                    Vector2 c = new Vector2(size / 2f, size / 2f) + rng.InCircle * size * 0.34f;
                    float ang = Mathf.Atan2(c.y - size / 2f, c.x - size / 2f) + rng.Range(-1.0f, 1.0f);
                    float len = rng.Range(38f, 78f);
                    StampLeaf(px, size, c, ang, len, len * rng.Range(0.2f, 0.34f), rng.Range(0.45f, 1f));
                }
                Dilate(px, size, 6);
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
                tex.SetPixels(px); tex.Apply();
                Forge.SavePng(tex, "Blattwerk", true, true, TextureWrapMode.Clamp, 512);
            }
            // Hängende Ranke: Blätter entlang einer senkrechten Achse
            {
                var px = new Color[size * size];
                var rng = new Rng(131);
                for (int i = 0; i < 90; i++)
                {
                    float t = rng.Value;
                    float sway = Mathf.Sin(t * 9f) * 26f;
                    Vector2 c = new Vector2(size / 2f + sway + rng.Range(-40f, 40f), t * size * 0.94f + 12f);
                    float ang = -Mathf.PI / 2f + rng.Range(-1.3f, 1.3f);
                    float len = rng.Range(30f, 62f);
                    StampLeaf(px, size, c, ang, len, len * rng.Range(0.22f, 0.36f), rng.Range(0.4f, 1f));
                }
                Dilate(px, size, 6);
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
                tex.SetPixels(px); tex.Apply();
                Forge.SavePng(tex, "Ranke", true, true, TextureWrapMode.Clamp, 512);
            }
            // Grasbüschel: Halme von unten
            {
                var px = new Color[size * size];
                var rng = new Rng(9);
                for (int i = 0; i < 70; i++)
                {
                    Vector2 c = new Vector2(size / 2f + rng.Range(-190f, 190f), rng.Range(2f, 30f));
                    float ang = Mathf.PI / 2f + rng.Range(-0.45f, 0.45f);
                    float len = rng.Range(200f, 470f);
                    StampLeaf(px, size, c, ang, len, rng.Range(7f, 15f), rng.Range(0.45f, 1f));
                }
                Dilate(px, size, 6);
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
                tex.SetPixels(px); tex.Apply();
                Forge.SavePng(tex, "Gras", true, true, TextureWrapMode.Clamp, 512);
            }
        }

        // ------------------------------------------------------------ Partikel

        public static void BuildParticles()
        {
            const int size = 128;
            // Weicher Punkt
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f) / size, new Vector2(0.5f, 0.5f)) * 2f;
                    float a = Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f);
                    tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
                tex.Apply();
                Forge.SavePng(tex, "PartikelWeich", false, true, TextureWrapMode.Clamp, 128);
            }
            // Rauch/Staub: weicher Punkt mit Rauschen
            {
                const int s2 = 256;
                var tex = new Texture2D(s2, s2, TextureFormat.RGBA32, false, false);
                for (int y = 0; y < s2; y++)
                for (int x = 0; x < s2; x++)
                {
                    float u = (x + 0.5f) / s2, v = (y + 0.5f) / s2;
                    float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
                    float n = Fbm(u, v, 3, 5, 41);
                    float a = Mathf.Clamp01((1f - d) * 1.7f - (1f - n) * 0.95f);
                    a = Forge.Smooth(0f, 1f, a);
                    float shade = 0.7f + 0.3f * Fbm(u, v, 5, 3, 3);
                    tex.SetPixel(x, y, new Color(shade, shade, shade, a));
                }
                tex.Apply();
                Forge.SavePng(tex, "PartikelRauch", false, true, TextureWrapMode.Clamp, 256);
            }
            // Funke/Streifen
            {
                var tex = new Texture2D(size, size / 4, TextureFormat.RGBA32, false, false);
                for (int y = 0; y < size / 4; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size, v = (y + 0.5f) / (size / 4f);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(v - 0.5f) * 2f), 2f) * Mathf.Pow(u, 0.6f) * Mathf.Clamp01((1f - u) * 6f);
                    tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
                tex.Apply();
                Forge.SavePng(tex, "PartikelFunke", false, true, TextureWrapMode.Clamp, 128);
            }
            // Blendstern für Mündungsfeuer und Lichter
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = (new Vector2(x + 0.5f, y + 0.5f) / size - new Vector2(0.5f, 0.5f)) * 2f;
                    float d = p.magnitude;
                    float ang = Mathf.Atan2(p.y, p.x);
                    float rays = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 3f)), 14f) * 0.8f + Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 5f + 0.6f)), 30f) * 0.5f;
                    float a = Mathf.Pow(Mathf.Clamp01(1f - d), 3f) * (0.55f + rays) + Mathf.Pow(Mathf.Clamp01(1f - d * 2.6f), 2f);
                    tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(a)));
                }
                tex.Apply();
                Forge.SavePng(tex, "PartikelBlitz", false, true, TextureWrapMode.Clamp, 128);
            }
        }

        /// <summary>Atlanten für Effekte: je 2 × 2 Spielarten von Rauchballen, Flammen, Mündungsblitzen und Brocken, dazu Brandfleck und Druckring.</summary>
        public static void BuildParticleAtlases()
        {
            const int tile = 256, size = tile * 2;
            // Rauchballen: klumpiger Umriss, innen gewölbt schattiert (hell oben links, dunkel unten rechts)
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
                for (int t = 0; t < 4; t++)
                    for (int y = 0; y < tile; y++)
                    for (int x = 0; x < tile; x++)
                    {
                        float u = (x + 0.5f) / tile, v = (y + 0.5f) / tile;
                        float wu = u + (Fbm(u, v, 3, 3, 90 + t * 7) - 0.5f) * 0.22f, wv = v + (Fbm(u, v, 3, 3, 130 + t * 7) - 0.5f) * 0.22f;
                        float d = Vector2.Distance(new Vector2(wu, wv), new Vector2(0.5f, 0.5f)) * 2f;
                        float n = Fbm(wu, wv, 4, 5, 41 + t * 11);
                        float dens = Mathf.Clamp01((1f - d) * 1.9f - (1f - n) * 1.05f);
                        float a = Forge.Smooth(0f, 0.85f, dens);
                        // Schattierung aus dem Dichtegefälle
                        float e = 2.5f / tile;
                        float nx = Fbm(wu + e, wv, 4, 5, 41 + t * 11) - Fbm(wu - e, wv, 4, 5, 41 + t * 11);
                        float ny = Fbm(wu, wv + e, 4, 5, 41 + t * 11) - Fbm(wu, wv - e, 4, 5, 41 + t * 11);
                        float shade = Mathf.Clamp01(0.62f + (ny - nx) * 9f + (0.5f - d * 0.5f) * 0.25f) * (0.75f + 0.25f * Fbm(u, v, 8, 3, 3 + t));
                        tex.SetPixel((t % 2) * tile + x, (t / 2) * tile + y, new Color(shade, shade, shade, a));
                    }
                tex.Apply();
                Forge.SavePng(tex, "PartikelRauchAtlas", false, true, TextureWrapMode.Clamp, 512);
            }
            // Flammen: nach oben züngelnd, heller Kern
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
                for (int t = 0; t < 4; t++)
                    for (int y = 0; y < tile; y++)
                    for (int x = 0; x < tile; x++)
                    {
                        float u = (x + 0.5f) / tile, v = (y + 0.5f) / tile;
                        float wu = u + (Fbm(u, v * 0.7f, 3, 4, 200 + t * 13) - 0.5f) * 0.3f * v;
                        float cx = (wu - 0.5f) * 2f, cy = (v - 0.42f) * 2f;
                        float body = 1f - Mathf.Sqrt(cx * cx * (1.3f + v * 1.6f) + cy * cy * 0.9f);
                        float n = Fbm(wu, v - 0.1f * t, 4, 5, 300 + t * 5);
                        float dens = Mathf.Clamp01(body * 1.7f - (1f - n) * 0.9f);
                        float a = Forge.Smooth(0f, 0.7f, dens);
                        float heat = Mathf.Clamp01(dens * 1.6f);
                        Color c = Color.Lerp(new Color(1f, 0.32f, 0.06f), new Color(1f, 0.95f, 0.75f), heat * heat);
                        c.a = a;
                        tex.SetPixel((t % 2) * tile + x, (t / 2) * tile + y, c);
                    }
                tex.Apply();
                Forge.SavePng(tex, "PartikelFeuerAtlas", false, true, TextureWrapMode.Clamp, 512);
            }
            // Mündungsblitze: Kern und ungleich lange Zacken
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
                var rng = new Rng(77);
                for (int t = 0; t < 4; t++)
                {
                    int spikes = 4 + t;
                    var ang = new float[spikes]; var len = new float[spikes]; var wid = new float[spikes];
                    for (int k = 0; k < spikes; k++) { ang[k] = (k + rng.Range(-0.3f, 0.3f)) / spikes * Mathf.PI * 2f; len[k] = rng.Range(0.45f, 1f); wid[k] = rng.Range(18f, 60f); }
                    for (int y = 0; y < tile; y++)
                    for (int x = 0; x < tile; x++)
                    {
                        Vector2 p = (new Vector2(x + 0.5f, y + 0.5f) / tile - new Vector2(0.5f, 0.5f)) * 2f;
                        float d = p.magnitude, a0 = Mathf.Atan2(p.y, p.x);
                        float v = Mathf.Pow(Mathf.Clamp01(1f - d * 2.4f), 1.6f) * 1.4f;
                        for (int k = 0; k < spikes; k++)
                        {
                            float da = Mathf.Abs(Mathf.DeltaAngle(a0 * Mathf.Rad2Deg, ang[k] * Mathf.Rad2Deg)) * Mathf.Deg2Rad;
                            v += Mathf.Exp(-da * da * wid[k]) * Mathf.Pow(Mathf.Clamp01(1f - d / len[k]), 1.5f);
                        }
                        v *= 0.8f + 0.4f * Fbm((x + 0.5f) / tile, (y + 0.5f) / tile, 6, 3, 500 + t);
                        tex.SetPixel((t % 2) * tile + x, (t / 2) * tile + y, new Color(1, 1, 1, Mathf.Clamp01(v)));
                    }
                }
                tex.Apply();
                Forge.SavePng(tex, "PartikelBlitzAtlas", false, true, TextureWrapMode.Clamp, 512);
            }
            // Brocken: kantige Splitter
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
                var rng = new Rng(91);
                for (int t = 0; t < 4; t++)
                {
                    int n = 5 + t;
                    var poly = new Vector2[n];
                    for (int k = 0; k < n; k++) { float a = (k + rng.Range(-0.3f, 0.3f)) / n * Mathf.PI * 2f; poly[k] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rng.Range(0.45f, 0.92f); }
                    for (int y = 0; y < tile; y++)
                    for (int x = 0; x < tile; x++)
                    {
                        Vector2 p = (new Vector2(x + 0.5f, y + 0.5f) / tile - new Vector2(0.5f, 0.5f)) * 2f;
                        float inside = 1f;
                        for (int k = 0; k < n; k++)
                        {
                            Vector2 a = poly[k], b = poly[(k + 1) % n];
                            Vector2 e = b - a;
                            float side = e.x * (p.y - a.y) - e.y * (p.x - a.x);
                            inside = Mathf.Min(inside, Mathf.Clamp01(side * 40f));
                        }
                        float shade = 0.35f + 0.5f * Fbm((x + 0.5f) / tile, (y + 0.5f) / tile, 6, 3, 700 + t) + (p.y - p.x) * 0.12f;
                        tex.SetPixel((t % 2) * tile + x, (t / 2) * tile + y, new Color(shade, shade * 0.95f, shade * 0.9f, inside));
                    }
                }
                tex.Apply();
                Forge.SavePng(tex, "PartikelBrockenAtlas", false, true, TextureWrapMode.Clamp, 512);
            }
            // Brandfleck: dunkle Mitte, ausgefranster Rand, Strahlen nach außen
            {
                var tex = new Texture2D(tile, tile, TextureFormat.RGBA32, false, false);
                for (int y = 0; y < tile; y++)
                for (int x = 0; x < tile; x++)
                {
                    float u = (x + 0.5f) / tile, v = (y + 0.5f) / tile;
                    Vector2 p = (new Vector2(u, v) - new Vector2(0.5f, 0.5f)) * 2f;
                    float d = p.magnitude, ang = Mathf.Atan2(p.y, p.x);
                    float rays = Fbm(ang / (Mathf.PI * 2f) + 0.5f, 0.3f, 16, 3, 61);
                    float edge = 0.55f + rays * 0.45f + (Fbm(u, v, 5, 4, 67) - 0.5f) * 0.3f;
                    float a = Forge.Smooth(0f, 1f, Mathf.Clamp01((edge - d) * 2.6f)) * (0.55f + 0.45f * Mathf.Clamp01(1.2f - d));
                    float soot = 0.04f + 0.1f * Fbm(u, v, 9, 3, 71);
                    tex.SetPixel(x, y, new Color(soot, soot * 0.9f, soot * 0.8f, Mathf.Clamp01(a)));
                }
                tex.Apply();
                Forge.SavePng(tex, "PartikelSchmauch", false, true, TextureWrapMode.Clamp, 256);
            }
            // Druckring
            {
                var tex = new Texture2D(tile, tile, TextureFormat.RGBA32, false, false);
                for (int y = 0; y < tile; y++)
                for (int x = 0; x < tile; x++)
                {
                    float u = (x + 0.5f) / tile, v = (y + 0.5f) / tile;
                    float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
                    float ring = Mathf.Exp(-Mathf.Pow((d - 0.82f) / 0.07f, 2f)) + 0.25f * Mathf.Exp(-Mathf.Pow((d - 0.6f) / 0.16f, 2f));
                    ring *= 0.7f + 0.5f * Fbm(u, v, 7, 3, 81);
                    tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(ring) * Mathf.Clamp01((1f - d) * 12f)));
                }
                tex.Apply();
                Forge.SavePng(tex, "PartikelRing", false, true, TextureWrapMode.Clamp, 256);
            }
        }

        /// <summary>Sechseckraster für Energieschilde (kachelbar).</summary>
        public static void BuildHex()
        {
            const int w = 512, h = 512;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, false);
            var px = new Color[w * h];
            // 4 x 2 Zellen pro Kachel ergeben ein nahtloses Wabenmuster
            const float cols = 4f;
            float size = 1f / cols;                       // Abstand der Zellmitten in u
            float rowH = size * 0.8660254f;
            float rows = Mathf.Round(1f / rowH / 2f) * 2f;
            float sv = 1f / (rows * rowH);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w, v = (y + 0.5f) / h / sv;
                float best = 9f, second = 9f;
                int r0 = Mathf.FloorToInt(v / rowH);
                for (int dr = -1; dr <= 1; dr++)
                for (int dc = -1; dc <= 1; dc++)
                {
                    int row = r0 + dr;
                    float cu = (Mathf.Floor(u / size) + dc + ((row & 1) == 0 ? 0f : 0.5f)) * size;
                    float cv = row * rowH;
                    float du = u - cu, dv = v - cv;
                    float d = du * du + dv * dv;
                    if (d < best) { second = best; best = d; } else if (d < second) second = d;
                }
                float edge = Mathf.Sqrt(second) - Mathf.Sqrt(best);
                float line = 1f - Mathf.SmoothStep(0.004f, 0.022f, edge);
                float fill = 0.12f + 0.1f * Mathf.SmoothStep(0.0f, 0.12f, edge);
                float a = Mathf.Clamp01(line + fill);
                px[y * w + x] = new Color(a, line, a, a);
            }
            tex.SetPixels(px);
            tex.Apply();
            Forge.SavePng(tex, "Waben", false, true, TextureWrapMode.Repeat, 512);
        }

        [MenuItem("Y2555/Texturen erzeugen")]
        /// <summary>
        /// Gleicht großflächige Helligkeitsunterschiede einer Bodentextur aus. Solche Verläufe fallen aus der Ferne
        /// als Schachbrett auf, sobald die Textur gekachelt wird. Das Ergebnis liegt als &lt;name&gt;_flach neben dem Original.
        /// </summary>
        public static void FlattenGround(string name)
        {
            string folder = Forge.Textures + "/Boden";
            string src = $"{folder}/{name}_diff.jpg", dst = $"{folder}/{name}_flach_diff.jpg";
            if (!System.IO.File.Exists(src)) { Forge.Fail("Textur fehlt: " + src); return; }
            var tex = new Texture2D(2, 2, TextureFormat.RGB24, false);
            tex.LoadImage(System.IO.File.ReadAllBytes(src));
            int w = tex.width, h = tex.height;
            var px = tex.GetPixels();
            // grobes Helligkeitsfeld (umlaufend gemittelt)
            const int G = 7;
            var cell = new Vector3[G * G];
            var count = new int[G * G];
            Vector3 mean = Vector3.zero;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color c = px[y * w + x];
                    int ci = (y * G / h) * G + x * G / w;
                    cell[ci] += new Vector3(c.r, c.g, c.b); count[ci]++;
                    mean += new Vector3(c.r, c.g, c.b);
                }
            mean /= w * h;
            for (int i = 0; i < cell.Length; i++) cell[i] /= Mathf.Max(count[i], 1);
            Vector3 Local(float u, float v)
            {
                float fx = u * G - 0.5f, fy = v * G - 0.5f;
                int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
                float tx = fx - x0, ty = fy - y0;
                Vector3 S(int x, int y) => cell[((y % G + G) % G) * G + ((x % G + G) % G)];
                return Vector3.Lerp(Vector3.Lerp(S(x0, y0), S(x0 + 1, y0), tx), Vector3.Lerp(S(x0, y0 + 1), S(x0 + 1, y0 + 1), tx), ty);
            }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Vector3 l = Local((x + 0.5f) / w, (y + 0.5f) / h);
                    Color c = px[y * w + x];
                    px[y * w + x] = new Color(Mathf.Clamp01(c.r * mean.x / Mathf.Max(l.x, 0.02f)), Mathf.Clamp01(c.g * mean.y / Mathf.Max(l.y, 0.02f)), Mathf.Clamp01(c.b * mean.z / Mathf.Max(l.z, 0.02f)), 1f);
                }
            tex.SetPixels(px);
            tex.Apply();
            System.IO.File.WriteAllBytes(dst, tex.EncodeToJPG(93));
            Object.DestroyImmediate(tex);
            // Normalenkarte ebenso: großflächige Neigungen entfernen, die Riffel bleiben
            string nsrc = $"{folder}/{name}_nor.jpg", ndst = $"{folder}/{name}_flach_nor.jpg";
            if (System.IO.File.Exists(nsrc))
            {
                var nt = new Texture2D(2, 2, TextureFormat.RGB24, false);
                nt.LoadImage(System.IO.File.ReadAllBytes(nsrc));
                int nw = nt.width, nh = nt.height;
                var np = nt.GetPixels();
                const int NG = 8;
                var tilt = new Vector2[NG * NG]; var tc = new int[NG * NG];
                for (int y = 0; y < nh; y++)
                    for (int x = 0; x < nw; x++)
                    {
                        Color c = np[y * nw + x];
                        int ci = (y * NG / nh) * NG + x * NG / nw;
                        tilt[ci] += new Vector2(c.r * 2f - 1f, c.g * 2f - 1f); tc[ci]++;
                    }
                for (int i = 0; i < tilt.Length; i++) tilt[i] /= Mathf.Max(tc[i], 1);
                Vector2 Tilt(float u, float v)
                {
                    float fx = u * NG - 0.5f, fy = v * NG - 0.5f;
                    int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
                    float tx = fx - x0, ty = fy - y0;
                    Vector2 S(int x, int y) => tilt[((y % NG + NG) % NG) * NG + ((x % NG + NG) % NG)];
                    return Vector2.Lerp(Vector2.Lerp(S(x0, y0), S(x0 + 1, y0), tx), Vector2.Lerp(S(x0, y0 + 1), S(x0 + 1, y0 + 1), tx), ty);
                }
                for (int y = 0; y < nh; y++)
                    for (int x = 0; x < nw; x++)
                    {
                        Color c = np[y * nw + x];
                        Vector2 t = Tilt((x + 0.5f) / nw, (y + 0.5f) / nh);
                        float nx = (c.r * 2f - 1f) - t.x, ny = (c.g * 2f - 1f) - t.y;
                        float nz = Mathf.Sqrt(Mathf.Max(0.05f, 1f - nx * nx - ny * ny));
                        var n = new Vector3(nx, ny, nz).normalized;
                        np[y * nw + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                    }
                nt.SetPixels(np);
                nt.Apply();
                System.IO.File.WriteAllBytes(ndst, nt.EncodeToJPG(93));
                Object.DestroyImmediate(nt);
            }
            AssetDatabase.Refresh();
        }

        public static void BuildAll()
        {
            BuildNoise();
            BuildLeaves();
            BuildParticles();
            BuildParticleAtlases();
            BuildHex();
            AssetDatabase.SaveAssets();
            Forge.Log("Texturen erzeugt");
        }
    }
}
