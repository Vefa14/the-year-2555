using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Y2555.World;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Backt die Himmelskarte: höchste Oberkante je Ort (Gelände, Bauten, Felsen, Baumkronen) über die ganze Welt.
    /// Der Shader liest daraus, wie viel Himmel ein Ort sieht (siehe SkyOcclusion).
    /// </summary>
    public static class SkyMapForge
    {
        public const string MapPath = Forge.Textures + "/Himmelskarte.asset";
        public const string LowPath = Forge.Textures + "/HimmelskarteKlein.asset";
        public const string HeightPath = Forge.Textures + "/Gelaendehoehe.asset";
        public const string GrowthPath = Forge.Textures + "/Bewuchs.asset";
        const int Res = 2048, LowRes = 512;

        static readonly HashSet<string> Solid = new HashSet<string> { "Y2555/Structure", "Y2555/Facade", "Y2555/Rock" };

        [MenuItem("Y2555/Himmelskarte backen")]
        public static void BakeFromScene()
        {
            EditorSceneManager.OpenScene(ScreenshotTool.DefaultScene, OpenSceneMode.Single);
            Bake();
        }

        public static void Bake()
        {
            SectionForge.OpenAround(Vector3.zero, 1e6f);
            float texel = WorldMap.Size / Res;
            var h = new float[Res * Res];

            // 1) Gelände
            int n = WorldMap.TilesPerSide;
            var tiles = new float[n, n][,];
            var tileY = new float[n, n];
            var tileH = new float[n, n];
            foreach (var t in Terrain.activeTerrains)
            {
                var p = t.transform.position;
                int tx = Mathf.Clamp(Mathf.RoundToInt((p.x + WorldMap.Half) / WorldMap.TileSize), 0, n - 1);
                int tz = Mathf.Clamp(Mathf.RoundToInt((p.z + WorldMap.Half) / WorldMap.TileSize), 0, n - 1);
                var td = t.terrainData;
                tiles[tx, tz] = td.GetHeights(0, 0, td.heightmapResolution, td.heightmapResolution);
                tileY[tx, tz] = p.y;
                tileH[tx, tz] = td.size.y;
            }
            for (int z = 0; z < Res; z++)
            for (int x = 0; x < Res; x++)
            {
                float wx = (x + 0.5f) * texel, wz = (z + 0.5f) * texel;
                int tx = Mathf.Min((int)(wx / WorldMap.TileSize), n - 1), tz = Mathf.Min((int)(wz / WorldMap.TileSize), n - 1);
                var hm = tiles[tx, tz];
                if (hm == null) { h[z * Res + x] = WorldMap.Height(wx - WorldMap.Half, wz - WorldMap.Half); continue; }
                int r = hm.GetLength(0);
                float fx = (wx - tx * WorldMap.TileSize) / WorldMap.TileSize * (r - 1), fz = (wz - tz * WorldMap.TileSize) / WorldMap.TileSize * (r - 1);
                int x0 = Mathf.Min((int)fx, r - 2), z0 = Mathf.Min((int)fz, r - 2);
                float ax = fx - x0, az = fz - z0;
                float v = Mathf.Lerp(Mathf.Lerp(hm[z0, x0], hm[z0, x0 + 1], ax), Mathf.Lerp(hm[z0 + 1, x0], hm[z0 + 1, x0 + 1], ax), az);
                h[z * Res + x] = tileY[tx, tz] + v * tileH[tx, tz];
            }

            var terrainOnly = (float[])h.Clone();

            // Geländehöhe für das Grasfeld: genau auf den Stützstellen des Geländes (2 m), eine Reihe mehr als Felder
            const int hRes = Res + 1;
            var hData = new ushort[hRes * hRes];
            int samples = TerrainForge.HeightRes - 1;
            for (int z = 0; z < hRes; z++)
            for (int x = 0; x < hRes; x++)
            {
                int tx = Mathf.Min(x / samples, n - 1), tz = Mathf.Min(z / samples, n - 1);
                var hm = tiles[tx, tz];
                float wy = hm != null ? tileY[tx, tz] + hm[z - tz * samples, x - tx * samples] * tileH[tx, tz] : WorldMap.Height(x * 2f - WorldMap.Half, z * 2f - WorldMap.Half);
                hData[z * hRes + x] = (ushort)Mathf.RoundToInt(Mathf.Clamp01((wy - SkyOcclusion.BaseY) / SkyOcclusion.HeightRange) * 65535f);
            }
            var hTex = new Texture2D(hRes, hRes, TextureFormat.R16, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, anisoLevel = 0 };
            hTex.SetPixelData(hData, 0);
            hTex.Apply(false, true);
            var heightTex = Save(hTex, HeightPath);

            // 2) Bauteile von oben zeichnen (größte Höhe gewinnt)
            var shader = Shader.Find("Hidden/Y2555/SkyHeight");
            if (shader == null) { Forge.Fail("Shader für die Himmelskarte fehlt"); return; }
            var mat = new Material(shader);
            var rt = new RenderTexture(Res, Res, 0, RenderTextureFormat.RFloat, RenderTextureReadWrite.Linear);
            rt.Create();
            var cmd = new CommandBuffer { name = "Himmelskarte" };
            cmd.SetRenderTarget(rt);
            cmd.ClearRenderTarget(false, true, new Color(-10000f, 0f, 0f, 0f));
            var view = Matrix4x4.Scale(new Vector3(1, 1, -1)) * Matrix4x4.TRS(new Vector3(0, 3000f, 0), Quaternion.LookRotation(Vector3.down, Vector3.forward), Vector3.one).inverse;
            var proj = GL.GetGPUProjectionMatrix(Matrix4x4.Ortho(-WorldMap.Half, WorldMap.Half, -WorldMap.Half, WorldMap.Half, 1f, 6000f), true);
            cmd.SetViewProjectionMatrices(view, proj);
            int worldLayer = LayerMask.NameToLayer("Welt");
            int draws = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!r.enabled) continue;
                int layer = r.gameObject.layer;
                if (layer != 0 && layer != worldLayer) continue;
                var b = r.bounds;
                if (b.size.x < 1.5f && b.size.z < 1.5f) continue;
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length && i < mf.sharedMesh.subMeshCount; i++)
                {
                    if (mats[i] == null || !Solid.Contains(mats[i].shader.name)) continue;
                    cmd.DrawRenderer(r, mat, i, 0);
                    draws++;
                }
            }
            Graphics.ExecuteCommandBuffer(cmd);
            cmd.Release();
            RenderTexture.active = rt;
            var read = new Texture2D(Res, Res, TextureFormat.RFloat, false, true);
            read.ReadPixels(new Rect(0, 0, Res, Res), 0, 0);
            read.Apply();
            RenderTexture.active = null;
            var px = read.GetRawTextureData<float>();

            // Ausrichtung der Aufnahme an den bekannten Gebäuden prüfen
            var plan = CityPlan.Get();
            int[] match = new int[4];
            foreach (var lot in plan.lots)
            {
                if (lot.kind == LotKind.Park || lot.kind == LotKind.Plaza || lot.kind == LotKind.Rubble || lot.height < 20f) continue;
                int ix = Mathf.Clamp((int)((lot.Center.x + WorldMap.Half) / texel), 0, Res - 1), iz = Mathf.Clamp((int)((lot.Center.y + WorldMap.Half) / texel), 0, Res - 1);
                for (int f = 0; f < 4; f++)
                {
                    int sx = (f & 1) != 0 ? Res - 1 - ix : ix, sz = (f & 2) != 0 ? Res - 1 - iz : iz;
                    if (px[sz * Res + sx] > lot.ground + lot.height * 0.5f) match[f]++;
                }
            }
            int flip = 0;
            for (int f = 1; f < 4; f++) if (match[f] > match[flip]) flip = f;
            for (int z = 0; z < Res; z++)
            for (int x = 0; x < Res; x++)
            {
                int sx = (flip & 1) != 0 ? Res - 1 - x : x, sz = (flip & 2) != 0 ? Res - 1 - z : z;
                float v = px[sz * Res + sx];
                if (v > h[z * Res + x]) h[z * Res + x] = v;
            }
            Object.DestroyImmediate(read);
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(mat);

            // Bewuchskarte: wo Gras, Hochgras, Dürrgras und Farn stehen – nicht unter Bauten
            var growth = new Color32[Res * Res];
            var planG = CityPlan.Get();
            System.Threading.Tasks.Parallel.For(0, Res, z =>
            {
                for (int x = 0; x < Res; x++)
                {
                    int i = z * Res + x;
                    if (h[i] - terrainOnly[i] > 0.22f) continue;
                    float wx = (x + 0.5f) * texel - WorldMap.Half, wz = (z + 0.5f) * texel - WorldMap.Half;
                    VegetationForge.Growth(wx, wz, planG, out float g, out float tall, out float dry, out float fern);
                    growth[i] = new Color32((byte)(Mathf.Clamp01(g) * 255f), (byte)(Mathf.Clamp01(tall) * 255f), (byte)(Mathf.Clamp01(dry) * 255f), (byte)(Mathf.Clamp01(fern) * 255f));
                }
            });
            var gTex = new Texture2D(Res, Res, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, anisoLevel = 0 };
            gTex.SetPixelData(growth, 0);
            gTex.Apply(false, true);
            var growthTex = Save(gTex, GrowthPath);

            // 3) Baumkronen als Kuppeln
            int trees = 0;
            foreach (var t in Terrain.activeTerrains)
            {
                var td = t.terrainData;
                var protos = td.treePrototypes;
                var bounds = new Bounds[protos.Length];
                for (int i = 0; i < protos.Length; i++)
                {
                    var b = new Bounds(Vector3.zero, Vector3.zero);
                    bool first = true;
                    if (protos[i].prefab != null)
                        foreach (var mf in protos[i].prefab.GetComponentsInChildren<MeshFilter>())
                        {
                            if (mf.sharedMesh == null) continue;
                            var mb = mf.sharedMesh.bounds;
                            if (first) { b = mb; first = false; } else b.Encapsulate(mb);
                        }
                    bounds[i] = b;
                }
                var origin = t.transform.position;
                foreach (var inst in td.treeInstances)
                {
                    var b = bounds[inst.prototypeIndex];
                    if (b.size.y < 2.5f) continue;
                    Vector3 wp = origin + Vector3.Scale(inst.position, td.size);
                    float radius = Mathf.Max(b.extents.x, b.extents.z) * inst.widthScale * 0.8f;
                    float top = wp.y + b.max.y * inst.heightScale * 0.92f;
                    float drop = b.size.y * inst.heightScale * 0.3f;
                    int cx = (int)((wp.x + WorldMap.Half) / texel), cz = (int)((wp.z + WorldMap.Half) / texel);
                    int rr = Mathf.CeilToInt(radius / texel);
                    for (int z = cz - rr; z <= cz + rr; z++)
                    for (int x = cx - rr; x <= cx + rr; x++)
                    {
                        if (x < 0 || z < 0 || x >= Res || z >= Res) continue;
                        float dx = (x + 0.5f) * texel - WorldMap.Half - wp.x, dz = (z + 0.5f) * texel - WorldMap.Half - wp.z;
                        float d2 = (dx * dx + dz * dz) / (radius * radius);
                        if (d2 > 1f) continue;
                        float v = top - d2 * drop;
                        if (v > h[z * Res + x]) h[z * Res + x] = v;
                    }
                    trees++;
                }
            }

            // 4) kodieren, Mip-Stufen mitteln
            var level = new ushort[Res * Res];
            for (int i = 0; i < level.Length; i++)
                level[i] = (ushort)Mathf.RoundToInt(Mathf.Clamp01((h[i] - SkyOcclusion.BaseY) / SkyOcclusion.HeightRange) * 65535f);
            var tex = new Texture2D(Res, Res, TextureFormat.R16, true, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 0 };
            ushort[] lowData = null;
            int size = Res;
            for (int mip = 0; mip < tex.mipmapCount; mip++)
            {
                tex.SetPixelData(level, mip);
                if (size == LowRes) lowData = level;
                if (size == 1) break;
                int half = size / 2;
                var next = new ushort[half * half];
                for (int z = 0; z < half; z++)
                for (int x = 0; x < half; x++)
                    next[z * half + x] = (ushort)((level[(z * 2) * size + x * 2] + level[(z * 2) * size + x * 2 + 1] + level[(z * 2 + 1) * size + x * 2] + level[(z * 2 + 1) * size + x * 2 + 1] + 2) / 4);
                level = next;
                size = half;
            }
            tex.Apply(false, true);
            var lowTex = new Texture2D(LowRes, LowRes, TextureFormat.R16, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            lowTex.SetPixelData(lowData, 0);
            lowTex.Apply(false, false);

            var map = Save(tex, MapPath);
            var low = Save(lowTex, LowPath);

            var occ = Object.FindFirstObjectByType<SkyOcclusion>();
            if (occ != null)
            {
                occ.map = map;
                occ.mapLow = low;
                occ.Apply();
                EditorUtility.SetDirty(occ);
                var main = EditorSceneManager.GetSceneByPath(ScreenshotTool.DefaultScene);
                if (main.IsValid()) { EditorSceneManager.MarkSceneDirty(main); EditorSceneManager.SaveScene(main); }
            }
            var grassField = Object.FindFirstObjectByType<GrassField>();
            if (grassField != null)
            {
                grassField.heightMap = heightTex;
                grassField.growthMap = growthTex;
                var streets = AssetDatabase.LoadAssetAtPath<Texture2D>(StreetPath);
                if (streets != null) grassField.streetMap = streets;
                EditorUtility.SetDirty(grassField);
                var main2 = EditorSceneManager.GetSceneByPath(ScreenshotTool.DefaultScene);
                if (main2.IsValid()) { EditorSceneManager.MarkSceneDirty(main2); EditorSceneManager.SaveScene(main2); }
            }
            AssetDatabase.SaveAssets();
            Forge.Log($"Himmelskarte gebacken: {draws} Bauteile, {trees} Baumkronen, Ausrichtung {flip} ({match[flip]} Treffer)");
        }

        public const string StreetPath = Forge.Textures + "/Strassenkarte.asset";

        /// <summary>
        /// Straßenkarte für die Fahrbahnmarkierung: je Bildpunkt der seitliche Abstand zur Mitte der nächsten Straße
        /// in Nord-Süd-Richtung (R) samt halber Breite (G), dasselbe für Ost-West (B, A). Werte in Metern.
        /// </summary>
        [MenuItem("Y2555/Straßenkarte backen")]
        public static void BakeStreets()
        {
            var plan = CityPlan.Get();
            float texel = WorldMap.Size / Res;
            var px = new Color[Res * Res];
            float x0 = plan.xs[0], x1 = plan.xs[plan.xs.Count - 1], z0 = plan.zs[0], z1 = plan.zs[plan.zs.Count - 1];
            var colX = new Vector2[Res]; var rowZ = new Vector2[Res];
            for (int i = 0; i < Res; i++)
            {
                float w = (i + 0.5f) * texel - WorldMap.Half;
                colX[i] = Nearest(w, plan.xs, plan.xw);
                rowZ[i] = Nearest(w, plan.zs, plan.zw);
            }
            for (int z = 0; z < Res; z++)
            {
                float wz = (z + 0.5f) * texel - WorldMap.Half;
                for (int x = 0; x < Res; x++)
                {
                    float wx = (x + 0.5f) * texel - WorldMap.Half;
                    Vector2 a = colX[x], b = rowZ[z];
                    // Straßen enden am Rand des Rasters
                    if (wz < z0 - 20f || wz > z1 + 20f) a.y = 0f;
                    if (wx < x0 - 20f || wx > x1 + 20f) b.y = 0f;
                    px[z * Res + x] = new Color(a.x, a.y, b.x, b.y);
                }
            }
            var tex = new Texture2D(Res, Res, TextureFormat.RGBAHalf, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, anisoLevel = 0 };
            tex.SetPixels(px);
            tex.Apply(false, true);
            var saved = Save(tex, StreetPath);
            var grassField = Object.FindFirstObjectByType<GrassField>();
            if (grassField != null)
            {
                grassField.streetMap = saved;
                EditorUtility.SetDirty(grassField);
                var main = EditorSceneManager.GetSceneByPath(ScreenshotTool.DefaultScene);
                if (main.IsValid()) { EditorSceneManager.MarkSceneDirty(main); EditorSceneManager.SaveScene(main); }
            }
            AssetDatabase.SaveAssets();
            Forge.Log("Straßenkarte gebacken");
        }

        static Vector2 Nearest(float v, List<float> pos, List<float> width)
        {
            float best = float.MaxValue, off = 32f, hw = 0f;
            for (int i = 0; i < pos.Count; i++)
            {
                float d = Mathf.Abs(v - pos[i]);
                if (d < best) { best = d; off = Mathf.Clamp(v - pos[i], -32f, 32f); hw = width[i] * 0.5f; }
            }
            return new Vector2(off, hw);
        }

        static Texture2D Save(Texture2D tex, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(tex, existing);
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(tex);
                return existing;
            }
            AssetDatabase.CreateAsset(tex, path);
            return tex;
        }
    }
}
