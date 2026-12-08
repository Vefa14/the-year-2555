using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Y2555.Core;
using Y2555.Home;
using Y2555.World;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Die Hütte des Spielers: ein bewachsener Schalenbau, der wie ein Hügel aus der Wiese wächst – vorn eine große
    /// Glasfront unter einem Vordach aus Holz, innen Rippengewölbe, Feuerstelle unter dem Dachauge, Bettnische, Küche,
    /// Werkbank. Alles im Haus-Koordinatensystem: x entlang der Front, +z zeigt aus der Front, y = 0 ist der Fußboden.
    /// </summary>
    public static partial class LandmarkForge
    {
        /// <summary>Sammelt Geometrie je Werkstoff; Push/Pop stellen ein Möbel an seinen Platz.</summary>
        class HomeParts
        {
            public readonly Dictionary<string, MeshBuilder> map = new Dictionary<string, MeshBuilder>();
            readonly Stack<Matrix4x4> stack = new Stack<Matrix4x4>();
            public Matrix4x4 current = Matrix4x4.identity;
            public Rng rng = new Rng(2555);

            public MeshBuilder this[string mat]
            {
                get
                {
                    if (!map.TryGetValue(mat, out var mb))
                    {
                        mb = new MeshBuilder();
                        mb.color = new Color(0.06f, 1f, 0.15f, 0f);
                        mb.matrix = current;
                        map[mat] = mb;
                    }
                    return mb;
                }
            }

            public void Push(Vector3 p, float yaw = 0f, float pitch = 0f, float roll = 0f)
            {
                stack.Push(current);
                current = current * Matrix4x4.TRS(p, Quaternion.Euler(pitch, yaw, roll), Vector3.one);
                foreach (var mb in map.Values) mb.matrix = current;
            }

            public void Pop()
            {
                current = stack.Pop();
                foreach (var mb in map.Values) mb.matrix = current;
            }
            public Vector3 World(Vector3 local) => current.MultiplyPoint3x4(local);

            /// <summary>Gibt alles aus: je Werkstoff ein Mesh. Glas, Licht und Bewuchs ohne Kollision.</summary>
            public void Emit(Transform root, string prefix, bool colliders = true)
            {
                foreach (var kv in map)
                {
                    if (kv.Value.VertexCount == 0) continue;
                    var mat = Forge.LoadMat(kv.Key);
                    if (mat == null) { Forge.Fail("Werkstoff fehlt: " + kv.Key); continue; }
                    bool glow = mat.shader.name == "Y2555/Glow";
                    bool water = mat.shader.name == "Y2555/Water";
                    bool soft = water || kv.Key == "Gras" || kv.Key == "Zimmerpflanze" || kv.Key.StartsWith("HeimWolle") || kv.Key.StartsWith("Buch");
                    kv.Value.matrix = Matrix4x4.identity;
                    if (glow) LandmarkForge.EmitGlow(root, prefix + " " + kv.Key, kv.Value, mat);
                    else
                    {
                        var go = LandmarkForge.Emit(root, prefix + " " + kv.Key, kv.Value, mat, colliders && !soft);
                        if (mat.shader.name == "Y2555/Glass" || kv.Key == "Gras" || water) go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                }
            }
        }

        // Maße der Schale: außen (A, C, B), innen (a, c, b); vorn bei zO bzw. zI abgeschnitten
        const float HA = 9.2f, HC = 4.9f, HB = 6.4f, Ha = 8.8f, Hc = 4.5f, Hb = 6.0f, HzO = 3.4f, HzI = 2.4f, HFloor = 0.55f;

        /// <summary>Lichte Höhe unter der Schale an einer Stelle des Fußbodens.</summary>
        static float HomeCeil(float x, float z)
        {
            float k = 1f - x * x / (Ha * Ha) - z * z / (Hb * Hb);
            return k > 0f ? Hc * Mathf.Sqrt(k) : 0f;
        }

        /// <summary>Halbe Schale als Gitter. inner: Innenseite (Normalen nach innen).</summary>
        static void HomeShell(MeshBuilder mb, float A, float C, float B, float zCut, bool inner, float topDeg, float skirt)
        {
            const int NI = 72, NJ = 24;
            var rows = new List<int>();
            // Ringe: unter dem Fußboden eine ausschwingende Schürze (nur außen), dann vom Boden bis zum Dachauge
            var elev = new List<Vector3>();   // (cos, sin, Streckung)
            if (skirt > 0f) { elev.Add(new Vector3(1f, -skirt / C, 1.16f)); elev.Add(new Vector3(1f, -skirt * 0.45f / C, 1.06f)); }
            for (int j = 0; j <= NJ; j++)
            {
                float psi = Mathf.Lerp(0f, topDeg, j / (float)NJ) * Mathf.Deg2Rad;
                elev.Add(new Vector3(Mathf.Cos(psi), Mathf.Sin(psi), 1f));
            }
            foreach (var e in elev)
            {
                float cos = e.x, sin = e.y, stretch = e.z;
                float reach = B * cos;
                float amax = reach > zCut ? Mathf.Acos(Mathf.Clamp(-zCut / reach, -1f, 1f)) : Mathf.PI;
                rows.Add(mb.VertexCount);
                for (int i = 0; i <= NI; i++)
                {
                    float al = Mathf.Lerp(-amax, amax, i / (float)NI);
                    var p = new Vector3(A * cos * Mathf.Sin(al) * stretch, C * sin, -B * cos * Mathf.Cos(al) * stretch);
                    if (stretch > 1f) p.z = Mathf.Min(p.z, zCut);
                    var n = new Vector3(p.x / (A * A), Mathf.Max(C * sin, 0.4f) / (C * C), p.z / (B * B)).normalized;
                    mb.Vert(p, inner ? -n : n, new Vector2(i / (float)NI * 20f, C * sin));
                }
            }
            for (int r = 0; r < rows.Count - 1; r++)
                for (int i = 0; i < NI; i++)
                {
                    int a0 = rows[r] + i, a1 = a0 + 1, b0 = rows[r + 1] + i, b1 = b0 + 1;
                    if (inner) { mb.Tri(a0, a1, b1); mb.Tri(a0, b1, b0); }
                    else { mb.Tri(a0, b1, a1); mb.Tri(a0, b0, b1); }
                }
        }

        /// <summary>Kissen und Polster: Superellipsoid – rundliche Kanten, pralle Mitte, keine Facetten.</summary>
        static void Cushion(MeshBuilder mb, Vector3 c, Vector3 size, float yaw = 0f, float pitch = 0f, float roll = 0f)
        {
            mb.Push(); mb.Translate(c); mb.Rotate(pitch, yaw, roll);
            const int Seg = 20, Rings = 12;
            const float e = 0.42f, ey = 0.72f;
            Vector3 r = size * 0.5f;
            int start = mb.VertexCount;
            for (int j = 0; j <= Rings; j++)
            {
                float phi = (j / (float)Rings - 0.5f) * Mathf.PI;
                for (int i = 0; i <= Seg; i++)
                {
                    float th = i / (float)Seg * Mathf.PI * 2f;
                    Vector3 d = new Vector3(Mathf.Cos(phi) * Mathf.Cos(th), Mathf.Sin(phi), Mathf.Cos(phi) * Mathf.Sin(th));
                    System.Func<float, float, float> pw = (v, ex) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), ex);
                    Vector3 p = new Vector3(pw(d.x, e) * r.x, pw(d.y, ey) * r.y, pw(d.z, e) * r.z);
                    Vector3 n = new Vector3(pw(d.x, 2f - e) / r.x, pw(d.y, 2f - ey) / r.y, pw(d.z, 2f - e) / r.z).normalized;
                    mb.Vert(p, n, new Vector2(i / (float)Seg, j / (float)Rings));
                }
            }
            for (int j = 0; j < Rings; j++)
                for (int i = 0; i < Seg; i++)
                {
                    int a0 = start + j * (Seg + 1) + i, b0 = a0 + Seg + 1;
                    mb.Tri(a0, b0, b0 + 1);
                    mb.Tri(a0, b0 + 1, a0 + 1);
                }
            mb.Pop();
        }

        /// <summary>Topfpflanze: Topf, Erde, aufstrebende Blätter.</summary>
        static void PotPlant(HomeParts hp, Vector3 pos, float potR, float height, int leaves, bool broad)
        {
            hp.Push(pos);
            hp["HeimTon"].Lathe(new List<Vector2> { new Vector2(potR * 0.7f, 0f), new Vector2(potR, potR * 1.5f), new Vector2(potR * 1.08f, potR * 1.6f), new Vector2(potR * 0.92f, potR * 1.6f), new Vector2(potR * 0.9f, potR * 1.42f) }, 14, false);
            hp["HeimStahl"].Cylinder(new Vector3(0, potR * 1.4f, 0), potR * 0.9f, potR * 0.9f, 0.02f, 12);
            var green = hp["Zimmerpflanze"];
            for (int i = 0; i < leaves; i++)
            {
                float a = i * 2.399f + hp.rng.Range(-0.3f, 0.3f);
                float lean = broad ? hp.rng.Range(0.35f, 0.8f) : hp.rng.Range(0.12f, 0.45f);
                float len = height * hp.rng.Range(0.6f, 1f);
                Vector3 dir = new Vector3(Mathf.Cos(a) * lean, 1f, Mathf.Sin(a) * lean).normalized;
                Vector3 root = new Vector3(Mathf.Cos(a) * potR * 0.3f, potR * 1.42f, Mathf.Sin(a) * potR * 0.3f);
                Vector3 mid = root + dir * len * 0.55f;
                Vector3 tip = mid + (dir + Vector3.down * (broad ? 0.55f : 0.25f)).normalized * len * 0.45f;
                Vector3 side = Vector3.Cross(dir, Vector3.up).normalized;
                Vector3 up = Vector3.Cross(side, dir).normalized;
                float w = broad ? len * 0.24f : len * 0.09f;
                CritterSmall.Feather(green, root, mid, w * 0.6f, up, 0.3f, 1f, 3);
                CritterSmall.Feather(green, mid - dir * 0.02f, tip, w, Vector3.Cross(side, (tip - mid).normalized).normalized, 0.3f, 0.1f, 4);
            }
            hp.Pop();
        }

        /// <summary>Hängeleuchte: Kabel, Schirm aus Geflecht, warmes Licht.</summary>
        static void Pendant(HomeParts hp, Transform lights, Vector3 pos, float drop, float r, float intensity, float range)
        {
            hp["HeimStahl"].Tube(new List<Vector3> { pos, pos - Vector3.up * drop }, 0.008f, 4, null, false);
            float sy = pos.y - drop;
            hp.Push(new Vector3(pos.x, 0, pos.z));
            hp["HeimGeflecht"].Lathe(new List<Vector2> { new Vector2(r * 0.92f, sy - r * 1.05f), new Vector2(r, sy - r * 0.9f), new Vector2(r * 0.75f, sy - r * 0.35f), new Vector2(0.05f, sy) }, 16, true);
            hp["HeimGeflecht"].Lathe(new List<Vector2> { new Vector2(0.04f, sy - 0.01f), new Vector2(r * 0.73f, sy - r * 0.36f), new Vector2(r * 0.97f, sy - r * 0.9f), new Vector2(r * 0.9f, sy - r * 1.04f) }, 16, true);
            hp["HeimLicht"].Sphere(new Vector3(0, sy - r * 0.6f, 0), Vector3.one * r * 0.32f, 10, 8);
            Vector3 lp = hp.World(new Vector3(0, sy - r * 0.7f, 0));
            hp.Pop();
            PointLight(lights, "Hängeleuchte", lp, new Color(1f, 0.76f, 0.5f), intensity, range);
        }

        static void BuildHomeHouse(Transform home, Vector3 localPos, float yaw)
        {
            var house = Forge.Child(home, "Huette", localPos, Quaternion.Euler(0, yaw, 0)).transform;
            var lights = Forge.Child(house, "Lichter").transform;
            var props = Forge.Child(house, "Dinge").transform;
            var hp = new HomeParts();
            var rng = hp.rng;

            // ---------------------------------------------------------------- Schale
            HomeShell(hp["Dachwiese"], HA, HC, HB, HzO, false, 84.5f, HFloor + 0.25f);
            HomeShell(hp["HeimHolzHell"], Ha, Hc, Hb, HzI, true, 84.5f, 0f);
            float ko = Mathf.Sqrt(1f - HzO * HzO / (HB * HB)), ki = Mathf.Sqrt(1f - HzI * HzI / (Hb * Hb));
            float Ao = HA * ko, Co = HC * ko, ai = Ha * ki, ci = Hc * ki;
            System.Func<float, Vector3> archO = t => new Vector3(Ao * Mathf.Cos(t), Co * Mathf.Sin(t), HzO);
            System.Func<float, Vector3> archI = t => new Vector3(ai * Mathf.Cos(t), ci * Mathf.Sin(t), HzI);
            System.Func<float, float> frontH = x => Mathf.Abs(x) < ai ? ci * Mathf.Sqrt(1f - x * x / (ai * ai)) : 0f;
            {
                // Vordach-Untersicht aus hellen Latten, Stirnbretter innen und außen
                var soffit = hp["HeimHolzHell"];
                var fo = new List<Vector3>(); var fi = new List<Vector3>();
                const int NS = 56;
                for (int k = 0; k <= NS; k++)
                {
                    float t = k / (float)NS * Mathf.PI;
                    fo.Add(archO(t)); fi.Add(archI(t));
                    if (k == 0) continue;
                    soffit.Quad(fi[k - 1], fi[k], fo[k], fo[k - 1]);
                    soffit.Quad(fo[k - 1], fo[k], fi[k], fi[k - 1]);
                    // Latten: jede zweite Teilung trägt eine Leiste
                    if (k % 2 == 0) hp["HeimHolz"].Tube(new List<Vector3> { Vector3.Lerp(fi[k], fo[k], 0.06f) * 0.995f, Vector3.Lerp(fi[k], fo[k], 0.96f) * 0.995f }, 0.035f, 4, null, false);
                }
                hp["HeimHolz"].Tube(fo, 0.085f, 6, null, true);
                hp["HeimHolz"].Tube(fi, 0.1f, 6, null, true);
                // Lichtband unter dem Vordach
                var strip = new List<Vector3>();
                for (int k = 3; k <= NS - 3; k++) strip.Add(Vector3.Lerp(fi[k], fo[k], 0.55f) * 0.992f);
                hp["HeimLichtSanft"].Tube(strip, 0.022f, 4, null, false);
            }
            // Schürze unter der Front: Sockel der Terrasse
            hp["HeimStahl"].Box(new Vector3(0, -HFloor * 0.5f, HzI + 0.02f), new Vector3(ai * 2f, HFloor, 0.1f));

            // Dachauge: Kragen und Glas
            {
                float psi = 84.5f * Mathf.Deg2Rad;
                var outer = new List<Vector3>(); var innerR = new List<Vector3>();
                for (int k = 0; k <= 28; k++)
                {
                    float a = k / 28f * Mathf.PI * 2f;
                    outer.Add(new Vector3(HA * Mathf.Cos(psi) * Mathf.Sin(a), HC * Mathf.Sin(psi), -HB * Mathf.Cos(psi) * Mathf.Cos(a)));
                    innerR.Add(new Vector3(Ha * Mathf.Cos(psi) * Mathf.Sin(a), Hc * Mathf.Sin(psi), -Hb * Mathf.Cos(psi) * Mathf.Cos(a)));
                    if (k == 0) continue;
                    hp["HeimHolz"].Quad(innerR[k - 1], outer[k - 1], outer[k], innerR[k]);
                    hp["HeimHolz"].Quad(innerR[k], outer[k], outer[k - 1], innerR[k - 1]);
                    hp["HeimGlas"].Triangle(new Vector3(0, outer[k].y + 0.06f, 0), outer[k] + Vector3.up * 0.04f, outer[k - 1] + Vector3.up * 0.04f);
                    hp["HeimGlas"].Triangle(new Vector3(0, outer[k].y + 0.06f, 0), outer[k - 1] + Vector3.up * 0.04f, outer[k] + Vector3.up * 0.04f);
                }
                hp["HeimBronze"].Tube(outer, 0.07f, 6, null, false);
                hp["HeimHolz"].Tube(innerR, 0.06f, 6, null, false);
            }

            // Rippengewölbe: Leimholzbögen von der Front über den Scheitel zur Rückwand, zwei Längspfetten
            for (int r = -5; r <= 5; r++)
            {
                float x = r * 1.5f;
                float zBack = -Hb * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x / (Ha * Ha))) * 0.985f;
                var path = new List<Vector3>();
                for (int k = 0; k <= 22; k++)
                {
                    float z = Mathf.Lerp(HzI - 0.05f, zBack, k / 22f);
                    float y = HomeCeil(x, z) - 0.07f;
                    // um das Dachauge herum weicht die mittlere Rippe aus
                    if (r == 0 && Mathf.Abs(z) < 0.75f) continue;
                    path.Add(new Vector3(x, Mathf.Max(y, 0f), z));
                }
                if (r == 0)
                {
                    hp["HeimHolz"].Tube(path.GetRange(0, path.FindIndex(p => p.z < 0f)), 0.095f, 6, null, true);
                    hp["HeimHolz"].Tube(path.GetRange(path.FindIndex(p => p.z < 0f), path.Count - path.FindIndex(p => p.z < 0f)), 0.095f, 6, null, true);
                }
                else hp["HeimHolz"].Tube(path, 0.095f, 6, null, true);
            }
            foreach (float z in new[] { -2.6f, 1.1f })
            {
                var path = new List<Vector3>();
                float xMax = Ha * Mathf.Sqrt(1f - z * z / (Hb * Hb)) * 0.97f;
                for (int k = 0; k <= 30; k++) { float x = Mathf.Lerp(-xMax, xMax, k / 30f); path.Add(new Vector3(x, Mathf.Max(HomeCeil(x, z) - 0.16f, 0f), z)); }
                hp["HeimHolz"].Tube(path, 0.06f, 5, null, true);
            }
            // Lichtkehle am Fuß der Schale: warmes Band rundum
            {
                var cove = new List<Vector3>();
                float amax = Mathf.Acos(-HzI / Hb);
                for (int k = 0; k <= 60; k++) { float al = Mathf.Lerp(-amax * 0.985f, amax * 0.985f, k / 60f); cove.Add(new Vector3(Ha * 0.985f * Mathf.Sin(al), 0.2f, -Hb * 0.985f * Mathf.Cos(al))); }
                hp["HeimLichtSanft"].Tube(cove, 0.02f, 4, null, false);
                var skirtPath = new List<Vector3>();
                foreach (var p in cove) skirtPath.Add(new Vector3(p.x * 0.992f, 0.08f, p.z * 0.992f));
                hp["HeimHolz"].Tube(skirtPath, 0.085f, 5, null, false);
            }

            // Fußboden: Fischgrat auf massivem Sockel
            {
                var poly = new List<Vector2>();
                float amax = Mathf.Acos(-HzI / Hb);
                for (int k = 0; k <= 48; k++) { float al = Mathf.Lerp(-amax, amax, k / 48f); poly.Add(new Vector2(Ha * Mathf.Sin(al), -Hb * Mathf.Cos(al))); }
                hp["HeimFischgrat"].Prism(poly, -HFloor - 0.3f, 0f, true, false);
            }

            // ---------------------------------------------------------------- Glasfront mit Schiebetür
            float[] posts = { -6.9f, -5.4f, -3.9f, -2.4f, -1.0f, 1.0f, 2.4f, 3.9f, 5.4f, 6.9f };
            foreach (float x in posts)
            {
                float h = frontH(x) - 0.05f;
                hp["HeimHolz"].Box(new Vector3(x, h * 0.5f, HzI), new Vector3(0.1f, h, 0.13f), 0.015f);
            }
            hp["HeimHolz"].Box(new Vector3(0, 0.05f, HzI), new Vector3(ai * 1.98f, 0.1f, 0.16f), 0.02f);
            {
                // Kämpfer auf Türhöhe über die ganze Breite, soweit der Bogen reicht
                float xr = ai * Mathf.Sqrt(1f - (2.6f * 2.6f) / (ci * ci)) - 0.05f;
                hp["HeimHolz"].Box(new Vector3(0, 2.55f, HzI), new Vector3(xr * 2f, 0.09f, 0.12f), 0.015f);
            }
            var glass = hp["HeimGlas"];
            float[] edges = { -ai + 0.04f, -6.9f, -5.4f, -3.9f, -2.4f, -1.0f, 1.0f, 2.4f, 3.9f, 5.4f, 6.9f, ai - 0.04f };
            for (int e = 0; e < edges.Length - 1; e++)
            {
                bool doorBay = Mathf.Abs(edges[e] + edges[e + 1]) < 0.01f;
                for (int q = 0; q < 4; q++)
                {
                    float x0 = Mathf.Lerp(edges[e], edges[e + 1], q / 4f), x1 = Mathf.Lerp(edges[e], edges[e + 1], (q + 1) / 4f);
                    float h0 = frontH(x0) - 0.06f, h1 = frontH(x1) - 0.06f, y0 = doorBay ? 2.6f : 0.1f;
                    if (h0 <= y0 && h1 <= y0) continue;
                    h0 = Mathf.Max(h0, y0); h1 = Mathf.Max(h1, y0);
                    glass.Quad(new Vector3(x1, y0, HzI), new Vector3(x1, h1, HzI), new Vector3(x0, h0, HzI), new Vector3(x0, y0, HzI));
                    glass.Quad(new Vector3(x0, y0, HzI), new Vector3(x0, h0, HzI), new Vector3(x1, h1, HzI), new Vector3(x1, y0, HzI));
                }
            }
            // Schiebetür: zwei Glasflügel im Holzrahmen, gleiten vor die Nachbarfelder
            {
                var door = Forge.Child(house, "Tuer", new Vector3(0, 0, HzI + 0.09f));
                var ad = door.AddComponent<AutoDoor>();
                var leaves = new List<Transform>(); var offs = new List<Vector3>();
                for (int s = -1; s <= 1; s += 2)
                {
                    var wood = new MeshBuilder(); var pane = new MeshBuilder(); var metal = new MeshBuilder();
                    wood.color = new Color(0.06f, 1f, 0.15f, 0f);
                    foreach (float fx in new[] { -0.46f, 0.46f }) wood.Box(new Vector3(fx, 1.28f, 0), new Vector3(0.07f, 2.46f, 0.05f), 0.01f);
                    foreach (float fy in new[] { 0.09f, 2.47f }) wood.Box(new Vector3(0, fy, 0), new Vector3(0.99f, 0.08f, 0.05f), 0.01f);
                    pane.Box(new Vector3(0, 1.28f, 0), new Vector3(0.86f, 2.3f, 0.02f));
                    metal.Box(new Vector3(-s * 0.36f, 1.1f, 0.04f), new Vector3(0.03f, 0.5f, 0.03f), 0.01f);
                    var leaf = Forge.Child(door.transform, s < 0 ? "Fluegel links" : "Fluegel rechts", new Vector3(s * 0.5f, 0, 0));
                    Emit(leaf.transform, "Zuhause Tuer Holz " + s, wood, Forge.LoadMat("HeimHolz"));
                    Emit(leaf.transform, "Zuhause Tuer Glas " + s, pane, Forge.LoadMat("HeimGlas"), false).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    Emit(leaf.transform, "Zuhause Tuer Griff " + s, metal, Forge.LoadMat("HeimBronze"), false);
                    leaves.Add(leaf.transform); offs.Add(new Vector3(s * 0.96f, 0, 0));
                }
                ad.leaves = leaves.ToArray(); ad.openOffsets = offs.ToArray();
                var block = door.AddComponent<BoxCollider>();
                block.center = new Vector3(0, 1.3f, 0); block.size = new Vector3(2f, 2.6f, 0.12f);
                ad.blocker = block;
                door.layer = LayerMask.NameToLayer("Welt");
            }

            // ---------------------------------------------------------------- Terrasse
            {
                var deck = hp["HeimDeck"];
                deck.Box(new Vector3(0, -0.1f, 5.0f), new Vector3(15.6f, 0.12f, 5.2f), 0.02f);
                for (float x = -7.6f; x <= 7.61f; x += 1.9f) hp["HeimStahl"].Box(new Vector3(x, -0.36f, 5.0f), new Vector3(0.12f, 0.4f, 5.0f));
                for (int st = 0; st < 2; st++) deck.Box(new Vector3(0, -0.26f - st * 0.16f, 7.85f + st * 0.38f), new Vector3(4.2f, 0.12f, 0.42f), 0.02f);
                // Dielenfugen als feine Leisten
                for (float x = -7.7f; x <= 7.71f; x += 0.22f) hp["HeimStahl"].Box(new Vector3(x, -0.045f, 5.0f), new Vector3(0.012f, 0.012f, 5.18f));
                // zwei Liegen mit Polster, Beistelltisch
                for (int s = -1; s <= 1; s += 2)
                {
                    hp.Push(new Vector3(s * 3.9f, -0.04f, 5.6f), s * -12f);
                    hp["HeimHolz"].Box(new Vector3(0, 0.3f, 0.2f), new Vector3(0.72f, 0.07f, 1.4f), 0.02f);
                    hp["HeimHolz"].Push(); hp["HeimHolz"].Translate(0, 0.33f, -0.52f); hp["HeimHolz"].Rotate(-52f, 0, 0); hp["HeimHolz"].Box(new Vector3(0, 0, -0.36f), new Vector3(0.72f, 0.07f, 0.8f), 0.02f); hp["HeimHolz"].Pop();
                    foreach (float lz in new[] { -0.4f, 0.8f }) foreach (float lx in new[] { -0.3f, 0.3f }) hp["HeimStahl"].Cylinder(new Vector3(lx, 0, lz), 0.02f, 0.02f, 0.3f, 6);
                    Cushion(hp["HeimLeinen"], new Vector3(0, 0.4f, 0.2f), new Vector3(0.66f, 0.12f, 1.34f));
                    Cushion(hp["HeimLeinen"], new Vector3(0, 0.68f, -0.74f), new Vector3(0.66f, 0.12f, 0.74f), 0f, -52f);
                    Cushion(hp["HeimWolleSenf"], new Vector3(0, 0.86f, -0.92f), new Vector3(0.4f, 0.12f, 0.3f), 0f, -52f);
                    hp.Pop();
                }
                hp["HeimHolz"].Cylinder(new Vector3(0, 0.36f - 0.04f, 5.5f), 0.36f, 0.36f, 0.04f, 18);
                hp["HeimStahl"].Cylinder(new Vector3(0, -0.04f, 5.5f), 0.05f, 0.03f, 0.38f, 8);
                hp["HeimStahl"].Cylinder(new Vector3(0, -0.04f, 5.5f), 0.22f, 0.2f, 0.02f, 14);
                hp.Push(new Vector3(0.12f, 0.32f, 5.42f));
                hp["HeimKeramik"].Lathe(new List<Vector2> { new Vector2(0.03f, 0), new Vector2(0.045f, 0.01f), new Vector2(0.05f, 0.09f), new Vector2(0.042f, 0.1f) }, 10, false);
                hp.Pop();
                // Pflanzkübel an den Enden und zwei Laternen an der Kante
                PotPlant(hp, new Vector3(-7.0f, -0.04f, 3.3f), 0.34f, 1.25f, 9, true);
                PotPlant(hp, new Vector3(7.0f, -0.04f, 3.3f), 0.34f, 1.1f, 11, false);
                PotPlant(hp, new Vector3(-6.4f, -0.04f, 7.1f), 0.26f, 0.7f, 8, true);
                foreach (float lx in new[] { -2.5f, 2.5f })
                {
                    hp["HeimStahl"].Box(new Vector3(lx, 0.02f, 7.35f), new Vector3(0.2f, 0.04f, 0.2f), 0.01f);
                    foreach (float cx in new[] { -0.085f, 0.085f }) foreach (float cz in new[] { -0.085f, 0.085f }) hp["HeimStahl"].Box(new Vector3(lx + cx, 0.2f, 7.35f + cz), new Vector3(0.014f, 0.34f, 0.014f));
                    hp["HeimStahl"].Box(new Vector3(lx, 0.38f, 7.35f), new Vector3(0.22f, 0.03f, 0.22f), 0.01f);
                    hp["HeimLicht"].Sphere(new Vector3(lx, 0.19f, 7.35f), new Vector3(0.05f, 0.08f, 0.05f), 8, 6);
                    PointLight(lights, "Terrassenlaterne", new Vector3(lx, 0.3f, 7.35f), new Color(1f, 0.72f, 0.42f), 1.4f, 6f);
                }
            }

            // ---------------------------------------------------------------- Mitte: Feuerstelle, Sofa, Bücherwand
            Vector3 hearth = new Vector3(0f, 0f, -0.9f);
            {
                // runder Teppich, niedriger Tisch mit Plasmaherd im Glaszylinder
                hp["HeimTeppich"].Cylinder(hearth + Vector3.up * 0.005f, 2.7f, 2.7f, 0.025f, 40);
                hp.Push(hearth);
                hp["HeimWolle"].Lathe(new List<Vector2> { new Vector2(2.7f, 0.004f), new Vector2(2.78f, 0.012f), new Vector2(2.74f, 0.03f), new Vector2(2.7f, 0.03f) }, 40, false);
                hp["HeimStahl"].Cylinder(Vector3.zero, 0.6f, 0.66f, 0.12f, 24);
                hp["HeimTerrazzo"].Lathe(new List<Vector2> { new Vector2(0.66f, 0.12f), new Vector2(0.98f, 0.3f), new Vector2(1.0f, 0.36f), new Vector2(0.44f, 0.36f), new Vector2(0.42f, 0.3f) }, 28, false);
                hp["HeimBronze"].Lathe(new List<Vector2> { new Vector2(0.42f, 0.3f), new Vector2(0.44f, 0.4f), new Vector2(0.36f, 0.4f), new Vector2(0.34f, 0.32f) }, 24, false);
                hp["HeimStahl"].Cylinder(new Vector3(0, 0.28f, 0), 0.36f, 0.36f, 0.04f, 20);
                // Glut: schwebender Kern, Flammenzungen, Glaszylinder
                hp["HeimFeuer"].Sphere(new Vector3(0, 0.56f, 0), new Vector3(0.13f, 0.16f, 0.13f), 12, 8);
                for (int f = 0; f < 7; f++)
                {
                    float a = f * 0.9f;
                    Vector3 b = new Vector3(Mathf.Cos(a) * 0.14f, 0.36f, Mathf.Sin(a) * 0.14f);
                    hp["HeimFeuer"].Tube(new List<Vector3> { b, b * 0.6f + Vector3.up * (0.52f + (f % 3) * 0.06f), new Vector3(Mathf.Cos(a + 1f) * 0.03f, 0.84f + (f % 2) * 0.1f, Mathf.Sin(a + 1f) * 0.03f) }, 0.045f, 5, t => 1f - t * 0.92f, false);
                }
                var cyl = hp["HeimGlas"];
                cyl.Cylinder(new Vector3(0, 0.4f, 0), 0.34f, 0.3f, 0.62f, 24, false, false);
                hp["HeimBronze"].Lathe(new List<Vector2> { new Vector2(0.3f, 1.02f), new Vector2(0.33f, 1.05f), new Vector2(0.2f, 1.2f), new Vector2(0.09f, 1.24f), new Vector2(0.08f, 1.2f) }, 20, false);
                // Abzug: schlankes Rohr hinauf zum Dachauge
                hp["HeimBronze"].Cylinder(new Vector3(0, 1.22f, 0), 0.06f, 0.05f, HomeCeil(0, hearth.z) - 1.3f, 10, false, false);
                // drei Tassen und ein Buch auf dem Tischrand
                for (int q = 0; q < 2; q++) { hp.Push(new Vector3(Mathf.Cos(1.1f + q * 1.9f) * 0.76f, 0.36f, Mathf.Sin(1.1f + q * 1.9f) * 0.76f)); hp["HeimKeramik"].Lathe(new List<Vector2> { new Vector2(0.03f, 0), new Vector2(0.04f, 0.005f), new Vector2(0.044f, 0.085f), new Vector2(0.038f, 0.085f), new Vector2(0.034f, 0.012f) }, 10, false); hp.Pop(); }
                hp["BuchOcker"].Box(new Vector3(-0.6f, 0.38f, -0.45f), new Vector3(0.2f, 0.035f, 0.27f), 0.004f);
                hp["BuchCreme"].Box(new Vector3(-0.6f, 0.38f, -0.45f), new Vector3(0.19f, 0.028f, 0.275f));
                hp.Pop();
                var fire = PointLight(lights, "Herdfeuer", hearth + Vector3.up * 0.75f, new Color(1f, 0.56f, 0.24f), 3.4f, 9.5f);
                fire.gameObject.AddComponent<LightFlicker>();
                Forge.Child(house, "Herd", hearth + Vector3.up * 0.6f);
            }
            {
                // Sofa im Bogen hinter dem Herd, Blick durch die Glasfront in den Garten
                const float R = 2.25f;
                for (int k = 0; k < 7; k++)
                {
                    float a = Mathf.Lerp(205f, 335f, k / 6f) * Mathf.Deg2Rad;
                    Vector3 c = hearth + new Vector3(Mathf.Cos(a) * R, 0, Mathf.Sin(a) * R);
                    float yawS = 90f - a * Mathf.Rad2Deg + 180f;
                    hp.Push(c, yawS);
                    hp["HeimHolz"].Box(new Vector3(0, 0.12f, 0), new Vector3(0.84f, 0.14f, 0.92f), 0.03f);
                    Cushion(hp["HeimLeinenGrau"], new Vector3(0, 0.33f, 0.04f), new Vector3(0.8f, 0.24f, 0.8f));
                    Cushion(hp["HeimLeinenGrau"], new Vector3(0, 0.68f, -0.36f), new Vector3(0.8f, 0.52f, 0.24f), 0f, -10f);
                    hp["HeimHolz"].Box(new Vector3(0, 0.5f, -0.5f), new Vector3(0.84f, 0.9f, 0.06f), 0.02f);
                    if (k % 2 == 0) Cushion(hp[k == 2 ? "HeimWolleSenf" : (k == 4 ? "HeimWolleGruen" : "HeimWolle")], new Vector3(k == 0 ? 0.18f : -0.12f, 0.6f, -0.14f), new Vector3(0.42f, 0.16f, 0.42f), 14f, -58f, k * 9f);
                    hp.Pop();
                }
                // Wolldecke über der Lehne, zwei Sitzkissen vorn, Stehleuchte
                hp.Push(hearth + new Vector3(-1.92f, 0, -1.2f), 58f);
                hp["HeimWolleGruen"].Box(new Vector3(0, 0.74f, -0.46f), new Vector3(0.62f, 0.5f, 0.1f), 0.04f);
                hp["HeimWolleGruen"].Box(new Vector3(0, 0.99f, -0.5f), new Vector3(0.62f, 0.06f, 0.16f), 0.03f);
                hp.Pop();
                foreach (var pf in new[] { new Vector3(1.55f, 0, 1.25f), new Vector3(-1.4f, 0, 1.5f) })
                {
                    hp.Push(hearth + pf);
                    hp["HeimLeder"].Lathe(new List<Vector2> { new Vector2(0.3f, 0f), new Vector2(0.4f, 0.1f), new Vector2(0.4f, 0.3f), new Vector2(0.3f, 0.4f), new Vector2(0.02f, 0.42f) }, 18, true);
                    hp.Pop();
                }
                Vector3 lampBase = hearth + new Vector3(2.9f, 0, -1.7f);
                hp["HeimBronze"].Cylinder(lampBase, 0.2f, 0.17f, 0.03f, 16);
                hp["HeimBronze"].Tube(new List<Vector3> { lampBase, lampBase + new Vector3(0, 1.5f, 0), lampBase + new Vector3(-0.35f, 1.86f, 0.2f), lampBase + new Vector3(-0.7f, 1.78f, 0.4f) }, 0.014f, 6, null, false);
                hp.Push(lampBase + new Vector3(-0.7f, 0, 0.4f));
                hp["HeimGeflecht"].Lathe(new List<Vector2> { new Vector2(0.22f, 1.46f), new Vector2(0.24f, 1.5f), new Vector2(0.2f, 1.66f), new Vector2(0.05f, 1.8f) }, 14, true);
                hp["HeimLicht"].Sphere(new Vector3(0, 1.58f, 0), Vector3.one * 0.07f, 8, 6);
                hp.Pop();
                PointLight(lights, "Stehleuchte", lampBase + new Vector3(-0.7f, 1.5f, 0.4f), new Color(1f, 0.76f, 0.5f), 1.5f, 6.5f);
            }
            {
                // Bücherwand entlang der Rückwand: fünf Felder, die dem Bogen folgen
                for (int k = -2; k <= 2; k++)
                {
                    float x = k * 1.22f;
                    float z = -Hb * Mathf.Sqrt(1f - x * x / (Ha * Ha)) + 1.05f;
                    float zWall = -Hb * Mathf.Sqrt(1f - x * x / (Ha * Ha));
                    float yawB = Mathf.Atan2(-x / (Ha * Ha), -zWall / (Hb * Hb)) * Mathf.Rad2Deg;
                    float top = Mathf.Min(HomeCeil(x, z - 0.2f) - 0.12f, 2.3f);
                    hp.Push(new Vector3(x, 0, z), yawB);
                    var wood = hp["HeimHolz"];
                    wood.Box(new Vector3(-0.59f, top * 0.5f, 0), new Vector3(0.04f, top, 0.34f)); wood.Box(new Vector3(0.59f, top * 0.5f, 0), new Vector3(0.04f, top, 0.34f));
                    wood.Box(new Vector3(0, top * 0.5f, -0.16f), new Vector3(1.18f, top, 0.02f));
                    int shelves = Mathf.FloorToInt((top - 0.1f) / 0.38f);
                    for (int s = 0; s <= shelves; s++)
                    {
                        float y = 0.06f + s * 0.38f;
                        wood.Box(new Vector3(0, y, 0), new Vector3(1.16f, 0.03f, 0.33f));
                        if (s == shelves) continue;
                        // Bücher: stehend, mal ein Stapel, mal eine Lücke mit Fundstück
                        float bx = -0.54f;
                        int style = (k * 7 + s * 3 + 40) % 5;
                        while (bx < 0.5f)
                        {
                            float w = rng.Range(0.025f, 0.06f), h = rng.Range(0.2f, 0.31f), d = rng.Range(0.18f, 0.26f);
                            if (style == 2 && bx > 0.05f && bx < 0.32f)
                            {
                                // liegender Stapel
                                for (int q = 0; q < 3; q++) hp[q == 1 ? "BuchCreme" : "BuchBlau"].Box(new Vector3(0.2f, y + 0.035f + q * 0.04f, 0.02f), new Vector3(0.26f, 0.036f, 0.19f), 0.004f);
                                bx = 0.36f; continue;
                            }
                            if (style == 4 && bx > -0.2f && bx < 0.1f)
                            {
                                // Fundstück: kleine Vase
                                hp.Push(new Vector3(-0.04f, y + 0.015f, 0.02f));
                                hp["HeimKeramik"].Lathe(new List<Vector2> { new Vector2(0.03f, 0), new Vector2(0.07f, 0.06f), new Vector2(0.05f, 0.16f), new Vector2(0.02f, 0.2f), new Vector2(0.03f, 0.23f) }, 12, true);
                                hp.Pop();
                                bx = 0.14f; continue;
                            }
                            string[] cols = { "BuchRot", "BuchBlau", "BuchOcker", "BuchGruen", "BuchCreme" };
                            float tilt = rng.Chance(0.12f) ? rng.Range(-12f, 12f) : 0f;
                            var bm = hp[cols[rng.Range(0, cols.Length)]];
                            bm.Push(); bm.Translate(bx + w * 0.5f, y + 0.015f + h * 0.5f, 0.03f - (0.26f - d) * 0.5f); bm.Rotate(0, 0, tilt);
                            bm.Box(Vector3.zero, new Vector3(w, h, d), 0.004f);
                            bm.Pop();
                            bx += w + 0.004f + (tilt != 0f ? 0.03f : 0f);
                        }
                    }
                    // Leselicht oben im Feld
                    hp["HeimLichtSanft"].Box(new Vector3(0, top - 0.05f, 0.12f), new Vector3(1.0f, 0.012f, 0.02f));
                    hp.Pop();
                }
                PointLight(lights, "Bücherlicht", new Vector3(0, 1.7f, -3.9f), new Color(1f, 0.8f, 0.58f), 0.9f, 6f);
                // Holo-Globus auf dem Ständer neben der Bücherwand
                Vector3 gp = new Vector3(3.2f, 0, -3.5f);
                hp["HeimBronze"].Cylinder(gp, 0.2f, 0.16f, 0.03f, 14);
                hp["HeimBronze"].Cylinder(gp, 0.025f, 0.02f, 1.0f, 8);
                hp.Push(gp);
                hp["HeimBronze"].Lathe(new List<Vector2> { new Vector2(0.02f, 1.0f), new Vector2(0.12f, 1.03f), new Vector2(0.14f, 1.06f) }, 12, false);
                hp.Pop();
                var globe = Forge.Child(house, "Holo-Globus", gp + Vector3.up * 1.36f);
                var gm = new MeshBuilder();
                for (int q = 0; q < 5; q++) RobotParts.Torus(gm, Vector3.zero, Quaternion.Euler(0, q * 36f, 0) * Vector3.right, 0.24f, 0.004f, 28, 0);
                for (int q = -2; q <= 2; q++) RobotParts.Torus(gm, Vector3.up * Mathf.Sin(q * 0.5f) * 0.24f, Vector3.up, Mathf.Cos(q * 0.5f) * 0.24f, 0.004f, 28, 0);
                // fester Startwert: Die Punkte sitzen bei jedem Bau an derselben Stelle (sonst änderte sich die Datei bei jedem Erzeugen)
                var globeRng = new Y2555.Core.Rng(2555);
                for (int q = 0; q < 14; q++) gm.Sphere(globeRng.OnSphere * 0.243f, Vector3.one * 0.012f, 6, 4);
                EmitGlow(globe.transform, "Zuhause Globus", gm, Forge.LoadMat("HeimHolo"));
                globe.AddComponent<Spinner>().degreesPerSecond = 9f;
                globe.AddComponent<Hover>().amplitude = 0.02f;
            }

            // ---------------------------------------------------------------- Schlafnische (links)
            {
                // Lattenwand zwischen Wohnen und Schlafen
                for (int k = 0; k < 17; k++)
                {
                    float z = -4.6f + k * 0.2f;
                    float top = Mathf.Min(HomeCeil(-3.5f, z) - 0.2f, 2.6f);
                    if (top < 0.5f) continue;
                    hp["HeimHolz"].Box(new Vector3(-3.5f, top * 0.5f, z), new Vector3(0.05f, top, 0.09f), 0.01f);
                }
                hp["HeimHolz"].Box(new Vector3(-3.5f, 0.05f, -3.0f), new Vector3(0.1f, 0.1f, 3.4f), 0.015f);

                // Bett: Podest aus Holz mit Lichtfuge, dicke Matratze, Federbett, Kissen, Kopfteil
                Vector3 bc = new Vector3(-5.5f, 0, -2.7f);
                hp.Push(bc);
                hp["HeimStahl"].Box(new Vector3(0, 0.05f, 0), new Vector3(1.9f, 0.1f, 2.2f));
                hp["HeimLichtSanft"].Box(new Vector3(0, 0.07f, 0), new Vector3(2.04f, 0.02f, 2.34f));
                hp["HeimHolz"].Box(new Vector3(0, 0.22f, 0), new Vector3(2.2f, 0.24f, 2.5f), 0.04f);
                Cushion(hp["HeimLeinen"], new Vector3(0, 0.47f, 0.02f), new Vector3(1.96f, 0.3f, 2.24f));
                // Federbett: weich, am Fußende umgeschlagen
                Cushion(hp["HeimWolle"], new Vector3(0, 0.66f, 0.32f), new Vector3(1.9f, 0.22f, 1.5f));
                Cushion(hp["HeimWolle"], new Vector3(0.1f, 0.74f, -0.38f), new Vector3(1.8f, 0.14f, 0.34f), 2f, 6f);
                Cushion(hp["HeimWolleSenf"], new Vector3(0.25f, 0.76f, 0.86f), new Vector3(1.2f, 0.1f, 0.6f), -8f);
                // Kissen am Kopfende, halb aufgestellt
                Cushion(hp["HeimLeinen"], new Vector3(-0.44f, 0.76f, -0.86f), new Vector3(0.74f, 0.2f, 0.46f), 4f, -34f);
                Cushion(hp["HeimLeinen"], new Vector3(0.44f, 0.76f, -0.86f), new Vector3(0.74f, 0.2f, 0.46f), -5f, -34f);
                Cushion(hp["HeimLeinenGrau"], new Vector3(0.05f, 0.74f, -0.62f), new Vector3(0.5f, 0.16f, 0.34f), 10f, -18f);
                // Kopfteil mit Polster und Leselicht
                hp["HeimHolz"].Box(new Vector3(0, 0.62f, -1.22f), new Vector3(2.3f, 0.96f, 0.1f), 0.03f);
                Cushion(hp["HeimLeder"], new Vector3(0, 0.78f, -1.14f), new Vector3(2.1f, 0.5f, 0.1f));
                hp["HeimLichtSanft"].Box(new Vector3(0, 1.12f, -1.2f), new Vector3(1.8f, 0.015f, 0.02f));
                hp.Pop();
                var bed = Forge.Child(house, "Bett", bc);
                var bedComp = bed.AddComponent<Bed>();
                bedComp.pillow = Forge.Child(bed.transform, "Kissen", new Vector3(0.02f, 1.02f, -0.62f)).transform;
                bedComp.edge = Forge.Child(bed.transform, "Bettkante", new Vector3(0.1f, 1.1f, 1.2f)).transform;
                var night = PointLight(lights, "Nachtlicht", bc + new Vector3(0, 1.2f, -0.9f), new Color(1f, 0.72f, 0.46f), 0.9f, 5f);
                bedComp.nightLight = night;

                // Schlafpult rechts neben dem Bett: zwei schwebende Zeichen
                Vector3 pc = bc + new Vector3(1.42f, 0, -0.85f);
                hp["HeimHolz"].Cylinder(pc, 0.2f, 0.17f, 0.56f, 16);
                hp["HeimBronze"].Cylinder(pc + Vector3.up * 0.56f, 0.22f, 0.22f, 0.025f, 18);
                hp["HeimHolo"].Cylinder(pc + Vector3.up * 0.586f, 0.14f, 0.14f, 0.004f, 18);
                for (int o = 0; o < 2; o++)
                {
                    var sign = Forge.Child(bed.transform, o == 0 ? "Schlaf bis morgens" : "Schlaf bis mittags", (pc - bc) + new Vector3(o == 0 ? -0.2f : 0.2f, 0.98f, o == 0 ? 0.14f : -0.14f));
                    var sm = new MeshBuilder();
                    if (o == 0)
                    {
                        // Sonnenaufgang: halbe Scheibe über dem Horizont, fünf Strahlen
                        sm.Push(); sm.Rotate(90f, 0, 0);
                        sm.Cylinder(new Vector3(0, -0.006f, 0), 0.055f, 0.055f, 0.012f, 16);
                        sm.Pop();
                        sm.Box(new Vector3(0, -0.035f, 0), new Vector3(0.24f, 0.07f, 0.02f));
                    }
                    else
                    {
                        sm.Push(); sm.Rotate(90f, 0, 0);
                        sm.Cylinder(new Vector3(0, -0.006f, 0), 0.05f, 0.05f, 0.012f, 16);
                        sm.Pop();
                    }
                    for (int ray = 0; ray < (o == 0 ? 5 : 8); ray++)
                    {
                        float a = (o == 0 ? 30f + ray * 30f : ray * 45f) * Mathf.Deg2Rad;
                        Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                        sm.Tube(new List<Vector3> { d * 0.075f, d * 0.115f }, 0.007f, 4, null, true);
                    }
                    var signMesh = EmitGlow(sign.transform, "Zuhause Schlafzeichen " + o, sm, Forge.LoadMat("HeimHolo"));
                    if (o == 0)
                    {
                        // die untere Hälfte der Scheibe verdeckt ein dunkler Horizontbalken
                        var hm = new MeshBuilder();
                        hm.Box(new Vector3(0, -0.036f, 0), new Vector3(0.25f, 0.066f, 0.03f));
                        Emit(sign.transform, "Zuhause Schlafzeichen Horizont", hm, Forge.LoadMat("HeimStahl"), false);
                        var lm = new MeshBuilder();
                        lm.Box(new Vector3(0, -0.002f, 0), new Vector3(0.25f, 0.008f, 0.032f));
                        EmitGlow(sign.transform, "Zuhause Schlafzeichen Linie", lm, Forge.LoadMat("HeimHolo"));
                    }
                    sign.transform.localRotation = Quaternion.Euler(0, -58f, 0);
                    var opt = sign.AddComponent<SleepOption>();
                    opt.bed = bedComp; opt.hours = o == 0 ? 8f : 15f; opt.icon = o == 0 ? "Morgen" : "Mittag";
                    var hv = sign.AddComponent<Hover>(); hv.amplitude = 0.018f; hv.period = 3.2f + o;
                }

                // Wandbord am Kopfende mit Leuchte, Büchern, Uhr; Teppich vor dem Bett
                hp["HeimHolz"].Box(bc + new Vector3(-1.32f, 0.5f, -0.5f), new Vector3(0.36f, 0.04f, 1.3f), 0.01f);
                hp["HeimHolz"].Box(bc + new Vector3(-1.32f, 0.25f, -0.5f), new Vector3(0.3f, 0.5f, 0.04f));
                hp["BuchRot"].Box(bc + new Vector3(-1.32f, 0.56f, -0.2f), new Vector3(0.2f, 0.04f, 0.27f), 0.004f);
                hp["BuchGruen"].Box(bc + new Vector3(-1.3f, 0.6f, -0.22f), new Vector3(0.18f, 0.035f, 0.25f), 0.004f);
                hp.Push(bc + new Vector3(-1.34f, 0.52f, -0.86f));
                hp["HeimKeramik"].Lathe(new List<Vector2> { new Vector2(0.07f, 0), new Vector2(0.09f, 0.02f), new Vector2(0.03f, 0.12f), new Vector2(0.03f, 0.2f) }, 12, true);
                hp["HeimLeinen"].Lathe(new List<Vector2> { new Vector2(0.14f, 0.2f), new Vector2(0.1f, 0.4f), new Vector2(0.095f, 0.4f) }, 14, true);
                hp["HeimLicht"].Sphere(new Vector3(0, 0.27f, 0), Vector3.one * 0.045f, 8, 6);
                hp.Pop();
                hp["HeimTeppichBlau"].Box(bc + new Vector3(0.2f, 0.012f, 2.0f), new Vector3(2.4f, 0.024f, 1.3f), 0.01f);

                // Anzugständer und Kommode an der Front links
                Vector3 sp = new Vector3(-6.8f, 0, 0.9f);
                hp["HeimStahl"].Cylinder(sp, 0.28f, 0.24f, 0.04f, 16);
                hp["HeimStahl"].Cylinder(sp, 0.03f, 0.03f, 1.5f, 8);
                hp["HeimStahl"].Box(sp + new Vector3(0, 1.42f, 0), new Vector3(0.5f, 0.05f, 0.08f), 0.02f);
                hp.Push(sp, 60f);
                hp["Anzug"].Box(new Vector3(0, 1.12f, 0), new Vector3(0.46f, 0.56f, 0.1f), 0.05f);
                for (int sd = -1; sd <= 1; sd += 2) hp["Anzug"].Tube(new List<Vector3> { new Vector3(sd * 0.22f, 1.36f, 0), new Vector3(sd * 0.3f, 1.08f, 0.02f), new Vector3(sd * 0.29f, 0.78f, 0.03f) }, 0.06f, 8, t => 1f - t * 0.2f, true);
                hp["AnzugAkzent"].Box(new Vector3(0, 1.3f, 0.055f), new Vector3(0.3f, 0.05f, 0.02f), 0.01f);
                hp["Anzug"].Sphere(new Vector3(0, 1.66f, 0), new Vector3(0.15f, 0.17f, 0.17f), 14, 10);
                hp["RoboGlas"].Sphere(new Vector3(0, 1.67f, 0.07f), new Vector3(0.12f, 0.1f, 0.12f), 12, 8);
                hp.Pop();
                hp.Push(new Vector3(-5.2f, 0, 1.75f), 180f);
                hp["HeimHolz"].Box(new Vector3(0, 0.42f, 0), new Vector3(1.5f, 0.76f, 0.46f), 0.02f);
                for (int q = 0; q < 3; q++) { hp["HeimHolzHell"].Box(new Vector3(0, 0.18f + q * 0.24f, 0.235f), new Vector3(1.4f, 0.2f, 0.012f), 0.004f); hp["HeimBronze"].Box(new Vector3(0, 0.18f + q * 0.24f, 0.25f), new Vector3(0.24f, 0.02f, 0.02f), 0.005f); }
                foreach (float lx in new[] { -0.66f, 0.66f }) foreach (float lz in new[] { -0.17f, 0.17f }) hp["HeimStahl"].Cylinder(new Vector3(lx, 0, lz), 0.02f, 0.015f, 0.05f, 6);
                hp.Pop();
                PotPlant(hp, new Vector3(-4.4f, 0.8f, 1.75f), 0.12f, 0.42f, 9, true);
                PotPlant(hp, new Vector3(-7.4f, 0, -1.1f), 0.24f, 0.95f, 10, false);
            }

            // ---------------------------------------------------------------- Küche, Esstisch, Werkbank (rechts)
            {
                // Küchenzeile in zwei Stücken entlang der Rückwand
                Vector3[] seg = { new Vector3(3.9f, 0, -4.15f), new Vector3(5.75f, 0, -3.2f) };
                float[] yaws = { 16f, 42f };
                for (int s = 0; s < 2; s++)
                {
                    hp.Push(seg[s], yaws[s]);
                    hp["HeimHolz"].Box(new Vector3(0, 0.45f, 0), new Vector3(1.9f, 0.82f, 0.62f), 0.015f);
                    hp["HeimStahl"].Box(new Vector3(0, 0.04f, 0.02f), new Vector3(1.86f, 0.08f, 0.52f));
                    hp["HeimTerrazzo"].Box(new Vector3(0, 0.885f, 0.02f), new Vector3(1.98f, 0.05f, 0.7f), 0.012f);
                    for (int q = 0; q < 3; q++) { hp["HeimHolzHell"].Box(new Vector3(-0.63f + q * 0.63f, 0.46f, 0.315f), new Vector3(0.6f, 0.74f, 0.012f), 0.004f); hp["HeimBronze"].Box(new Vector3(-0.63f + q * 0.63f, 0.78f, 0.33f), new Vector3(0.2f, 0.016f, 0.02f), 0.004f); }
                    if (s == 0)
                    {
                        // Kochfeld mit Glutring, Kessel, Spüle mit Hahn
                        hp["RoboGlas"].Box(new Vector3(-0.42f, 0.913f, 0.02f), new Vector3(0.62f, 0.008f, 0.5f));
                        RobotParts.Torus(hp["HeimFeuer"], new Vector3(-0.56f, 0.92f, 0.04f), Vector3.up, 0.09f, 0.006f, 18, 0);
                        RobotParts.Torus(hp["HeimHolo"], new Vector3(-0.28f, 0.92f, -0.06f), Vector3.up, 0.07f, 0.004f, 16, 0);
                        hp.Push(new Vector3(-0.56f, 0.918f, 0.04f));
                        hp["HeimBronze"].Lathe(new List<Vector2> { new Vector2(0.085f, 0), new Vector2(0.1f, 0.04f), new Vector2(0.085f, 0.13f), new Vector2(0.03f, 0.16f), new Vector2(0.015f, 0.19f) }, 14, true);
                        hp["HeimBronze"].Tube(new List<Vector3> { new Vector3(0.08f, 0.08f, 0), new Vector3(0.16f, 0.12f, 0), new Vector3(0.19f, 0.17f, 0) }, 0.014f, 6, t => 1f - t * 0.4f, false);
                        hp["HeimStahl"].Tube(new List<Vector3> { new Vector3(-0.05f, 0.15f, 0), new Vector3(-0.04f, 0.24f, 0), new Vector3(0.04f, 0.24f, 0), new Vector3(0.05f, 0.15f, 0) }, 0.008f, 5, null, false);
                        hp.Pop();
                        hp["HeimStahl"].Box(new Vector3(0.5f, 0.9f, 0.02f), new Vector3(0.56f, 0.03f, 0.42f), 0.02f);
                        hp["RoboGlas"].Box(new Vector3(0.5f, 0.905f, 0.02f), new Vector3(0.48f, 0.01f, 0.34f));
                        hp["HeimBronze"].Tube(new List<Vector3> { new Vector3(0.5f, 0.91f, -0.24f), new Vector3(0.5f, 1.2f, -0.24f), new Vector3(0.5f, 1.26f, -0.14f), new Vector3(0.5f, 1.2f, -0.04f) }, 0.015f, 6, null, false);
                    }
                    else
                    {
                        // Speisegerät mit Leuchtfeld, Schalen, Gläser, Kräutertopf
                        hp["HeimSchale"].Box(new Vector3(-0.5f, 1.14f, -0.06f), new Vector3(0.56f, 0.46f, 0.44f), 0.05f);
                        hp["RoboGlas"].Box(new Vector3(-0.5f, 1.12f, 0.165f), new Vector3(0.4f, 0.3f, 0.01f));
                        hp["HeimHolo"].Box(new Vector3(-0.5f, 1.31f, 0.166f), new Vector3(0.3f, 0.012f, 0.01f));
                        hp["HeimBildschirm"].Box(new Vector3(-0.38f, 1.0f, 0.168f), new Vector3(0.1f, 0.04f, 0.006f));
                        for (int q = 0; q < 3; q++) { hp.Push(new Vector3(0.15f + q * 0.2f, 0.91f, 0.1f - q * 0.07f)); hp["HeimKeramik"].Lathe(new List<Vector2> { new Vector2(0.03f, 0), new Vector2(0.075f, 0.035f), new Vector2(0.08f, 0.05f), new Vector2(0.072f, 0.05f), new Vector2(0.03f, 0.012f) }, 12, false); hp.Pop(); }
                        PotPlant(hp, new Vector3(0.74f, 0.91f, -0.14f), 0.07f, 0.26f, 12, false);
                    }
                    hp.Pop();
                }
                // Wandbord über der Zeile mit Gläsern und Tassen
                hp.Push(new Vector3(4.2f, 1.45f, -4.5f), 16f);
                hp["HeimHolz"].Box(Vector3.zero, new Vector3(1.6f, 0.035f, 0.22f), 0.008f);
                for (int q = 0; q < 6; q++)
                {
                    hp.Push(new Vector3(-0.65f + q * 0.26f, 0.018f, 0));
                    if (q % 2 == 0) hp["HeimKeramik"].Lathe(new List<Vector2> { new Vector2(0.03f, 0), new Vector2(0.04f, 0.005f), new Vector2(0.044f, 0.085f), new Vector2(0.038f, 0.085f) }, 10, false);
                    else hp["HeimMilchglas"].Cylinder(Vector3.zero, 0.04f, 0.045f, 0.14f, 10, true, false);
                    hp.Pop();
                }
                hp.Pop();
                Pendant(hp, lights, new Vector3(4.5f, HomeCeil(4.5f, -3.2f) - 0.1f, -3.2f), HomeCeil(4.5f, -3.2f) - 2.05f, 0.22f, 1.5f, 5.5f);

                // Esstisch am Fenster mit zwei Schalenstühlen
                Vector3 tp = new Vector3(4.3f, 0, 0.5f);
                hp["HeimHolz"].Cylinder(tp + Vector3.up * 0.72f, 0.62f, 0.6f, 0.045f, 28);
                hp.Push(tp);
                hp["HeimBronze"].Lathe(new List<Vector2> { new Vector2(0.34f, 0f), new Vector2(0.3f, 0.03f), new Vector2(0.05f, 0.1f), new Vector2(0.04f, 0.6f), new Vector2(0.16f, 0.72f) }, 16, true);
                hp.Pop();
                for (int s = -1; s <= 1; s += 2)
                {
                    hp.Push(tp + new Vector3(s * 0.98f, 0, 0.06f * s), s * -90f + 180f);
                    hp["HeimStahl"].Lathe(new List<Vector2> { new Vector2(0.24f, 0f), new Vector2(0.22f, 0.02f), new Vector2(0.03f, 0.06f), new Vector2(0.025f, 0.4f) }, 12, true);
                    hp["HeimSchale"].Lathe(new List<Vector2> { new Vector2(0.03f, 0.4f), new Vector2(0.22f, 0.43f), new Vector2(0.26f, 0.5f), new Vector2(0.24f, 0.5f), new Vector2(0.03f, 0.43f) }, 16, true);
                    hp["HeimSchale"].Push(); hp["HeimSchale"].Translate(0, 0.72f, -0.22f); hp["HeimSchale"].Rotate(-12f, 0, 0); hp["HeimSchale"].Sphere(Vector3.zero, new Vector3(0.23f, 0.28f, 0.05f), 12, 8); hp["HeimSchale"].Pop();
                    Cushion(hp["HeimWolleSenf"], new Vector3(0, 0.5f, 0), new Vector3(0.4f, 0.06f, 0.4f));
                    hp.Pop();
                }
                hp.Push(tp + Vector3.up * 0.765f);
                hp["HeimKeramik"].Lathe(new List<Vector2> { new Vector2(0.05f, 0), new Vector2(0.14f, 0.05f), new Vector2(0.15f, 0.07f), new Vector2(0.14f, 0.07f), new Vector2(0.05f, 0.015f) }, 14, false);
                for (int q = 0; q < 4; q++) hp[q % 2 == 0 ? "BuchRot" : "BuchOcker"].Sphere(new Vector3(Mathf.Cos(q * 1.6f) * 0.06f, 0.075f, Mathf.Sin(q * 1.6f) * 0.06f), Vector3.one * 0.038f, 8, 6);
                hp.Pop();
                Pendant(hp, lights, new Vector3(tp.x, HomeCeil(tp.x, tp.z) - 0.1f, tp.z), HomeCeil(tp.x, tp.z) - 1.95f, 0.26f, 1.5f, 5.5f);

                // Werkbank an der rechten Front: Platte, Schraubstock, Werkzeugwand, Bildschirme, Hocker
                hp.Push(new Vector3(6.75f, 0, 0.75f), -72f);
                hp["HeimHolz"].Box(new Vector3(0, 0.88f, 0), new Vector3(2.0f, 0.06f, 0.7f), 0.012f);
                foreach (float lx in new[] { -0.92f, 0.92f }) { hp["HeimStahl"].Box(new Vector3(lx, 0.43f, 0), new Vector3(0.05f, 0.86f, 0.62f)); }
                hp["HeimStahl"].Box(new Vector3(0, 0.3f, 0), new Vector3(1.8f, 0.03f, 0.56f));
                hp["HeimStahl"].Box(new Vector3(0, 1.45f, -0.33f), new Vector3(1.9f, 1.0f, 0.03f), 0.01f);
                // Werkzeuge an der Wand
                for (int q = 0; q < 7; q++)
                {
                    float x = -0.8f + q * 0.26f;
                    hp["HeimBronze"].Box(new Vector3(x, 1.55f + (q % 2) * 0.1f, -0.3f), new Vector3(0.03f, 0.3f - (q % 3) * 0.05f, 0.03f), 0.008f);
                    hp["HeimStahl"].Box(new Vector3(x, 1.74f + (q % 2) * 0.1f - (q % 3) * 0.025f, -0.3f), new Vector3(0.09f - (q % 2) * 0.03f, 0.06f, 0.03f), 0.01f);
                }
                // zwei Bildschirme, schwebend über der Platte
                hp["RoboGlas"].Box(new Vector3(-0.45f, 1.25f, -0.22f), new Vector3(0.56f, 0.34f, 0.015f));
                hp["HeimBildschirm"].Box(new Vector3(-0.45f, 1.25f, -0.21f), new Vector3(0.5f, 0.28f, 0.004f));
                hp["HeimHolo"].Box(new Vector3(0.3f, 1.18f, -0.2f), new Vector3(0.36f, 0.22f, 0.004f));
                // Schraubstock, Lötstation, Ersatzteile, Kapselrohling
                hp["HeimStahl"].Box(new Vector3(0.78f, 0.97f, 0.14f), new Vector3(0.16f, 0.12f, 0.22f), 0.02f);
                hp["HeimStahl"].Tube(new List<Vector3> { new Vector3(0.78f, 0.97f, 0.25f), new Vector3(0.78f, 0.97f, 0.42f) }, 0.012f, 6, null, true);
                hp["HeimBronze"].Cylinder(new Vector3(0.15f, 0.91f, 0.1f), 0.05f, 0.04f, 0.09f, 10);
                hp["KapselCyan"].Sphere(new Vector3(-0.2f, 0.97f, 0.14f), new Vector3(0.05f, 0.06f, 0.05f), 10, 8);
                hp["HeimStahl"].Cylinder(new Vector3(-0.2f, 0.91f, 0.14f), 0.06f, 0.06f, 0.02f, 12);
                // Hocker
                hp["HeimLeder"].Lathe(new List<Vector2> { new Vector2(0.16f, 0.54f), new Vector2(0.19f, 0.56f), new Vector2(0.18f, 0.6f), new Vector2(0.02f, 0.62f) }, 14, true);
                hp["HeimStahl"].Lathe(new List<Vector2> { new Vector2(0.2f, 0f), new Vector2(0.18f, 0.02f), new Vector2(0.025f, 0.05f), new Vector2(0.02f, 0.55f) }, 12, true);
                hp.Pop();
                PointLight(lights, "Werkbanklicht", new Vector3(6.4f, 1.7f, 0.6f), new Color(0.75f, 0.9f, 1f), 1.0f, 4.5f);

                // Hygienezelle: Zylinder aus Milchglas mit Lichtring
                Vector3 hc = new Vector3(2.35f, 0, -4.45f);
                hp.Push(hc);
                hp["HeimStahl"].Cylinder(Vector3.zero, 0.74f, 0.74f, 0.08f, 24);
                hp["HeimMilchglas"].Cylinder(new Vector3(0, 0.08f, 0), 0.7f, 0.7f, 1.95f, 24, false, false);
                hp["HeimStahl"].Cylinder(new Vector3(0, 2.03f, 0), 0.74f, 0.7f, 0.07f, 24);
                RobotParts.Torus(hp["HeimLichtSanft"], new Vector3(0, 2.0f, 0), Vector3.up, 0.66f, 0.014f, 28, 0);
                hp["HeimBronze"].Cylinder(new Vector3(0, 1.9f, 0), 0.09f, 0.11f, 0.05f, 12);
                hp.Pop();
            }
            // Fernrohr am Fenster, große Pflanze, Teppichläufer am Eingang
            {
                Vector3 tb = new Vector3(-2.6f, 0, 1.5f);
                for (int q = 0; q < 3; q++) { float a = q * 2.094f; hp["HeimHolz"].Tube(new List<Vector3> { tb + new Vector3(Mathf.Cos(a) * 0.38f, 0, Mathf.Sin(a) * 0.38f), tb + new Vector3(0, 1.25f, 0) }, 0.018f, 6, null, true); }
                hp["HeimBronze"].Sphere(tb + new Vector3(0, 1.27f, 0), Vector3.one * 0.05f, 8, 6);
                hp.Push(tb + new Vector3(0, 1.36f, 0), 12f, -24f);
                hp["HeimBronze"].Push(); hp["HeimBronze"].Rotate(90f, 0, 0); hp["HeimBronze"].Cylinder(new Vector3(0, -0.5f, 0), 0.05f, 0.075f, 1.0f, 14); hp["HeimBronze"].Cylinder(new Vector3(0, -0.62f, 0), 0.03f, 0.04f, 0.14f, 10); hp["HeimBronze"].Pop();
                hp["RoboGlas"].Push(); hp["RoboGlas"].Rotate(90f, 0, 0); hp["RoboGlas"].Cylinder(new Vector3(0, 0.49f, 0), 0.07f, 0.07f, 0.012f, 14); hp["RoboGlas"].Pop();
                hp.Pop();
                PotPlant(hp, new Vector3(2.1f, 0, 1.55f), 0.3f, 1.5f, 11, true);
                hp["HeimTeppichBlau"].Box(new Vector3(0, 0.012f, 1.5f), new Vector3(1.7f, 0.022f, 1.1f), 0.01f);
            }

            // ---------------------------------------------------------------- Dach: Grasbüschel, Abzug, Funkmast
            {
                var gm = hp["Gras"];
                var grng = new Rng(8812);
                for (int i = 0; i < 620; i++)
                {
                    float al = grng.Range(-2.1f, 2.1f), psi = grng.Range(0.05f, 1.3f);
                    Vector3 p = new Vector3(HA * Mathf.Cos(psi) * Mathf.Sin(al), HC * Mathf.Sin(psi), -HB * Mathf.Cos(psi) * Mathf.Cos(al));
                    if (p.z > HzO - 0.15f) continue;
                    Vector3 n = new Vector3(p.x / (HA * HA), p.y / (HC * HC), p.z / (HB * HB)).normalized;
                    float w = grng.Range(0.5f, 0.85f), h = grng.Range(0.3f, 0.55f) * Mathf.Lerp(0.7f, 1.1f, n.y);
                    for (int k = 0; k < 3; k++)
                    {
                        float a = k * Mathf.PI / 3f + grng.Range(-0.2f, 0.2f);
                        Vector3 r = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * w * 0.5f;
                        Vector3 lean = (Vector3.up * 0.8f + n * 0.3f + new Vector3(grng.Range(-0.12f, 0.12f), 0, grng.Range(-0.12f, 0.12f))) * h;
                        Color bottom = new Color(0f, 0.55f, grng.Value, grng.Value), top = new Color(1f, 1f, bottom.b, bottom.a);
                        Vector3 b0 = p - n * 0.04f;
                        int i0 = gm.Vert(b0 - r, Vector3.up, new Vector2(0, 0), bottom), i1 = gm.Vert(b0 - r + lean, Vector3.up, new Vector2(0, 1), top);
                        int i2 = gm.Vert(b0 + r + lean, Vector3.up, new Vector2(1, 1), top), i3 = gm.Vert(b0 + r, Vector3.up, new Vector2(1, 0), bottom);
                        gm.Tri(i0, i1, i2); gm.Tri(i0, i2, i3);
                    }
                }
                // Abzug über dem Dachauge: schlanker Kamin neben der Scheibe
                Vector3 flue = new Vector3(0.75f, HC * 0.985f, -0.9f);
                hp["HeimBronze"].Cylinder(flue - Vector3.up * 0.3f, 0.09f, 0.075f, 1.5f, 12);
                hp.Push(flue + Vector3.up * 1.26f);
                hp["HeimBronze"].Lathe(new List<Vector2> { new Vector2(0.06f, 0f), new Vector2(0.17f, 0.05f), new Vector2(0.03f, 0.17f) }, 12, false);
                hp.Pop();
                // Funkmast am Rücken der Schale
                Vector3 mast = new Vector3(-5.6f, HC * 0.6f, -2.9f);
                hp["HeimStahl"].Cylinder(mast - Vector3.up * 0.4f, 0.05f, 0.03f, 4.2f, 8);
                for (int q = 0; q < 3; q++) hp["HeimStahl"].Box(mast + Vector3.up * (2.2f + q * 0.55f), new Vector3(0.9f - q * 0.22f, 0.02f, 0.02f));
                hp["LichtWarnRot"].Sphere(mast + Vector3.up * 3.86f, Vector3.one * 0.05f, 8, 6);
            }

            hp.Emit(house, "Zuhause");

            // Innenlicht: warme Grundhelle unter dem Scheitel, damit die Schale auch am Tag wohnlich wirkt
            PointLight(lights, "Raumlicht Mitte", new Vector3(0, 3.2f, -1.2f), new Color(1f, 0.82f, 0.62f), 1.5f, 11f);
            PointLight(lights, "Raumlicht links", new Vector3(-5.2f, 2.0f, -1.2f), new Color(1f, 0.8f, 0.6f), 0.8f, 7f);
            PointLight(lights, "Raumlicht rechts", new Vector3(5.0f, 2.2f, -1.4f), new Color(1f, 0.82f, 0.62f), 0.8f, 7f);

            var zone = house.gameObject.AddComponent<HomeZone>();
            zone.size = new Vector3(17.6f, 5f, 8.6f);
            zone.centre = new Vector3(0, 2.2f, -1.9f);
            zone.hearth = house.Find("Herd");
            // Raumklang: im Haus klingt alles nah und warm
            var reverb = house.gameObject.AddComponent<AudioReverbZone>();
            reverb.reverbPreset = AudioReverbPreset.Livingroom;
            reverb.minDistance = 5.5f; reverb.maxDistance = 9.5f;

            // Rauchfahne am Abzug (dünn, warm)
            var smoke = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Effekte/Schachtdampf.prefab");
            if (smoke != null)
            {
                var sgo = (GameObject)PrefabUtility.InstantiatePrefab(smoke, house);
                sgo.transform.localPosition = new Vector3(0.75f, HC + 1.25f, -0.9f);
                sgo.transform.localScale = Vector3.one * 0.35f;
            }
            _ = props;
        }
    }
}
