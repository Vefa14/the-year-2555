using System.Collections.Generic;
using UnityEngine;
using Y2555.Core;

namespace Y2555.World
{
    public enum LotKind { Tower, Slab, Twin, Mega, Ruin, Round, Park, Rubble, Plaza }

    public class Lot
    {
        public int id;
        public Rect rect;          // Grundfläche des Gebäudes (xz)
        public Rect block;         // umgebender Block
        public LotKind kind;
        public float height;
        public float ground;
        public int seed;
        public int facade;         // Index der Fassadenvariante
        public bool neon;
        public bool garden;
        public bool antenna;
        public bool holo;
        public bool stairs;        // Feuertreppe aufs Dach
        public Vector2 Center => rect.center;
    }

    public class Street
    {
        public Vector2 a, b;
        public float width;
        public bool avenue;
    }

    /// <summary>
    /// Der Stadtplan von THE OVERGROWTH und NEON DISTRICT: Straßenraster, Blöcke, Grundstücke.
    /// Reine Daten – Generatoren bauen daraus die Stadt, die Karte zeichnet daraus den Grundriss.
    /// </summary>
    public class CityPlan
    {
        public readonly List<Lot> lots = new List<Lot>();
        public readonly List<Street> streets = new List<Street>();
        public readonly List<float> xs = new List<float>();
        public readonly List<float> zs = new List<float>();
        public readonly List<float> xw = new List<float>();
        public readonly List<float> zw = new List<float>();

        static CityPlan cached;
        public static CityPlan Get() => cached ?? (cached = new CityPlan());

        public const float MaglevClearance = 26f;

        CityPlan()
        {
            var rng = new Rng(2555);
            float min = -WorldMap.CityRadius - 60f, max = WorldMap.CityRadius + 60f;
            BuildAxis(ref rng, WorldMap.CityCenter.x + min, WorldMap.CityCenter.x + max, WorldMap.NeonCenter.x, xs, xw);
            BuildAxis(ref rng, WorldMap.CityCenter.y + min, WorldMap.CityCenter.y + max, WorldMap.NeonCenter.y, zs, zw);

            for (int i = 0; i < xs.Count; i++)
                streets.Add(new Street { a = new Vector2(xs[i], zs[0]), b = new Vector2(xs[i], zs[zs.Count - 1]), width = xw[i], avenue = xw[i] > 24f });
            for (int j = 0; j < zs.Count; j++)
                streets.Add(new Street { a = new Vector2(xs[0], zs[j]), b = new Vector2(xs[xs.Count - 1], zs[j]), width = zw[j], avenue = zw[j] > 24f });

            int id = 0;
            for (int i = 0; i < xs.Count - 1; i++)
            for (int j = 0; j < zs.Count - 1; j++)
            {
                var block = Rect.MinMaxRect(xs[i] + xw[i] * 0.5f, zs[j] + zw[j] * 0.5f, xs[i + 1] - xw[i + 1] * 0.5f, zs[j + 1] - zw[j + 1] * 0.5f);
                if (block.width < 24f || block.height < 24f) continue;
                var brng = new Rng(i * 7919 + j * 104729 + 17);
                Subdivide(block, ref brng, ref id);
            }
        }

        static void BuildAxis(ref Rng rng, float from, float to, float neonCenter, List<float> pos, List<float> widths)
        {
            float c = from;
            int n = 0;
            while (c < to)
            {
                bool avenue = n % 3 == 0;
                pos.Add(c);
                widths.Add(avenue ? rng.Range(30f, 38f) : rng.Range(16f, 21f));
                // im Neon District enger
                float dn = Mathf.Abs(c - neonCenter);
                float gap = dn < WorldMap.NeonRadius ? rng.Range(58f, 92f) : rng.Range(92f, 168f);
                c += gap;
                n++;
            }
        }

        static float AxisDistance(float v, List<float> pos, List<float> width)
        {
            float best = float.MaxValue;
            for (int i = 0; i < pos.Count; i++)
            {
                float d = Mathf.Abs(v - pos[i]) - width[i] * 0.5f;
                if (d < best) best = d;
            }
            return best;
        }

        /// <summary>Abstand zur nächsten Straßenkante: negativ auf der Fahrbahn, positiv im Block.</summary>
        public float StreetDistance(float x, float z)
        {
            if (x < xs[0] - 40f || x > xs[xs.Count - 1] + 40f || z < zs[0] - 40f || z > zs[zs.Count - 1] + 40f) return 999f;
            return Mathf.Min(AxisDistance(x, xs, xw), AxisDistance(z, zs, zw));
        }

        /// <summary>Liegt der Punkt auf einem bebauten Grundstück (mit Rand)?</summary>
        public Lot LotAt(float x, float z, float margin = 3f)
        {
            for (int i = 0; i < lots.Count; i++)
            {
                var r = lots[i].rect;
                if (x > r.xMin - margin && x < r.xMax + margin && z > r.yMin - margin && z < r.yMax + margin) return lots[i];
            }
            return null;
        }

        public static bool Buildable(Rect r)
        {
            // alle vier Ecken und die Mitte müssen auf der Stadtplatte liegen
            Vector2[] pts = { r.center, new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax) };
            foreach (var p in pts)
            {
                var reg = WorldMap.Regions(p.x, p.y);
                if (reg.overgrowth + reg.neon < 0.56f) return false;
                if (WorldMap.RiverDistance(p.x, p.y, out _) < 46f) return false;
                if (WorldMap.DistanceToPolyline(p, WorldMap.MaglevPath, out _, out _) < MaglevClearance) return false;
                if (WorldMap.HighwayDistance(p.x, p.y) < 20f) return false;
            }
            // die Trasse darf auch nicht mitten durchs Gebäude laufen
            for (int k = 0; k <= 8; k++)
            {
                Vector2 p = new Vector2(Mathf.Lerp(r.xMin, r.xMax, k / 8f), r.center.y);
                Vector2 q = new Vector2(r.center.x, Mathf.Lerp(r.yMin, r.yMax, k / 8f));
                if (WorldMap.DistanceToPolyline(p, WorldMap.MaglevPath, out _, out _) < MaglevClearance) return false;
                if (WorldMap.DistanceToPolyline(q, WorldMap.MaglevPath, out _, out _) < MaglevClearance) return false;
            }
            return true;
        }

        void Subdivide(Rect block, ref Rng rng, ref int id)
        {
            var c = block.center;
            var reg = WorldMap.Regions(c.x, c.y);
            bool neon = reg.neon > 0.35f;
            // Altmarkt: freier Platz
            var market = WorldMap.Havens[5];
            if (Vector2.Distance(c, market.pos) < 70f)
            {
                lots.Add(new Lot { id = id++, rect = block, block = block, kind = LotKind.Plaza, ground = WorldMap.CityFloor(c.x, c.y), seed = (int)rng.Next() });
                return;
            }

            var parts = new List<Rect>();
            Split(block, ref rng, neon ? 34f : 52f, neon ? 2 : 1, parts);
            foreach (var part in parts)
            {
                float inset = neon ? rng.Range(1.5f, 3.5f) : rng.Range(3f, 7f);
                var r = Rect.MinMaxRect(part.xMin + inset, part.yMin + inset, part.xMax - inset, part.yMax - inset);
                if (r.width < 16f || r.height < 16f) continue;
                if (!Buildable(r)) continue;

                var lot = new Lot { id = id++, rect = r, block = block, neon = neon, seed = (int)(rng.Next() & 0x7FFFFFFF) };
                float dist = Vector2.Distance(r.center, WorldMap.CityCenter) / WorldMap.CityRadius;
                float central = Mathf.Clamp01(1f - dist);
                float roll = rng.Value;
                // Grundfläche in Höhe umsetzen: schlanke Türme hoch, breite Blöcke flacher
                float baseH = Mathf.Lerp(64f, 300f, Mathf.Pow(central, 0.9f)) * rng.Range(0.42f, 1.5f);
                if (neon) baseH = rng.Range(38f, 170f);
                lot.height = Mathf.Max(baseH, 22f);
                lot.ground = MinGround(r);
                lot.facade = neon ? 4 + rng.Range(0, 2) : rng.Range(0, 4);
                lot.garden = rng.Chance(neon ? 0.25f : 0.7f);
                lot.antenna = rng.Chance(0.35f);
                lot.holo = rng.Chance(neon ? 0.8f : 0.22f);
                lot.stairs = lot.height < 62f && rng.Chance(0.55f);

                if (!neon && roll < 0.07f) { lot.kind = LotKind.Park; lot.height = 0f; }
                else if (!neon && roll < 0.12f) { lot.kind = LotKind.Rubble; lot.height = rng.Range(8f, 22f); }
                else if (roll < 0.26f) { lot.kind = LotKind.Ruin; lot.height *= 0.9f; }
                else if (roll < 0.36f && Mathf.Min(r.width, r.height) > 40f) { lot.kind = LotKind.Twin; lot.height *= 1.15f; }
                else if (roll < 0.46f && r.width * r.height > 4300f && central > 0.16f && !neon) { lot.kind = LotKind.Mega; lot.height = rng.Range(380f, 640f); }
                else if (roll < 0.5f && central > 0.25f && !neon) { lot.kind = LotKind.Tower; lot.height = rng.Range(430f, 690f); lot.antenna = true; }
                else if (roll < 0.56f) { lot.kind = LotKind.Round; }
                else if (roll < 0.7f && Mathf.Max(r.width, r.height) > 60f) { lot.kind = LotKind.Slab; lot.height *= 0.8f; }
                else lot.kind = LotKind.Tower;
                lots.Add(lot);
            }
        }

        static float MinGround(Rect r)
        {
            float g = WorldMap.Height(r.center.x, r.center.y);
            g = Mathf.Min(g, WorldMap.Height(r.xMin, r.yMin));
            g = Mathf.Min(g, WorldMap.Height(r.xMax, r.yMin));
            g = Mathf.Min(g, WorldMap.Height(r.xMin, r.yMax));
            g = Mathf.Min(g, WorldMap.Height(r.xMax, r.yMax));
            return g;
        }

        static void Split(Rect r, ref Rng rng, float minSide, int depth, List<Rect> output)
        {
            bool wide = r.width >= r.height;
            float longSide = wide ? r.width : r.height;
            if (depth <= 0 && longSide < minSide * 2.6f || longSide < minSide * 1.9f || (depth <= 0 && rng.Chance(0.45f)))
            {
                output.Add(r);
                return;
            }
            float gap = rng.Range(5f, 9f);
            float t = rng.Range(0.38f, 0.62f);
            if (wide)
            {
                float cut = r.xMin + r.width * t;
                Split(Rect.MinMaxRect(r.xMin, r.yMin, cut - gap * 0.5f, r.yMax), ref rng, minSide, depth - 1, output);
                Split(Rect.MinMaxRect(cut + gap * 0.5f, r.yMin, r.xMax, r.yMax), ref rng, minSide, depth - 1, output);
            }
            else
            {
                float cut = r.yMin + r.height * t;
                Split(Rect.MinMaxRect(r.xMin, r.yMin, r.xMax, cut - gap * 0.5f), ref rng, minSide, depth - 1, output);
                Split(Rect.MinMaxRect(r.xMin, cut + gap * 0.5f, r.xMax, r.yMax), ref rng, minSide, depth - 1, output);
            }
        }
    }
}
