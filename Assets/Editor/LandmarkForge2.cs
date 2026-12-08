using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Y2555.Core;
using Y2555.World;

namespace Y2555.EditorTools
{
    public static partial class LandmarkForge
    {
        const string WorldMeshes = "Assets/Game/Art/Meshes/Welt";

        static GameObject Emit(Transform parent, string name, MeshBuilder mb, Material mat, bool collider = true, Vector3 pos = default)
        {
            var go = Forge.Child(parent, name, pos);
            var mesh = Forge.SaveMesh(mb.ToMesh(name), WorldMeshes, name.Replace(' ', '_'));
            Forge.Render(go, mesh, mat);
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.layer = LayerMask.NameToLayer("Welt");
            return go;
        }

        static GameObject EmitGlow(Transform parent, string name, MeshBuilder mb, Material mat, Vector3 pos = default)
        {
            var go = Emit(parent, name, mb, mat, false, pos);
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        // ------------------------------------------------------------------ Fluss

        /// <summary>Mittellinie des Flusses in Weltkoordinaten (mit Mäandern), samt Wasserspiegel.</summary>
        public static List<Vector3> RiverLine(float step = 7f)
        {
            var pts = new List<Vector3>();
            var path = WorldMap.RiverPath;
            for (int i = 0; i < path.Length - 1; i++)
            {
                Vector3 a = path[i], b = path[i + 1];
                int n = Mathf.CeilToInt(Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z)) / step);
                for (int k = 0; k < n; k++)
                {
                    Vector3 q = Vector3.Lerp(a, b, (float)k / n);
                    // Umkehrung der Mäander-Verzerrung aus WorldMap.RiverDistance (zwei Näherungsschritte)
                    Vector2 w = new Vector2(q.x, q.z);
                    for (int it = 0; it < 3; it++)
                    {
                        float mx = Mathf.Sin(w.y * 0.011f) * 26f + Mathf.Sin(w.x * 0.007f + 1.3f) * 18f;
                        float mz = Mathf.Sin(w.x * 0.012f + 2.1f) * 26f;
                        w = new Vector2(q.x - mx, q.z - mz);
                    }
                    pts.Add(new Vector3(w.x, q.y + 1.25f, w.y));
                }
            }
            return pts;
        }

        static void BuildRiver(Transform parent)
        {
            var line = RiverLine();
            var mb = new MeshBuilder();
            float width = 15.5f;
            int prev0 = -1, prev1 = -1;
            for (int i = 0; i < line.Count; i++)
            {
                Vector3 p = line[i];
                Vector3 tan = (line[Mathf.Min(i + 1, line.Count - 1)] - line[Mathf.Max(i - 1, 0)]); tan.y = 0; tan.Normalize();
                Vector3 side = Vector3.Cross(Vector3.up, tan);
                p.y = Mathf.Max(p.y, WorldMap.SeaLevel + 0.02f);
                // Stromschnellen dort, wo das Gefälle groß ist
                float slope = i > 0 ? Mathf.Clamp01((line[i - 1].y - line[i].y) * 0.9f) : 0f;
                var c = new Color(slope, 1, 0, 0);
                int i0 = mb.Vert(p - side * width, Vector3.up, new Vector2(0, i), c);
                int i1 = mb.Vert(p + side * width, Vector3.up, new Vector2(1, i), c);
                if (prev0 >= 0) { mb.Tri(prev0, i0, i1); mb.Tri(prev0, i1, prev1); }
                prev0 = i0; prev1 = i1;
            }
            var go = Emit(parent, "Fluss", mb, Forge.LoadMat("Fluss"), false);
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.layer = LayerMask.NameToLayer("Wasser");
        }

        // ------------------------------------------------------------------ Staudamm

        static void BuildDam(Transform parent)
        {
            Vector2 site = WorldMap.DamSite;
            Vector3 up = new Vector3(WorldMap.DamUpstream.x, 0, WorldMap.DamUpstream.y);
            Vector3 across = Vector3.Cross(Vector3.up, up);
            float top = WorldMap.LakeLevel + 6f;
            float baseY = 72f;
            Vector3 origin = new Vector3(site.x, 0, site.y);
            var mb = new MeshBuilder();
            mb.color = new Color(0.2f, 1f, 0.6f, 0.4f);
            // Bogenmauer: Segmente entlang eines flachen Bogens, unten dicker
            const int segs = 22;
            const float half = 190f;
            Vector3 P(float t, float y, bool front)
            {
                float x = Mathf.Lerp(-half, half, t);
                float bow = (1f - Mathf.Pow(Mathf.Abs(t * 2f - 1f), 2f)) * 42f;      // wölbt sich dem Wasser entgegen
                float thick = Mathf.Lerp(26f, 7f, Mathf.InverseLerp(baseY, top, y));
                return origin + across * x + up * (bow + (front ? -thick : 0f)) + Vector3.up * y;
            }
            for (int i = 0; i < segs; i++)
            {
                float t0 = (float)i / segs, t1 = (float)(i + 1) / segs;
                // Talseite (Luftseite), geneigt
                mb.Quad(P(t0, baseY, true), P(t0, top, true), P(t1, top, true), P(t1, baseY, true));
                // Wasserseite
                mb.Quad(P(t1, baseY, false), P(t1, top, false), P(t0, top, false), P(t0, baseY, false));
                // Krone (begehbar)
                mb.Quad(P(t0, top, true), P(t0, top, false), P(t1, top, false), P(t1, top, true));
                // Brüstung
                Vector3 a = P(t0, top, true), b = P(t1, top, true);
                mb.Quad(a, a + Vector3.up * 1.2f, b + Vector3.up * 1.2f, b);
                mb.Quad(b, b + Vector3.up * 1.2f, a + Vector3.up * 1.2f, a);
                // Pfeilerrippen an der Talseite
                if (i % 2 == 0)
                {
                    Vector3 r0 = P(t0, baseY, true) - up * 6f, r1 = P(t0, top - 8f, true) - up * 1.5f;
                    mb.Push();
                    mb.Translate((r0 + r1) / 2f);
                    mb.Rotate(Quaternion.LookRotation((r1 - r0).normalized, -up));
                    mb.Box(Vector3.zero, new Vector3(5f, 6f, Vector3.Distance(r0, r1)), 0.6f);
                    mb.Pop();
                }
            }
            // Überlauf: zwei Türme und das Maschinenhaus am Fuß
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 tp = P(0.5f + s * 0.09f, top, false);
                mb.Box(tp + Vector3.up * 9f + up * -4f, new Vector3(12f, 18f, 12f), 1f);
                mb.Box(tp + Vector3.up * 19.5f + up * -4f, new Vector3(14f, 3f, 14f), 0.5f);
            }
            Vector3 house = P(0.5f, baseY, true) - up * 34f;
            mb.Box(house + Vector3.up * 9f, new Vector3(70f, 18f, 26f), 1.2f);
            Emit(parent, "Staumauer", mb, Forge.LoadMat("Beton"));

            // ---------------- Ausbau: Kronenstraße mit Geländer und Laternen, Wehrfelder, Druckrohre, Treppe, Umspannfeld
            {
                var steel = new MeshBuilder(); steel.color = new Color(0.3f, 1f, 0.7f, 0.1f);
                var pipe = new MeshBuilder(); pipe.color = new Color(0.4f, 1f, 0.8f, 0.2f);
                var road = new MeshBuilder(); road.color = new Color(0.2f, 1f, 0.7f, 0.2f);
                var glass = new MeshBuilder();
                var lamp = new MeshBuilder();
                var vines = new MeshBuilder();
                var warn = new MeshBuilder();
                var drng = new Rng(4711);
                Quaternion face = Quaternion.LookRotation(-up, Vector3.up);
                // Fahrbahn auf der Krone
                for (int i = 0; i < segs; i++)
                {
                    float t0 = (float)i / segs, t1 = (float)(i + 1) / segs;
                    Vector3 a0 = P(t0, top + 0.06f, true) + up * 1.2f, a1 = P(t0, top + 0.06f, false) - up * 1.2f, b0 = P(t1, top + 0.06f, true) + up * 1.2f, b1 = P(t1, top + 0.06f, false) - up * 1.2f;
                    road.Quad(a0, a1, b1, b0, Vector3.up, new Vector2(0, t0 * 40f), new Vector2(1, t0 * 40f), new Vector2(1, t1 * 40f), new Vector2(0, t1 * 40f));
                }
                // Geländer beidseits, Laternen jede dritte Teilung
                for (int side = 0; side < 2; side++)
                {
                    var rail = new List<Vector3>(); var rail2 = new List<Vector3>();
                    for (int i = 0; i <= segs * 3; i++)
                    {
                        float t = (float)i / (segs * 3);
                        Vector3 p = side == 0 ? P(t, top + 1.2f, true) + up * 0.15f : P(t, top, false) - up * 0.3f;
                        if (side == 1) { rail.Add(p + Vector3.up * 1.15f); rail2.Add(p + Vector3.up * 0.6f); steel.Box(p + Vector3.up * 0.58f, new Vector3(0.09f, 1.16f, 0.09f)); }
                        else { rail.Add(p + Vector3.up * 0.25f); if (i % 3 == 0) steel.Box(p + Vector3.up * 0.12f, new Vector3(0.1f, 0.26f, 0.1f)); }
                        if (side == 1 && i % 9 == 4)
                        {
                            // Laterne: Mast mit Ausleger zur Fahrbahn
                            steel.Cylinder(p, 0.11f, 0.07f, 6.5f, 8);
                            steel.Tube(new List<Vector3> { p + Vector3.up * 6.5f, p + Vector3.up * 7f + up * 0.6f, p + Vector3.up * 7.05f + up * 1.9f }, 0.05f, 6, null, true);
                            steel.Box(p + Vector3.up * 7f + up * 2.1f, new Vector3(0.34f, 0.12f, 0.7f), 0.03f);
                            lamp.Box(p + Vector3.up * 6.93f + up * 2.1f, new Vector3(0.26f, 0.03f, 0.56f));
                        }
                    }
                    steel.Tube(rail, 0.045f, 5, null, false);
                    if (side == 1) steel.Tube(rail2, 0.03f, 5, null, false);
                }
                // Wehrfelder zwischen den Türmen: Schützentafeln, Hubrahmen mit Spindeln, Rinnen die Mauer hinab
                for (int k = 0; k < 3; k++)
                {
                    float tc = 0.44f + k * 0.04f + 0.014f;
                    Vector3 c = P(tc, top, true), cw = P(tc, top, false);
                    Vector3 al = (P(tc + 0.01f, top, true) - P(tc - 0.01f, top, true)).normalized;
                    Quaternion q = Quaternion.LookRotation(-up, Vector3.up);
                    steel.Push(); steel.Translate(c + Vector3.up * 4.5f + up * 3f); steel.Rotate(q);
                    for (int sx = -1; sx <= 1; sx += 2) steel.Box(new Vector3(sx * 4.6f, 0, 0), new Vector3(0.6f, 9f, 0.6f), 0.06f);
                    steel.Box(new Vector3(0, 4.6f, 0), new Vector3(10.4f, 0.8f, 1.2f), 0.08f);
                    steel.Box(new Vector3(0, 5.6f, 0), new Vector3(3f, 1.4f, 1.8f), 0.1f);                     // Windwerk
                    for (int sx = -1; sx <= 1; sx += 2) steel.Cylinder(new Vector3(sx * 2.6f, -4f, 0), 0.12f, 0.12f, 8.4f, 8);          // Spindeln
                    steel.Pop();
                    pipe.Push(); pipe.Translate(c + Vector3.up * -3.2f + up * 0.2f); pipe.Rotate(q);
                    pipe.Box(Vector3.zero, new Vector3(8.6f, 6f, 0.5f), 0.08f);                                                     // Schütztafel
                    for (int r = -1; r <= 1; r++) pipe.Box(new Vector3(0, r * 2f, -0.3f), new Vector3(8.6f, 0.3f, 0.3f));
                    pipe.Pop();
                    warn.Push(); warn.Translate(c + Vector3.up * 0.3f + up * 0.02f); warn.Rotate(q);
                    warn.Box(Vector3.zero, new Vector3(8.6f, 0.5f, 0.1f));
                    warn.Pop();
                }
                // Druckrohre von der Mauer zum Maschinenhaus
                for (int k = 0; k < 4; k++)
                {
                    float tp2 = 0.36f + k * 0.093f;
                    Vector3 hi = P(tp2, Mathf.Lerp(baseY, top, 0.55f), true) - up * 0.5f;
                    Vector3 mid = P(tp2, baseY + 9f, true) - up * 5f;
                    Vector3 lo = house + across * ((k - 1.5f) * 15f) + Vector3.up * 5f + up * 13f;
                    pipe.Tube(new List<Vector3> { hi + up * 2f, hi, Vector3.Lerp(hi, mid, 0.5f) - up * 1.4f, mid, Vector3.Lerp(mid, lo, 0.5f), lo, lo - up * 2f }, 2.1f, 14, null, true);
                    for (int r = 1; r < 6; r++)
                    {
                        Vector3 rp = Vector3.Lerp(hi, mid, r / 6f) - up * (Mathf.Sin(r / 6f * Mathf.PI) * 0.7f);
                        RobotParts.Torus(steel, rp, (mid - hi).normalized, 2.25f, 0.16f, 16, 0);
                    }
                }
                // Treppe im Zickzack an der Luftseite, mit Podesten
                {
                    float tt = 0.2f;
                    float y = baseY + 2f;
                    int flight = 0;
                    while (y < top - 3f)
                    {
                        float y1 = Mathf.Min(y + 7f, top);
                        float dir = flight % 2 == 0 ? 1f : -1f;
                        Vector3 a = P(tt, y, true) - up * 1.6f, b = P(tt + dir * 0.03f, y1, true) - up * 1.6f;
                        int steps = 16;
                        for (int sIdx = 0; sIdx < steps; sIdx++)
                        {
                            Vector3 sp = Vector3.Lerp(a, b, (sIdx + 0.5f) / steps);
                            steel.Push(); steel.Translate(sp); steel.Rotate(face);
                            steel.Box(Vector3.zero, new Vector3(Vector3.Distance(new Vector3(a.x, 0, a.z), new Vector3(b.x, 0, b.z)) / steps + 0.1f, 0.08f, 1.4f));
                            steel.Pop();
                        }
                        steel.Tube(new List<Vector3> { a - up * 0.7f + Vector3.up * 1.1f, b - up * 0.7f + Vector3.up * 1.1f }, 0.04f, 5, null, false);
                        steel.Tube(new List<Vector3> { a - up * 0.7f - Vector3.up * 0.2f, b - up * 0.7f - Vector3.up * 0.2f }, 0.07f, 5, null, false);
                        steel.Push(); steel.Translate(b - up * 0.2f); steel.Rotate(face);
                        steel.Box(new Vector3(0, -0.05f, 0), new Vector3(2.4f, 0.1f, 2.2f));
                        steel.Pop();
                        tt += dir * 0.03f; y = y1; flight++;
                    }
                }
                // Türme: Fensterbänder, Dachkante, Antenne
                for (int s2 = -1; s2 <= 1; s2 += 2)
                {
                    Vector3 tp3 = P(0.5f + s2 * 0.09f, top, false) + up * -4f;
                    for (int fl = 0; fl < 3; fl++)
                        for (int sd = 0; sd < 4; sd++)
                        {
                            Quaternion sq = Quaternion.Euler(0, sd * 90f, 0) * face;
                            glass.Push(); glass.Translate(tp3 + Vector3.up * (4.5f + fl * 4.6f)); glass.Rotate(sq);
                            glass.Box(new Vector3(0, 0, 6.02f), new Vector3(8.6f, 1.5f, 0.08f));
                            glass.Pop();
                            steel.Push(); steel.Translate(tp3 + Vector3.up * (4.5f + fl * 4.6f)); steel.Rotate(sq);
                            for (int m = -2; m <= 2; m++) steel.Box(new Vector3(m * 2.15f, 0, 6.06f), new Vector3(0.14f, 1.7f, 0.12f));
                            steel.Box(new Vector3(0, -0.9f, 6.1f), new Vector3(9f, 0.14f, 0.3f));
                            steel.Pop();
                        }
                    steel.Cylinder(tp3 + Vector3.up * 21f, 0.22f, 0.08f, 12f, 8);
                    lamp.Sphere(tp3 + Vector3.up * 33.2f, Vector3.one * 0.35f, 8, 6);
                    for (int g = 0; g < 2; g++) BuildingForge.VineStrip(vines, tp3 + Vector3.up * 18f + across * (g == 0 ? -6.2f : 6.2f), up, across * (g == 0 ? -1f : 1f), 6f, drng.Range(8f, 16f), ref drng, 0);
                }
                // Maschinenhaus: Fensterband, Tore, Dachlüfter; Umspannfeld daneben
                {
                    Quaternion hq = Quaternion.LookRotation(-up, Vector3.up);
                    glass.Push(); glass.Translate(house + Vector3.up * 13.5f); glass.Rotate(hq);
                    glass.Box(new Vector3(0, 0, 13.05f), new Vector3(62f, 3.2f, 0.1f));
                    glass.Pop();
                    steel.Push(); steel.Translate(house); steel.Rotate(hq);
                    for (int m = -7; m <= 7; m++) steel.Box(new Vector3(m * 4.4f, 13.5f, 13.1f), new Vector3(0.3f, 3.6f, 0.2f));
                    for (int d = -1; d <= 1; d++)
                    {
                        steel.Box(new Vector3(d * 20f, 4.2f, 13.1f), new Vector3(8f, 8.4f, 0.3f), 0.06f);                  // Tore
                        for (int r = 0; r < 5; r++) steel.Box(new Vector3(d * 20f, 1f + r * 1.7f, 13.3f), new Vector3(8f, 0.14f, 0.1f));
                    }
                    for (int v = -2; v <= 2; v++) { steel.Cylinder(new Vector3(v * 12f, 18f, 0), 1.6f, 1.6f, 1.4f, 14); steel.Cylinder(new Vector3(v * 12f, 19.4f, 0), 2f, 0.4f, 0.8f, 14); }
                    // Umspannfeld: Transformatoren, Portale, Isolatoren
                    for (int tr = 0; tr < 3; tr++)
                    {
                        Vector3 tpos = new Vector3(50f + tr * 11f, 0, 4f);
                        steel.Box(tpos + Vector3.up * 2.4f, new Vector3(6f, 4.8f, 4f), 0.15f);
                        for (int f = 0; f < 6; f++) steel.Box(tpos + new Vector3(-2.6f + f * 1.04f, 2.4f, 2.3f), new Vector3(0.12f, 4f, 0.7f));
                        for (int ins = -1; ins <= 1; ins++)
                        {
                            Vector3 ip = tpos + new Vector3(ins * 1.8f, 4.8f, 0);
                            for (int ring = 0; ring < 5; ring++) glass.Cylinder(ip + Vector3.up * ring * 0.34f, 0.3f - ring * 0.03f, 0.16f, 0.3f, 10);
                        }
                        for (int sx = -1; sx <= 1; sx += 2) steel.Box(tpos + new Vector3(sx * 4.6f, 5.5f, -4f), new Vector3(0.4f, 11f, 0.4f));
                        steel.Box(tpos + new Vector3(0, 11f, -4f), new Vector3(9.6f, 0.5f, 0.5f));
                    }
                    steel.Pop();
                    // Zaun ums Umspannfeld
                    var fences = PropForge.LoadAll("Maschendrahtzaun");
                    if (fences != null && fences.Count > 0)
                    {
                        var holder = Forge.Child(parent, "Staudamm Zaun").transform;
                        for (int f = 0; f < 14; f++)
                        {
                            var go = (GameObject)PrefabUtility.InstantiatePrefab(fences[0], holder);
                            Vector3 lp = f < 7 ? new Vector3(42f + f * 5.6f, 0, 12f) : new Vector3(42f + (f - 7) * 5.6f, 0, -10f);
                            go.transform.position = house + hq * lp;
                            go.transform.rotation = hq;
                        }
                    }
                }
                // Ranken über die Krone und Feuchtefahnen an der Luftseite
                for (int v = 0; v < 26; v++)
                {
                    float tv = drng.Range(0.04f, 0.96f);
                    if (Mathf.Abs(tv - 0.5f) < 0.1f) continue;
                    Vector3 vp = P(tv, top + 1.1f, true) - up * 0.2f;
                    Vector3 val = (P(tv + 0.01f, top, true) - P(tv - 0.01f, top, true)).normalized;
                    BuildingForge.VineStrip(vines, vp, val, -up, drng.Range(4f, 9f), drng.Range(8f, 26f), ref drng, 0);
                }
                Emit(parent, "Staudamm Stahl", steel, Forge.LoadMat("StahlDunkel"));
                Emit(parent, "Staudamm Rohre", pipe, Forge.LoadMat("Rost"));
                Emit(parent, "Staudamm Fahrbahn", road, Forge.LoadMat("Asphalt"), false);
                Emit(parent, "Staudamm Glas", glass, Forge.LoadMat("Spiegelglas"), false);
                EmitGlow(parent, "Staudamm Lampen", lamp, Forge.LoadMat("LichtWarm"));
                EmitGlow(parent, "Staudamm Warnlack", warn, Forge.LoadMat("Warnlack"));
                if (vines.VertexCount > 0) EmitGlow(parent, "Staudamm Ranken", vines, Forge.LoadMat("Ranke"));
            }

            // Stausee: Wasserfläche flussaufwärts der Mauer
            var lake = new MeshBuilder();
            var poly = new List<Vector2>();
            for (int i = 0; i <= segs; i++) { Vector3 p = P((float)i / segs, 0, false); poly.Add(new Vector2(p.x, p.z)); }
            for (int i = 0; i <= 24; i++)
            {
                float a = Mathf.PI * (1f - (float)i / 24f);
                Vector3 p = origin + across * (Mathf.Cos(a) * -half) + up * (Mathf.Sin(a) * 420f + 20f);
                poly.Add(new Vector2(p.x, p.z));
            }
            lake.Fan(poly, WorldMap.LakeLevel, true);
            var lgo = Emit(parent, "Stausee", lake, Forge.LoadMat("See"), false);
            lgo.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lgo.layer = LayerMask.NameToLayer("Wasser");

            // Überlaufendes Wasser: weiße Bahn die Mauer hinab
            var fall = new MeshBuilder();
            for (int k = 0; k < 3; k++)
            {
                float t0 = 0.44f + k * 0.04f, t1 = t0 + 0.028f;
                Vector3 a = P(t0, top - 5f, true) - up * 0.4f, b = P(t1, top - 5f, true) - up * 0.4f;
                Vector3 a2 = P(t0, baseY + 2f, true) - up * 0.6f, b2 = P(t1, baseY + 2f, true) - up * 0.6f;
                fall.QuadColored(a2, a, b, b2, -up, new Vector2(0, 0), new Vector2(0, 8), new Vector2(1, 8), new Vector2(1, 0), new Color(1, 1, 0, 0), new Color(1, 1, 0, 0), new Color(1, 1, 0, 0), new Color(1, 1, 0, 0));
            }
            var fgo = EmitGlow(parent, "Ueberlauf", fall, Forge.LoadMat("Wasserfall"));
            // Gischt am Fuß
            var mist = GameLibrary.Prefab("Gischt");
            if (mist != null)
            {
                var m = (GameObject)PrefabUtility.InstantiatePrefab(mist, fgo.transform);
                m.transform.position = P(0.5f, baseY + 3f, true) - up * 6f;
            }
        }

        // ------------------------------------------------------------------ Magnetbahn

        /// <summary>Höhenverlauf der Trasse: aufgeständert, an drei Stellen eingestürzt – dort liegt die Fahrbahn als Rampe am Boden.</summary>
        public static List<Vector3> MaglevLine(out List<bool> gap, float step = 10f)
        {
            var path = WorldMap.MaglevPath;
            var raw = new List<Vector2>();
            for (int i = 0; i < path.Length - 1; i++)
            {
                Vector2 p0 = path[Mathf.Max(i - 1, 0)], p1 = path[i], p2 = path[i + 1], p3 = path[Mathf.Min(i + 2, path.Length - 1)];
                int n = Mathf.CeilToInt(Vector2.Distance(p1, p2) / step);
                for (int k = 0; k < n; k++)
                {
                    float t = (float)k / n;
                    raw.Add(0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (-p0 + 3f * p1 - 3f * p2 + p3) * t * t * t));
                }
            }
            var pts = new List<Vector3>();
            gap = new List<bool>();
            float dist = 0f;
            // Einsturzstellen (Meter entlang der Trasse): Rampe ab, Lücke, Rampe auf
            float[] breaks = { 1430f, 2250f, 3260f };
            int win = 6;
            for (int i = 0; i < raw.Count; i++)
            {
                if (i > 0) dist += Vector2.Distance(raw[i], raw[i - 1]);
                float g = 0f; float gw = 0f;
                for (int k = -win; k <= win; k++)
                {
                    int j = Mathf.Clamp(i + k, 0, raw.Count - 1);
                    float w = 1f - Mathf.Abs(k) / (win + 1f);
                    g += Mathf.Max(WorldMap.Height(raw[j].x, raw[j].y), 1f) * w; gw += w;
                }
                float ground = Mathf.Max(WorldMap.Height(raw[i].x, raw[i].y), 0.5f);
                float y = g / gw + 17f;
                bool isGap = false;
                foreach (float b in breaks)
                {
                    float d = dist - b;
                    if (d > -70f && d <= 0f) y = Mathf.Lerp(y, ground + 0.9f, Mathf.SmoothStep(0f, 1f, (d + 70f) / 70f));
                    else if (d > 0f && d < 46f) { isGap = true; y = ground + 0.9f; }
                    else if (d >= 46f && d < 104f) y = Mathf.Lerp(ground + 0.9f, y, Mathf.SmoothStep(0f, 1f, (d - 46f) / 58f));
                }
                pts.Add(new Vector3(raw[i].x, y, raw[i].y));
                gap.Add(isGap);
            }
            return pts;
        }

        static void BuildMaglev(Transform parent)
        {
            var line = MaglevLine(out var gap);
            var beam = new MeshBuilder();
            var pylons = new MeshBuilder();
            var rail = new MeshBuilder();
            beam.color = new Color(0.3f, 1f, 0.5f, 0.5f);
            pylons.color = new Color(0.2f, 1f, 0.5f, 0.6f);
            const float halfW = 3.4f;
            for (int i = 0; i < line.Count - 1; i++)
            {
                if (gap[i] || gap[i + 1]) continue;
                Vector3 a = line[i], b = line[i + 1];
                Vector3 dir = (b - a).normalized;
                beam.Push();
                beam.Translate((a + b) / 2f - Vector3.up * 0.8f);
                beam.Rotate(Quaternion.LookRotation(dir, Vector3.up));
                float len = Vector3.Distance(a, b) + 0.2f;
                beam.Box(Vector3.zero, new Vector3(halfW * 2f, 1.6f, len), 0.25f);
                beam.Box(new Vector3(0, -1.4f, 0), new Vector3(2.6f, 1.4f, len), 0.2f);
                // Seitenwangen
                beam.Box(new Vector3(-halfW + 0.2f, 1.1f, 0), new Vector3(0.4f, 0.7f, len));
                beam.Box(new Vector3(halfW - 0.2f, 1.1f, 0), new Vector3(0.4f, 0.7f, len));
                beam.Pop();
                rail.Push();
                rail.Translate((a + b) / 2f + Vector3.up * 0.12f);
                rail.Rotate(Quaternion.LookRotation(dir, Vector3.up));
                rail.Box(Vector3.zero, new Vector3(1.1f, 0.22f, len), 0.05f);
                rail.Pop();
                // Stütze alle vier Segmente, wo die Bahn hoch genug liegt
                float ground = WorldMap.Height(a.x, a.z);
                if (i % 4 == 0 && a.y - ground > 5f)
                {
                    float h = a.y - 2.2f - ground + 4f;
                    pylons.Push();
                    pylons.Translate(new Vector3(a.x, ground - 4f, a.z));
                    pylons.Rotate(Quaternion.LookRotation(new Vector3(dir.x, 0, dir.z).normalized, Vector3.up));
                    pylons.Box(new Vector3(0, h * 0.5f, 0), new Vector3(2.4f, h, 3f), 0.3f);
                    pylons.Box(new Vector3(0, h - 0.9f, 0), new Vector3(7.4f, 1.8f, 3.4f), 0.4f);
                    pylons.Box(new Vector3(0, 4.6f, 0), new Vector3(4f, 1.2f, 4.6f), 0.3f);
                    pylons.Pop();
                }
            }
            var go = Forge.Child(parent, "Magnetbahn");
            Emit(go.transform, "Magnetbahn Fahrweg", beam, Forge.LoadMat("Beton"));
            Emit(go.transform, "Magnetbahn Stuetzen", pylons, Forge.LoadMat("BetonDunkel"));
            Emit(go.transform, "Magnetbahn Schiene", rail, Forge.LoadMat("Stahl"), false);

            // Entgleister Zug: liegt hinter der zweiten Einsturzstelle auf dem Fahrweg, der vorderste Wagen hängt über die Kante
            var train = new MeshBuilder();
            var glass = new MeshBuilder();
            var stripe = new MeshBuilder();
            var under = new MeshBuilder();
            var marks = new MeshBuilder();
            train.color = new Color(0.25f, 1f, 0.6f, 0.3f); stripe.color = new Color(0.25f, 1f, 0.6f, 0.2f); under.color = new Color(0.3f, 1f, 0.7f, 0.2f);
            int start = 0; float acc = 0f;
            for (int i = 1; i < line.Count; i++) { acc += Vector3.Distance(line[i], line[i - 1]); if (acc > 2120f) { start = i; break; } }
            var rng = new Rng(8);
            const int cars = 4;
            for (int c = 0; c < cars; c++)
            {
                int idx = Mathf.Clamp(start - c * 3, 1, line.Count - 2);
                Vector3 p = line[idx] + Vector3.up * 0.4f;
                Vector3 dir = (line[idx + 1] - line[idx - 1]).normalized;
                Quaternion rot = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(c == 0 ? 14f : rng.Range(-2f, 2f), rng.Range(-4f, 4f) + (c == 0 ? 9f : 0f), c == 0 ? -12f : rng.Range(-5f, 5f));
                bool nose = c == 0, tail = c == cars - 1;
                void At(MeshBuilder mb) { mb.Push(); mb.Translate(p + Vector3.up * 2.3f); mb.Rotate(rot); }
                // Wagenkasten: elliptischer Querschnitt, an Kopf und Schluss zur Nase gezogen
                At(train);
                train.Push(); train.Scale(new Vector3(2.3f, 1.75f, 1f));
                var path = new List<Vector3>();
                const int n = 26;
                for (int i = 0; i <= n; i++) path.Add(new Vector3(0, 0, Mathf.Lerp(-13f, 13f, (float)i / n)));
                float Taper(float t)
                {
                    float r = 1f;
                    if (nose && t > 0.62f) r = Mathf.Lerp(1f, 0.12f, Mathf.SmoothStep(0f, 1f, (t - 0.62f) / 0.38f));
                    if (tail && t < 0.38f) r = Mathf.Lerp(0.12f, 1f, Mathf.SmoothStep(0f, 1f, t / 0.38f));
                    return r;
                }
                train.Tube(path, 1f, 20, Taper, true);
                train.Pop();
                // Dachaufbauten: Klimakästen und Stromabnehmerschiene
                for (int q = -1; q <= 1; q++)
                {
                    if ((nose && q == 1) || (tail && q == -1)) continue;
                    train.Box(new Vector3(0, 1.82f, q * 7f), new Vector3(1.8f, 0.34f, 3.4f), 0.1f);
                }
                train.Pop();
                // Schürze, Magnetschuhe, Kupplung
                At(under);
                under.Box(new Vector3(0, -1.9f, 0), new Vector3(3.4f, 1.1f, nose || tail ? 20f : 24.6f), 0.25f);
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int q = -2; q <= 2; q++) under.Box(new Vector3(sx * 1.9f, -2.2f, q * 4.6f), new Vector3(0.7f, 0.9f, 3.2f), 0.12f);
                under.Pop();
                // Faltenbalg zum nächsten Wagen
                if (!tail)
                {
                    At(under);
                    for (int f = 0; f < 5; f++) under.Box(new Vector3(0, 0f, -13.1f - f * 0.22f), new Vector3(f % 2 == 0 ? 3.6f : 3.2f, f % 2 == 0 ? 3.0f : 2.7f, 0.2f), 0.3f);
                    under.Pop();
                }
                // Fensterband mit Pfosten, Türen, Frontscheibe
                At(glass);
                float z0 = nose ? -11.5f : (tail ? -4f : -11.5f), z1 = nose ? 4f : (tail ? 11.5f : 11.5f);
                for (int sx = -1; sx <= 1; sx += 2) glass.Box(new Vector3(sx * 2.275f, 0.42f, (z0 + z1) * 0.5f), new Vector3(0.06f, 1.05f, z1 - z0));
                if (nose || tail)
                {
                    float sgn = nose ? 1f : -1f;
                    glass.Push(); glass.Translate(0, 0.95f, sgn * 9.3f); glass.Rotate(sgn * 62f, 0, 0);
                    glass.Scale(new Vector3(1.5f, 1f, 1f));
                    glass.Cylinder(new Vector3(0, -0.03f, 0), 1f, 0.9f, 0.08f, 16);
                    glass.Pop();
                }
                glass.Pop();
                At(train);
                for (float z = z0 + 1.1f; z < z1; z += 2.2f)
                    for (int sx = -1; sx <= 1; sx += 2) train.Box(new Vector3(sx * 2.29f, 0.42f, z), new Vector3(0.07f, 1.1f, 0.34f));
                train.Pop();
                At(stripe);
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    stripe.Box(new Vector3(sx * 2.25f, -0.52f, (z0 + z1) * 0.5f), new Vector3(0.05f, 0.34f, z1 - z0 + 1.4f));
                    // Türen: farbig abgesetzt, mit dunklem Fenster
                    foreach (float dz in new[] { z0 + 2.4f, z1 - 2.4f })
                    {
                        stripe.Box(new Vector3(sx * 2.3f, 0.02f, dz), new Vector3(0.05f, 2.3f, 1.5f), 0.01f);
                    }
                }
                stripe.Pop();
                At(glass);
                for (int sx = -1; sx <= 1; sx += 2)
                    foreach (float dz in new[] { z0 + 2.4f, z1 - 2.4f }) glass.Box(new Vector3(sx * 2.33f, 0.5f, dz), new Vector3(0.03f, 0.9f, 1.0f));
                glass.Pop();
                // Wagennummer und Linie
                Vector3 side = rot * Vector3.right;
                RobotParts.Decal(marks, p + Vector3.up * 2.3f + rot * new Vector3(2.31f, -0.95f, z1 - 5f), side, rot * Vector3.up, 0.5f, c == 0 ? "EIL-4" : (c == 1 ? "02" : (c == 2 ? "03" : "04")), new Color(0.1f, 0.1f, 0.11f));
                RobotParts.Decal(marks, p + Vector3.up * 2.3f + rot * new Vector3(-2.31f, -0.95f, z0 + 5f), -side, rot * Vector3.up, 0.5f, c == 0 ? "EIL-4" : (c == 1 ? "02" : (c == 2 ? "03" : "04")), new Color(0.1f, 0.1f, 0.11f));
            }
            Emit(go.transform, "Magnetbahn Zugstreifen", stripe, Forge.LoadMat("LackTeal"), false);
            Emit(go.transform, "Magnetbahn Zugunterbau", under, Forge.LoadMat("StahlDunkel"));
            if (marks.VertexCount > 0) EmitGlow(go.transform, "Magnetbahn Zugschrift", marks, Forge.LoadMat("RoboSchrift"));
            Emit(go.transform, "Magnetbahn Zug", train, Forge.LoadMat("LackWeiss"));
            Emit(go.transform, "Magnetbahn Zugfenster", glass, Forge.LoadMat("Spiegelglas"), false);
        }
    }
}
