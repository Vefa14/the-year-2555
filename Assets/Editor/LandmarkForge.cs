using System.Collections.Generic;
using UnityEngine;
using Y2555.Core;
using Y2555.World;

namespace Y2555.EditorTools
{
    /// <summary>Wahrzeichen, die von überall sichtbar sind und immer geladen bleiben.</summary>
    public static partial class LandmarkForge
    {
        public const float CableRadius = 26f;
        public const float AnchorHeight = 460f;

        public static void BuildAll(Transform parent)
        {
            var root = Forge.Child(parent, "Wahrzeichen");
            BuildCable(root.transform);
            BuildRiver(root.transform);
            BuildDam(root.transform);
            BuildMaglev(root.transform);
            for (int i = 0; i < WorldMap.Factories.Length; i++) BuildFactory(root.transform, i);
            BuildTitan(root.transform);
            BuildCoastAndHighlands(root.transform);
            BuildDunesAndWood(root.transform);
            BuildBackdrop(root.transform);
        }

        /// <summary>Höhenprofil des Kabels: fällt vom Ankerturm herab und liegt dann wie ein Gebirgszug in der Landschaft.</summary>
        public static List<Vector3> CableSpine(float step = 14f)
        {
            var pts = new List<Vector3>();
            var path = WorldMap.CablePath;
            // gleichmäßig abtasten (Catmull-Rom durch die Stützpunkte)
            var raw = new List<Vector2>();
            for (int i = 0; i < path.Length - 1; i++)
            {
                Vector2 p0 = path[Mathf.Max(i - 1, 0)], p1 = path[i], p2 = path[i + 1], p3 = path[Mathf.Min(i + 2, path.Length - 1)];
                int n = Mathf.CeilToInt(Vector2.Distance(p1, p2) / step);
                for (int k = 0; k < n; k++)
                {
                    float t = (float)k / n;
                    Vector2 p = 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (-p0 + 3f * p1 - 3f * p2 + p3) * t * t * t);
                    raw.Add(p);
                }
            }
            raw.Add(path[path.Length - 1]);
            var ground = new float[raw.Count];
            for (int i = 0; i < raw.Count; i++) ground[i] = Mathf.Max(WorldMap.Height(raw[i].x, raw[i].y), WorldMap.SeaLevel - 6f);
            // glätten: das Kabel überspannt Senken, statt jeder Welle zu folgen
            int win = Mathf.RoundToInt(110f / step);
            float dist = 0f;
            float anchorGround = WorldMap.Height(WorldMap.ElevatorAnchor.x, WorldMap.ElevatorAnchor.y);
            for (int i = 0; i < raw.Count; i++)
            {
                if (i > 0) dist += Vector2.Distance(raw[i], raw[i - 1]);
                float sum = 0f, wsum = 0f, max = -999f;
                for (int k = -win; k <= win; k++)
                {
                    int j = Mathf.Clamp(i + k, 0, raw.Count - 1);
                    float w = 1f - Mathf.Abs(k) / (win + 1f);
                    sum += ground[j] * w; wsum += w;
                    max = Mathf.Max(max, ground[j] - Mathf.Abs(k) * step * 0.22f);
                }
                float y = Mathf.Max(sum / wsum, max) + CableRadius * 0.42f;
                // Abstieg vom Ankerturm
                float fall = Mathf.Clamp01(1f - dist / 760f);
                y = Mathf.Lerp(y, anchorGround + AnchorHeight, Mathf.Pow(fall, 2.1f));
                pts.Add(new Vector3(raw[i].x, y, raw[i].y));
            }
            return pts;
        }

        public static void BuildCable(Transform parent)
        {
            var spine = CableSpine();
            var body = new MeshBuilder();
            var collars = new MeshBuilder();
            var rng = new Rng(555);
            body.color = new Color(0.1f, 1f, 0.3f, 0.2f);

            // Bruchstellen: das Kabel ist an drei Stellen gerissen
            var breaks = new HashSet<int>();
            int[] breakAt = { Mathf.RoundToInt(spine.Count * 0.36f), Mathf.RoundToInt(spine.Count * 0.61f), Mathf.RoundToInt(spine.Count * 0.84f) };
            int gapLen = 5;
            foreach (int b in breakAt) for (int k = 0; k < gapLen; k++) breaks.Add(b + k);

            var piece = new List<Vector3>();
            void Flush(bool frayStart, bool frayEnd)
            {
                if (piece.Count < 3) { piece.Clear(); return; }
                int count = piece.Count;
                body.Tube(piece, CableRadius, 18, t =>
                {
                    // Enden leicht aufgequollen, wo die Stränge aufgehen
                    float e = Mathf.Min(t, 1f - t) * count;
                    return 1f + 0.05f * Mathf.Sin(t * count * 0.9f) + (e < 2f ? 0.08f * (2f - e) : 0f);
                }, true);
                // verdrillte Stränge: sechs Wülste winden sich um den Kern
                {
                    Vector3 prevN = Vector3.up;
                    var ns = new Vector3[count]; var bs = new Vector3[count];
                    for (int k = 0; k < count; k++)
                    {
                        Vector3 tan = (piece[Mathf.Min(k + 1, count - 1)] - piece[Mathf.Max(k - 1, 0)]).normalized;
                        Vector3 nn = Vector3.ProjectOnPlane(prevN, tan);
                        if (nn.sqrMagnitude < 1e-4f) nn = Vector3.ProjectOnPlane(Vector3.forward, tan);
                        nn.Normalize(); prevN = nn;
                        ns[k] = nn; bs[k] = Vector3.Cross(tan, nn).normalized;
                    }
                    for (int strand = 0; strand < 6; strand++)
                    {
                        var path = new List<Vector3>();
                        for (int k = 0; k < count; k++)
                        {
                            float a = strand * Mathf.PI / 3f + k * 0.42f;
                            path.Add(piece[k] + (ns[k] * Mathf.Cos(a) + bs[k] * Mathf.Sin(a)) * CableRadius * 0.9f);
                        }
                        body.Tube(path, CableRadius * 0.2f, 7, null, true);
                    }
                }
                for (int end = 0; end < 2; end++)
                {
                    if (end == 0 && !frayStart) continue;
                    if (end == 1 && !frayEnd) continue;
                    Vector3 tip = end == 0 ? piece[0] : piece[count - 1];
                    Vector3 dir = end == 0 ? (piece[0] - piece[2]).normalized : (piece[count - 1] - piece[count - 3]).normalized;
                    Fray(body, tip, dir, ref rng);
                }
                piece.Clear();
            }

            for (int i = 0; i < spine.Count; i++)
            {
                if (breaks.Contains(i))
                {
                    if (piece.Count > 0) Flush(piece.Count < spine.Count - 2 && i > gapLen + 2 && HasBreakBefore(breaks, i - piece.Count - 1), true);
                    continue;
                }
                piece.Add(spine[i]);
            }
            Flush(true, false);

            // Manschetten in regelmäßigen Abständen
            collars.color = new Color(0.5f, 0.9f, 0.5f, 0.1f);
            for (int i = 6; i < spine.Count - 6; i += 11)
            {
                if (breaks.Contains(i) || breaks.Contains(i + 1) || breaks.Contains(i - 1)) continue;
                collars.Tube(new List<Vector3> { spine[i - 1] * 0.25f + spine[i] * 0.75f, spine[i], spine[i + 1] * 0.25f + spine[i] * 0.75f }, CableRadius * 1.13f, 18, null, true);
            }

            var go = Forge.Child(parent, "Weltraumlift-Kabel");
            var mesh = Forge.SaveMesh(body.ToMesh("Liftkabel"), Forge.Meshes + "/Welt", "Liftkabel");
            Forge.Render(go, mesh, Forge.LoadMat("Liftkabel"));
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.layer = LayerMask.NameToLayer("Welt");
            var cgo = Forge.Child(go.transform, "Manschetten");
            var cmesh = Forge.SaveMesh(collars.ToMesh("LiftkabelManschetten"), Forge.Meshes + "/Welt", "LiftkabelManschetten");
            Forge.Render(cgo, cmesh, Forge.LoadMat("Stahl"));
            cgo.AddComponent<MeshCollider>().sharedMesh = cmesh;
            cgo.layer = go.layer;

            BuildAnchor(parent, spine[0]);
        }

        static bool HasBreakBefore(HashSet<int> breaks, int index) => breaks.Contains(index);

        /// <summary>Aufgefaserte Stränge an einer Bruchstelle.</summary>
        static void Fray(MeshBuilder mb, Vector3 tip, Vector3 dir, ref Rng rng)
        {
            Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;
            Vector3 up = Vector3.Cross(dir, side).normalized;
            int strands = 9;
            for (int k = 0; k < strands; k++)
            {
                float a = k * Mathf.PI * 2f / strands + rng.Range(-0.2f, 0.2f);
                Vector3 off = (side * Mathf.Cos(a) + up * Mathf.Sin(a));
                float len = rng.Range(34f, 90f);
                var pts = new List<Vector3>();
                Vector3 start = tip + off * CableRadius * 0.55f - dir * 6f;
                for (int s = 0; s <= 6; s++)
                {
                    float t = s / 6f;
                    Vector3 p = start + dir * len * t + off * (t * t * rng.Range(14f, 40f)) + Vector3.down * (t * t * len * 0.55f);
                    float g = WorldMap.Height(p.x, p.z) + 2.5f;
                    if (p.y < g) p.y = g;
                    pts.Add(p);
                }
                mb.Tube(pts, rng.Range(3.2f, 5.5f), 7, t => 1f - t * 0.35f, true);
            }
        }

        /// <summary>Ankerturm: der abgebrochene Stumpf des Lifts, höher als jeder Berg in der Nähe.</summary>
        static void BuildAnchor(Transform parent, Vector3 cableTop)
        {
            Vector3 basePos = WorldMap.OnGround(WorldMap.ElevatorAnchor, -12f);
            var mb = new MeshBuilder();
            var dark = new MeshBuilder();
            var warn = new MeshBuilder();
            var rng = new Rng(4242);
            float H = AnchorHeight + 60f;
            mb.color = new Color(0.2f, 1f, 0.4f, 0.2f);
            // Schaft in Stufen
            var profile = new List<Vector2>
            {
                new Vector2(118f, 0f), new Vector2(104f, 26f), new Vector2(92f, 34f), new Vector2(84f, 120f), new Vector2(78f, 128f),
                new Vector2(70f, 250f), new Vector2(64f, 258f), new Vector2(56f, 380f), new Vector2(50f, 388f), new Vector2(44f, H)
            };
            mb.Lathe(profile, 24, false);
            // senkrechte Rippen am Schaft und Gesimse an den Stufen
            for (int k = 0; k < 24; k++)
            {
                float a = (k + 0.5f) * Mathf.PI / 12f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                for (int seg = 1; seg < profile.Count - 1; seg += 2)
                {
                    Vector2 p0 = profile[seg + 1 < profile.Count ? seg + 1 : seg], p1 = profile[Mathf.Min(seg + 2, profile.Count - 1)];
                    if (p1.y - p0.y < 20f) continue;
                    var fin = new List<Vector3> { dir * (p0.x + 1.2f) + Vector3.up * (p0.y + 2f), dir * (p1.x + 1.2f) + Vector3.up * (p1.y - 2f) };
                    dark.Tube(fin, 2.2f, 4, null, true);
                }
            }
            for (int seg = 1; seg < profile.Count; seg += 2)
                dark.Cylinder(Vector3.up * (profile[seg].y - 2f), profile[seg].x + 3f, profile[seg].x + 3f, 4f, 32);
            // Strebepfeiler
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var pts = new List<Vector3> { dir * 178f + Vector3.up * -4f, dir * 132f + Vector3.up * 60f, dir * 92f + Vector3.up * 150f, dir * 68f + Vector3.up * 262f };
                dark.Tube(pts, 9f, 8, t => 1f - t * 0.45f, true);
                dark.Box(dir * 178f + Vector3.up * 3f, new Vector3(34f, 22f, 34f), 2f);
            }
            // Ringplattformen
            float[] ringY = { 124f, 254f, 384f };
            float[] ringR = { 102f, 86f, 70f };
            for (int i = 0; i < 3; i++)
            {
                dark.Cylinder(Vector3.up * ringY[i], ringR[i], ringR[i], 7f, 32);
                for (int k = 0; k < 12; k++)
                {
                    float a = k * Mathf.PI / 6f;
                    warn.Seed(rng.Value);
                    warn.Sphere(new Vector3(Mathf.Cos(a) * ringR[i], ringY[i] + 8.5f, Mathf.Sin(a) * ringR[i]), Vector3.one * 2.2f, 8, 6);
                }
            }
            // abgebrochene Krone: gezackte Platten
            for (int k = 0; k < 16; k++)
            {
                float a = k * Mathf.PI / 8f;
                float h = rng.Range(14f, 78f);
                mb.Push();
                mb.Translate(new Vector3(Mathf.Cos(a) * 42f, H + h / 2f - 6f, Mathf.Sin(a) * 42f));
                mb.Rotate(rng.Range(-9f, 9f), -a * Mathf.Rad2Deg, rng.Range(-12f, 12f));
                mb.Box(Vector3.zero, new Vector3(5f, h, 17f), 0.6f);
                mb.Pop();
            }
            var go = Forge.Child(parent, "Ankerturm", basePos);
            var mesh = Forge.SaveMesh(mb.ToMesh("Ankerturm"), Forge.Meshes + "/Welt", "Ankerturm");
            Forge.Render(go, mesh, Forge.LoadMat("Ankerturm"));
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.layer = LayerMask.NameToLayer("Welt");
            var d = Forge.Child(go.transform, "Streben");
            var dmesh = Forge.SaveMesh(dark.ToMesh("AnkerturmStreben"), Forge.Meshes + "/Welt", "AnkerturmStreben");
            Forge.Render(d, dmesh, Forge.LoadMat("Rost"));
            d.AddComponent<MeshCollider>().sharedMesh = dmesh;
            d.layer = go.layer;
            var w = Forge.Child(go.transform, "Warnlichter");
            Forge.Render(w, Forge.SaveMesh(warn.ToMesh("AnkerturmLichter"), Forge.Meshes + "/Welt", "AnkerturmLichter"), Forge.LoadMat("LichtWarnRot"));
        }
    }
}
