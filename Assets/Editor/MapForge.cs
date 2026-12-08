using UnityEditor;
using UnityEngine;
using Y2555.World;

namespace Y2555.EditorTools
{
    /// <summary>Zeichnet die Weltkarte für Minimap und große Karte im Stil des HUD.</summary>
    public static class MapForge
    {
        public const int Size = 2048;

        [MenuItem("Y2555/Karte zeichnen")]
        public static void Build()
        {
            var plan = CityPlan.Get();
            float step = WorldMap.Size / Size;
            var heights = new float[Size * Size];
            System.Threading.Tasks.Parallel.For(0, Size, y =>
            {
                for (int x = 0; x < Size; x++)
                    heights[y * Size + x] = WorldMap.Height(-WorldMap.Half + (x + 0.5f) * step, -WorldMap.Half + (y + 0.5f) * step);
            });

            // Gebäudegrundrisse rastern
            var built = new byte[Size * Size];
            foreach (var lot in plan.lots)
            {
                if (lot.kind == LotKind.Plaza) continue;
                int x0 = Mathf.Clamp(Mathf.FloorToInt((lot.rect.xMin + WorldMap.Half) / step), 0, Size - 1), x1 = Mathf.Clamp(Mathf.CeilToInt((lot.rect.xMax + WorldMap.Half) / step), 0, Size - 1);
                int y0 = Mathf.Clamp(Mathf.FloorToInt((lot.rect.yMin + WorldMap.Half) / step), 0, Size - 1), y1 = Mathf.Clamp(Mathf.CeilToInt((lot.rect.yMax + WorldMap.Half) / step), 0, Size - 1);
                byte v = lot.kind == LotKind.Park ? (byte)2 : (lot.kind == LotKind.Rubble ? (byte)3 : (byte)1);
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    bool edge = x == x0 || x == x1 || y == y0 || y == y1;
                    built[y * Size + x] = edge && v == 1 ? (byte)4 : v;
                }
            }

            var px = new Color32[Size * Size];
            System.Threading.Tasks.Parallel.For(0, Size, y =>
            {
                for (int x = 0; x < Size; x++)
                {
                    float wx = -WorldMap.Half + (x + 0.5f) * step, wz = -WorldMap.Half + (y + 0.5f) * step;
                    int i = y * Size + x;
                    float h = heights[i];
                    float hx = heights[y * Size + Mathf.Min(x + 1, Size - 1)] - h;
                    float hz = heights[Mathf.Min(y + 1, Size - 1) * Size + x] - h;
                    var r = WorldMap.Regions(wx, wz);
                    Color c = new Color(0.15f, 0.23f, 0.15f) * r.overgrowth + new Color(0.22f, 0.13f, 0.27f) * r.neon + new Color(0.06f, 0.19f, 0.12f) * r.whisperwood
                            + new Color(0.2f, 0.21f, 0.21f) * r.highlands + new Color(0.34f, 0.22f, 0.11f) * r.dunes + new Color(0.22f, 0.24f, 0.2f) * r.coast;
                    float shade = Mathf.Clamp(1f + (hx * 0.9f - hz * 0.6f) / step * 0.9f, 0.55f, 1.5f);
                    c *= shade * (0.85f + 0.5f * Mathf.InverseLerp(40f, 420f, h));
                    // Höhenlinien
                    float contour = Mathf.Abs(Mathf.Repeat(h / 25f + 0.5f, 1f) - 0.5f) * 25f / Mathf.Max(Mathf.Sqrt(hx * hx + hz * hz), 0.02f);
                    if (contour < 0.7f && h > 2f) c *= 1.22f;

                    if (h < WorldMap.SeaLevel)
                    {
                        c = Color.Lerp(new Color(0.07f, 0.19f, 0.22f), new Color(0.025f, 0.07f, 0.11f), Mathf.Clamp01(-h / 22f));
                        float wave = Mathf.Abs(Mathf.Repeat(-h / 5f + 0.5f, 1f) - 0.5f);
                        if (wave < 0.04f && h > -16f) c *= 1.3f;
                    }
                    else
                    {
                        float city = r.overgrowth + r.neon;
                        if (city > 0.5f)
                        {
                            float sd = plan.StreetDistance(wx, wz);
                            if (sd < 0f) c = Color.Lerp(c, new Color(0.27f, 0.33f, 0.33f), 0.85f);
                            byte b = built[i];
                            if (b == 1) c = new Color(0.075f, 0.1f, 0.11f);
                            else if (b == 4) c = new Color(0.2f, 0.27f, 0.28f);
                            else if (b == 2) c = new Color(0.08f, 0.26f, 0.13f);
                            else if (b == 3) c = new Color(0.17f, 0.17f, 0.15f);
                        }
                        float rd = WorldMap.RiverDistance(wx, wz, out float bed);
                        if (rd < 12f && h < bed + 3f) c = new Color(0.08f, 0.3f, 0.38f);
                        float hd = WorldMap.HighwayDistance(wx, wz);
                        if (hd < 6.5f) c = Color.Lerp(c, new Color(0.5f, 0.55f, 0.54f), 0.9f);
                        else if (hd < 8.5f) c *= 0.7f;
                    }
                    float md = WorldMap.DistanceToPolyline(new Vector2(wx, wz), WorldMap.MaglevPath, out float mt, out int ms);
                    if (md < 4f && Mathf.Repeat((ms + mt) * 9f, 1f) < 0.6f) c = new Color(0.72f, 0.84f, 0.9f);
                    float cd = WorldMap.DistanceToPolyline(new Vector2(wx, wz), WorldMap.CablePath, out _, out _);
                    if (cd < 20f) c = cd > 15f ? new Color(0.36f, 0.4f, 0.44f) : new Color(0.035f, 0.04f, 0.05f);

                    float host = WorldMap.Hostility(wx, wz);
                    float red = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 0.82f, host));
                    float amber = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.5f, host)) * (1f - red);
                    c = Color.Lerp(c, new Color(0.5f, 0.07f, 0.04f) * (0.6f + shade * 0.4f), red * 0.42f);
                    c = Color.Lerp(c, new Color(0.45f, 0.32f, 0.08f), amber * 0.12f);
                    // feine Rasterung an der Zonengrenze
                    if (Mathf.Abs(host - 0.72f) < 0.012f) c = Color.Lerp(c, new Color(0.9f, 0.2f, 0.1f), 0.5f);
                    px[i] = c;
                }
            });
            var tex = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            tex.SetPixels32(px);
            tex.Apply();
            var saved = Forge.SavePng(tex, "Weltkarte", false, false, TextureWrapMode.Clamp, 2048, true);
            var mat = Forge.Mat("Karte", "Y2555/UI/Map", m => m.SetTexture("_MapTex", saved));
            var lib = LibraryForge.Get();
            lib.SetMaterial("Karte", mat);
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            Forge.Log("Weltkarte gezeichnet");
        }
    }
}
