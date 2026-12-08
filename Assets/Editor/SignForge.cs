using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Y2555.Core;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Leuchtschilder der Stadt: ein Atlas aus 64 Ladenschildern (deutsche Schriftzüge, Rahmen, Lichthof).
    /// RGB = Schildfarbe, Alpha = Leuchtanteil. Kachel 512 × 128, 4 Spalten × 16 Zeilen.
    /// </summary>
    public static class SignForge
    {
        public const int Cols = 4, Rows = 16, TileW = 512, TileH = 128;
        public const int Count = Cols * Rows;
        public const float TileAspect = (float)TileW / TileH;

        static readonly string[] Words =
        {
            "BÄCKEREI", "APOTHEKE", "KIOSK", "NUDELN", "REPARATUR", "ERSATZTEILE", "WERKSTATT", "BLUMEN",
            "IMBISS", "WASCHSALON", "BÜCHER", "SPIELHALLE", "HOTEL", "CAFÉ", "MARKT 24", "TEEHAUS",
            "OPTIK", "AKKUS", "DROHNEN", "HOLO-KINO", "KLINIK", "U-BAHN", "PARKHAUS", "SYNTH-BAR",
            "SUPPENKÜCHE", "PFANDHAUS", "FRISEUR", "SCHLÜSSEL", "BANK", "POST", "FUNDBÜRO", "WETTBÜRO",
            "ROBOTIK", "SCHROTT AN- UND VERKAUF", "NACHTMARKT", "KARAOKE", "TANKSTELLE", "LADEPUNKT", "ZAHNARZT", "MÖBEL",
            "STOFFE", "UHREN", "TABAK", "GEMÜSE", "FISCH", "REISEBÜRO", "KINO", "LEIHHAUS",
            "ZIMMER FREI", "GESCHLOSSEN", "OFFEN", "AUSGANG", "LIEFERUNG", "LAGER 7", "SEKTOR 12", "EBENE 3",
            "NOTAUSGANG", "ZUTRITT VERBOTEN", "HOCHSPANNUNG", "WARTUNG", "DEPOT", "ARCHIV", "TERMINAL", "PASSAGE",
        };

        static readonly Color[] Palette =
        {
            new Color(0.2f, 0.95f, 1f), new Color(1f, 0.2f, 0.75f), new Color(1f, 0.72f, 0.18f), new Color(0.45f, 1f, 0.4f),
            new Color(1f, 0.96f, 0.86f), new Color(1f, 0.25f, 0.2f), new Color(0.6f, 0.5f, 1f), new Color(1f, 0.5f, 0.15f),
        };

        public static Vector4 TileUV(int index)
        {
            index = ((index % Count) + Count) % Count;
            int col = index % Cols, row = index / Cols;
            return new Vector4((float)col / Cols, 1f - (row + 1f) / Rows, 1f / Cols, 1f / Rows);
        }

        static Color[] tileColors;

        /// <summary>Leuchtfarbe eines Schilds (dieselbe Zufallsfolge wie beim Zeichnen des Atlas).</summary>
        public static Color TileColor(int index)
        {
            if (tileColors == null)
            {
                tileColors = new Color[Count];
                var rng = new Rng(2555);
                for (int s = 0; s < Count; s++) { tileColors[s] = Palette[rng.Range(0, Palette.Length)]; rng.Chance(0.7f); }
            }
            return tileColors[((index % Count) + Count) % Count];
        }

        public static bool Exists() => File.Exists($"{Forge.Textures}/Schilder.png");

        [MenuItem("Y2555/Schilder zeichnen")]
        public static void BuildForced() => Build(true);

        public static void Build(bool force = false)
        {
            if (!force && Exists()) return;
            var font = AssetDatabase.LoadAssetAtPath<Font>(Forge.Art + "/Fonts/Rajdhani-Bold.ttf");
            if (font == null) { Forge.Fail("Schrift fehlt für die Schilder"); return; }
            const int fontSize = 88;
            var chars = new HashSet<char>();
            foreach (string w in Words) foreach (char ch in w) chars.Add(ch);
            string all = new string(new List<char>(chars).ToArray());
            font.RequestCharactersInTexture(all, fontSize, FontStyle.Normal);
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
            // Schriftatlas: Deckkraft steht im Alphakanal (bei manchen Formaten im Rotkanal)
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

            int W = Cols * TileW, H = Rows * TileH;
            var px = new Color[W * H];
            var rng = new Rng(2555);
            for (int s = 0; s < Count; s++)
            {
                string word = Words[s % Words.Length];
                Color col = Palette[rng.Range(0, Palette.Length)];
                int col0 = s % Cols, row0 = s / Cols;
                int ox = col0 * TileW, oy = H - (row0 + 1) * TileH;
                // Schriftzug in einen Zwischenpuffer setzen (Deckkraft)
                var mask = new float[TileW * TileH];
                float width = 0f;
                foreach (char ch in word) if (font.GetCharacterInfo(ch, out var ci, fontSize)) width += ci.advance;
                float scale = Mathf.Min(1f, (TileW - 60f) / Mathf.Max(width, 1f));
                float penX = (TileW - width * scale) * 0.5f, baseY = TileH * 0.5f - fontSize * 0.33f * scale;
                foreach (char ch in word)
                {
                    if (!font.GetCharacterInfo(ch, out var ci, fontSize)) continue;
                    int gx0 = Mathf.FloorToInt(penX + ci.minX * scale), gx1 = Mathf.CeilToInt(penX + ci.maxX * scale);
                    int gy0 = Mathf.FloorToInt(baseY + ci.minY * scale), gy1 = Mathf.CeilToInt(baseY + ci.maxY * scale);
                    for (int y = Mathf.Max(gy0, 0); y < Mathf.Min(gy1, TileH); y++)
                    for (int x = Mathf.Max(gx0, 0); x < Mathf.Min(gx1, TileW); x++)
                    {
                        float fu = (x + 0.5f - (penX + ci.minX * scale)) / Mathf.Max((ci.maxX - ci.minX) * scale, 0.01f);
                        float fv = (y + 0.5f - (baseY + ci.minY * scale)) / Mathf.Max((ci.maxY - ci.minY) * scale, 0.01f);
                        if (fu < 0f || fu > 1f || fv < 0f || fv > 1f) continue;
                        Vector2 uv = Vector2.Lerp(Vector2.Lerp(ci.uvBottomLeft, ci.uvBottomRight, fu), Vector2.Lerp(ci.uvTopLeft, ci.uvTopRight, fu), fv);
                        mask[y * TileW + x] = Mathf.Max(mask[y * TileW + x], Glyph(uv.x, uv.y));
                    }
                    penX += ci.advance * scale;
                }
                // Rahmen
                bool frame = rng.Chance(0.7f);
                if (frame)
                    for (int y = 0; y < TileH; y++)
                    for (int x = 0; x < TileW; x++)
                    {
                        int d = Mathf.Min(Mathf.Min(x, TileW - 1 - x), Mathf.Min(y, TileH - 1 - y));
                        if (d >= 8 && d < 12) mask[y * TileW + x] = 1f;
                    }
                // Lichthof: weichgezeichnete Deckkraft
                var glow = new float[TileW * TileH];
                const int R = 7;
                var tmp = new float[TileW * TileH];
                for (int y = 0; y < TileH; y++)
                for (int x = 0; x < TileW; x++)
                {
                    float sum = 0f;
                    for (int k = -R; k <= R; k++) sum += mask[y * TileW + Mathf.Clamp(x + k, 0, TileW - 1)];
                    tmp[y * TileW + x] = sum / (2 * R + 1);
                }
                for (int y = 0; y < TileH; y++)
                for (int x = 0; x < TileW; x++)
                {
                    float sum = 0f;
                    for (int k = -R; k <= R; k++) sum += tmp[Mathf.Clamp(y + k, 0, TileH - 1) * TileW + x];
                    glow[y * TileW + x] = sum / (2 * R + 1);
                }
                Color panel = new Color(0.05f, 0.055f, 0.06f);
                for (int y = 0; y < TileH; y++)
                for (int x = 0; x < TileW; x++)
                {
                    float m = mask[y * TileW + x], g = glow[y * TileW + x];
                    Color c = Color.Lerp(panel + col * g * 0.25f, Color.Lerp(col, Color.white, 0.35f), m);
                    c.a = Mathf.Clamp01(m + g * 0.55f);
                    px[(oy + y) * W + ox + x] = c;
                }
            }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.SetPixels(px);
            tex.Apply();
            Forge.SavePng(tex, "Schilder", false, true, TextureWrapMode.Clamp, 2048);
            Forge.Log("Schilder gezeichnet");
        }
    }
}
