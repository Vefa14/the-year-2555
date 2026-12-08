using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;
using Y2555.Core;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Markierungen für Maschinen: Schablonenschrift (Typenbezeichnungen, Warnhinweise, Prüfvermerke) und Zeichen
    /// in einem Atlas. Jede Marke hat ihre eigene Breite; die Lage steht in einer Begleitdatei.
    /// </summary>
    public static class MarkForge
    {
        const int W = 2048, H = 1024, RowH = 88, FontSize = 64, Pad = 14;
        static string LayoutPath => $"{Forge.Textures}/Markierungen.kacheln.txt";

        static readonly string[] Words =
        {
            "ACHTUNG", "HOCHSPANNUNG", "400 V", "NICHT ÖFFNEN", "WARTUNG", "HEBEPUNKT", "DRUCK 12 BAR", "KÜHLMITTEL", "NOT-AUS", "LADEN",
            "STADTWERKE", "GEPRÜFT 2391", "BJ 2388", "BJ 2402", "SN 4471-B", "SN 0093-K", "SN 7715-A", "KLASSE III", "NUTZLAST 400 KG", "NUR ZIVIL",
            "01", "02", "03", "04", "05", "07", "09", "11", "12", "17", "23", "40",
            "WERK 2", "WERK 5", "LOS 88", "FETT", "ÖL", "ABGAS", "LUFT", "SENSOR", "FUNK", "ANTRIEB",
        };
        public const string Triangle = "#dreieck", Arrow = "#pfeil", Barcode = "#strich", Bars = "#streifen", Circle = "#kreis", Cross = "#kreuz";
        static readonly string[] Symbols = { Triangle, Arrow, Barcode, Bars, Circle, Cross };

        static Dictionary<string, Vector4> layout;
        static Dictionary<string, float> aspects;

        public static bool Exists() => File.Exists($"{Forge.Textures}/Markierungen.png") && File.Exists(LayoutPath);

        /// <summary>UV-Rechteck (x, y, Breite, Höhe) und Seitenverhältnis einer Marke. Unbekannte Marken fallen auf eine Seriennummer zurück.</summary>
        public static Vector4 Tile(string mark, out float aspect)
        {
            if (layout == null) Load();
            if (mark == null || !layout.ContainsKey(mark)) mark = "SN 4471-B";
            if (!layout.ContainsKey(mark)) { aspect = 1f; return new Vector4(0, 0, 0.05f, 0.05f); }
            aspect = aspects[mark];
            return layout[mark];
        }

        static void Load()
        {
            layout = new Dictionary<string, Vector4>();
            aspects = new Dictionary<string, float>();
            if (!File.Exists(LayoutPath)) return;
            foreach (string line in File.ReadAllLines(LayoutPath))
            {
                var p = line.Split('\t');
                if (p.Length < 5) continue;
                float x = float.Parse(p[1], CultureInfo.InvariantCulture), y = float.Parse(p[2], CultureInfo.InvariantCulture);
                float w = float.Parse(p[3], CultureInfo.InvariantCulture), h = float.Parse(p[4], CultureInfo.InvariantCulture);
                layout[p[0]] = new Vector4(x / W, y / H, w / W, h / H);
                aspects[p[0]] = w / h;
            }
        }

        static List<string> AllMarks()
        {
            var list = new List<string>();
            var seen = new HashSet<string>();
            void Add(string s) { if (!string.IsNullOrEmpty(s) && seen.Add(s)) list.Add(s); }
            foreach (var spec in RobotForge.Roster()) Add(spec.designation ?? spec.name.ToUpperInvariant());
            foreach (string s in new[] { "UNIT-7", "SPECTER", "NOVA", "ATLAS", "ECHO", "HORNET", "THE WARDEN", "THUNDERHEAD", "TITAN" }) Add(s);
            foreach (string s in Words) Add(s);
            foreach (string s in Symbols) Add(s);
            return list;
        }

        [MenuItem("Y2555/Markierungen zeichnen")]
        public static void BuildForced() => Build(true);

        public static void Build(bool force = false)
        {
            if (!force && Exists()) return;
            var font = AssetDatabase.LoadAssetAtPath<Font>(Forge.Art + "/Fonts/Rajdhani-Bold.ttf");
            if (font == null) { Forge.Fail("Schrift fehlt für die Markierungen"); return; }
            var marks = AllMarks();
            var chars = new HashSet<char>();
            foreach (string w in marks) if (!w.StartsWith("#")) foreach (char ch in w) chars.Add(ch);
            font.RequestCharactersInTexture(new string(new List<char>(chars).ToArray()), FontSize, FontStyle.Normal);
            var ftex = font.material.mainTexture;
            var rt = RenderTexture.GetTemporary(ftex.width, ftex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Graphics.Blit(ftex, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var read = new Texture2D(ftex.width, ftex.height, TextureFormat.RGBA32, false, true);
            read.ReadPixels(new Rect(0, 0, ftex.width, ftex.height), 0, 0);
            read.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            var fpx = read.GetPixels32();
            int fw = read.width, fh = read.height;
            Object.DestroyImmediate(read);
            bool useAlpha = false;
            for (int i = 0; i < fpx.Length; i += 37) if (fpx[i].a < 250) { useAlpha = true; break; }
            float Glyph(float u, float v)
            {
                float x = u * fw - 0.5f, y = v * fh - 0.5f;
                int x0 = Mathf.Clamp(Mathf.FloorToInt(x), 0, fw - 2), y0 = Mathf.Clamp(Mathf.FloorToInt(y), 0, fh - 2);
                float tx = Mathf.Clamp01(x - x0), ty = Mathf.Clamp01(y - y0);
                float S(int ix, int iy) { var c = fpx[iy * fw + ix]; return (useAlpha ? c.a : c.r) / 255f; }
                return Mathf.Lerp(Mathf.Lerp(S(x0, y0), S(x0 + 1, y0), tx), Mathf.Lerp(S(x0, y0 + 1), S(x0 + 1, y0 + 1), tx), ty);
            }

            var mask = new float[W * H];
            var lines = new List<string>();
            int penRowX = Pad, row = 0;
            foreach (string mark in marks)
            {
                int tileW;
                if (mark.StartsWith("#")) tileW = mark == Barcode || mark == Bars ? RowH * 2 : RowH;
                else
                {
                    float width = 0f;
                    foreach (char ch in mark) if (font.GetCharacterInfo(ch, out var ci, FontSize)) width += ci.advance;
                    tileW = Mathf.CeilToInt(width) + 8;
                }
                if (penRowX + tileW + Pad > W) { penRowX = Pad; row++; }
                int ox = penRowX, oy = H - (row + 1) * RowH;
                if (oy < 0) { Forge.Fail("Markierungs-Atlas zu klein"); break; }
                if (mark.StartsWith("#")) DrawSymbol(mask, mark, ox, oy, tileW);
                else
                {
                    float penX = ox + 4f, baseY = oy + RowH * 0.5f - FontSize * 0.33f;
                    foreach (char ch in mark)
                    {
                        if (!font.GetCharacterInfo(ch, out var ci, FontSize)) continue;
                        int gx0 = Mathf.FloorToInt(penX + ci.minX), gx1 = Mathf.CeilToInt(penX + ci.maxX);
                        int gy0 = Mathf.FloorToInt(baseY + ci.minY), gy1 = Mathf.CeilToInt(baseY + ci.maxY);
                        for (int y = Mathf.Max(gy0, 0); y < Mathf.Min(gy1, H); y++)
                        for (int x = Mathf.Max(gx0, 0); x < Mathf.Min(gx1, W); x++)
                        {
                            float fu = (x + 0.5f - (penX + ci.minX)) / Mathf.Max(ci.maxX - ci.minX, 0.01f);
                            float fv = (y + 0.5f - (baseY + ci.minY)) / Mathf.Max(ci.maxY - ci.minY, 0.01f);
                            if (fu < 0f || fu > 1f || fv < 0f || fv > 1f) continue;
                            Vector2 uv = Vector2.Lerp(Vector2.Lerp(ci.uvBottomLeft, ci.uvBottomRight, fu), Vector2.Lerp(ci.uvTopLeft, ci.uvTopRight, fu), fv);
                            mask[y * W + x] = Mathf.Max(mask[y * W + x], Glyph(uv.x, uv.y));
                        }
                        penX += ci.advance;
                    }
                }
                lines.Add(string.Format(CultureInfo.InvariantCulture, "{0}\t{1}\t{2}\t{3}\t{4}", mark, ox, oy + 6, tileW, RowH - 12));
                penRowX += tileW + Pad;
            }
            var px = new Color32[W * H];
            for (int i = 0; i < px.Length; i++) { byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(mask[i]) * 255f); px[i] = new Color32(255, 255, 255, a); }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.Apply();
            Forge.SavePng(tex, "Markierungen", true, true, TextureWrapMode.Clamp, 2048);
            File.WriteAllLines(LayoutPath, lines);
            layout = null;
            Forge.Log($"Markierungen gezeichnet: {marks.Count} Marken in {row + 1} Zeilen");
        }

        static void DrawSymbol(float[] mask, string mark, int ox, int oy, int tileW)
        {
            int h = RowH;
            float cx = tileW * 0.5f, cy = h * 0.5f;
            for (int y = 8; y < h - 8; y++)
            for (int x = 2; x < tileW - 2; x++)
            {
                float u = x + 0.5f, v = y + 0.5f, m = 0f;
                switch (mark)
                {
                    case Triangle:
                    {
                        // Warndreieck mit Ausrufezeichen
                        float top = h - 12f, bottom = 12f, half = (top - bottom) * 0.58f;
                        float t = (v - bottom) / (top - bottom);
                        float edge = half * (1f - t);
                        float d = Mathf.Abs(u - cx);
                        bool inside = t >= 0f && t <= 1f && d <= edge;
                        float inner = edge - 9f;
                        bool hollow = t > 0.13f && d < inner && t < 0.86f;
                        if (inside && !hollow) m = 1f;
                        if (d < 3.4f && t > 0.36f && t < 0.72f) m = 1f;
                        if (d < 3.6f && t > 0.22f && t < 0.3f) m = 1f;
                        break;
                    }
                    case Arrow:
                    {
                        float t = (u - 6f) / (tileW - 12f);
                        float d = Mathf.Abs(v - cy);
                        if (t > 0f && t < 0.6f && d < 9f) m = 1f;
                        if (t >= 0.6f && t < 1f && d < (1f - t) / 0.4f * 30f) m = 1f;
                        break;
                    }
                    case Barcode:
                    {
                        int bar = Mathf.FloorToInt((u - 4f) / 5f);
                        uint hash = (uint)(bar * 2654435761u) >> 13;
                        if (u > 4f && u < tileW - 4f && v > 16f && v < h - 16f && (hash % 5u) < 3u) m = 1f;
                        break;
                    }
                    case Bars:
                    {
                        float s = (u + v) / 26f;
                        if (v > 22f && v < h - 22f && u > 4f && u < tileW - 4f && s - Mathf.Floor(s) < 0.5f) m = 1f;
                        break;
                    }
                    case Circle:
                    {
                        float r = Mathf.Sqrt((u - cx) * (u - cx) + (v - cy) * (v - cy));
                        if (r < 34f && r > 26f) m = 1f;
                        if (r < 12f) m = 1f;
                        break;
                    }
                    case Cross:
                    {
                        float dx = Mathf.Abs(u - cx), dy = Mathf.Abs(v - cy);
                        if ((dx < 9f && dy < 30f) || (dy < 9f && dx < 30f)) m = 1f;
                        break;
                    }
                }
                if (m > 0f) mask[(oy + y) * W + ox + x] = m;
            }
        }
    }
}
