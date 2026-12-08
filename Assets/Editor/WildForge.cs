using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Y2555.Core;
using Y2555.World;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Kleinteile der Landschaft außerhalb der Stadt: leuchtende Pilze, gestürzte Stämme und Findlinge im Wald,
    /// Felsen im Hochland, Treibgut an der Küste, halb versunkener Schrott in der Wüste – und was auf den Highways liegen blieb.
    /// </summary>
    public static class WildForge
    {
        class Bag
        {
            public readonly MeshBuilder rockWood = new MeshBuilder(), rock = new MeshBuilder(), rockDune = new MeshBuilder(), rockCoast = new MeshBuilder();
            public readonly List<RockSpot> spots = new List<RockSpot>();
            public readonly MeshBuilder log = new MeshBuilder(), stem = new MeshBuilder(), capCyan = new MeshBuilder(), capViolet = new MeshBuilder();
            public readonly MeshBuilder steel = new MeshBuilder(), rust = new MeshBuilder(), scrap = new MeshBuilder(), holo = new MeshBuilder(), warn = new MeshBuilder(), glass = new MeshBuilder();
            public readonly MeshBuilder[] paint = { new MeshBuilder(), new MeshBuilder(), new MeshBuilder() };
            public static readonly string[] PaintMats = { "LackWeiss", "LackOrange", "LackTeal" };
            public readonly List<(Vector3 pos, Color color, float intensity, float range)> lights = new List<(Vector3, Color, float, float)>();
            public Bag()
            {
                foreach (var r in new[] { rockWood, rock, rockDune, rockCoast }) r.color = new Color(0.1f, 1f, 0.6f, 0.5f);
                log.color = new Color(0f, 0.75f, 0.4f, 0.6f); stem.color = new Color(0f, 0.9f, 0.4f, 0.2f);
                capCyan.color = new Color(0f, 1f, 0.3f, 0.2f); capViolet.color = new Color(0f, 1f, 0.7f, 0.2f);
                steel.color = new Color(0.14f, 1f, 0.6f, 0.15f); rust.color = new Color(0.2f, 1f, 0.8f, 0.3f); scrap.color = new Color(0.2f, 1f, 0.9f, 0.2f);
                foreach (var p in paint) p.color = new Color(0.3f, 1f, 0.8f, 0.5f);
            }
        }

        /// <summary>Stelle für einen gescannten Felsen (0 Wald, 1 Hochland, 2 Wüste, 3 Küste).</summary>
        public struct RockSpot { public int kind; public Vector3 pos; public float size, yaw, tilt, pick, squash; }

        static List<GameObject>[] rockSets;

        static List<GameObject> RockSet(int kind)
        {
            if (rockSets == null)
            {
                rockSets = new List<GameObject>[4];
                var moss = PropForge.LoadAll("Moosfels"); moss.AddRange(PropForge.LoadAll("Moosstein"));
                var high = PropForge.LoadAll("Findling"); high.AddRange(PropForge.LoadAll("Moosstein")); high.AddRange(PropForge.LoadAll("Felswand A")); high.AddRange(PropForge.LoadAll("Felswand B"));
                var dune = new List<GameObject>();
                foreach (string n in new[] { "Wuestenfels A", "Wuestenfels B", "Wuestenfels C", "Wuestenfels D" }) dune.AddRange(PropForge.LoadAll(n));
                var coast = PropForge.LoadAll("Moosstein"); coast.AddRange(PropForge.LoadAll("Findling"));
                rockSets[0] = moss; rockSets[1] = high; rockSets[2] = dune; rockSets[3] = coast;
            }
            return rockSets[kind];
        }

        /// <summary>Setzt einen gescannten Felsen als Prefab-Instanz, auf die gewünschte Größe gebracht und ein Stück eingesunken.</summary>
        public static GameObject PlaceRock(Transform parent, RockSpot spot, int layer)
        {
            var set = RockSet(spot.kind);
            if (set == null || set.Count == 0) return null;
            var prefab = set[Mathf.Min((int)(spot.pick * set.Count), set.Count - 1)];
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            var b = new Bounds(Vector3.zero, Vector3.zero);
            bool first = true;
            foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>())
            {
                var mb = mf.sharedMesh.bounds;
                var wb = new Bounds(mf.transform.TransformPoint(mb.center), Vector3.Scale(mb.size, mf.transform.lossyScale));
                if (first) { b = wb; first = false; } else b.Encapsulate(wb);
            }
            float dim = Mathf.Max(b.size.x, b.size.z, 0.2f);
            float scale = spot.size * 2f / dim;
            go.transform.localScale = new Vector3(scale, scale * Mathf.Lerp(0.8f, 1.15f, Mathf.InverseLerp(0.4f, 1.6f, spot.squash)), scale);
            go.transform.rotation = Quaternion.Euler(spot.tilt, spot.yaw, spot.tilt * 0.6f);
            go.transform.position = spot.pos + Vector3.down * (b.size.y * scale * 0.22f);
            Forge.SetLayerRecursive(go, layer);
            return go;
        }

        /// <summary>Unregelmäßiger Felsbrocken, halb im Boden.</summary>
        public static void Rock(MeshBuilder mb, Vector3 center, Vector3 radii, ref Rng rng, int seg = 9, int rings = 6)
        {
            int first = mb.positions.Count;
            Quaternion q = Quaternion.Euler(rng.Range(-20f, 20f), rng.Range(0f, 360f), rng.Range(-20f, 20f));
            mb.Sphere(Vector3.zero, radii, seg, rings);
            float ox = rng.Range(0f, 50f), oz = rng.Range(0f, 50f);
            float size = Mathf.Max(radii.x, radii.z);
            for (int i = first; i < mb.positions.Count; i++)
            {
                Vector3 p = mb.positions[i];
                float n = Mathf.PerlinNoise(p.x / size * 1.4f + ox, p.z / size * 1.4f + oz) + Mathf.PerlinNoise(p.y / size * 2.3f + oz, p.x / size * 2.3f + ox) * 0.5f;
                // kantig: Stufen in der Verformung
                float k = 0.7f + Mathf.Round(n * 5f) / 5f * 0.42f;
                mb.positions[i] = center + q * (p * k);
                mb.normals[i] = q * mb.normals[i];
            }
        }

        static void Mushroom(Bag b, Vector3 foot, float height, bool violet, ref Rng rng)
        {
            Vector3 lean = new Vector3(rng.Range(-0.18f, 0.18f), 1f, rng.Range(-0.18f, 0.18f)).normalized;
            Quaternion q = Quaternion.FromToRotation(Vector3.up, lean);
            float r = height * rng.Range(0.34f, 0.6f);
            b.stem.Push(); b.stem.Translate(foot + Vector3.down * 0.1f); b.stem.Rotate(q);
            b.stem.Cylinder(Vector3.zero, height * 0.085f, height * 0.05f, height + 0.1f, 7, false, false);
            b.stem.Pop();
            var cap = violet ? b.capViolet : b.capCyan;
            cap.color = new Color(0f, rng.Range(0.6f, 1f), rng.Value, 0.2f);
            cap.Push(); cap.Translate(foot + lean * height); cap.Rotate(q);
            cap.Lathe(new List<Vector2> { new Vector2(r * 0.16f, -r * 0.1f), new Vector2(r, -r * 0.08f), new Vector2(r * 0.9f, r * 0.14f), new Vector2(r * 0.55f, r * 0.34f), new Vector2(0.01f, r * 0.42f) }, 9, true);
            cap.Pop();
        }

        static void MushroomCluster(Bag b, Vector2 at, ref Rng rng)
        {
            bool violet = rng.Chance(0.3f);
            bool giant = rng.Chance(0.24f);
            bool ring = !giant && rng.Chance(0.3f);
            int n = giant ? rng.Range(3, 7) : rng.Range(10, 22);
            Vector3 c = WorldMap.OnGround(at);
            float ringR = rng.Range(2.2f, 4.2f);
            for (int i = 0; i < n; i++)
            {
                // Hexenring oder loser Trupp; die Hüte ragen über den Farn
                Vector2 p = ring ? at + new Vector2(Mathf.Cos(i * Mathf.PI * 2f / n), Mathf.Sin(i * Mathf.PI * 2f / n)) * (ringR + rng.Range(-0.3f, 0.3f)) : at + rng.InCircle * (giant ? 4.4f : 2.8f);
                float h = giant ? rng.Range(1.6f, 4.6f) : rng.Range(0.55f, 1.5f);
                Mushroom(b, WorldMap.OnGround(p), h, violet, ref rng);
                // Jungpilze am Fuß der großen
                if (giant) for (int k = 0; k < 3; k++) Mushroom(b, WorldMap.OnGround(p + rng.InCircle * 1.2f), rng.Range(0.5f, 1.1f), violet, ref rng);
            }
            if (giant || ring || rng.Chance(0.6f))
                b.lights.Add((c + Vector3.up * (giant ? 2.6f : 1.7f), violet ? new Color(0.7f, 0.35f, 1f) : new Color(0.2f, 1f, 0.9f), giant ? 34f : 15f, giant ? 18f : 10f));
        }

        static void FallenLog(Bag b, Vector2 at, ref Rng rng)
        {
            float len = rng.Range(9f, 24f), r = rng.Range(0.5f, 1.5f);
            float a = rng.Range(0f, Mathf.PI * 2f);
            Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            var pts = new List<Vector3>();
            for (int i = 0; i <= 6; i++)
            {
                Vector2 p = at + d * (i / 6f - 0.5f) * len;
                pts.Add(WorldMap.OnGround(p, r * 0.62f + Mathf.Sin(i * 1.7f) * 0.1f));
            }
            b.log.Tube(pts, r, 9, t => 1f - t * 0.3f, true);
            // Aststümpfe
            for (int i = 0; i < 3; i++)
            {
                Vector3 o = pts[rng.Range(1, 5)];
                Vector3 dir = new Vector3(rng.Range(-1f, 1f), rng.Range(0.3f, 1f), rng.Range(-1f, 1f)).normalized;
                b.log.Tube(new List<Vector3> { o, o + dir * rng.Range(1.2f, 3f) }, r * 0.22f, 6, t => 1f - t * 0.6f, true);
            }
            // Pilze wachsen darauf
            if (rng.Chance(0.7f))
                for (int i = 0; i < 5; i++)
                {
                    Vector3 o = pts[rng.Range(0, 6)] + Vector3.up * r * 0.8f;
                    Mushroom(b, o, rng.Range(0.14f, 0.36f), false, ref rng);
                }
        }

        /// <summary>Halb im Sand versunkenes Schrottteil: Rohrstück, Tank oder Rumpfsegment.</summary>
        static void DuneScrap(Bag b, Vector2 at, ref Rng rng)
        {
            Vector3 p = WorldMap.OnGround(at);
            int kind = rng.Range(0, 3);
            Quaternion q = Quaternion.Euler(rng.Range(-30f, 30f), rng.Range(0f, 360f), rng.Range(-30f, 30f));
            var mb = rng.Chance(0.5f) ? b.rust : b.scrap;
            mb.Push(); mb.Translate(p + Vector3.down * rng.Range(0.3f, 1.4f)); mb.Rotate(q);
            if (kind == 0)
            {
                float r = rng.Range(0.8f, 2.4f), len = rng.Range(5f, 14f);
                mb.Push(); mb.Rotate(90f, 0, 0); mb.Cylinder(new Vector3(0, -len / 2f, 0), r, r, len, 12, false, false); mb.Cylinder(new Vector3(0, -len / 2f, 0), r * 0.9f, r * 0.9f, len, 12, false, false); mb.Pop();
                for (int i = 0; i < 3; i++) { mb.Push(); mb.Rotate(90f, 0, 0); mb.Cylinder(new Vector3(0, -len / 2f + i * len / 2f - 0.2f, 0), r * 1.1f, r * 1.1f, 0.4f, 12); mb.Pop(); }
            }
            else if (kind == 1)
            {
                float r = rng.Range(1.4f, 3f);
                mb.Sphere(Vector3.zero, new Vector3(r, r, r * 1.7f), 12, 8);
                mb.Box(new Vector3(0, r * 0.9f, 0), new Vector3(r * 0.5f, r * 0.3f, r * 0.5f), 0.08f);
            }
            else
            {
                float w = rng.Range(3f, 7f);
                for (int i = 0; i < 4; i++) { mb.Push(); mb.Rotate(0, 0, i * 9f - 13f); mb.Box(new Vector3(i * 0.3f, i * 0.1f, i * 1.3f), new Vector3(w, 0.16f, 1.2f), 0.04f); mb.Pop(); }
                mb.Tube(new List<Vector3> { new Vector3(-w * 0.4f, 0, 0), new Vector3(-w * 0.2f, 1.6f, 2f), new Vector3(w * 0.3f, 2.4f, 4f) }, 0.14f, 6, null, true);
            }
            mb.Pop();
        }

        static void Driftwood(Bag b, Vector2 at, ref Rng rng)
        {
            float a = rng.Range(0f, Mathf.PI * 2f);
            Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            float len = rng.Range(3f, 8f), r = rng.Range(0.14f, 0.32f);
            var pts = new List<Vector3>();
            for (int i = 0; i <= 4; i++) pts.Add(WorldMap.OnGround(at + d * (i / 4f - 0.5f) * len, r * 0.7f + (i == 4 ? rng.Range(0f, 0.8f) : 0f)));
            b.log.Tube(pts, r, 6, t => 1f - t * 0.5f, true);
            if (rng.Chance(0.5f)) b.log.Tube(new List<Vector3> { pts[2], pts[2] + new Vector3(rng.Range(-1f, 1f), rng.Range(0.4f, 1.2f), rng.Range(-1f, 1f)) }, r * 0.5f, 5, t => 1f - t * 0.7f, true);
        }

        // ------------------------------------------------------------------ Highways

        static void Truck(Bag b, Vector3 pos, float yaw, ref Rng rng)
        {
            bool jack = rng.Chance(0.3f);
            Quaternion q = Quaternion.Euler(rng.Range(-2f, 2f), yaw, rng.Range(-4f, 4f));
            var cab = b.paint[rng.Range(0, b.paint.Length)];
            cab.Seed(rng.Value);
            cab.Push(); cab.Translate(pos + Vector3.up * 0.9f); cab.Rotate(q);
            cab.Box(new Vector3(0, 1.3f, 5.6f), new Vector3(2.9f, 2.6f, 2.8f), 0.3f);
            cab.Pop();
            b.glass.Push(); b.glass.Translate(pos + Vector3.up * 0.9f); b.glass.Rotate(q);
            b.glass.Box(new Vector3(0, 1.75f, 6.96f), new Vector3(2.5f, 1.1f, 0.12f), 0.04f);
            b.glass.Pop();
            var trailer = b.rust;
            trailer.Push(); trailer.Translate(pos + Vector3.up * 0.9f); trailer.Rotate(q); trailer.Rotate(0, jack ? rng.Range(-48f, 48f) : rng.Range(-4f, 4f), 0);
            trailer.Box(new Vector3(0, 1.75f, -1.9f), new Vector3(3f, 3.4f, 11.2f), 0.14f);
            for (int i = 0; i < 6; i++) trailer.Box(new Vector3(0, 1.75f, -6.6f + i * 1.9f), new Vector3(3.12f, 3.5f, 0.12f));
            trailer.Pop();
            b.steel.Push(); b.steel.Translate(pos + Vector3.up * 0.9f); b.steel.Rotate(q);
            b.steel.Box(new Vector3(0, -0.2f, 0.4f), new Vector3(2.6f, 0.5f, 13.6f), 0.1f);
            for (int i = 0; i < 4; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    b.steel.Push(); b.steel.Translate(s * 1.4f, -0.45f, -5.4f + i * 3.5f + (i == 3 ? 1.2f : 0f)); b.steel.Rotate(0, 0, 90f);
                    b.steel.Cylinder(new Vector3(0, -0.22f, 0), 0.5f, 0.5f, 0.44f, 12);
                    b.steel.Pop();
                }
            b.steel.Pop();
        }

        static void Gantry(Bag b, Vector3 a, Vector3 c, ref Rng rng, int index)
        {
            float h = 8.5f;
            Vector3 across = (c - a);
            b.steel.Cylinder(a, 0.3f, 0.24f, h, 8);
            bool broken = rng.Chance(0.25f);
            if (!broken) b.steel.Cylinder(c, 0.3f, 0.24f, h, 8);
            Vector3 end = broken ? Vector3.Lerp(a, c, 0.62f) + Vector3.up * (h - 3.4f) : c + Vector3.up * h;
            b.steel.Tube(new List<Vector3> { a + Vector3.up * h, end }, 0.2f, 6, null, true);
            b.steel.Tube(new List<Vector3> { a + Vector3.up * (h - 1.1f), end + Vector3.down * 1.1f }, 0.12f, 6, null, true);
            int n = 6;
            for (int i = 0; i < n; i++)
            {
                Vector3 p0 = Vector3.Lerp(a + Vector3.up * h, end, (float)i / n), p1 = Vector3.Lerp(a + Vector3.up * (h - 1.1f), end + Vector3.down * 1.1f, (i + 1f) / n);
                b.steel.Tube(new List<Vector3> { p0, p1 }, 0.05f, 4, null, false);
            }
            // Schild: flackert noch
            Quaternion q = Quaternion.LookRotation(Vector3.Cross(Vector3.up, across.normalized), Vector3.up);
            Vector3 sc = Vector3.Lerp(a, c, broken ? 0.3f : rng.Range(0.3f, 0.7f)) + Vector3.up * (h - 2.6f);
            b.steel.Push(); b.steel.Translate(sc); b.steel.Rotate(q);
            b.steel.Box(Vector3.zero, new Vector3(6.4f, 3f, 0.2f), 0.05f);
            b.steel.Pop();
            b.holo.Seed(rng.Value);
            b.holo.Push(); b.holo.Translate(sc); b.holo.Rotate(q);
            b.holo.Quad(new Vector3(-3f, -1.3f, 0.13f), new Vector3(-3f, 1.3f, 0.13f), new Vector3(3f, 1.3f, 0.13f), new Vector3(3f, -1.3f, 0.13f));
            b.holo.Quad(new Vector3(3f, -1.3f, -0.13f), new Vector3(3f, 1.3f, -0.13f), new Vector3(-3f, 1.3f, -0.13f), new Vector3(-3f, -1.3f, -0.13f));
            b.holo.Pop();
            b.warn.Seed(rng.Value);
            b.warn.Sphere(a + Vector3.up * (h + 0.4f), Vector3.one * 0.22f, 8, 6);
        }

        static void Highways(SectionContext ctx, Bag b)
        {
            int index = 0;
            foreach (var line in WorldMap.Highways)
            {
                float travelled = 0f;
                for (int s = 0; s < line.Length - 1; s++)
                {
                    Vector2 a = line[s], c = line[s + 1];
                    float len = Vector2.Distance(a, c);
                    Vector2 d = (c - a) / len, side = new Vector2(-d.y, d.x);
                    float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
                    for (float t = 0f; t < len; t += 8f)
                    {
                        Vector2 mid = a + d * t;
                        int slot = Mathf.RoundToInt((travelled + t) / 8f);
                        var rng = new Rng(index * 7717 + slot * 131 + 3);
                        float r1 = rng.Value, r2 = rng.Value, r3 = rng.Value;
                        if (!ctx.Contains(mid)) continue;
                        var reg = WorldMap.Regions(mid.x, mid.y);
                        if (reg.overgrowth + reg.neon > 0.55f) continue;                    // in der Stadt übernimmt das Straßenraster
                        if (WorldMap.Height(mid.x, mid.y) < 1.5f) continue;
                        const float half = 8.6f;
                        // Leitplanken auf beiden Seiten, mit Lücken
                        for (int sd = -1; sd <= 1; sd += 2)
                        {
                            if (rng.Chance(0.22f)) continue;
                            Vector3 p0 = WorldMap.OnGround(mid + side * sd * half, 0.7f), p1 = WorldMap.OnGround(mid + d * 8f + side * sd * half, 0.7f);
                            bool bent = rng.Chance(0.12f);
                            if (bent) p1 += new Vector3(side.x, 0, side.y) * sd * rng.Range(0.8f, 2.4f) + Vector3.down * 0.5f;
                            Vector3 n = Vector3.Cross(Vector3.up, (p1 - p0).normalized) * 0.05f;
                            b.steel.Quad(p0 - Vector3.up * 0.2f - n, p0 + Vector3.up * 0.2f - n, p1 + Vector3.up * 0.2f - n, p1 - Vector3.up * 0.2f - n);
                            b.steel.Quad(p1 - Vector3.up * 0.2f + n, p1 + Vector3.up * 0.2f + n, p0 + Vector3.up * 0.2f + n, p0 - Vector3.up * 0.2f + n);
                            b.steel.Cylinder(p0 + Vector3.down * 0.7f, 0.07f, 0.07f, 0.8f, 5, false, false);
                            b.steel.Cylinder(Vector3.Lerp(p0, p1, 0.5f) + Vector3.down * 0.7f, 0.07f, 0.07f, 0.8f, 5, false, false);
                        }
                        // Lichtmasten in der Mitte
                        if (slot % 6 == 0)
                        {
                            Vector3 foot = WorldMap.OnGround(mid);
                            Quaternion lean = Quaternion.Euler(rng.Range(-4f, 4f) + (r1 < 0.1f ? 70f : 0f), yaw, rng.Range(-4f, 4f));
                            b.steel.Push(); b.steel.Translate(foot); b.steel.Rotate(lean);
                            b.steel.Cylinder(Vector3.zero, 0.2f, 0.12f, 11f, 8);
                            b.steel.Box(new Vector3(0, 11f, 0), new Vector3(5.6f, 0.16f, 0.3f), 0.04f);
                            b.steel.Pop();
                            if (r1 > 0.6f)
                            {
                                b.warn.Seed(rng.Value);
                                b.warn.Push(); b.warn.Translate(foot); b.warn.Rotate(lean);
                                b.warn.Sphere(new Vector3(0, 11.3f, 0), Vector3.one * 0.16f, 6, 5);
                                b.warn.Pop();
                            }
                        }
                        // Schilderbrücken
                        if (slot % 26 == 9)
                            Gantry(b, WorldMap.OnGround(mid - side * (half + 0.8f)), WorldMap.OnGround(mid + side * (half + 0.8f)), ref rng, index);
                        // liegengebliebene Lastzüge und Schweber
                        if (r2 < 0.045f) Truck(b, WorldMap.OnGround(mid + side * rng.Range(-4.5f, 4.5f)), yaw + (rng.Chance(0.5f) ? 0f : 180f) + rng.Range(-9f, 9f), ref rng);
                        else if (r3 < 0.06f)
                        {
                            // kleiner Schweber: flache Kapsel
                            Vector3 p = WorldMap.OnGround(mid + side * rng.Range(-6f, 6f), 0.45f);
                            var body = b.paint[rng.Range(0, b.paint.Length)];
                            body.Seed(rng.Value);
                            body.Push(); body.Translate(p); body.Rotate(rng.Range(-6f, 6f), yaw + rng.Range(-30f, 30f), rng.Range(-8f, 8f));
                            body.Sphere(new Vector3(0, 0.25f, 0), new Vector3(0.98f, 0.5f, 2.2f), 12, 7);
                            body.Box(new Vector3(0, 0.1f, 0), new Vector3(1.9f, 0.3f, 3.6f), 0.14f);
                            body.Pop();
                        }
                    }
                    travelled += len;
                }
                index++;
            }
        }

        // ------------------------------------------------------------------ Abschnitt

        public static void BuildTile(SectionContext ctx)
        {
            var bag = new Bag();
            var plan = CityPlan.Get();
            int count = 0;
            const float cell = 34f;
            for (float z = ctx.rect.yMin + cell * 0.5f; z < ctx.rect.yMax; z += cell)
            for (float x = ctx.rect.xMin + cell * 0.5f; x < ctx.rect.xMax; x += cell)
            {
                var rng = new Rng(Mathf.RoundToInt(x) * 5381 + Mathf.RoundToInt(z) * 9241 + 77);
                Vector2 c = new Vector2(x + rng.Range(-14f, 14f), z + rng.Range(-14f, 14f));
                float roll = rng.Value, roll2 = rng.Value;
                if (!ctx.Contains(c)) continue;
                float h = WorldMap.Height(c.x, c.y);
                var reg = WorldMap.Regions(c.x, c.y);
                if (reg.overgrowth + reg.neon > 0.45f) continue;
                if (WorldMap.HighwayDistance(c.x, c.y) < 14f) continue;
                if (WorldMap.RiverDistance(c.x, c.y, out _) < 18f) continue;
                if (Vector2.Distance(c, WorldMap.PodSite) < 60f) continue;
                float slope = 1f - WorldMap.Normal(c.x, c.y).y;
                float host = WorldMap.Hostility(c.x, c.y);

                if (reg.whisperwood > 0.5f && h > 2f)
                {
                    if (slope < 0.14f && roll < 0.5f) { MushroomCluster(bag, c, ref rng); count++; }
                    else if (slope < 0.1f && roll < 0.58f) { FallenLog(bag, c, ref rng); count++; }
                    // zweiter und dritter Trupp in der Nähe: der Wald ist durchzogen von Leuchtpilzen
                    for (int extra = 0; extra < 2; extra++)
                    {
                        Vector2 c2 = c + new Vector2(rng.Range(-15f, 15f), rng.Range(-15f, 15f));
                        if (!ctx.Contains(c2) || !rng.Chance(0.55f)) continue;
                        if (1f - WorldMap.Normal(c2.x, c2.y).y > 0.14f || WorldMap.Regions(c2.x, c2.y).whisperwood < 0.5f) continue;
                        MushroomCluster(bag, c2, ref rng); count++;
                    }
                    // Stümpfe, Wurzelstöcke und liegende Stämme aus Scans
                    if (slope < 0.16f && roll2 > 0.72f)
                    {
                        string[] kinds = { "Baumstumpf A", "Baumstumpf B", "Totstamm", "Wurzelstock" };
                        var prefab = PropForge.Load(kinds[rng.Range(0, kinds.Length)]);
                        if (prefab != null)
                        {
                            Vector2 p = c + rng.InCircle * 9f;
                            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, ctx.Group("Totholz"));
                            float sc = rng.Range(0.9f, 1.6f);
                            go.transform.localScale = Vector3.one * sc;
                            go.transform.SetPositionAndRotation(WorldMap.OnGround(p, -0.06f * sc), Quaternion.Euler(rng.Range(-4f, 4f), rng.Range(0f, 360f), rng.Range(-4f, 4f)));
                            Forge.SetLayerRecursive(go, ctx.worldLayer);
                        }
                    }
                    if (roll2 < 0.2f)
                    {
                        int n = rng.Range(1, 4);
                        for (int i = 0; i < n; i++)
                        {
                            Vector2 p = c + rng.InCircle * 7f;
                            float s = rng.Range(0.8f, 3.4f);
                            bag.spots.Add(new RockSpot { kind = 0, pos = WorldMap.OnGround(p, 0f), size = s, yaw = rng.Range(0f, 360f), tilt = rng.Range(-14f, 14f), pick = rng.Value, squash = rng.Range(0.5f, 0.9f) });
                        }
                        count++;
                    }
                }
                else if (reg.highlands > 0.5f && h > 2f)
                {
                    float alt = Mathf.InverseLerp(60f, 280f, h);
                    if (roll < 0.14f + alt * 0.4f + slope * 0.6f)
                    {
                        int n = rng.Range(1, 5);
                        for (int i = 0; i < n; i++)
                        {
                            Vector2 p = c + rng.InCircle * 10f;
                            float s = rng.Range(0.9f, 4.5f) * (1f + alt);
                            bag.spots.Add(new RockSpot { kind = 1, pos = WorldMap.OnGround(p, 0f), size = s, yaw = rng.Range(0f, 360f), tilt = rng.Range(-14f, 14f), pick = rng.Value, squash = rng.Range(0.5f, 1.1f) });
                        }
                        count++;
                    }
                }
                else if (reg.dunes > 0.5f && h > 2f)
                {
                    if (roll < 0.06f + host * 0.07f && slope < 0.2f) { DuneScrap(bag, c, ref rng); count++; }
                    else if (roll2 < 0.07f)
                    {
                        // Felsrippen, vom Wind freigelegt
                        int n = rng.Range(2, 6);
                        float a = rng.Range(0f, Mathf.PI);
                        for (int i = 0; i < n; i++)
                        {
                            Vector2 p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i - n / 2f) * 4.5f + rng.InCircle * 1.5f;
                            float s = rng.Range(1.2f, 4f);
                            bag.spots.Add(new RockSpot { kind = 2, pos = WorldMap.OnGround(p, 0f), size = s, yaw = rng.Range(0f, 360f), tilt = rng.Range(-14f, 14f), pick = rng.Value, squash = rng.Range(0.6f, 1.6f) });
                        }
                        count++;
                    }
                }
                else if (reg.coast > 0.5f)
                {
                    if (h > 0.2f && h < 4f && roll < 0.3f) { Driftwood(bag, c, ref rng); count++; }
                    if (h > -2f && h < 6f && roll2 < 0.16f)
                    {
                        int n = rng.Range(1, 5);
                        for (int i = 0; i < n; i++)
                        {
                            Vector2 p = c + rng.InCircle * 8f;
                            float s = rng.Range(0.7f, 3.2f);
                            bag.spots.Add(new RockSpot { kind = 3, pos = WorldMap.OnGround(p, 0f), size = s, yaw = rng.Range(0f, 360f), tilt = rng.Range(-14f, 14f), pick = rng.Value, squash = rng.Range(0.4f, 0.8f) });
                        }
                        count++;
                    }
                }
            }
            Highways(ctx, bag);

            Transform group = null;
            void Emit(string name, MeshBuilder mb, string mat, bool collider, bool shadows = true)
            {
                if (mb.VertexCount == 0) return;
                if (group == null) group = ctx.Group("Landschaft");
                var go = Forge.Child(group, name);
                var mesh = ctx.Keep(mb.ToMesh($"Landschaft {name} {ctx.tx} {ctx.tz}"));
                var mr = Forge.Render(go, mesh, Forge.LoadMat(mat));
                if (!shadows) mr.shadowCastingMode = ShadowCastingMode.Off;
                if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
                go.layer = ctx.worldLayer;
            }
            if (bag.spots.Count > 0)
            {
                var rocks = ctx.Group("Felsen");
                foreach (var spot in bag.spots) PlaceRock(rocks, spot, ctx.worldLayer);
            }
            Emit("Fels Wald", bag.rockWood, "FelsWald", true);
            Emit("Fels", bag.rock, "Fels", true);
            Emit("Fels Wueste", bag.rockDune, "FelsWueste", true);
            Emit("Fels Kueste", bag.rockCoast, "FelsKueste", true);
            Emit("Staemme", bag.log, "Stamm", true);
            Emit("Pilzstiele", bag.stem, "StammTot", false, false);
            Emit("Pilze Cyan", bag.capCyan, "Pilzleuchten", false, false);
            Emit("Pilze Violett", bag.capViolet, "PilzleuchtenViolett", false, false);
            Emit("Stahl", bag.steel, "StahlDunkel", true);
            Emit("Rost", bag.rust, "Rost", true);
            Emit("Schrott", bag.scrap, "Schrott", true);
            Emit("Glas", bag.glass, "Spiegelglas", false);
            Emit("Schilder", bag.holo, "HoloReklameWarm", false, false);
            Emit("Warnlicht", bag.warn, "LichtWarnGelb", false, false);
            for (int i = 0; i < bag.paint.Length; i++) Emit("Lack " + i, bag.paint[i], Bag.PaintMats[i], true);
            if (bag.lights.Count > 0)
            {
                if (group == null) group = ctx.Group("Landschaft");
                var lg = Forge.Child(group, "Lichter");
                for (int i = 0; i < bag.lights.Count; i++)
                {
                    var l = Forge.Child(lg.transform, "Licht " + i, bag.lights[i].pos).AddComponent<Light>();
                    l.type = LightType.Point; l.color = bag.lights[i].color; l.intensity = bag.lights[i].intensity; l.range = bag.lights[i].range; l.shadows = LightShadows.None;
                }
            }
            if (count > 0) Forge.Log($"Abschnitt {ctx.tx},{ctx.tz}: {count} Landschaftsdetails, {bag.lights.Count} Pilzlichter");
        }
    }
}
