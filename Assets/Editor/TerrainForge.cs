using UnityEditor;
using UnityEngine;
using Y2555.World;

namespace Y2555.EditorTools
{
    /// <summary>Erzeugt die 16 Geländekacheln (Höhen + Bodenschichten) aus der Weltkarte.</summary>
    public static class TerrainForge
    {
        public const int HeightRes = 513;
        public const int AlphaRes = 1024;
        public const string Folder = "Assets/Game/Art/Terrain";

        struct LayerDef { public string name, texture; public float tile; public float smoothness; public Color tint; }

        static readonly LayerDef[] Defs =
        {
            new LayerDef { name = "Gras", texture = "forrest_ground_01", tile = 7f, smoothness = 0.08f, tint = new Color(0.62f, 0.95f, 0.42f) },
            new LayerDef { name = "Waldboden", texture = "forest_leaves_02", tile = 6f, smoothness = 0.1f, tint = new Color(0.56f, 0.62f, 0.42f) },
            new LayerDef { name = "Fels", texture = "rock_face", tile = 14f, smoothness = 0.14f, tint = new Color(0.78f, 0.76f, 0.74f) },
            new LayerDef { name = "Geroell", texture = "rocky_terrain_02", tile = 9f, smoothness = 0.1f, tint = new Color(0.8f, 0.76f, 0.68f) },
            new LayerDef { name = "Rostsand", texture = "sand_01", tile = 11f, smoothness = 0.12f, tint = new Color(1f, 0.6f, 0.36f) },
            new LayerDef { name = "Strand", texture = "coast_sand_01", tile = 9f, smoothness = 0.2f, tint = new Color(0.86f, 0.82f, 0.72f) },
            new LayerDef { name = "Asphalt", texture = "road_damaged", tile = 10f, smoothness = 0.46f, tint = new Color(0.66f, 0.66f, 0.68f) },
            new LayerDef { name = "Schlacke", texture = "burned_ground_01", tile = 14f, smoothness = 0.1f, tint = new Color(0.62f, 0.55f, 0.52f) },
            new LayerDef { name = "Pflaster", texture = "overgrown_concrete_pavers", tile = 6f, smoothness = 0.3f, tint = new Color(0.74f, 0.8f, 0.7f) },
        };

        public static string DataPath(int tx, int tz) => $"{Folder}/Kachel_{tx}_{tz}.asset";

        static Texture2D ImportGround(string file, bool normal)
        {
            string path = $"{Forge.Textures}/Boden/{file}.jpg";
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp == null) { Forge.Fail("Textur fehlt: " + path); return null; }
            bool dirty = false;
            var wantType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (imp.textureType != wantType) { imp.textureType = wantType; dirty = true; }
            if (imp.maxTextureSize != 2048) { imp.maxTextureSize = 2048; dirty = true; }
            if (imp.anisoLevel != 8) { imp.anisoLevel = 8; dirty = true; }
            if (imp.wrapMode != TextureWrapMode.Repeat) { imp.wrapMode = TextureWrapMode.Repeat; dirty = true; }
            if (dirty) imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Schichtstapel und Kachel-Materialien neu schreiben – ohne das Gelände neu zu berechnen.</summary>
        public static void RefreshLayers()
        {
            TerrainLayerForge.Build(true);
            for (int tz = 0; tz < WorldMap.TilesPerSide; tz++)
            for (int tx = 0; tx < WorldMap.TilesPerSide; tx++) TileMaterial(tx, tz);
            AssetDatabase.SaveAssets();
            Forge.Log("Bodenschichten aktualisiert");
        }

        public static float[,] SampleHeights(int tx, int tz)
        {
            var origin = WorldMap.TileOrigin(tx, tz);
            var heights = new float[HeightRes, HeightRes];
            float step = WorldMap.TileSize / (HeightRes - 1);
            System.Threading.Tasks.Parallel.For(0, HeightRes, z =>
            {
                for (int x = 0; x < HeightRes; x++)
                {
                    float h = WorldMap.Height(origin.x + x * step, origin.z + z * step);
                    heights[z, x] = Mathf.Clamp01((h - WorldMap.TerrainBaseY) / WorldMap.TerrainHeight);
                }
            });
            return heights;
        }

        static float[,,] SampleAlpha(int tx, int tz, float[,] heights)
        {
            var origin = WorldMap.TileOrigin(tx, tz);
            int L = Defs.Length;
            var plan = CityPlan.Get();
            var alpha = new float[AlphaRes, AlphaRes, L];
            float step = WorldMap.TileSize / AlphaRes;
            float hStep = WorldMap.TileSize / (HeightRes - 1);
            System.Threading.Tasks.Parallel.For(0, AlphaRes, z =>
            {
                var w = new float[L];
                for (int x = 0; x < AlphaRes; x++)
                {
                    float wx = origin.x + (x + 0.5f) * step, wz = origin.z + (z + 0.5f) * step;
                    int hx = Mathf.Clamp(x * (HeightRes - 1) / AlphaRes, 1, HeightRes - 2), hz = Mathf.Clamp(z * (HeightRes - 1) / AlphaRes, 1, HeightRes - 2);
                    float h = heights[hz, hx] * WorldMap.TerrainHeight + WorldMap.TerrainBaseY;
                    float dx = (heights[hz, hx + 1] - heights[hz, hx - 1]) * WorldMap.TerrainHeight / (2f * hStep);
                    float dz = (heights[hz + 1, hx] - heights[hz - 1, hx]) * WorldMap.TerrainHeight / (2f * hStep);
                    float slope = Mathf.Sqrt(dx * dx + dz * dz);
                    var r = WorldMap.Regions(wx, wz);
                    float host = WorldMap.Hostility(wx, wz);
                    float n1 = Mathf.PerlinNoise(wx * 0.021f + 300f, wz * 0.021f + 100f);
                    float n2 = Mathf.PerlinNoise(wx * 0.09f + 50f, wz * 0.09f + 700f);
                    float n3 = Mathf.PerlinNoise(wx * 0.004f + 900f, wz * 0.004f + 400f);
                    float patch = n1 * 0.65f + n2 * 0.35f;

                    for (int i = 0; i < L; i++) w[i] = 0f;

                    float city = r.overgrowth + r.neon;
                    // Stadt: Fahrbahnen aus aufgebrochenem Asphalt, Gehwege und Höfe aus Platten, alles von Gras durchwachsen
                    float sd = plan.StreetDistance(wx, wz);
                    float wild = Forge.Smooth(0.5f, 0.75f, patch + n3 * 0.3f - r.neon * 0.5f);
                    float crack = Forge.Smooth(0.6f, 0.78f, n2 * 0.6f + n1 * 0.5f - r.neon * 0.3f);
                    float onRoad = 1f - Forge.Smooth(-1.2f, 0.6f, sd);
                    float onWalk = (1f - onRoad) * (1f - Forge.Smooth(4.5f, 7f, sd));
                    float yard = Mathf.Clamp01(1f - onRoad - onWalk);
                    float gAsphalt = onRoad * (1f - crack * 0.55f);
                    float gPaver = onWalk * (1f - wild * 0.35f) + yard * (1f - wild) * 0.75f;
                    float gGrass = onRoad * crack * 0.55f + onWalk * wild * 0.35f + yard * (0.25f + 0.75f * wild);
                    if (sd > 900f) { gAsphalt = 1f - wild; gPaver = 0f; gGrass = wild; }
                    w[6] += city * gAsphalt;
                    w[8] += city * gPaver;
                    w[0] += city * gGrass;
                    // Wald
                    float woodGrass = Forge.Smooth(0.5f, 0.7f, patch);
                    w[1] += r.whisperwood * (1f - woodGrass * 0.6f);
                    w[0] += r.whisperwood * woodGrass * 0.6f;
                    // Hochland: Wiesen unten, Geröll und Fels oben
                    float alt = Mathf.InverseLerp(110f, 300f, h + (patch - 0.5f) * 60f);
                    // Matten reichen in Flecken weit hinauf; Geröll sammelt sich in Rinnen, darüber bricht der Fels durch
                    float mat = Forge.Smooth(0.42f, 0.66f, n1 * 0.7f + n3 * 0.5f);
                    float gully = Forge.Smooth(0.55f, 0.8f, n2 * 0.8f + (1f - n1) * 0.35f);
                    w[0] += r.highlands * ((1f - alt) * (0.5f + 0.5f * (1f - patch)) + alt * 0.5f * mat);
                    w[3] += r.highlands * (alt * 0.32f * gully + (1f - alt) * patch * 0.3f);
                    w[2] += r.highlands * (alt * alt * 0.9f + alt * 0.45f * (1f - mat));
                    // Dünen
                    w[4] += r.dunes * (0.8f + 0.2f * patch);
                    w[3] += r.dunes * 0.2f * (1f - patch) * Forge.Smooth(0.5f, 0.75f, n3);
                    // Küste
                    float beach = 1f - Forge.Smooth(1.5f, 7f, h + (n1 - 0.5f) * 3f);
                    w[5] += r.coast * beach;
                    w[0] += r.coast * (1f - beach) * (0.4f + 0.6f * patch);
                    w[3] += r.coast * (1f - beach) * 0.6f * (1f - patch);

                    // Steilhänge sind Fels
                    float craggy = Mathf.Max(r.highlands, r.dunes * 0.85f);
                    float rock = Forge.Smooth(Mathf.Lerp(0.62f, 0.34f, craggy), Mathf.Lerp(1.05f, 0.66f, craggy), slope + (n2 - 0.5f) * 0.25f);
                    // Sand hält sich nicht auf Gipfeln: über der Dünenhöhe tritt Fels und Geröll hervor
                    rock = Mathf.Max(rock, r.dunes * Forge.Smooth(150f, 230f, h + (patch - 0.5f) * 50f) * 0.85f);
                    float keep = 1f - rock;
                    for (int i = 0; i < L; i++) w[i] *= keep;
                    w[2] += rock * (1f - r.dunes * 0.3f);
                    w[3] += rock * r.dunes * 0.3f;

                    // unter Wasser und im Flussbett: Sand und Kies
                    float wet = 1f - Forge.Smooth(-0.5f, 1.2f, h);
                    float rd = WorldMap.RiverDistance(wx, wz, out float bed);
                    float riverBed = (1f - Forge.Smooth(8f, 22f, rd)) * (h < bed + 3.5f ? 1f : 0f);
                    float sandy = Mathf.Max(wet, riverBed);
                    if (sandy > 0f)
                    {
                        for (int i = 0; i < L; i++) w[i] *= 1f - sandy;
                        w[5] += sandy * 0.6f;
                        w[3] += sandy * 0.4f;
                    }

                    // Fabrikumfeld: verbrannte Schlacke
                    float slag = Forge.Smooth(0.62f, 0.95f, host + (patch - 0.5f) * 0.3f);
                    float podDist = Vector2.Distance(new Vector2(wx, wz), WorldMap.PodSite);
                    slag = Mathf.Max(slag, 1f - Forge.Smooth(4f, 13f, podDist + (n2 - 0.5f) * 5f));
                    if (slag > 0f)
                    {
                        // Schlacke bedeckt den Boden, nicht den nackten Fels der Steilhänge
                        float cover = slag * 0.85f * (1f - rock);
                        for (int i = 0; i < L; i++) if (i != 2) w[i] *= 1f - cover;
                        w[7] += cover * (1f - w[2]);
                    }

                    // Highways
                    float hd = WorldMap.HighwayDistance(wx, wz);
                    float road = 1f - Forge.Smooth(7.5f, 10.5f, hd + (n2 - 0.5f) * 2.5f);
                    if (road > 0f)
                    {
                        float cracked = road * (0.75f + 0.25f * Forge.Smooth(0.3f, 0.5f, patch));
                        for (int i = 0; i < L; i++) w[i] *= 1f - cracked;
                        w[6] += cracked;
                    }

                    float sum = 0f;
                    for (int i = 0; i < L; i++) sum += w[i];
                    if (sum < 1e-4f) { w[0] = 1f; sum = 1f; }
                    for (int i = 0; i < L; i++) alpha[z, x, i] = w[i] / sum;
                }
            });
            return alpha;
        }

        static byte B(float v) => (byte)Mathf.RoundToInt(Mathf.Clamp01(v) * 255f);

        public static string ControlPath(int tx, int tz, int index) => $"{Folder}/Kachel_{tx}_{tz}_C{index}.asset";

        static void SaveControl(Color32[] px, string path)
        {
            var tex = new Texture2D(AlphaRes, AlphaRes, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            tex.SetPixels32(px);
            tex.Apply(true);
            EditorUtility.CompressTexture(tex, TextureFormat.BC7, TextureCompressionQuality.Normal);
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(tex, existing);
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(tex);
            }
            else AssetDatabase.CreateAsset(tex, path);
        }

        /// <summary>Material einer Kachel: gemeinsame Schichtstapel + die beiden Steuertexturen der Kachel.</summary>
        public static Material TileMaterial(int tx, int tz)
        {
            return Forge.Mat($"Gelaende_{tx}_{tz}", "Y2555/Terrain", m =>
            {
                m.SetTexture("_LayerAlbedo", AssetDatabase.LoadAssetAtPath<Texture2DArray>(TerrainLayerForge.AlbedoPath));
                m.SetTexture("_LayerNormal", AssetDatabase.LoadAssetAtPath<Texture2DArray>(TerrainLayerForge.NormalPath));
                m.SetTexture("_Control0", AssetDatabase.LoadAssetAtPath<Texture2D>(ControlPath(tx, tz, 0)));
                m.SetTexture("_Control1", AssetDatabase.LoadAssetAtPath<Texture2D>(ControlPath(tx, tz, 1)));
                m.SetFloat("_FarTile", 4.3f);
                m.enableInstancing = true;
            }, Folder + "/Material");
        }

        public static TerrainData BuildTile(int tx, int tz)
        {
            Forge.EnsureFolder(Folder);
            string path = DataPath(tx, tz);
            var data = AssetDatabase.LoadAssetAtPath<TerrainData>(path);
            if (data == null)
            {
                data = new TerrainData();
                AssetDatabase.CreateAsset(data, path);
            }
            data.heightmapResolution = HeightRes;
            data.size = new Vector3(WorldMap.TileSize, WorldMap.TerrainHeight, WorldMap.TileSize);
            var heights = SampleHeights(tx, tz);
            data.SetHeights(0, 0, heights);
            var full = SampleAlpha(tx, tz, heights);
            // Gewichte der neun Schichten in zwei Steuertexturen (die neunte ergibt sich als Rest); das Gelände selbst trägt keine Unity-Schichten mehr
            int L = Defs.Length;
            var c0 = new Color32[AlphaRes * AlphaRes];
            var c1 = new Color32[AlphaRes * AlphaRes];
            System.Threading.Tasks.Parallel.For(0, AlphaRes, z =>
            {
                for (int x = 0; x < AlphaRes; x++)
                {
                    int i = z * AlphaRes + x;
                    c0[i] = new Color32(B(full[z, x, 0]), B(full[z, x, 1]), B(full[z, x, 2]), B(full[z, x, 3]));
                    c1[i] = new Color32(B(full[z, x, 4]), B(full[z, x, 5]), B(full[z, x, 6]), B(full[z, x, 7]));
                }
            });
            SaveControl(c0, ControlPath(tx, tz, 0));
            SaveControl(c1, ControlPath(tx, tz, 1));
            data.terrainLayers = new TerrainLayer[0];
            data.baseMapResolution = 32;
            EditorUtility.SetDirty(data);
            return data;
        }

        [MenuItem("Y2555/Gelände erzeugen")]
        public static void BuildAll()
        {
            TerrainLayerForge.Build();
            for (int tz = 0; tz < WorldMap.TilesPerSide; tz++)
            for (int tx = 0; tx < WorldMap.TilesPerSide; tx++)
            {
                BuildTile(tx, tz);
                TileMaterial(tx, tz);
            }
            AssetDatabase.SaveAssets();
            Forge.Log("Gelände erzeugt (16 Kacheln)");
        }

        /// <summary>Setzt die Kacheln in die offene Szene.</summary>
        public static GameObject PlaceTiles(Transform parent)
        {
            var root = Forge.Child(parent, "Gelaende");
            var grid = new Terrain[WorldMap.TilesPerSide, WorldMap.TilesPerSide];
            int layer = LayerMask.NameToLayer("Welt");
            for (int tz = 0; tz < WorldMap.TilesPerSide; tz++)
            for (int tx = 0; tx < WorldMap.TilesPerSide; tx++)
            {
                var data = AssetDatabase.LoadAssetAtPath<TerrainData>(DataPath(tx, tz));
                if (data == null) { Forge.Fail("Geländedaten fehlen: " + DataPath(tx, tz)); continue; }
                var go = Terrain.CreateTerrainGameObject(data);
                go.name = $"Kachel {tx} {tz}";
                go.transform.SetParent(root.transform, false);
                go.transform.position = WorldMap.TileOrigin(tx, tz);
                go.layer = layer;
                var t = go.GetComponent<Terrain>();
                t.heightmapPixelError = 6f;
                t.basemapDistance = 100000f;    // keine vereinfachte Fernkarte: der eigene Shader kachelt in der Ferne selbst gröber
                t.drawInstanced = true;
                t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                t.detailObjectDistance = 110f;
                t.detailObjectDensity = 1f;
                t.treeDistance = 0f;            // Bäume zeichnet das Baumfeld (TreeField) instanziert
                t.treeBillboardDistance = 5000f;
                t.treeCrossFadeLength = 30f;
                t.treeMaximumFullLODCount = 4000;
                t.allowAutoConnect = true;
                t.materialTemplate = TileMaterial(tx, tz);
                grid[tx, tz] = t;
            }
            for (int tz = 0; tz < WorldMap.TilesPerSide; tz++)
            for (int tx = 0; tx < WorldMap.TilesPerSide; tx++)
            {
                if (grid[tx, tz] == null) continue;
                Terrain L = tx > 0 ? grid[tx - 1, tz] : null, R = tx < WorldMap.TilesPerSide - 1 ? grid[tx + 1, tz] : null;
                Terrain T = tz < WorldMap.TilesPerSide - 1 ? grid[tx, tz + 1] : null, B = tz > 0 ? grid[tx, tz - 1] : null;
                grid[tx, tz].SetNeighbors(L, T, R, B);
            }
            return root;
        }
    }
}
