using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Y2555.Core;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Die Siedlung im Brustkorb des Titanen: Hütten aus Wellblech und Containerresten, Marktstände unter Segeltuch,
    /// Bohlenwege auf dem Rückgrat, Hochstände zwischen den Rippen, Treppen, Lichterketten und allerlei Hausrat.
    /// </summary>
    public static partial class LandmarkForge
    {
        class TownParts
        {
            public MeshBuilder wood, steel, lights;
            public MeshBuilder sheetA = new MeshBuilder(), sheetB = new MeshBuilder(), blue = new MeshBuilder(), red = new MeshBuilder(), green = new MeshBuilder();
            public MeshBuilder[] cloth = { new MeshBuilder(), new MeshBuilder(), new MeshBuilder() };
            public MeshBuilder glass = new MeshBuilder();
            public Transform root;
            public MeshBuilder Wall(ref Rng rng)
            {
                float r = rng.Value;
                return r < 0.3f ? sheetA : r < 0.6f ? sheetB : r < 0.74f ? blue : r < 0.88f ? red : green;
            }
        }

        static void TownProp(TownParts t, string prefix, Vector3 pos, float yaw, ref Rng rng, float scale = 1f)
        {
            var list = PropForge.LoadAll(prefix);
            if (list == null || list.Count == 0) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(list[rng.Range(0, list.Count)], t.root);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale = Vector3.one * scale;
        }

        static readonly string[] Clutter = { "Fass", "Holzkiste", "Plastikkiste", "Karton", "Kanister", "Altreifen", "Plastikstuhl", "Zementsack", "Gasflasche", "Muellsack" };

        /// <summary>Hütte: Bohlenboden auf Kanthölzern, Eckpfosten, zusammengestückelte Blechwände, Pultdach, Vordach aus Tuch, Ofenrohr.</summary>
        static void TownHut(TownParts t, Vector3 pos, float yaw, float w, float d, float h, ref Rng rng, bool props = true)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            void Begin(MeshBuilder mb) { mb.Push(); mb.Translate(pos); mb.Rotate(q); }
            float hw = w * 0.5f, hd = d * 0.5f;
            // Boden
            Begin(t.wood);
            for (int i = -1; i <= 1; i++) t.wood.Box(new Vector3(i * hw * 0.8f, 0.1f, 0), new Vector3(0.16f, 0.2f, d + 0.3f));
            int boards = Mathf.RoundToInt((w + 0.6f) / 0.24f);
            for (int i = 0; i < boards; i++)
                t.wood.Box(new Vector3(-hw - 0.3f + (i + 0.5f) * (w + 0.6f) / boards, 0.23f, rng.Range(-0.05f, 0.05f)), new Vector3((w + 0.6f) / boards - 0.02f, 0.05f, d + 0.5f + rng.Range(-0.1f, 0.1f)));
            // Türblatt, halb offen, und Fensterladen
            t.wood.Push(); t.wood.Translate(-0.5f, 0.26f, hd); t.wood.Rotate(0, -52f, 0);
            t.wood.Box(new Vector3(0.5f, 1f, 0), new Vector3(0.96f, 1.96f, 0.05f), 0.01f);
            t.wood.Box(new Vector3(0.5f, 1.2f, 0.035f), new Vector3(0.9f, 0.1f, 0.03f));
            t.wood.Box(new Vector3(0.5f, 0.5f, 0.035f), new Vector3(0.9f, 0.1f, 0.03f));
            t.wood.Pop();
            t.wood.Push(); t.wood.Translate(hw + 0.03f, h * 0.55f + 0.5f, -hd * 0.2f); t.wood.Rotate(0, 0, -62f);
            t.wood.Box(new Vector3(0, -0.3f, 0), new Vector3(0.04f, 0.62f, 0.9f));
            t.wood.Pop();
            // Vordachstützen
            float aw = Mathf.Min(1.8f, d * 0.6f);
            for (int sx = -1; sx <= 1; sx += 2) t.wood.Cylinder(new Vector3(sx * (hw - 0.1f), 0.25f, hd + aw), 0.045f, 0.04f, h * 0.84f, 6);
            t.wood.Pop();

            // Eckpfosten und Dachträger
            Begin(t.steel);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2) t.steel.Box(new Vector3(sx * hw, 0.25f + h * 0.5f + (sz > 0 ? 0.2f : 0f), sz * hd), new Vector3(0.1f, h + (sz > 0 ? 0.4f : 0f), 0.1f), 0.01f);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                t.steel.Push(); t.steel.Translate(sx * hw, 0.25f + h + 0.2f, 0); t.steel.Rotate(-Mathf.Atan2(0.4f, d) * Mathf.Rad2Deg, 0, 0);
                t.steel.Box(Vector3.zero, new Vector3(0.08f, 0.1f, d + 0.5f));
                t.steel.Pop();
            }
            // Ofenrohr mit Hut
            float cx = rng.Range(-hw * 0.6f, hw * 0.6f), cz = -hd * 0.5f;
            t.steel.Cylinder(new Vector3(cx, 0.25f + h * 0.6f, cz), 0.08f, 0.08f, h * 0.4f + 0.9f, 8);
            t.steel.Cylinder(new Vector3(cx, 0.25f + h + 0.95f, cz), 0.17f, 0.03f, 0.12f, 8);
            // Fensterrahmen
            t.steel.Box(new Vector3(hw + 0.02f, h * 0.55f + 0.25f, -hd * 0.2f), new Vector3(0.05f, 0.74f, 1.04f));
            t.steel.Pop();

            // Wände: je Seite zwei bis drei Bleche unterschiedlicher Herkunft und Höhe
            for (int side = 0; side < 4; side++)
            {
                bool alongX = side < 2;
                float len = alongX ? w : d, off = (side % 2 == 0 ? 1f : -1f) * (alongX ? hd : hw);
                int panels = len > 3.4f ? 3 : 2;
                for (int p = 0; p < panels; p++)
                {
                    float a0 = -len * 0.5f + p * len / panels, a1 = a0 + len / panels + 0.08f;
                    float ph = h + rng.Range(-0.12f, 0.18f) + (alongX ? (side == 0 ? 0.36f : 0f) : 0.18f);
                    float y0 = 0.25f;
                    // Türöffnung in der Vorderwand, Fensteröffnung rechts
                    bool door = side == 0 && a0 <= 0f && a1 >= 0.4f && panels == 2 ? false : false;
                    var mb = t.Wall(ref rng);
                    Begin(mb);
                    float tilt = rng.Range(-1.6f, 1.6f);
                    if (side == 0)
                    {
                        // Vorderwand lässt die Tür frei: Bleche links und rechts, Sturz darüber
                        float l0 = -hw, l1 = -0.5f, r0 = 0.5f, r1 = hw;
                        if (p == 0) mb.Box(new Vector3((l0 + l1) * 0.5f, y0 + ph * 0.5f, hd), new Vector3(l1 - l0 + 0.06f, ph, 0.045f));
                        else if (p == 1) mb.Box(new Vector3((r0 + r1) * 0.5f, y0 + ph * 0.5f, hd + 0.02f), new Vector3(r1 - r0 + 0.06f, ph, 0.045f));
                        else mb.Box(new Vector3(0, y0 + 2f + (ph - 2f) * 0.5f, hd + 0.04f), new Vector3(1.2f, Mathf.Max(ph - 2f, 0.2f), 0.045f));
                        if (panels == 2 && p == 1) mb.Box(new Vector3(0, y0 + 2f + (ph - 2f) * 0.5f, hd + 0.04f), new Vector3(1.2f, Mathf.Max(ph - 2f, 0.2f), 0.045f));
                    }
                    else if (side == 2)
                    {
                        // rechte Wand mit Fensteröffnung im mittleren Feld
                        float zc = -((a0 + a1) * 0.5f);
                        bool window = Mathf.Abs(zc - (-hd * 0.2f)) < len / panels * 0.5f;
                        mb.Push(); mb.Translate(hw + p * 0.015f, 0, zc); mb.Rotate(tilt, 0, 0);
                        if (window)
                        {
                            float wy = h * 0.55f + 0.25f;
                            mb.Box(new Vector3(0, y0 + (wy - 0.35f - y0) * 0.5f, 0), new Vector3(0.045f, wy - 0.35f - y0, a1 - a0));
                            mb.Box(new Vector3(0, wy + 0.35f + (y0 + ph - wy - 0.35f) * 0.5f, 0), new Vector3(0.045f, y0 + ph - wy - 0.35f, a1 - a0));
                        }
                        else mb.Box(new Vector3(0, y0 + ph * 0.5f, 0), new Vector3(0.045f, ph, a1 - a0));
                        mb.Pop();
                    }
                    else if (alongX)
                    {
                        mb.Push(); mb.Translate((a0 + a1) * 0.5f, 0, off - p * 0.015f); mb.Rotate(0, 0, tilt);
                        mb.Box(new Vector3(0, y0 + ph * 0.5f, 0), new Vector3(a1 - a0, ph, 0.045f));
                        mb.Pop();
                    }
                    else
                    {
                        mb.Push(); mb.Translate(off - p * 0.015f, 0, (a0 + a1) * 0.5f); mb.Rotate(tilt, 0, 0);
                        mb.Box(new Vector3(0, y0 + ph * 0.5f, 0), new Vector3(0.045f, ph, a1 - a0));
                        mb.Pop();
                    }
                    mb.Pop();
                }
            }
            // Pultdach: zwei überlappende Bleche, vorn höher
            for (int p = 0; p < 2; p++)
            {
                var mb = t.Wall(ref rng);
                Begin(mb);
                mb.Push(); mb.Translate((p == 0 ? -1f : 1f) * w * 0.24f, 0.25f + h + 0.3f + p * 0.03f, 0.05f); mb.Rotate(-Mathf.Atan2(0.4f, d) * Mathf.Rad2Deg, 0, rng.Range(-1.5f, 1.5f));
                mb.Box(Vector3.zero, new Vector3(w * 0.58f + 0.3f, 0.04f, d + 0.9f));
                mb.Pop();
                mb.Pop();
            }
            // warmes Licht hinter Fenster und Türspalt, Laterne am Türpfosten
            Begin(t.lights);
            t.lights.Seed(rng.Value);
            t.lights.Box(new Vector3(hw - 0.06f, h * 0.55f + 0.25f, -hd * 0.2f), new Vector3(0.02f, 0.62f, 0.9f));
            t.lights.Box(new Vector3(0.1f, 1.2f, hd - 0.3f), new Vector3(0.7f, 1.9f, 0.02f));
            t.lights.Sphere(new Vector3(0.75f, 2.1f, hd + 0.22f), Vector3.one * 0.09f, 8, 6);
            t.lights.Pop();
            Begin(t.steel);
            t.steel.Box(new Vector3(0.75f, 2.26f, hd + 0.12f), new Vector3(0.03f, 0.03f, 0.26f));
            t.steel.Cylinder(new Vector3(0.75f, 1.96f, hd + 0.22f), 0.07f, 0.1f, 0.04f, 8);
            t.steel.Pop();
            // Vordach aus Tuch, hängt in der Mitte durch
            var cl = t.cloth[rng.Range(0, t.cloth.Length)];
            Begin(cl);
            const int seg = 5;
            for (int i = 0; i < seg; i++)
            {
                float u0 = (float)i / seg, u1 = (float)(i + 1) / seg;
                float z0 = hd + 0.05f + u0 * aw, z1 = hd + 0.05f + u1 * aw;
                float y0 = 0.25f + h + 0.3f - u0 * 0.6f - Mathf.Sin(u0 * Mathf.PI) * 0.14f, y1 = 0.25f + h + 0.3f - u1 * 0.6f - Mathf.Sin(u1 * Mathf.PI) * 0.14f;
                Vector3 a = new Vector3(-hw + 0.05f, y0, z0), b = new Vector3(hw - 0.05f, y0, z0), c = new Vector3(hw - 0.05f, y1, z1), dd = new Vector3(-hw + 0.05f, y1, z1);
                Vector3 n = Vector3.Cross(dd - a, b - a).normalized;
                QuadFacing(cl, a, b, c, dd, n);
                QuadFacing(cl, a - n * 0.012f, dd - n * 0.012f, c - n * 0.012f, b - n * 0.012f, -n);
            }
            cl.Pop();
            if (!props) return;
            // Hausrat vor der Tür
            int count = rng.Range(2, 5);
            for (int i = 0; i < count; i++)
            {
                Vector3 lp = new Vector3(rng.Range(-hw, hw) * 1.1f + (rng.Chance(0.5f) ? -1f : 1f) * 0.9f, 0.02f, hd + rng.Range(0.6f, 2.2f));
                if (Mathf.Abs(lp.x) < 0.8f) lp.x += 1.4f;
                TownProp(t, Clutter[rng.Range(0, Clutter.Length)], pos + q * lp, rng.Range(0f, 360f), ref rng);
            }
        }

        /// <summary>Marktstand: Tisch auf Böcken, vier Stangen, gestreiftes Tuchdach, Kisten.</summary>
        static void TownStall(TownParts t, Vector3 pos, float yaw, ref Rng rng)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            t.wood.Push(); t.wood.Translate(pos); t.wood.Rotate(q);
            t.wood.Box(new Vector3(0, 0.86f, 0), new Vector3(2.6f, 0.06f, 1.0f), 0.01f);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                t.wood.Box(new Vector3(sx * 1.05f, 0.42f, 0.36f), new Vector3(0.07f, 0.84f, 0.07f));
                t.wood.Box(new Vector3(sx * 1.05f, 0.42f, -0.36f), new Vector3(0.07f, 0.84f, 0.07f));
                t.wood.Cylinder(new Vector3(sx * 1.4f, 0, 0.7f), 0.04f, 0.035f, 2.5f, 6);
                t.wood.Cylinder(new Vector3(sx * 1.4f, 0, -0.7f), 0.04f, 0.035f, 2.2f, 6);
            }
            t.wood.Pop();
            int c0 = rng.Range(0, 3), c1 = (c0 + 1 + rng.Range(0, 2)) % 3;
            for (int i = 0; i < 6; i++)
            {
                var cl = t.cloth[i % 2 == 0 ? c0 : c1];
                cl.Push(); cl.Translate(pos); cl.Rotate(q);
                cl.Push(); cl.Translate(-1.4f + (i + 0.5f) * 2.8f / 6f, 2.36f, 0); cl.Rotate(Mathf.Atan2(0.3f, 1.4f) * Mathf.Rad2Deg * -1f, 0, 0);
                cl.Box(Vector3.zero, new Vector3(2.8f / 6f, 0.015f, 1.7f));
                cl.Pop();
                cl.Pop();
            }
            t.lights.Push(); t.lights.Translate(pos); t.lights.Rotate(q);
            t.lights.Seed(rng.Value);
            t.lights.Sphere(new Vector3(0, 2.0f, 0), Vector3.one * 0.08f, 8, 6);
            t.lights.Pop();
            TownProp(t, "Holzkiste", pos + q * new Vector3(-0.7f, 0.9f, 0), rng.Range(-20f, 20f), ref rng, 0.7f);
            TownProp(t, "Plastikkiste", pos + q * new Vector3(0.6f, 0.9f, 0.1f), rng.Range(-20f, 20f), ref rng, 0.8f);
            TownProp(t, "Fass", pos + q * new Vector3(1.9f, 0.02f, -0.3f), rng.Range(0f, 360f), ref rng);
            TownProp(t, "Karton", pos + q * new Vector3(-0.4f, 0.02f, -0.1f), rng.Range(0f, 360f), ref rng);
        }

        /// <summary>Treppe aus Bohlen zwischen zwei Punkten, mit Wangen und Handlauf.</summary>
        static void TownStairs(TownParts t, Vector3 from, Vector3 to, float width)
        {
            Vector3 flat = new Vector3(to.x - from.x, 0, to.z - from.z);
            float run = flat.magnitude, rise = to.y - from.y;
            int steps = Mathf.Max(2, Mathf.RoundToInt(Mathf.Abs(rise) / 0.22f));
            var q = Quaternion.LookRotation(flat.normalized, Vector3.up);
            for (int i = 0; i < steps; i++)
            {
                float u = (i + 0.5f) / steps;
                Vector3 p = from + flat * u + Vector3.up * (rise * (i + 1f) / steps - 0.03f);
                t.wood.Push(); t.wood.Translate(p); t.wood.Rotate(q);
                t.wood.Box(Vector3.zero, new Vector3(width, 0.06f, run / steps + 0.05f));
                t.wood.Pop();
            }
            float len = Mathf.Sqrt(run * run + rise * rise);
            var slope = Quaternion.LookRotation((to - from).normalized, Vector3.up);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 mid = (from + to) * 0.5f + q * new Vector3(s * width * 0.5f, 0, 0);
                t.steel.Push(); t.steel.Translate(mid + Vector3.down * 0.12f); t.steel.Rotate(slope);
                t.steel.Box(Vector3.zero, new Vector3(0.06f, 0.2f, len));
                t.steel.Pop();
                t.steel.Push(); t.steel.Translate(mid + Vector3.up * 1.0f); t.steel.Rotate(slope);
                t.steel.Box(Vector3.zero, new Vector3(0.04f, 0.04f, len));
                t.steel.Pop();
                for (int k = 0; k <= 3; k++)
                {
                    Vector3 p = Vector3.Lerp(from, to, k / 3f) + q * new Vector3(s * width * 0.5f, 0, 0);
                    t.steel.Box(p + Vector3.up * 0.5f, new Vector3(0.04f, 1.0f, 0.04f));
                }
            }
        }

        /// <summary>Bohlenweg mit Seilgeländer zwischen zwei Punkten.</summary>
        static void TownWalk(TownParts t, Vector3 a, Vector3 b, float width, ref Rng rng, bool rails = true)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            var q = Quaternion.LookRotation(d.normalized, Vector3.up);
            int boards = Mathf.Max(2, Mathf.RoundToInt(len / 0.3f));
            for (int i = 0; i < boards; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, (i + 0.5f) / boards);
                t.wood.Push(); t.wood.Translate(p); t.wood.Rotate(q); t.wood.Rotate(0, rng.Range(-2f, 2f), 0);
                t.wood.Box(Vector3.zero, new Vector3(width + rng.Range(-0.12f, 0.12f), 0.06f, len / boards - 0.025f));
                t.wood.Pop();
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 off = q * new Vector3(s * (width * 0.5f - 0.1f), -0.1f, 0);
                t.steel.Push(); t.steel.Translate((a + b) * 0.5f + off); t.steel.Rotate(q);
                t.steel.Box(Vector3.zero, new Vector3(0.1f, 0.16f, len));
                t.steel.Pop();
                if (!rails) continue;
                Vector3 ro = q * new Vector3(s * width * 0.5f, 0, 0);
                int posts = Mathf.Max(2, Mathf.RoundToInt(len / 3f));
                var rope = new List<Vector3>();
                for (int k = 0; k <= posts; k++)
                {
                    Vector3 p = Vector3.Lerp(a, b, (float)k / posts) + ro;
                    t.steel.Box(p + Vector3.up * 0.55f, new Vector3(0.05f, 1.1f, 0.05f));
                    rope.Add(p + Vector3.up * 1.05f);
                    if (k < posts) rope.Add(Vector3.Lerp(a, b, (k + 0.5f) / posts) + ro + Vector3.up * 0.93f);
                }
                t.steel.Tube(rope, 0.018f, 5, null, false);
            }
        }

        static void TitanTown(Transform root, MeshBuilder town, MeshBuilder wood, MeshBuilder lights, ref Rng rng)
        {
            const float chestL = 110f, chestW = 38f;
            var t = new TownParts { wood = wood, steel = town, lights = lights, root = Forge.Child(root, "Titan Hausrat").transform };
            town.color = new Color(0.35f, 0.9f, 0.6f, 0.1f);
            wood.color = new Color(0.25f, 0.95f, 0.5f, 0.1f);
            foreach (var mb in new[] { t.sheetA, t.sheetB, t.blue, t.red, t.green }) mb.color = new Color(0.3f, 0.95f, 0.6f, 0.05f);
            foreach (var mb in t.cloth) mb.color = new Color(0.1f, 1f, 0.4f, 0f);
            const float floor = 6.0f, spine = 11.3f, upper = 18.2f;

            // ---------------- Bohlenweg auf dem Rückgrat, Treppen hinunter auf beide Seiten
            TownWalk(t, new Vector3(0, spine, -chestL * 0.46f), new Vector3(0, spine, -6f), 3.2f, ref rng);
            TownWalk(t, new Vector3(0, spine, 18f), new Vector3(0, spine, chestL * 0.46f), 3.2f, ref rng);
            foreach (float z in new[] { -34f, 32f })
                for (int s = -1; s <= 1; s += 2)
                    TownStairs(t, new Vector3(s * 16f, floor, z), new Vector3(s * 8.4f, spine - 0.3f, z), 1.8f);
            // Treppen vom Rückgrat zu den Hochstegen
            TownStairs(t, new Vector3(1f, spine, -40f), new Vector3(1f, upper - 0.1f, -30f), 1.4f);
            TownStairs(t, new Vector3(-1f, spine, 44f), new Vector3(-1f, upper - 0.1f, 34f), 1.4f);

            // ---------------- Erdgeschoss: Hütten entlang der Flanken, Tür zur Mitte
            for (int s = -1; s <= 1; s += 2)
            {
                float z = -chestL * 0.4f;
                while (z < chestL * 0.4f)
                {
                    float w = rng.Range(3.6f, 5.4f), d = rng.Range(3.2f, 4.4f), h = rng.Range(2.4f, 3.1f);
                    float x = s * rng.Range(21f, 25f);
                    if (Mathf.Abs(z + w * 0.5f - 6f) > 13f || Mathf.Abs(x) > 19f)
                        TownHut(t, new Vector3(x, floor, z + w * 0.5f), s > 0 ? -90f + rng.Range(-9f, 9f) : 90f + rng.Range(-9f, 9f), w, d, h, ref rng);
                    z += w + rng.Range(1.6f, 4.5f);
                }
            }
            // Markt rund um den Reaktorkern
            for (int i = 0; i < 6; i++)
            {
                float a = (i + 0.5f) * Mathf.PI / 3f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 15.5f, floor, 6f + Mathf.Sin(a) * 15.5f);
                if (Mathf.Abs(p.x) < 9.5f) continue;
                TownStall(t, p, Mathf.Atan2(-p.x, -(p.z - 6f)) * Mathf.Rad2Deg + 180f, ref rng);
            }
            // Wassertank und Generator an der Rückgratwand
            TownProp(t, "Generator", new Vector3(10.5f, floor + 0.02f, -14f), 90f, ref rng);
            TownProp(t, "Gasflasche", new Vector3(10.2f, floor + 0.02f, -11.6f), 20f, ref rng);
            t.blue.Cylinder(new Vector3(-11.5f, floor + 1.2f, -20f), 1.3f, 1.3f, 2.6f, 16);
            t.steel.Cylinder(new Vector3(-11.5f, floor + 3.8f, -20f), 1.36f, 1.2f, 0.2f, 16);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + 0.78f;
                t.steel.Box(new Vector3(-11.5f + Mathf.Cos(a) * 1.1f, floor + 0.6f, -20f + Mathf.Sin(a) * 1.1f), new Vector3(0.12f, 1.2f, 0.12f));
            }

            // ---------------- Hochstege quer durch den Brustkorb, an den Rippen abgehängt
            for (int i = 0; i < 6; i++)
            {
                float z = Mathf.Lerp(-chestL * 0.38f, chestL * 0.38f, i / 5f);
                TownWalk(t, new Vector3(-chestW * 0.66f, upper, z), new Vector3(chestW * 0.66f, upper, z), 2.2f, ref rng);
                for (int s = -1; s <= 1; s += 2)
                    for (int k = 0; k < 3; k++)
                    {
                        float x = s * (6f + k * 8f);
                        town.Tube(new List<Vector3> { new Vector3(x, upper, z - 1.1f), new Vector3(x + s * 2f, upper + 14f - k * 3f, z - 1.1f) }, 0.03f, 4, null, false);
                    }
                // Lichterkette
                Vector3 a = new Vector3(-chestW * 0.85f, 32f, z + 5f), b = new Vector3(chestW * 0.85f, 30f, z + 5f + rng.Range(-8f, 8f));
                var chain = new List<Vector3>();
                for (int j = 0; j <= 14; j++)
                {
                    float u = j / 14f;
                    Vector3 p = Vector3.Lerp(a, b, u) + Vector3.down * Mathf.Sin(u * Mathf.PI) * 6f;
                    chain.Add(p);
                    if (j > 0 && j < 14) { lights.Seed(rng.Value); lights.Sphere(p + Vector3.down * 0.4f, Vector3.one * 0.26f, 6, 5); }
                }
                town.Tube(chain, 0.04f, 4, null, false);
            }
            // Längssteg verbindet die Querstege
            TownWalk(t, new Vector3(1f, upper, -chestL * 0.38f), new Vector3(1f, upper, -8f), 1.8f, ref rng);
            TownWalk(t, new Vector3(-1f, upper, 20f), new Vector3(-1f, upper, chestL * 0.38f), 1.8f, ref rng);

            // ---------------- Hochstände: Plattformen auf Stahlstützen mit Hütte und Leiter
            for (int i = 0; i < 6; i++)
            {
                float z = Mathf.Lerp(-chestL * 0.34f, chestL * 0.34f, i / 5f) + 5.5f;
                float x = (i % 2 == 0 ? -1f : 1f) * rng.Range(15f, 21f);
                float pw = rng.Range(5.5f, 7f), pd = rng.Range(5f, 6.5f);
                Vector3 c = new Vector3(x, upper, z);
                for (int k = 0; k < Mathf.RoundToInt(pw / 0.3f); k++)
                    wood.Box(c + new Vector3(-pw * 0.5f + (k + 0.5f) * 0.3f, 0, 0), new Vector3(0.28f, 0.06f, pd + rng.Range(-0.1f, 0.1f)));
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Vector3 foot = new Vector3(x + sx * pw * 0.45f, floor, z + sz * pd * 0.45f);
                        town.Box(foot + Vector3.up * (upper - floor) * 0.5f, new Vector3(0.16f, upper - floor, 0.16f));
                        town.Tube(new List<Vector3> { foot + Vector3.up * 0.3f, new Vector3(x - sx * pw * 0.45f, upper - 0.4f, z + sz * pd * 0.45f) }, 0.035f, 5, null, false);
                    }
                town.Box(c + new Vector3(0, -0.14f, pd * 0.45f), new Vector3(pw, 0.16f, 0.1f));
                town.Box(c + new Vector3(0, -0.14f, -pd * 0.45f), new Vector3(pw, 0.16f, 0.1f));
                TownHut(t, c + new Vector3(0, 0.03f, -pd * 0.1f), x > 0 ? -90f : 90f, pw * 0.62f, pd * 0.6f, rng.Range(2.2f, 2.7f), ref rng, false);
                // Leiter
                Vector3 l0 = new Vector3(x - Mathf.Sign(x) * (pw * 0.5f + 0.1f), floor, z + pd * 0.3f);
                for (int s = -1; s <= 1; s += 2) town.Box(l0 + new Vector3(0, (upper - floor) * 0.5f + 0.4f, s * 0.22f), new Vector3(0.05f, upper - floor + 0.8f, 0.05f));
                for (float y = 0.3f; y < upper - floor; y += 0.3f) town.Box(l0 + new Vector3(0, y, 0), new Vector3(0.035f, 0.035f, 0.44f));
                TownProp(t, Clutter[rng.Range(0, Clutter.Length)], c + new Vector3(rng.Range(-1f, 1f), 0.05f, pd * 0.32f), rng.Range(0f, 360f), ref rng);
            }

            // ---------------- Rampen von außen in den Brustkorb
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 top = new Vector3(s * chestW * 0.86f, floor + 0.05f, -12f), bottom = new Vector3(s * (chestW * 0.86f + 30f), 0.2f, -12f);
                TownWalk(t, bottom, top, 4.2f, ref rng);
                for (int k = 1; k < 5; k++)
                {
                    Vector3 p = Vector3.Lerp(bottom, top, k / 5f);
                    for (int e = -1; e <= 1; e += 2) town.Box(new Vector3(p.x, p.y * 0.5f - 1f, p.z + e * 1.8f), new Vector3(0.18f, p.y + 2f, 0.18f));
                }
            }

            Emit(root, "Titan Blech A", t.sheetA, Forge.LoadMat("Wellblech"));
            Emit(root, "Titan Blech B", t.sheetB, Forge.LoadMat("WellblechRost"));
            Emit(root, "Titan Blech Blau", t.blue, Forge.LoadMat("ContainerBlau"));
            Emit(root, "Titan Blech Rot", t.red, Forge.LoadMat("ContainerRot"));
            Emit(root, "Titan Blech Gruen", t.green, Forge.LoadMat("ContainerGruen"));
            string[] clothMats = { "PlaneRot", "PlaneBlau", "PlaneGelb" };
            for (int i = 0; i < t.cloth.Length; i++) Emit(root, "Titan Tuch " + i, t.cloth[i], Forge.LoadMat(clothMats[i]), false);
        }
    }
}
