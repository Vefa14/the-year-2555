using UnityEditor;
using UnityEngine;

namespace Y2555.EditorTools
{
    public static class DebugTools
    {
        public static void TerrainInfo()
        {
            for (int tz = 0; tz < 4; tz++)
            for (int tx = 0; tx < 4; tx++)
            {
                var data = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainForge.DataPath(tx, tz));
                var a = data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight);
                var sum = new float[data.alphamapLayers];
                for (int z = 0; z < data.alphamapHeight; z += 8)
                for (int x = 0; x < data.alphamapWidth; x += 8)
                for (int l = 0; l < sum.Length; l++) sum[l] += a[z, x, l];
                float total = 0; foreach (var s in sum) total += s;
                string line = $"Kachel {tx},{tz} Schichten={data.alphamapLayers} res={data.alphamapWidth}: ";
                for (int l = 0; l < sum.Length; l++) line += $"{data.terrainLayers[l].name}={(sum[l] / total * 100f):F0}% ";
                Forge.Log(line);
            }
            var d0 = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainForge.DataPath(0, 0));
            foreach (var l in d0.terrainLayers) Forge.Log($"{l.name}: {(l.diffuseTexture ? l.diffuseTexture.name : "KEINE")} / {(l.normalMapTexture ? l.normalMapTexture.name : "KEINE")} tint={l.diffuseRemapMax}");
        }
    
        /// <summary>Geländehöhen entlang der langen Achse des Zuhauses (Prüfung der Einebnung).</summary>
        public static void HomeHeights()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Game/Scenes/Welt.unity");
            string line = "";
            foreach (float u in new[] { 0f, 30f, 41f, 47f, 55f, 65f, 74f, 90f, 120f })
            {
                Vector2 w = Y2555.World.WorldMap.HomeWorld(u, 22f);
                float h = Y2555.World.WorldMap.Height(w.x, w.y);
                float th = 0f;
                foreach (var t in Terrain.activeTerrains) { var b = new Bounds(t.transform.position + t.terrainData.size * 0.5f, t.terrainData.size); if (w.x >= b.min.x && w.x < b.max.x && w.y >= b.min.z && w.y < b.max.z) th = t.SampleHeight(new Vector3(w.x, 0, w.y)) + t.transform.position.y; }
                line += $"u={u}: Karte {h:F2} Gelände {th:F2} | ";
            }
            Forge.Log(line);
        }

        /// <summary>Sucht im Flüsterwald ebene, tief im Wald liegende Plätze (für das Zuhause) und meldet Höhe und Lage.</summary>
        public static void HomeProbe()
        {
            var found = new System.Collections.Generic.List<(float score, string line)>();
            for (float z = 850f; z <= 1560f; z += 30f)
            for (float x = -1050f; x <= -200f; x += 30f)
            {
                var p = new Vector2(x, z);
                if (Vector2.Distance(p, Y2555.World.WorldMap.ClearingSite) < 300f) continue;
                if (Y2555.World.WorldMap.ShoreDistance(x, z) < 380f) continue;
                if (Y2555.World.WorldMap.RiverDistance(x, z, out _) < 260f) continue;
                if (Y2555.World.WorldMap.Hostility(x, z) > 0.3f) continue;
                float wood = 1f, lo = 9999f, hi = -9999f;
                for (int i = 0; i < 24; i++)
                {
                    float a = i * Mathf.PI / 12f, r = i % 2 == 0 ? 90f : 45f;
                    float qx = x + Mathf.Cos(a) * r, qz = z + Mathf.Sin(a) * r;
                    wood = Mathf.Min(wood, Y2555.World.WorldMap.Regions(qx, qz).whisperwood);
                    float h = Y2555.World.WorldMap.Height(qx, qz);
                    lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h);
                }
                if (wood < 0.62f) continue;
                float h0 = Y2555.World.WorldMap.Height(x, z);
                found.Add((hi - lo, $"Platz {x:F0},{z:F0}: Höhe {h0:F1}, Spanne {hi - lo:F1} ({lo:F1}..{hi:F1}), Wald {wood:F2}, Feind {Y2555.World.WorldMap.Hostility(x, z):F2}, zur Lichtung {Vector2.Distance(p, Y2555.World.WorldMap.ClearingSite):F0}"));
            }
            found.Sort((a, b) => a.score.CompareTo(b.score));
            for (int i = 0; i < Mathf.Min(14, found.Count); i++) Forge.Log(found[i].line);
            // Naturhöhe am gewählten Zuhause
            Y2555.World.WorldMap.NaturalOnly = true;
            var hs = Y2555.World.WorldMap.HomeSite;
            float hlo = 9999f, hhi = -9999f, hsum = 0f; int hn = 0;
            for (float u = -47f; u <= 47f; u += 4f)
            for (float v = -33f; v <= 33f; v += 4f)
            {
                Vector2 w = Y2555.World.WorldMap.HomeWorld(u, v);
                if (Y2555.World.WorldMap.HomeOval(w.x, w.y) > 1f) continue;
                float h = Y2555.World.WorldMap.Height(w.x, w.y);
                hlo = Mathf.Min(hlo, h); hhi = Mathf.Max(hhi, h); hsum += h; hn++;
            }
            Forge.Log($"Zuhause {hs.x:F0},{hs.y:F0}: Naturhöhe {hlo:F1}..{hhi:F1}, Mittel {hsum / hn:F2}, Wald {Y2555.World.WorldMap.Regions(hs.x, hs.y).whisperwood:F2}, Feind {Y2555.World.WorldMap.Hostility(hs.x, hs.y):F2}");
            Y2555.World.WorldMap.NaturalOnly = false;
            var s = Y2555.World.WorldMap.SolarFieldSite;
            float slo = 9999f, shi = -9999f;
            for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12f, r = i % 2 == 0 ? 40f : 20f; float h = Y2555.World.WorldMap.Height(s.x + Mathf.Cos(a) * r, s.y + Mathf.Sin(a) * r); slo = Mathf.Min(slo, h); shi = Mathf.Max(shi, h); }
            Forge.Log($"Solarfeld: Höhe {Y2555.World.WorldMap.Height(s.x, s.y):F1}, im Umkreis {slo:F1}..{shi:F1}");
        }

        /// <summary>Dreieckszahlen der Baum-Detailstufen (für die Leistungsanalyse der Schatten).</summary>
        public static void TreeStats()
        {
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:Mesh", new[] { "Assets/Game/Art/Meshes/Natur" }))
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                var mesh = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(path);
                if (mesh == null) continue;
                long tris = 0;
                for (int sm = 0; sm < mesh.subMeshCount; sm++) tris += mesh.GetIndexCount(sm) / 3;
                Forge.Log($"{System.IO.Path.GetFileNameWithoutExtension(path)}: {tris} Dreiecke, {mesh.vertexCount} Ecken, {mesh.subMeshCount} Teile");
            }
        }

        /// <summary>Sucht Plätze für feindliche Vorposten: festes Land, eben, fern von Zufluchten, Stadt und Fabriken, gut über die Welt verteilt.</summary>
        public static void OutpostSites()
        {
            var cand = new System.Collections.Generic.List<Vector2>();
            for (float z = -1850f; z <= 1850f; z += 60f)
            for (float x = -1850f; x <= 1850f; x += 60f)
            {
                var p = new Vector2(x, z);
                float h = Y2555.World.WorldMap.Height(x, z);
                if (h < 4f) continue;
                bool flat = true;
                for (int a = 0; a < 8 && flat; a++)
                {
                    Vector2 q = p + new Vector2(Mathf.Cos(a * 0.785f), Mathf.Sin(a * 0.785f)) * 45f;
                    if (Y2555.World.WorldMap.Height(q.x, q.y) < 3f || Y2555.World.WorldMap.Normal(q.x, q.y).y < 0.9f) flat = false;
                }
                if (!flat || Y2555.World.WorldMap.Normal(x, z).y < 0.93f) continue;
                if (Vector2.Distance(p, Y2555.World.WorldMap.CityCenter) < Y2555.World.WorldMap.CityRadius + 120f) continue;
                bool ok = true;
                foreach (var hv in Y2555.World.WorldMap.Havens) if (Vector2.Distance(p, hv.pos) < hv.radius * 1.5f + 190f) ok = false;
                foreach (var f in Y2555.World.WorldMap.Factories) if (Vector2.Distance(p, f.pos) < f.borderRadius * 1.25f + 200f) ok = false;
                if (Y2555.World.WorldMap.RiverDistance(x, z, out _) < 60f) ok = false;
                if (ok) cand.Add(p);
            }
            Forge.Log($"{cand.Count} mögliche Plätze");
            var chosen = new System.Collections.Generic.List<Vector2>();
            // zuerst je einer in Reichweite des Zuhauses und des alten Landeplatzes
            Vector2 Near(Vector2 from, float lo, float hi)
            {
                Vector2 best = Vector2.zero; float bd = float.MaxValue;
                foreach (var c in cand) { float d = Vector2.Distance(c, from); if (d < lo || d > hi) continue; if (Mathf.Abs(d - (lo + hi) * 0.5f) < bd) { bd = Mathf.Abs(d - (lo + hi) * 0.5f); best = c; } }
                return best;
            }
            foreach (var c in cand) { float d = Vector2.Distance(c, Y2555.World.WorldMap.HomeSite); if (d < 900f) Forge.Log($"  nahe Zuhause: ({c.x:F0}, {c.y:F0}) Abstand {d:F0}, Region {Y2555.World.WorldMap.Regions(c.x, c.y).dominant}"); }
            Vector2 home = Near(Y2555.World.WorldMap.HomeSite, 520f, 700f);
            if (home != Vector2.zero) chosen.Add(home);
            while (chosen.Count < 12)
            {
                Vector2 best = Vector2.zero; float bd = 0f;
                foreach (var c in cand)
                {
                    float d = float.MaxValue;
                    foreach (var q in chosen) d = Mathf.Min(d, Vector2.Distance(c, q));
                    foreach (var f in Y2555.World.WorldMap.Factories) d = Mathf.Min(d, Vector2.Distance(c, f.pos) * 0.8f);
                    if (d > bd) { bd = d; best = c; }
                }
                if (bd < 420f) break;
                chosen.Add(best);
            }
            foreach (var c in chosen)
                Forge.Log($"Vorposten ({c.x:F0}f, {c.y:F0}f)  Höhe {Y2555.World.WorldMap.Height(c.x, c.y):F0}, Region {Y2555.World.WorldMap.Regions(c.x, c.y).dominant}, Zuhause {Vector2.Distance(c, Y2555.World.WorldMap.HomeSite):F0} m, Landeplatz {Vector2.Distance(c, Y2555.World.WorldMap.PodSite):F0} m");
        }
}
}
