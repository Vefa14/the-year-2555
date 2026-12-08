using System.IO;
using UnityEngine;
using Y2555.World;

namespace Y2555.EditorTools
{
    /// <summary>Zeichnet die Weltkarte als Bild – zur Kontrolle des Layouts.</summary>
    public static class MapPreview
    {
        public static readonly Color[] RegionColors =
        {
            new Color(0.36f, 0.52f, 0.30f), // Overgrowth
            new Color(0.62f, 0.24f, 0.62f), // Neon
            new Color(0.12f, 0.36f, 0.20f), // Whisperwood
            new Color(0.52f, 0.52f, 0.48f), // Highlands
            new Color(0.78f, 0.52f, 0.28f), // Dunes
            new Color(0.62f, 0.66f, 0.56f), // Coast
        };

        public static Color RegionColor(RegionSample r)
        {
            return RegionColors[0] * r.overgrowth + RegionColors[1] * r.neon + RegionColors[2] * r.whisperwood
                 + RegionColors[3] * r.highlands + RegionColors[4] * r.dunes + RegionColors[5] * r.coast;
        }

        public static void Render()
        {
            const int size = 1024;
            var tex = new Texture2D(size, size, TextureFormat.RGB24, false);
            var px = new Color[size * size];
            float step = WorldMap.Size / size;
            var heights = new float[size * size];
            float minH = 1e9f, maxH = -1e9f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float wx = -WorldMap.Half + (x + 0.5f) * step, wz = -WorldMap.Half + (y + 0.5f) * step;
                float h = WorldMap.Height(wx, wz);
                heights[y * size + x] = h;
                minH = Mathf.Min(minH, h); maxH = Mathf.Max(maxH, h);
            }
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float wx = -WorldMap.Half + (x + 0.5f) * step, wz = -WorldMap.Half + (y + 0.5f) * step;
                float h = heights[y * size + x];
                float hx = heights[y * size + Mathf.Min(x + 1, size - 1)] - h;
                float hz = heights[Mathf.Min(y + 1, size - 1) * size + x] - h;
                float shade = Mathf.Clamp01(0.75f + (hx * 0.8f - hz * 0.5f) / step * 0.9f);
                Color c = RegionColor(WorldMap.Regions(wx, wz)) * shade * (0.75f + 0.5f * Mathf.InverseLerp(0f, 300f, h));
                if (h < WorldMap.SeaLevel) c = Color.Lerp(new Color(0.12f, 0.3f, 0.42f), new Color(0.03f, 0.1f, 0.2f), Mathf.Clamp01(-h / 30f));
                float host = WorldMap.Hostility(wx, wz);
                if (host > 0.72f) c = Color.Lerp(c, new Color(0.9f, 0.1f, 0.05f), 0.35f);
                else if (host > 0.34f) c = Color.Lerp(c, new Color(0.9f, 0.7f, 0.1f), 0.16f);
                else c = Color.Lerp(c, new Color(0.3f, 1f, 0.5f), 0.12f);
                float rd = WorldMap.RiverDistance(wx, wz, out _);
                if (rd < 12f && h < 130f) c = new Color(0.2f, 0.5f, 0.75f);
                if (WorldMap.HighwayDistance(wx, wz) < 7f) c = new Color(0.15f, 0.15f, 0.16f);
                if (WorldMap.DistanceToPolyline(new Vector2(wx, wz), WorldMap.MaglevPath, out _, out _) < 5f) c = new Color(0.9f, 0.9f, 1f);
                if (WorldMap.DistanceToPolyline(new Vector2(wx, wz), WorldMap.CablePath, out _, out _) < 16f) c = new Color(0.1f, 0.08f, 0.08f);
                px[y * size + x] = c;
            }
            void Dot(Vector2 p, Color c, int r)
            {
                int cx = Mathf.RoundToInt((p.x + WorldMap.Half) / step), cy = Mathf.RoundToInt((p.y + WorldMap.Half) / step);
                for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (dx * dx + dy * dy > r * r) continue;
                    int xx = cx + dx, yy = cy + dy;
                    if (xx < 0 || yy < 0 || xx >= size || yy >= size) continue;
                    px[yy * size + xx] = c;
                }
            }
            foreach (var f in WorldMap.Factories) Dot(f.pos, Color.red, 9);
            foreach (var hv in WorldMap.Havens) Dot(hv.pos, Color.green, 6);
            Dot(WorldMap.TitanSite, Color.cyan, 4);
            Dot(WorldMap.ElevatorAnchor, Color.black, 8);
            Dot(WorldMap.FreighterSite, Color.magenta, 5);
            Dot(WorldMap.SolarFieldSite, Color.yellow, 5);
            Dot(WorldMap.DamSite, Color.blue, 5);
            tex.SetPixels(px);
            tex.Apply();
            Directory.CreateDirectory("Screenshots");
            File.WriteAllBytes("Screenshots/_Karte.png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Forge.Log($"Kartenvorschau: Höhen {minH:F0} bis {maxH:F0} m, Start {WorldMap.Height(WorldMap.StartSite.x, WorldMap.StartSite.y):F1} m");
        }
    }
}
