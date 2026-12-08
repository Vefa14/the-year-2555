using System.Collections.Generic;
using UnityEngine;
using Y2555.Core;
using Y2555.World;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Erzeugt die Gebäude der Megastadt. Jedes Gebäude entsteht in zwei Stufen:
    /// "hi" mit allen Details (Gesimse, Stützen, Dachgärten, Ranken, Reklamen) und "lo" als Baukörper für die Ferne.
    /// Lokaler Ursprung: Mitte des Grundstücks auf Bodenhöhe.
    /// </summary>
    public static class BuildingForge
    {
        public const int SFacade = 0, SConcrete = 1, SMetal = 2, SRoof = 3, SLeaf = 4, SVine = 5, SGlow = 6, SHolo = 7, SWarn = 8;
        public const int SGlass = 9, SShutter = 10, SPave = 11, SPaint = 12, SSign = 13, SBark = 14, SCurb = 15, SVoid = 16;
        public const int SlotCount = 17;

        static readonly string[] AccentMats = { "LackTeal", "LackRot", "LackGelb", "LackOrange", "LackWeiss" };

        /// <summary>Gescannte Requisiten des zuletzt gebauten Gebäudes (füllt Build, liest CityForge).</summary>
        public static readonly List<PropSpot> Props = new List<PropSpot>();
        public const int LoFacade = 0, LoRoof = 1, LoConcrete = 2, LoLeaf = 3;

        public static readonly string[] FacadeMats = { "FassadeHell", "FassadeDunkel", "FassadeWarm", "FassadeGlas", "FassadeNeon", "FassadeNeonCyan" };

        public static Material[] HiMaterials(Lot lot)
        {
            return new[]
            {
                Forge.LoadMat(FacadeMats[lot.facade]), Forge.LoadMat("Beton"), Forge.LoadMat("StahlDunkel"), Forge.LoadMat("Dach"),
                Forge.LoadMat("LaubFest"), Forge.LoadMat("Ranke"), Forge.LoadMat(lot.neon ? "NeonCyan" : "LichtWarm"),
                Forge.LoadMat(lot.seed % 2 == 0 ? "HoloReklame" : "HoloReklameWarm"), Forge.LoadMat("LichtWarnRot"),
                Forge.LoadMat("Schaufenster"), Forge.LoadMat("Rolltor"), Forge.LoadMat("Pflaster"), Forge.LoadMat(AccentMats[lot.seed % AccentMats.Length]),
                Forge.LoadMat("Leuchtschild"), Forge.LoadMat("Stamm"), Forge.LoadMat("Bordstein"), Forge.LoadMat("Dunkel")
            };
        }

        public static Material[] LoMaterials(Lot lot)
        {
            return new[] { Forge.LoadMat(FacadeMats[lot.facade]), Forge.LoadMat("Dach"), Forge.LoadMat("Beton"), Forge.LoadMat("LaubFern") };
        }

        class Ctx
        {
            public Lot lot;
            public MeshBuilder hi, lo;
            public Rng rng;
            public float seed;       // 0..1 für den Fassadenshader
            public float height;     // Gesamthöhe für den Fassadenshader
            public float floor = 3.8f;
        }

        // ------------------------------------------------------------------ Einstieg

        public static void Build(Lot lot, MeshBuilder hi, MeshBuilder lo)
        {
            var c = new Ctx { lot = lot, hi = hi, lo = lo, rng = new Rng(lot.seed), seed = (lot.seed % 9973) / 9973f, height = lot.height };
            Props.Clear();
            hi.Sub(SlotCount - 1); hi.Sub(0);
            lo.Sub(3); lo.Sub(0);
            float w = lot.rect.width, d = lot.rect.height;
            var foot = Rect.MinMaxRect(-w / 2f, -d / 2f, w / 2f, d / 2f);

            switch (lot.kind)
            {
                case LotKind.Tower: Tower(c, foot, lot.height); break;
                case LotKind.Slab: Slab(c, foot, lot.height); break;
                case LotKind.Twin: Twin(c, foot, lot.height); break;
                case LotKind.Mega: Mega(c, foot, lot.height); break;
                case LotKind.Ruin: Ruin(c, foot, lot.height); break;
                case LotKind.Round: Round(c, foot, lot.height); break;
                case LotKind.Rubble: Rubble(c, foot, lot.height); break;
            }
            Apron(c, foot);
        }

        // ------------------------------------------------------------------ Bausteine

        static Rect Inset(Rect r, float a) => Rect.MinMaxRect(r.xMin + a, r.yMin + a, r.xMax - a, r.yMax - a);
        static Rect Inset(Rect r, float ax, float az) => Rect.MinMaxRect(r.xMin + ax, r.yMin + az, r.xMax - ax, r.yMax - az);

        /// <summary>Vier Fassadenwände mit durchlaufenden Meter-UVs.</summary>
        static void FacadeWalls(MeshBuilder mb, int slot, Rect r, float y0, float y1, float seed, float bHeight, float growth = 0f, float aoBottom = 1f)
        {
            if (y1 <= y0 + 0.01f) return;
            mb.Sub(slot);
            var saved = mb.extra; var savedCol = mb.color;
            mb.extra = new Vector2(seed, bHeight);
            Vector3[] p =
            {
                new Vector3(r.xMin, 0, r.yMin), new Vector3(r.xMax, 0, r.yMin), new Vector3(r.xMax, 0, r.yMax), new Vector3(r.xMin, 0, r.yMax)
            };
            Vector3[] n = { Vector3.back, Vector3.right, Vector3.forward, Vector3.left };
            float u = 0f;
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = p[i], b = p[(i + 1) % 4];
                float len = Vector3.Distance(a, b);
                var cBot = new Color(0, aoBottom, 0, growth);
                var cTop = new Color(0, 1, 0, growth);
                mb.QuadColored(a + Vector3.up * y0, a + Vector3.up * y1, b + Vector3.up * y1, b + Vector3.up * y0, n[i],
                    new Vector2(u, y0), new Vector2(u, y1), new Vector2(u + len, y1), new Vector2(u + len, y0), cBot, cTop, cTop, cBot);
                u += len;
            }
            mb.extra = saved; mb.color = savedCol;
        }

        static void FlatRoof(MeshBuilder mb, int slot, Rect r, float y)
        {
            mb.Sub(slot);
            mb.Quad(new Vector3(r.xMin, y, r.yMin), new Vector3(r.xMin, y, r.yMax), new Vector3(r.xMax, y, r.yMax), new Vector3(r.xMax, y, r.yMin),
                Vector3.up, new Vector2(r.xMin, r.yMin), new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax), new Vector2(r.xMax, r.yMin));
        }

        static void BoxAt(MeshBuilder mb, int slot, float x0, float y0, float z0, float x1, float y1, float z1, float bevel = 0f)
        {
            mb.Sub(slot);
            mb.Box(new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f), new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0)), bevel);
        }

        /// <summary>Ein Geschossblock mit Fassade, Eckstützen, Gesimsen und Attika.</summary>
        static void Tier(Ctx c, Rect r, float y0, float y1, int style, bool closeTop = true, float growth = 0f)
        {
            FacadeWalls(c.hi, SFacade, r, y0, y1, c.seed, c.height, growth, y0 < 1f ? 0.55f : 1f);
            FacadeWalls(c.lo, LoFacade, r, y0, y1, c.seed, c.height, growth, y0 < 1f ? 0.55f : 1f);
            var hi = c.hi;
            hi.color = new Color(0, 1, 0, growth);
            float h = y1 - y0;

            // Eckstützen
            if (style != 2)
            {
                float cw = Mathf.Clamp(Mathf.Min(r.width, r.height) * 0.06f, 1.2f, 3.2f);
                float o = 0.45f;
                BoxAt(hi, SConcrete, r.xMin - o, y0, r.yMin - o, r.xMin + cw, y1, r.yMin + cw, 0.18f);
                BoxAt(hi, SConcrete, r.xMax - cw, y0, r.yMin - o, r.xMax + o, y1, r.yMin + cw, 0.18f);
                BoxAt(hi, SConcrete, r.xMin - o, y0, r.yMax - cw, r.xMin + cw, y1, r.yMax + o, 0.18f);
                BoxAt(hi, SConcrete, r.xMax - cw, y0, r.yMax - cw, r.xMax + o, y1, r.yMax + o, 0.18f);
            }
            // Gesimsbänder
            if (style == 0 || style == 3)
            {
                int every = style == 0 ? 6 : 10;
                float step = c.floor * every;
                for (float y = y0 + step; y < y1 - 2f; y += step)
                    Band(hi, SConcrete, r, y - 0.35f, y + 0.35f, 0.7f);
            }
            // senkrechte Lamellen
            if (style == 1)
            {
                float spacing = 6.4f;
                hi.Sub(SMetal);
                for (float x = r.xMin + spacing; x < r.xMax - 1f; x += spacing)
                {
                    BoxAt(hi, SMetal, x - 0.18f, y0, r.yMin - 0.9f, x + 0.18f, y1, r.yMin);
                    BoxAt(hi, SMetal, x - 0.18f, y0, r.yMax, x + 0.18f, y1, r.yMax + 0.9f);
                }
                for (float z = r.yMin + spacing; z < r.yMax - 1f; z += spacing)
                {
                    BoxAt(hi, SMetal, r.xMin - 0.9f, y0, z - 0.18f, r.xMin, y1, z + 0.18f);
                    BoxAt(hi, SMetal, r.xMax, y0, z - 0.18f, r.xMax + 0.9f, y1, z + 0.18f);
                }
            }
            // Balkonbänder
            if (style == 2)
            {
                float step = c.floor * 2f;
                for (float y = y0 + step; y < y1 - 1f; y += step)
                    Band(hi, SConcrete, r, y - 0.2f, y + 0.12f, 1.5f);
            }
            if (closeTop)
            {
                Band(hi, SConcrete, r, y1 - 0.5f, y1 + 0.9f, 0.55f);
                FlatRoof(hi, SRoof, r, y1);
                FlatRoof(c.lo, LoRoof, r, y1);
            }
        }

        /// <summary>Umlaufendes Band (vier Quader) außen um ein Rechteck.</summary>
        static void Band(MeshBuilder mb, int slot, Rect r, float y0, float y1, float depth)
        {
            BoxAt(mb, slot, r.xMin - depth, y0, r.yMin - depth, r.xMax + depth, y1, r.yMin + 0.05f);
            BoxAt(mb, slot, r.xMin - depth, y0, r.yMax - 0.05f, r.xMax + depth, y1, r.yMax + depth);
            BoxAt(mb, slot, r.xMin - depth, y0, r.yMin, r.xMin + 0.05f, y1, r.yMax);
            BoxAt(mb, slot, r.xMax - 0.05f, y0, r.yMin, r.xMax + depth, y1, r.yMax);
        }

        /// <summary>Sockelzone: Erdgeschoss mit Ladenfronten, Toren und Eingang (PodiumForge), darüber Fassade hinter den Stützen.</summary>
        static void Podium(Ctx c, Rect r, float y0, float y1)
        {
            PodiumForge.Build(c.hi, c.lot, r, y1, Props);
            float top = PodiumForge.Ground + Mathf.Min(4.5f, y1 - PodiumForge.Ground - 1.7f);
            if (y1 - top > 0.6f) FacadeWalls(c.hi, SFacade, Inset(r, 1.25f), top, y1, c.seed, c.height, 0f);
            c.lo.color = new Color(0, 0.8f, 0.3f, 0.2f);
            BoxAt(c.lo, LoConcrete, r.xMin, y0, r.yMin, r.xMax, y1, r.yMax);
            c.hi.color = new Color(0, 1, 0, 0);
            c.lo.color = new Color(0, 1, 0, 0);
        }

        /// <summary>Gehwegplatte und Fundament, damit nichts über Geländestufen schwebt.</summary>
        static void Apron(Ctx c, Rect foot)
        {
            if (c.lot.kind == LotKind.Park) return;
            PodiumForge.Sidewalk(c.hi, c.lo, foot, 3.4f);
        }

        // ------------------------------------------------------------------ Dachaufbauten

        static void RoofDressing(Ctx c, Rect r, float y, bool garden, bool antenna, float scale = 1f)
        {
            var hi = c.hi;
            var rng = c.rng;
            hi.color = new Color(0, 1, 0.4f, 0.5f);
            float area = r.width * r.height;
            // Technikaufbauten
            int boxes = Mathf.Clamp(Mathf.RoundToInt(area / 500f), 1, 6);
            for (int i = 0; i < boxes; i++)
            {
                float bw = rng.Range(3f, 9f), bd = rng.Range(3f, 8f), bh = rng.Range(2f, 5.5f);
                float x = rng.Range(r.xMin + bw, r.xMax - bw), z = rng.Range(r.yMin + bd, r.yMax - bd);
                BoxAt(hi, rng.Chance(0.5f) ? SConcrete : SMetal, x - bw / 2, y, z - bd / 2, x + bw / 2, y + bh, z + bd / 2, 0.12f);
                if (rng.Chance(0.4f))
                {
                    hi.Sub(SMetal);
                    hi.Cylinder(new Vector3(x + bw * 0.2f, y + bh, z), 0.55f, 0.55f, rng.Range(1.5f, 4f), 10);
                }
            }
            // Wassertank
            if (rng.Chance(0.45f) && area > 500f)
            {
                float x = rng.Range(r.xMin + 5f, r.xMax - 5f), z = rng.Range(r.yMin + 5f, r.yMax - 5f);
                hi.Sub(SMetal);
                for (int k = 0; k < 4; k++)
                {
                    float a = k * Mathf.PI / 2f + 0.78f;
                    hi.Cylinder(new Vector3(x + Mathf.Cos(a) * 1.8f, y, z + Mathf.Sin(a) * 1.8f), 0.14f, 0.14f, 3.2f, 6, false, false);
                }
                hi.Sub(SConcrete);
                hi.Cylinder(new Vector3(x, y + 3.2f, z), 2.5f, 2.5f, 4.2f, 16);
                hi.Cylinder(new Vector3(x, y + 7.4f, z), 2.5f, 0.3f, 1.3f, 16, false, true);
            }
            // Antennenmast mit Warnlicht
            if (antenna)
            {
                float x = rng.Range(r.xMin + 4f, r.xMax - 4f), z = rng.Range(r.yMin + 4f, r.yMax - 4f);
                float mh = rng.Range(14f, 46f) * scale;
                hi.Sub(SMetal);
                hi.Cylinder(new Vector3(x, y, z), 0.55f, 0.16f, mh, 8);
                for (int k = 1; k <= 3; k++)
                {
                    float yy = y + mh * k / 4f;
                    BoxAt(hi, SMetal, x - 2.2f + k * 0.4f, yy, z - 0.08f, x + 2.2f - k * 0.4f, yy + 0.16f, z + 0.08f);
                    BoxAt(hi, SMetal, x - 0.08f, yy + 0.5f, z - 1.8f + k * 0.3f, x + 0.08f, yy + 0.66f, z + 1.8f - k * 0.3f);
                }
                hi.Sub(SWarn);
                hi.Seed(rng.Value);
                hi.Sphere(new Vector3(x, y + mh + 0.4f, z), Vector3.one * 0.6f, 8, 6);
            }
            // Attika rund ums Dach mit Blechabdeckung
            hi.color = new Color(0.25f, 1f, 0.5f, 0.35f);
            {
                const float ph = 0.95f, pt = 0.34f;
                BoxAt(hi, SConcrete, r.xMin, y, r.yMin, r.xMax, y + ph, r.yMin + pt, 0.04f);
                BoxAt(hi, SConcrete, r.xMin, y, r.yMax - pt, r.xMax, y + ph, r.yMax, 0.04f);
                BoxAt(hi, SConcrete, r.xMin, y, r.yMin + pt, r.xMin + pt, y + ph, r.yMax - pt, 0.04f);
                BoxAt(hi, SConcrete, r.xMax - pt, y, r.yMin + pt, r.xMax, y + ph, r.yMax - pt, 0.04f);
                BoxAt(hi, SMetal, r.xMin - 0.06f, y + ph, r.yMin - 0.06f, r.xMax + 0.06f, y + ph + 0.05f, r.yMin + pt + 0.06f);
                BoxAt(hi, SMetal, r.xMin - 0.06f, y + ph, r.yMax - pt - 0.06f, r.xMax + 0.06f, y + ph + 0.05f, r.yMax + 0.06f);
                BoxAt(hi, SMetal, r.xMin - 0.06f, y + ph, r.yMin + pt, r.xMin + pt + 0.06f, y + ph + 0.05f, r.yMax - pt);
                BoxAt(hi, SMetal, r.xMax - pt - 0.06f, y + ph, r.yMin + pt, r.xMax + 0.06f, y + ph + 0.05f, r.yMax - pt);
            }
            hi.color = new Color(0.1f, 1f, 0.45f, 0.4f);
            if (area > 260f)
            {
                // Treppenhauskopf mit Tür
                float sx0 = rng.Range(r.xMin + 3f, r.xMax - 7f), sz0 = rng.Range(r.yMin + 3f, r.yMax - 6f);
                BoxAt(hi, SConcrete, sx0, y, sz0, sx0 + 3.6f, y + 2.9f, sz0 + 3f, 0.06f);
                BoxAt(hi, SMetal, sx0 - 0.15f, y + 2.9f, sz0 - 0.15f, sx0 + 3.75f, y + 3.02f, sz0 + 3.15f);
                BoxAt(hi, SShutter, sx0 + 1.2f, y + 0.05f, sz0 - 0.05f, sx0 + 2.3f, y + 2.15f, sz0 + 0.02f);
                // Klimageräte in Reihe: Gehäuse, Lüfterring, Sockel
                int units = Mathf.Clamp(Mathf.RoundToInt(area / 220f), 2, 7);
                float ux = rng.Range(r.xMin + 2.5f, r.xMax - units * 2.6f - 2f), uz = rng.Range(r.yMin + 2.5f, r.yMax - 4f);
                for (int u = 0; u < units; u++)
                {
                    float x0 = ux + u * 2.6f;
                    if (x0 + 2f > r.xMax - 1f) break;
                    BoxAt(hi, SConcrete, x0, y, uz, x0 + 2f, y + 0.25f, uz + 1.6f);
                    BoxAt(hi, SMetal, x0 + 0.1f, y + 0.25f, uz + 0.1f, x0 + 1.9f, y + 1.5f, uz + 1.5f, 0.05f);
                    hi.Sub(SVoid);
                    hi.Cylinder(new Vector3(x0 + 1f, y + 1.5f, uz + 0.8f), 0.6f, 0.6f, 0.04f, 12);
                    hi.Sub(SMetal);
                    hi.Cylinder(new Vector3(x0 + 1f, y + 1.5f, uz + 0.8f), 0.68f, 0.68f, 0.1f, 12, false, false);
                    for (int b = 0; b < 3; b++) { hi.Push(); hi.Translate(x0 + 1f, y + 1.58f, uz + 0.8f); hi.Rotate(0, b * 60f, 0); hi.Box(Vector3.zero, new Vector3(1.3f, 0.02f, 0.05f)); hi.Pop(); }
                }
                // Rohrtrasse auf Stützen quer übers Dach
                float pz = rng.Range(r.yMin + 2f, r.yMax - 2f);
                hi.Sub(SMetal);
                for (int q = 0; q < 3; q++)
                    hi.Tube(new List<Vector3> { new Vector3(r.xMin + 1.2f, y + 0.5f + q * 0.02f, pz + q * 0.34f), new Vector3(r.xMax - 1.2f, y + 0.5f + q * 0.02f, pz + q * 0.34f) }, 0.11f - q * 0.02f, 6, null, true);
                for (float px = r.xMin + 2f; px < r.xMax - 1.5f; px += 5f) BoxAt(hi, SConcrete, px - 0.15f, y, pz - 0.2f, px + 0.15f, y + 0.4f, pz + 0.9f);
                // Oberlichter oder Sonnenkollektoren
                if (rng.Chance(0.5f))
                {
                    int rows = Mathf.Clamp(Mathf.RoundToInt(r.height / 9f), 1, 4), cols = Mathf.Clamp(Mathf.RoundToInt(r.width / 6f), 2, 7);
                    float ox = r.xMin + (r.width - cols * 4.2f) * 0.5f, oz = r.yMin + r.height * 0.58f;
                    for (int rw = 0; rw < rows; rw++)
                        for (int cl = 0; cl < cols; cl++)
                        {
                            float x0 = ox + cl * 4.2f, z0 = oz + rw * 3f;
                            if (z0 + 2.4f > r.yMax - 1.2f || x0 < r.xMin + 1.2f || x0 + 3.8f > r.xMax - 1.2f) continue;
                            hi.Sub(SGlass);
                            hi.Push(); hi.Translate(x0 + 1.9f, y + 0.95f, z0 + 1f); hi.Rotate(-24f, 0, 0);
                            hi.Box(Vector3.zero, new Vector3(3.8f, 0.06f, 2.2f));
                            hi.Sub(SMetal);
                            hi.Box(new Vector3(0, -0.05f, 0), new Vector3(3.9f, 0.05f, 2.3f));
                            hi.Pop();
                            BoxAt(hi, SMetal, x0 + 0.3f, y, z0 + 1.7f, x0 + 0.42f, y + 1.35f, z0 + 1.82f);
                            BoxAt(hi, SMetal, x0 + 3.4f, y, z0 + 1.7f, x0 + 3.52f, y + 1.35f, z0 + 1.82f);
                        }
                }
                else
                {
                    int n = Mathf.Clamp(Mathf.RoundToInt(r.width / 7f), 1, 5);
                    for (int i = 0; i < n; i++)
                    {
                        float x0 = r.xMin + 2.5f + i * (r.width - 5f) / n, z0 = r.yMin + r.height * 0.62f;
                        if (z0 + 4.5f > r.yMax - 1.2f) continue;
                        BoxAt(hi, SConcrete, x0, y, z0, x0 + 3.2f, y + 0.45f, z0 + 4.4f, 0.04f);
                        hi.Sub(SGlass);
                        hi.Push(); hi.Translate(x0 + 1.6f, y + 0.72f, z0 + 2.2f);
                        hi.Push(); hi.Rotate(0, 0, 22f); hi.Box(new Vector3(-0.78f, 0, 0), new Vector3(1.7f, 0.05f, 4.3f)); hi.Pop();
                        hi.Push(); hi.Rotate(0, 0, -22f); hi.Box(new Vector3(0.78f, 0, 0), new Vector3(1.7f, 0.05f, 4.3f)); hi.Pop();
                        hi.Pop();
                    }
                }
            }
            hi.color = new Color(0, 1, 0, 0);
            // Dachwald
            if (garden)
            {
                int trees = Mathf.Clamp(Mathf.RoundToInt(area / 160f), 2, 14);
                for (int i = 0; i < trees; i++)
                {
                    float x = rng.Range(r.xMin + 2f, r.xMax - 2f), z = rng.Range(r.yMin + 2f, r.yMax - 2f);
                    float tr = rng.Range(3.2f, 7.5f) * scale;
                    float th = rng.Range(4f, 11f) * scale;
                    RoofTree(hi, new Vector3(x, y, z), th, tr, ref rng);
                    LoBlob(c.lo, new Vector3(x, y + th, z), tr * 1.25f, rng.Value);
                }
                // Buschsaum an der Kante
                int bushes = Mathf.Clamp(Mathf.RoundToInt((r.width + r.height) / 9f), 3, 22);
                for (int i = 0; i < bushes; i++)
                {
                    Vector3 p = EdgePoint(r, rng.Value, 0.6f);
                    Canopy(hi, new Vector3(p.x, y + 0.8f, p.z), rng.Range(1.6f, 3.4f), 7, ref rng, 0.75f);
                }
                // Ranken hängen über die Kante
                int vines = Mathf.Clamp(Mathf.RoundToInt((r.width + r.height) / 14f), 2, 12);
                for (int i = 0; i < vines; i++)
                {
                    float t = rng.Value;
                    Vector3 p = EdgePoint(r, t, -0.35f, out Vector3 normal, out Vector3 along);
                    VineStrip(hi, new Vector3(p.x, y + 0.9f, p.z), along, normal, rng.Range(2.5f, 6f), Mathf.Min(rng.Range(9f, 60f), y - 2f), ref rng);
                }
            }
        }

        static Vector3 EdgePoint(Rect r, float t, float inset) => EdgePoint(r, t, inset, out _, out _);

        /// <summary>Punkt auf dem Umfang des Rechtecks (t = 0..1), um inset nach innen versetzt.</summary>
        static Vector3 EdgePoint(Rect r, float t, float inset, out Vector3 normal, out Vector3 along)
        {
            float per = 2f * (r.width + r.height);
            float d = t * per;
            if (d < r.width) { normal = Vector3.back; along = Vector3.right; return new Vector3(r.xMin + d, 0, r.yMin + inset); }
            d -= r.width;
            if (d < r.height) { normal = Vector3.right; along = Vector3.forward; return new Vector3(r.xMax - inset, 0, r.yMin + d); }
            d -= r.height;
            if (d < r.width) { normal = Vector3.forward; along = Vector3.left; return new Vector3(r.xMax - d, 0, r.yMax - inset); }
            d -= r.width;
            normal = Vector3.left; along = Vector3.back;
            return new Vector3(r.xMin + inset, 0, r.yMax - d);
        }

        /// <summary>Grober Laubkörper für die Ferne.</summary>
        static void LoBlob(MeshBuilder lo, Vector3 center, float radius, float variation)
        {
            lo.Sub(LoLeaf);
            var saved = lo.color;
            lo.color = new Color(0f, 0.75f, variation, variation * 0.7f);
            lo.Sphere(center, new Vector3(radius, radius * 0.72f, radius), 7, 4);
            lo.color = saved;
        }

        public static void RoofTree(MeshBuilder mb, Vector3 basePos, float height, float radius, ref Rng rng)
        {
            mb.Sub(SBark);
            var saved = mb.color;
            mb.color = new Color(0, 0.6f, 0.8f, 0f);
            var path = new List<Vector3>();
            Vector3 lean = new Vector3(rng.Range(-0.2f, 0.2f), 1f, rng.Range(-0.2f, 0.2f));
            for (int i = 0; i <= 3; i++) path.Add(basePos + lean * (height * i / 3f) + new Vector3(Mathf.Sin(i * 1.7f) * 0.25f, 0, Mathf.Cos(i * 2.1f) * 0.25f));
            mb.Tube(path, 0.32f + radius * 0.035f, 6, t => 1f - t * 0.6f, false);
            mb.color = saved;
            Vector3 top = path[3];
            int blobs = rng.Range(2, 5);
            Canopy(mb, top, radius, 13, ref rng);
            for (int i = 0; i < blobs; i++)
                Canopy(mb, top + new Vector3(rng.Range(-1f, 1f) * radius * 0.7f, rng.Range(-0.5f, 0.3f) * radius, rng.Range(-1f, 1f) * radius * 0.7f), radius * rng.Range(0.5f, 0.8f), 8, ref rng);
        }

        static readonly int[] CanopyTiles = { FoliageAtlasForge.TOak, FoliageAtlasForge.TOak + 1, FoliageAtlasForge.TBeech, FoliageAtlasForge.TBeech + 1, FoliageAtlasForge.TBirch };
        public static readonly int[] IvyTiles = { FoliageAtlasForge.TIvy, FoliageAtlasForge.TIvy + 1 };

        /// <summary>Laubkörper aus Zweigkarten (Laubatlas), die von der Mitte nach außen wachsen. cardSize &gt; 0: feste Kartengröße (große Kronen), sonst passend zum Radius.</summary>
        public static void Canopy(MeshBuilder mb, Vector3 center, float radius, int cards, ref Rng rng, float squash = 0.8f, int slot = SLeaf, float cardSize = 0f, int[] tiles = null)
        {
            tiles = tiles ?? CanopyTiles;
            float phase = rng.Value;
            int count = cardSize > 0f ? cards : Mathf.RoundToInt(cards * 1.6f);
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = rng.OnSphere;
                dir.y = dir.y * 0.8f + 0.2f;
                Vector3 scaled = Vector3.Scale(dir, new Vector3(1f, squash, 1f));
                float size = cardSize > 0f ? cardSize * rng.Range(0.8f, 1.25f) : radius * rng.Range(0.85f, 1.25f);
                Vector3 basePos = center + scaled * radius * (cardSize > 0f ? rng.Range(0.3f, 0.9f) : rng.Range(0.05f, 0.4f));
                Vector3 axis = (scaled.normalized + rng.OnSphere * 0.5f + Vector3.up * 0.2f).normalized;
                TreeForge.Card(mb, slot, basePos - axis * size * 0.1f, axis, size, tiles[rng.Range(0, tiles.Length)], center, radius + size * 0.5f, phase, rng.Value, rng.Range(-60f, 60f));
            }
        }

        /// <summary>Hängende Ranke: Efeukarten, die an der Wand herabfallen (Ansatz oben).</summary>
        public static void VineStrip(MeshBuilder mb, Vector3 top, Vector3 along, Vector3 normal, float width, float length, ref Rng rng, int slot = SVine)
        {
            if (length < 3f) return;
            mb.Sub(slot);
            float seg = Mathf.Clamp(width * 1.15f, 2.2f, 6f);
            int n = Mathf.Max(1, Mathf.RoundToInt(length / (seg * 0.8f)));
            float phase = rng.Value, variation = rng.Value;
            Vector3 center = top + normal * 0.3f;
            float drift = 0f;
            for (int i = 0; i < n; i++)
            {
                float t0 = (float)i / n, t1 = Mathf.Min(1f, t0 + 1.25f / n);
                float w = width * (1f - t0 * 0.5f);
                float d1 = drift + rng.Range(-0.7f, 0.7f);
                float y0 = length * t0, y1 = Mathf.Min(length, y0 + seg);
                Vector3 c0 = center + along * drift + Vector3.down * y0 + normal * (0.12f + t0 * 0.2f + (i % 2) * 0.06f);
                Vector3 c1 = center + along * d1 + Vector3.down * y1 + normal * (0.12f + t1 * 0.2f + (i % 2) * 0.06f);
                Vector3 nrm = (normal + Vector3.up * 0.3f).normalized;
                Color ca = new Color(0.15f + t0 * 0.85f, 0.95f - t0 * 0.25f, phase, variation);
                Color cb = new Color(0.15f + t1 * 0.85f, 0.95f - t1 * 0.25f, phase, variation);
                Vector4 uv = FoliageAtlasForge.TileUV(IvyTiles[rng.Range(0, IvyTiles.Length)]);
                bool flip = rng.Chance(0.5f);
                float u0 = flip ? uv.x + uv.z : uv.x, u1 = flip ? uv.x : uv.x + uv.z;
                int i0 = mb.Vert(c1 - along * w * 0.5f, nrm, new Vector2(u0, uv.y), cb);
                int i1 = mb.Vert(c0 - along * w * 0.5f, nrm, new Vector2(u0, uv.y + uv.w), ca);
                int i2 = mb.Vert(c0 + along * w * 0.5f, nrm, new Vector2(u1, uv.y + uv.w), ca);
                int i3 = mb.Vert(c1 + along * w * 0.5f, nrm, new Vector2(u1, uv.y), cb);
                mb.Tri(i0, i1, i2);
                mb.Tri(i0, i2, i3);
                drift = d1;
            }
        }

        /// <summary>Hologramm-Reklame an einer Fassadenseite.</summary>
        static void HoloSign(Ctx c, Rect r, float y, float w, float h, int side)
        {
            var hi = c.hi;
            float off = 1.4f;
            Vector3 a, b;
            Vector3 up = Vector3.up * h;
            switch (side)
            {
                case 0: a = new Vector3(-w / 2f, y, r.yMin - off); b = new Vector3(w / 2f, y, r.yMin - off); break;
                case 1: a = new Vector3(r.xMax + off, y, -w / 2f); b = new Vector3(r.xMax + off, y, w / 2f); break;
                case 2: a = new Vector3(w / 2f, y, r.yMax + off); b = new Vector3(-w / 2f, y, r.yMax + off); break;
                default: a = new Vector3(r.xMin - off, y, w / 2f); b = new Vector3(r.xMin - off, y, -w / 2f); break;
            }
            hi.Sub(SHolo);
            hi.Seed(c.rng.Value);
            hi.Quad(a, a + up, b + up, b);
            // Projektorleiste
            Vector3 mid = (a + b) / 2f;
            Vector3 dir = (b - a).normalized;
            hi.color = new Color(0.4f, 1, 0.2f, 0);
            hi.Sub(SMetal);
            hi.Push();
            hi.Translate(mid + Vector3.down * 0.4f);
            hi.Rotate(Quaternion.LookRotation(Vector3.Cross(dir, Vector3.up), Vector3.up));
            hi.Box(Vector3.zero, new Vector3(w + 0.8f, 0.5f, 0.7f), 0.08f);
            hi.Box(new Vector3(-w * 0.4f, 0, 0.9f), new Vector3(0.3f, 0.3f, 1.6f));
            hi.Box(new Vector3(w * 0.4f, 0, 0.9f), new Vector3(0.3f, 0.3f, 1.6f));
            hi.Pop();
            hi.color = new Color(0, 1, 0, 0);
        }

        /// <summary>Feuertreppe im Zickzack an der -Z-Seite bis aufs Dach.</summary>
        static void FireStairs(Ctx c, Rect r, float height)
        {
            var hi = c.hi; var lo = c.lo;
            float run = 6.4f, rise = 3.8f, depth = 1.5f, w = 1.3f;
            float x0 = Mathf.Clamp(c.rng.Range(r.xMin + 2f, r.xMax - run - 4f), r.xMin + 1f, r.xMax - run - 2f);
            float z = r.yMin - depth - 0.2f;
            int flights = Mathf.CeilToInt(height / rise);
            hi.color = new Color(0.6f, 0.9f, 0.6f, 0);
            for (int f = 0; f < flights; f++)
            {
                float y = f * rise;
                bool right = (f & 1) == 0;
                float xa = right ? x0 : x0 + run, xb = right ? x0 + run : x0;
                float top = Mathf.Min(y + rise, height + 0.05f);
                // Lauf als schräge Platte (begehbar) + Stufenkanten
                Vector3 a = new Vector3(xa, y, z), b = new Vector3(xb, top, z);
                Vector3 side = Vector3.forward * w;
                hi.Sub(SMetal);
                hi.Quad(a, a + side, b + side, b);
                hi.Quad(b, b + side, a + side, a);
                lo.Sub(LoConcrete);
                lo.Quad(a, a + side, b + side, b);
                lo.Quad(b, b + side, a + side, a);
                int steps = 10;
                for (int s = 0; s < steps; s++)
                {
                    float t = (s + 0.5f) / steps;
                    Vector3 p = Vector3.Lerp(a, b, t);
                    BoxAt(hi, SMetal, p.x - 0.32f, p.y - 0.05f, z, p.x + 0.32f, p.y + 0.12f, z + w);
                }
                // Podest
                float px = xb + (right ? 0.0f : -1.6f);
                BoxAt(hi, SMetal, px, top - 0.12f, z, px + 1.6f, top, z + depth + 0.2f);
                BoxAt(lo, LoConcrete, px, top - 0.12f, z, px + 1.6f, top, z + depth + 0.2f);
                // Geländerpfosten und Holm
                for (int s = 0; s <= 4; s++)
                {
                    Vector3 p = Vector3.Lerp(a, b, s / 4f);
                    BoxAt(hi, SMetal, p.x - 0.04f, p.y, z - 0.04f, p.x + 0.04f, p.y + 1.1f, z + 0.04f);
                }
                hi.Sub(SMetal);
                hi.Tube(new List<Vector3> { a + Vector3.up * 1.1f, b + Vector3.up * 1.1f }, 0.05f, 5, null, false);
                // Halterung zur Wand
                BoxAt(hi, SMetal, xb - 0.08f, top - 0.3f, z, xb + 0.08f, top - 0.12f, r.yMin);
            }
            hi.color = new Color(0, 1, 0, 0);
        }

        // ------------------------------------------------------------------ Gebäudetypen

        static void Tower(Ctx c, Rect foot, float height)
        {
            var rng = c.rng;
            int style = rng.Range(0, 4);
            float podH = Mathf.Min(rng.Range(7.6f, 15.2f), height * 0.3f);
            Podium(c, foot, 0f, podH);
            int tiers = height > 110f ? rng.Range(2, 5) : rng.Range(1, 3);
            Rect r = Inset(foot, rng.Range(0.6f, 2.5f));
            float y = podH;
            float remaining = height - podH;
            for (int t = 0; t < tiers; t++)
            {
                float frac = t == tiers - 1 ? 1f : rng.Range(0.42f, 0.62f);
                float h = Mathf.Round(remaining * frac / c.floor) * c.floor;
                if (t == tiers - 1) h = remaining;
                if (h < c.floor * 2f) break;
                Tier(c, r, y, y + h, style);
                y += h;
                remaining -= h;
                if (t < tiers - 1)
                {
                    // Rücksprung: die frei werdende Terrasse begrünt
                    float ins = Mathf.Min(rng.Range(2.5f, 7f), Mathf.Min(r.width, r.height) * 0.16f);
                    var next = rng.Chance(0.6f) ? Inset(r, ins) : Inset(r, rng.Chance(0.5f) ? ins * 1.6f : ins * 0.4f, rng.Chance(0.5f) ? ins * 1.6f : ins * 0.4f);
                    if (c.lot.garden) TerraceGreen(c, r, next, y);
                    r = next;
                }
                c.rng = rng;
            }
            RoofDressing(c, r, y, c.lot.garden, c.lot.antenna);
            if (c.lot.holo)
            {
                float hw = Mathf.Min(foot.width, foot.height) * rng.Range(0.4f, 0.7f);
                HoloSign(c, Inset(foot, 1f), podH + rng.Range(4f, Mathf.Max(6f, height * 0.4f)), hw, hw * rng.Range(0.9f, 1.8f), rng.Range(0, 4));
            }
            if (c.lot.stairs) FireStairs(c, foot, podH);
        }

        static void TerraceGreen(Ctx c, Rect outer, Rect inner, float y)
        {
            var rng = c.rng;
            int n = Mathf.Clamp(Mathf.RoundToInt((outer.width + outer.height) / 10f), 3, 16);
            for (int i = 0; i < n; i++)
            {
                Vector3 p = EdgePoint(outer, rng.Value, 0.9f, out Vector3 normal, out Vector3 along);
                if (rng.Chance(0.6f)) Canopy(c.hi, new Vector3(p.x, y + 1f, p.z), rng.Range(1.6f, 3.2f), 7, ref rng, 0.75f);
                else VineStrip(c.hi, new Vector3(p.x - normal.x * 1.2f, y + 0.6f, p.z - normal.z * 1.2f), along, normal, rng.Range(2.5f, 5f), Mathf.Min(rng.Range(8f, 40f), y - 2f), ref rng);
            }
            c.rng = rng;
        }

        static void Slab(Ctx c, Rect foot, float height)
        {
            var rng = c.rng;
            bool alongX = foot.width >= foot.height;
            float thin = Mathf.Min(alongX ? foot.height : foot.width, rng.Range(18f, 30f));
            Rect r = alongX ? Rect.MinMaxRect(foot.xMin, -thin / 2f, foot.xMax, thin / 2f) : Rect.MinMaxRect(-thin / 2f, foot.yMin, thin / 2f, foot.yMax);
            float podH = Mathf.Min(7.6f, height * 0.3f);
            Podium(c, r, 0f, podH);
            // zwei Kerntürme an den Enden, dazwischen die Scheibe
            float coreW = 8f;
            Rect coreA, coreB;
            if (alongX)
            {
                coreA = Rect.MinMaxRect(r.xMin - 1.2f, r.yMin - 1.6f, r.xMin + coreW, r.yMax + 1.6f);
                coreB = Rect.MinMaxRect(r.xMax - coreW, r.yMin - 1.6f, r.xMax + 1.2f, r.yMax + 1.6f);
            }
            else
            {
                coreA = Rect.MinMaxRect(r.xMin - 1.6f, r.yMin - 1.2f, r.xMax + 1.6f, r.yMin + coreW);
                coreB = Rect.MinMaxRect(r.xMin - 1.6f, r.yMax - coreW, r.xMax + 1.6f, r.yMax + 1.2f);
            }
            float savedSeed = c.seed;
            c.seed = Mathf.Repeat(savedSeed + 0.37f, 1f);
            Tier(c, coreA, podH, height + c.floor * 2f, 3, true, 0.12f);
            Tier(c, coreB, podH, height + c.floor * (rng.Chance(0.5f) ? 4f : 1f), 3, true, 0.12f);
            c.seed = savedSeed;
            if (c.lot.garden)
            {
                for (int k = 0; k < 6; k++)
                {
                    var cr = k % 2 == 0 ? coreA : coreB;
                    Vector3 p = EdgePoint(cr, rng.Value, -0.3f, out Vector3 normal, out Vector3 along);
                    VineStrip(c.hi, new Vector3(p.x, height + c.floor, p.z), along, normal, rng.Range(3f, 6f), Mathf.Min(rng.Range(14f, 70f), height - podH), ref rng);
                }
            }
            // Durchbruch: große Öffnung im oberen Drittel
            if (height > 70f && rng.Chance(0.55f))
            {
                float gapY0 = Mathf.Round(height * rng.Range(0.45f, 0.6f) / c.floor) * c.floor;
                float gapY1 = gapY0 + c.floor * rng.Range(3, 6);
                Tier(c, r, podH, gapY0, 2);
                if (c.lot.garden) TerraceGreen(c, r, r, gapY0);
                // Stützen im Durchbruch
                int cols = 5;
                for (int i = 0; i <= cols; i++)
                {
                    float t = (float)i / cols;
                    if (alongX) BoxAt(c.hi, SConcrete, Mathf.Lerp(r.xMin + coreW, r.xMax - coreW, t) - 0.7f, gapY0, -1.2f, Mathf.Lerp(r.xMin + coreW, r.xMax - coreW, t) + 0.7f, gapY1, 1.2f, 0.15f);
                    else BoxAt(c.hi, SConcrete, -1.2f, gapY0, Mathf.Lerp(r.yMin + coreW, r.yMax - coreW, t) - 0.7f, 1.2f, gapY1, Mathf.Lerp(r.yMin + coreW, r.yMax - coreW, t) + 0.7f, 0.15f);
                }
                Tier(c, r, gapY1, height, 2);
            }
            else Tier(c, r, podH, height, rng.Chance(0.5f) ? 2 : 0);
            RoofDressing(c, r, height, c.lot.garden, c.lot.antenna);
            if (c.lot.holo) HoloSign(c, r, podH + height * 0.3f, Mathf.Min(r.width, 26f), 14f, alongX ? (rng.Chance(0.5f) ? 0 : 2) : (rng.Chance(0.5f) ? 1 : 3));
        }

        static void Twin(Ctx c, Rect foot, float height)
        {
            var rng = c.rng;
            float podH = Mathf.Min(rng.Range(11.4f, 19f), height * 0.25f);
            Podium(c, foot, 0f, podH);
            if (c.lot.garden) TerraceGreen(c, foot, foot, podH);
            FlatRoof(c.hi, SRoof, foot, podH);
            FlatRoof(c.lo, LoRoof, foot, podH);
            bool alongX = foot.width >= foot.height;
            float gap = (alongX ? foot.width : foot.height) * rng.Range(0.18f, 0.26f);
            Rect a, b;
            if (alongX)
            {
                a = Rect.MinMaxRect(foot.xMin + 1.5f, foot.yMin + 2.5f, -gap / 2f, foot.yMax - 2.5f);
                b = Rect.MinMaxRect(gap / 2f, foot.yMin + 2.5f, foot.xMax - 1.5f, foot.yMax - 2.5f);
            }
            else
            {
                a = Rect.MinMaxRect(foot.xMin + 2.5f, foot.yMin + 1.5f, foot.xMax - 2.5f, -gap / 2f);
                b = Rect.MinMaxRect(foot.xMin + 2.5f, gap / 2f, foot.xMax - 2.5f, foot.yMax - 1.5f);
            }
            float hA = height, hB = Mathf.Round(height * rng.Range(0.7f, 0.95f) / c.floor) * c.floor;
            int style = rng.Range(0, 4);
            Tier(c, a, podH, hA, style);
            Tier(c, b, podH, hB, style);
            c.rng = rng;
            RoofDressing(c, a, hA, c.lot.garden, c.lot.antenna);
            RoofDressing(c, b, hB, c.lot.garden, false);
            rng = c.rng;
            // Brücken zwischen den Türmen
            int bridges = rng.Range(1, 4);
            for (int i = 0; i < bridges; i++)
            {
                float y = Mathf.Round(Mathf.Lerp(podH + 12f, hB - 10f, (i + 0.6f) / (bridges + 0.4f)) / c.floor) * c.floor;
                float bw = 4.6f, bh = 3.6f;
                float off = rng.Range(-0.25f, 0.25f) * (alongX ? foot.height : foot.width);
                if (alongX) SkyBridge(c, new Vector3(a.xMax, y, off), new Vector3(b.xMin, y, off), bw, bh);
                else SkyBridge(c, new Vector3(off, y, a.yMax), new Vector3(off, y, b.yMin), bw, bh);
            }
            c.rng = rng;
        }

        /// <summary>Geschlossene Brücke: Fachwerkröhre mit Glas, begehbares Dach.</summary>
        static void SkyBridge(Ctx c, Vector3 from, Vector3 to, float width, float height)
        {
            Vector3 dir = (to - from).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, dir) * (width / 2f);
            float len = Vector3.Distance(from, to);
            var hi = c.hi; var lo = c.lo;
            // Boden und Dach
            hi.color = new Color(0.4f, 0.8f, 0.4f, 0.4f);
            hi.Sub(SMetal);
            hi.Push(); hi.Translate((from + to) / 2f); hi.Rotate(Quaternion.LookRotation(dir, Vector3.up));
            hi.Box(new Vector3(0, -0.2f, 0), new Vector3(width + 0.6f, 0.4f, len), 0.06f);
            hi.Box(new Vector3(0, height + 0.15f, 0), new Vector3(width + 0.6f, 0.3f, len), 0.06f);
            int ribs = Mathf.Max(2, Mathf.RoundToInt(len / 4f));
            for (int i = 0; i <= ribs; i++)
            {
                float z = Mathf.Lerp(-len / 2f, len / 2f, (float)i / ribs);
                hi.Box(new Vector3(-width / 2f - 0.1f, height / 2f, z), new Vector3(0.22f, height, 0.22f));
                hi.Box(new Vector3(width / 2f + 0.1f, height / 2f, z), new Vector3(0.22f, height, 0.22f));
            }
            hi.Pop();
            // Glaswände als Fassade
            hi.Sub(SFacade);
            var saved = hi.extra;
            hi.extra = new Vector2(c.seed + 0.31f, c.height);
            Vector3 a0 = from - side, a1 = to - side, b0 = from + side, b1 = to + side;
            Vector3 up = Vector3.up * height;
            hi.Quad(a1, a1 + up, a0 + up, a0, -side.normalized, new Vector2(0, from.y), new Vector2(0, from.y + height), new Vector2(len, from.y + height), new Vector2(len, from.y));
            hi.Quad(b0, b0 + up, b1 + up, b1, side.normalized, new Vector2(0, from.y), new Vector2(0, from.y + height), new Vector2(len, from.y + height), new Vector2(len, from.y));
            hi.extra = saved;
            hi.color = new Color(0, 1, 0, 0);
            lo.Sub(LoConcrete);
            lo.Push(); lo.Translate((from + to) / 2f + Vector3.up * height / 2f); lo.Rotate(Quaternion.LookRotation(dir, Vector3.up));
            lo.Box(Vector3.zero, new Vector3(width, height + 0.4f, len));
            lo.Pop();
        }

        static void Round(Ctx c, Rect foot, float height)
        {
            var rng = c.rng;
            float radius = Mathf.Min(foot.width, foot.height) / 2f - 1f;
            int sides = rng.Chance(0.5f) ? 8 : 12;
            float podH = Mathf.Min(rng.Range(7.6f, 11.4f), height * 0.3f);
            Podium(c, foot, 0f, podH);
            FlatRoof(c.hi, SRoof, foot, podH);
            FlatRoof(c.lo, LoRoof, foot, podH);
            if (c.lot.garden) TerraceGreen(c, foot, foot, podH);
            int tiers = height > 120f ? 3 : 2;
            float y = podH, r = radius;
            float remaining = height - podH;
            float rot = rng.Range(0f, Mathf.PI);
            for (int t = 0; t < tiers; t++)
            {
                float h = t == tiers - 1 ? remaining : Mathf.Round(remaining * rng.Range(0.5f, 0.65f) / c.floor) * c.floor;
                PolyTier(c, r, sides, rot, y, y + h);
                y += h; remaining -= h;
                r *= rng.Range(0.72f, 0.86f);
            }
            // Krone
            c.hi.color = new Color(0.3f, 1, 0.3f, 0.2f);
            c.hi.Sub(SMetal);
            c.hi.Cylinder(new Vector3(0, y, 0), r * 0.55f, r * 0.4f, 6f, sides);
            if (c.lot.antenna)
            {
                float mh = rng.Range(20f, 60f);
                c.hi.Cylinder(new Vector3(0, y + 6f, 0), 0.8f, 0.15f, mh, 8);
                c.hi.Sub(SWarn);
                c.hi.Seed(rng.Value);
                c.hi.Sphere(new Vector3(0, y + 6f + mh + 0.5f, 0), Vector3.one * 0.7f, 8, 6);
                c.lo.Sub(LoConcrete);
                c.lo.Cylinder(new Vector3(0, y, 0), 0.8f, 0.2f, mh + 6f, 5, false, false);
            }
            c.hi.color = new Color(0, 1, 0, 0);
            if (c.lot.garden)
            {
                int n = rng.Range(4, 9);
                float rr = r / rng.Range(0.72f, 0.86f);
                for (int i = 0; i < n; i++)
                {
                    float a = rng.Range(0f, Mathf.PI * 2f);
                    var p = new Vector3(Mathf.Cos(a) * rr * 0.75f, y, Mathf.Sin(a) * rr * 0.75f);
                    RoofTree(c.hi, p, rng.Range(4f, 8f), rng.Range(3f, 5.5f), ref rng);
                    Vector3 nrm = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    VineStrip(c.hi, nrm * (rr * 0.98f) + Vector3.up * y, Vector3.Cross(Vector3.up, nrm), nrm, rng.Range(3f, 6f), Mathf.Min(rng.Range(10f, 50f), y - podH), ref rng);
                }
            }
            c.rng = rng;
        }

        static void PolyTier(Ctx c, float radius, int sides, float rot, float y0, float y1)
        {
            foreach (var mb in new[] { c.hi, c.lo })
            {
                bool isHi = mb == c.hi;
                mb.Sub(isHi ? SFacade : LoFacade);
                var saved = mb.extra;
                mb.extra = new Vector2(c.seed, c.height);
                float u = 0f;
                for (int i = 0; i < sides; i++)
                {
                    float a0 = rot + i * Mathf.PI * 2f / sides, a1 = rot + (i + 1) * Mathf.PI * 2f / sides;
                    Vector3 p0 = new Vector3(Mathf.Cos(a0) * radius, 0, Mathf.Sin(a0) * radius);
                    Vector3 p1 = new Vector3(Mathf.Cos(a1) * radius, 0, Mathf.Sin(a1) * radius);
                    float len = Vector3.Distance(p0, p1);
                    Vector3 n = ((p0 + p1) / 2f).normalized;
                    mb.Quad(p0 + Vector3.up * y0, p0 + Vector3.up * y1, p1 + Vector3.up * y1, p1 + Vector3.up * y0, n,
                        new Vector2(u, y0), new Vector2(u, y1), new Vector2(u + len, y1), new Vector2(u + len, y0));
                    u += len;
                    if (isHi)
                    {
                        // Rippe an jeder Kante
                        mb.Sub(SConcrete);
                        mb.color = new Color(0.3f, 1, 0.2f, 0.2f);
                        mb.Push();
                        mb.Translate(p0 * 1.01f + Vector3.up * (y0 + y1) / 2f);
                        mb.Rotate(0, -a0 * Mathf.Rad2Deg, 0);
                        mb.Box(Vector3.zero, new Vector3(1.6f, y1 - y0, 1.1f), 0.2f);
                        mb.Pop();
                        mb.color = new Color(0, 1, 0, 0);
                        mb.Sub(SFacade);
                    }
                }
                mb.extra = saved;
                // Deckel
                mb.Sub(isHi ? SRoof : LoRoof);
                var poly = new List<Vector2>();
                for (int i = 0; i < sides; i++)
                {
                    float a = rot + i * Mathf.PI * 2f / sides;
                    poly.Add(new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius));
                }
                mb.Fan(poly, y1, true);
            }
            // Ringgesims
            c.hi.Sub(SConcrete);
            c.hi.color = new Color(0.3f, 1, 0.2f, 0.3f);
            c.hi.Cylinder(new Vector3(0, y1 - 0.6f, 0), radius + 0.9f, radius + 0.9f, 1.4f, sides * 2, true, true);
            c.hi.color = new Color(0, 1, 0, 0);
        }

        static void Mega(Ctx c, Rect foot, float height)
        {
            var rng = c.rng;
            float podH = rng.Range(38f, 57f);
            podH = Mathf.Round(podH / c.floor) * c.floor;
            // gewaltiger Sockel mit eigener Fassade
            Podium(c, foot, 0f, 11.4f);
            Tier(c, Inset(foot, 1.5f), 11.4f, podH, 3);
            if (c.lot.garden) TerraceGreen(c, foot, foot, podH);
            // Zentralturm in Stufen
            float cw = Mathf.Min(foot.width, foot.height) * rng.Range(0.42f, 0.55f);
            Rect r = Rect.MinMaxRect(-cw / 2f, -cw / 2f, cw / 2f, cw / 2f);
            float y = podH;
            float[] fr = { 0.45f, 0.3f, 0.25f };
            float total = height - podH;
            for (int t = 0; t < 3; t++)
            {
                float h = Mathf.Round(total * fr[t] / c.floor) * c.floor;
                Tier(c, r, y, y + h, t == 0 ? 1 : 0);
                y += h;
                if (t < 2)
                {
                    var next = Inset(r, cw * 0.09f);
                    if (c.lot.garden) TerraceGreen(c, r, next, y);
                    r = next;
                }
            }
            c.rng = rng;
            RoofDressing(c, r, y, true, true, 2.2f);
            rng = c.rng;
            // Strebetürme an den Ecken mit Verbindungsring
            float bw = cw * 0.3f;
            float bh = podH + (height - podH) * rng.Range(0.42f, 0.6f);
            bh = Mathf.Round(bh / c.floor) * c.floor;
            float ox = foot.width / 2f - bw / 2f - 3f, oz = foot.height / 2f - bw / 2f - 3f;
            Vector2[] corners = { new Vector2(-ox, -oz), new Vector2(ox, -oz), new Vector2(ox, oz), new Vector2(-ox, oz) };
            for (int i = 0; i < 4; i++)
            {
                var br = Rect.MinMaxRect(corners[i].x - bw / 2f, corners[i].y - bw / 2f, corners[i].x + bw / 2f, corners[i].y + bw / 2f);
                Tier(c, br, podH, bh - i % 2 * c.floor * 4, 1);
                c.rng = rng;
                RoofDressing(c, br, bh - i % 2 * c.floor * 4, c.lot.garden, i == 0);
                rng = c.rng;
            }
            // Ring: vier Brückenriegel zwischen den Strebetürmen
            float ringY = Mathf.Round((podH + (bh - podH) * 0.72f) / c.floor) * c.floor;
            for (int i = 0; i < 4; i++)
            {
                Vector2 a = corners[i], b = corners[(i + 1) % 4];
                Vector2 d = (b - a).normalized;
                Vector3 from = new Vector3(a.x + d.x * bw / 2f, ringY, a.y + d.y * bw / 2f);
                Vector3 to = new Vector3(b.x - d.x * bw / 2f, ringY, b.y - d.y * bw / 2f);
                SkyBridge(c, from, to, 9f, 7.6f);
            }
            // Riesenreklamen
            for (int s = 0; s < 4; s++)
                if (rng.Chance(0.6f)) HoloSign(c, Inset(foot, 1.5f), podH * 0.3f + rng.Range(0f, 8f), Mathf.Min(foot.width, foot.height) * 0.5f, podH * 0.55f, s);
            c.rng = rng;
        }

        /// <summary>Eingestürztes Hochhaus: unten intakt, oben stufig weggebrochen mit freiliegenden Decken.</summary>
        static void Ruin(Ctx c, Rect foot, float height)
        {
            var rng = c.rng;
            float podH = Mathf.Min(7.6f, height * 0.3f);
            Podium(c, foot, 0f, podH);
            Rect r = Inset(foot, 1.2f);
            float intact = Mathf.Round(height * rng.Range(0.4f, 0.7f) / c.floor) * c.floor;
            intact = Mathf.Max(intact, podH + c.floor);
            int style = rng.Range(0, 4);
            Tier(c, r, podH, intact, style, false);

            float cell = 8f;
            int nx = Mathf.Max(2, Mathf.RoundToInt(r.width / cell)), nz = Mathf.Max(2, Mathf.RoundToInt(r.height / cell));
            float cx = r.width / nx, cz = r.height / nz;
            var tops = new float[nx, nz];
            Vector2 strong = new Vector2(rng.Chance(0.5f) ? 0f : 1f, rng.Chance(0.5f) ? 0f : 1f);
            float off = rng.Range(0f, 100f);
            for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
            {
                Vector2 uv = new Vector2((i + 0.5f) / nx, (j + 0.5f) / nz);
                float d = Vector2.Distance(uv, strong) / 1.414f;
                float n = Mathf.PerlinNoise(i * 0.7f + off, j * 0.7f + off * 0.37f);
                float f = Mathf.Clamp01(1.15f - d * 1.5f + (n - 0.5f) * 0.9f);
                tops[i, j] = intact + Mathf.Round((height - intact) * f / c.floor) * c.floor;
            }
            float Top(int i, int j) => i < 0 || j < 0 || i >= nx || j >= nz ? intact : tops[i, j];

            var hi = c.hi; var lo = c.lo;
            for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
            {
                float top = tops[i, j];
                float x0 = r.xMin + i * cx, x1 = x0 + cx, z0 = r.yMin + j * cz, z1 = z0 + cz;
                // Deckel der Zelle (Geschossdecke liegt frei)
                foreach (var mb in new[] { hi, lo })
                {
                    mb.Sub(mb == hi ? SConcrete : LoConcrete);
                    mb.color = new Color(0.5f, 0.7f, 0.8f, 0.8f);
                    mb.Quad(new Vector3(x0, top, z0), new Vector3(x0, top, z1), new Vector3(x1, top, z1), new Vector3(x1, top, z0));
                    mb.color = new Color(0, 1, 0, 0);
                }
                if (top <= intact) continue;
                // Seiten zur jeweils niedrigeren Nachbarzelle
                for (int s = 0; s < 4; s++)
                {
                    int ni = i + (s == 1 ? 1 : s == 3 ? -1 : 0), nj = j + (s == 2 ? 1 : s == 0 ? -1 : 0);
                    bool outer = ni < 0 || nj < 0 || ni >= nx || nj >= nz;
                    float nt = outer ? intact : Top(ni, nj);
                    if (nt >= top) continue;
                    Vector3 a, b, nrm;
                    float u;
                    switch (s)
                    {
                        case 0: a = new Vector3(x0, 0, z0); b = new Vector3(x1, 0, z0); nrm = Vector3.back; u = x0 - r.xMin; break;
                        case 1: a = new Vector3(x1, 0, z0); b = new Vector3(x1, 0, z1); nrm = Vector3.right; u = r.width + z0 - r.yMin; break;
                        case 2: a = new Vector3(x1, 0, z1); b = new Vector3(x0, 0, z1); nrm = Vector3.forward; u = r.width + r.height + r.xMax - x1; break;
                        default: a = new Vector3(x0, 0, z1); b = new Vector3(x0, 0, z0); nrm = Vector3.left; u = 2 * r.width + r.height + r.yMax - z1; break;
                    }
                    float len = Vector3.Distance(a, b);
                    foreach (var mb in new[] { hi, lo })
                    {
                        bool isHi = mb == hi;
                        if (outer)
                        {
                            mb.Sub(isHi ? SFacade : LoFacade);
                            var saved = mb.extra;
                            mb.extra = new Vector2(c.seed, c.height);
                            mb.Quad(a + Vector3.up * nt, a + Vector3.up * top, b + Vector3.up * top, b + Vector3.up * nt, nrm,
                                new Vector2(u, nt), new Vector2(u, top), new Vector2(u + len, top), new Vector2(u + len, nt));
                            mb.extra = saved;
                        }
                        else
                        {
                            // Innenschnitt: dunkler Beton
                            mb.Sub(isHi ? SConcrete : LoConcrete);
                            mb.color = new Color(0.6f, 0.45f, 0.9f, 0.3f);
                            mb.Quad(a + Vector3.up * nt, a + Vector3.up * top, b + Vector3.up * top, b + Vector3.up * nt, nrm,
                                new Vector2(0, nt), new Vector2(0, top), new Vector2(len, top), new Vector2(len, nt));
                            mb.color = new Color(0, 1, 0, 0);
                        }
                    }
                    // herausragende Deckenstümpfe an inneren Bruchkanten
                    if (!outer)
                    {
                        hi.color = new Color(0.8f, 0.7f, 0.8f, 0.5f);
                        for (float y = nt + c.floor; y < top - 0.5f; y += c.floor)
                        {
                            float stick = rng.Range(0.6f, 2.6f);
                            Vector3 m = (a + b) / 2f + nrm * (stick / 2f) + Vector3.up * y;
                            hi.Sub(SConcrete);
                            hi.Push(); hi.Translate(m); hi.Rotate(Quaternion.LookRotation(nrm) * Quaternion.Euler(rng.Range(-4f, 10f), 0, rng.Range(-3f, 3f)));
                            hi.Box(Vector3.zero, new Vector3(len * rng.Range(0.6f, 0.98f), 0.42f, stick));
                            hi.Pop();
                        }
                        hi.color = new Color(0, 1, 0, 0);
                    }
                }
                // Bewehrungsstäbe ragen aus den höchsten Stümpfen
                if (top > intact + c.floor && rng.Chance(0.5f))
                {
                    hi.Sub(SMetal);
                    hi.color = new Color(0.2f, 1, 1f, 0);
                    int bars = rng.Range(2, 5);
                    for (int k = 0; k < bars; k++)
                    {
                        Vector3 p = new Vector3(rng.Range(x0 + 0.5f, x1 - 0.5f), top, rng.Range(z0 + 0.5f, z1 - 0.5f));
                        Vector3 tip = p + new Vector3(rng.Range(-0.8f, 0.8f), rng.Range(1.5f, 4.5f), rng.Range(-0.8f, 0.8f));
                        hi.Tube(new List<Vector3> { p, (p + tip) / 2f + new Vector3(rng.Range(-0.3f, 0.3f), 0, rng.Range(-0.3f, 0.3f)), tip }, 0.07f, 5, null, false);
                    }
                    hi.color = new Color(0, 1, 0, 0);
                }
                // Bewuchs auf den Bruchstufen
                if (c.lot.garden && rng.Chance(0.35f))
                {
                    Vector3 p = new Vector3((x0 + x1) / 2f, top, (z0 + z1) / 2f);
                    if (rng.Chance(0.4f)) { RoofTree(hi, p, rng.Range(3f, 7f), rng.Range(2.5f, 4.5f), ref rng); LoBlob(lo, p + Vector3.up * 5f, 4f, rng.Value); }
                    else Canopy(hi, p + Vector3.up * 0.8f, rng.Range(1.8f, 3.2f), 7, ref rng, 0.7f);
                }
            }
            // Ranken an den Außenwänden
            if (c.lot.garden)
            {
                int vines = rng.Range(3, 9);
                for (int i = 0; i < vines; i++)
                {
                    Vector3 p = EdgePoint(r, rng.Value, -0.3f, out Vector3 normal, out Vector3 along);
                    VineStrip(hi, new Vector3(p.x, intact + 0.5f, p.z), along, normal, rng.Range(3f, 6f), Mathf.Min(rng.Range(10f, 50f), intact - 2f), ref rng);
                }
            }
            c.rng = rng;
        }

        /// <summary>Trümmerfeld: gekippte Deckenplatten und Wandstücke, überwuchert.</summary>
        static void Rubble(Ctx c, Rect foot, float height)
        {
            var rng = c.rng;
            var hi = c.hi; var lo = c.lo;
            int slabs = Mathf.Clamp(Mathf.RoundToInt(foot.width * foot.height / 90f), 8, 44);
            for (int i = 0; i < slabs; i++)
            {
                Vector2 uv = rng.InCircle;
                float fall = 1f - uv.magnitude;
                Vector3 p = new Vector3(uv.x * foot.width * 0.5f, fall * height * rng.Range(0.3f, 0.9f), uv.y * foot.height * 0.5f);
                Vector3 size = new Vector3(rng.Range(5f, 14f), rng.Range(0.4f, 1.1f), rng.Range(4f, 11f));
                Quaternion rot = Quaternion.Euler(rng.Range(-38f, 38f), rng.Range(0f, 360f), rng.Range(-32f, 32f));
                hi.color = new Color(0.7f, rng.Range(0.6f, 1f), 0.8f, rng.Range(0.3f, 1f));
                hi.Sub(SConcrete);
                hi.Push(); hi.Translate(p); hi.Rotate(rot);
                hi.Box(Vector3.zero, size, 0.08f);
                hi.Pop();
                lo.Sub(LoConcrete);
                lo.color = hi.color;
                lo.Push(); lo.Translate(p); lo.Rotate(rot);
                lo.Box(Vector3.zero, size);
                lo.Pop();
                if (rng.Chance(0.3f))
                {
                    hi.Sub(SMetal);
                    hi.color = new Color(0.2f, 1, 1, 0);
                    Vector3 tip = p + rot * new Vector3(size.x * 0.5f + rng.Range(0.8f, 3f), rng.Range(0f, 1.5f), 0);
                    hi.Tube(new List<Vector3> { p + rot * new Vector3(size.x * 0.5f, 0, 0), tip }, 0.09f, 5, null, false);
                }
            }
            // stehengebliebene Wandscheibe
            if (rng.Chance(0.7f))
            {
                float wl = rng.Range(10f, foot.width * 0.6f), wh = height * rng.Range(1.2f, 2.4f);
                float x0 = rng.Range(foot.xMin, foot.xMax - wl), z = rng.Range(foot.yMin + 2f, foot.yMax - 2f);
                var wr = Rect.MinMaxRect(x0, z - 0.6f, x0 + wl, z + 0.6f);
                FacadeWalls(hi, SFacade, wr, 0, wh, c.seed, wh * 2f, 0.6f);
                FacadeWalls(lo, LoFacade, wr, 0, wh, c.seed, wh * 2f, 0.6f);
                FlatRoof(hi, SConcrete, wr, wh);
            }
            hi.color = new Color(0, 1, 0, 0);
            lo.color = new Color(0, 1, 0, 0);
            int green = rng.Range(4, 10);
            for (int i = 0; i < green; i++)
            {
                Vector2 uv = rng.InCircle * 0.9f;
                Vector3 p = new Vector3(uv.x * foot.width * 0.5f, (1f - uv.magnitude) * height * 0.6f + 1f, uv.y * foot.height * 0.5f);
                if (rng.Chance(0.3f)) RoofTree(hi, p - Vector3.up, rng.Range(4f, 9f), rng.Range(3f, 5f), ref rng);
                else Canopy(hi, p, rng.Range(2f, 4f), 8, ref rng, 0.7f);
            }
            c.rng = rng;
        }
    }
}
