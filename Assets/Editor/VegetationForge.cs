using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Y2555.Core;
using Y2555.World;

namespace Y2555.EditorTools
{
    /// <summary>Bäume, Büsche und Gras: erzeugt die Prefabs und verteilt sie über das Gelände.</summary>
    public static class VegetationForge
    {
        public const string Folder = "Assets/Game/Prefabs/Natur";
        public const string MeshFolder = "Assets/Game/Art/Meshes/Natur";

        public enum Species { Oak, Street, Giant, Pine, Bush, Dead }

        struct Proto { public string name; public Species species; public int seed; public float bend; }

        static readonly Proto[] Protos =
        {
            new Proto { name = "Eiche A", species = Species.Oak, seed = 11 },
            new Proto { name = "Eiche B", species = Species.Oak, seed = 29 },
            new Proto { name = "Eiche C", species = Species.Oak, seed = 47 },
            new Proto { name = "Stadtbaum A", species = Species.Street, seed = 5 },
            new Proto { name = "Stadtbaum B", species = Species.Street, seed = 71 },
            new Proto { name = "Riesenbaum A", species = Species.Giant, seed = 3 },
            new Proto { name = "Riesenbaum B", species = Species.Giant, seed = 97 },
            new Proto { name = "Kiefer A", species = Species.Pine, seed = 13 },
            new Proto { name = "Kiefer B", species = Species.Pine, seed = 59 },
            new Proto { name = "Busch A", species = Species.Bush, seed = 7 },
            new Proto { name = "Busch B", species = Species.Bush, seed = 83 },
            new Proto { name = "Totholz", species = Species.Dead, seed = 19 },
        };

        const int Oak0 = 0, Street0 = 3, Giant0 = 5, Pine0 = 7, Bush0 = 9, Dead0 = 11;

        // ------------------------------------------------------------------ Baumformen

        static TreeForge.Spec SpecFor(Species sp, int variant)
        {
            switch (sp)
            {
                case Species.Oak:
                    return new TreeForge.Spec
                    {
                        height = 14.5f + variant * 1.2f, trunkRadius = 0.44f, crownStart = 0.42f, leader = false, mainBranches = 12 + variant,
                        branchAngle = 62f, branchAngleVar = 18f, branchLength = 0.5f, upCurve = 0.55f, subBranches = 7, subLength = 0.6f, subAngle = 52f,
                        cardsPerTwig = 2, cardSize = 1.75f, leafSpacing = 0.5f, branchThickness = 0.62f,
                        tiles = variant == 1 ? new[] { FoliageAtlasForge.TBeech, FoliageAtlasForge.TBeech + 1 } : new[] { FoliageAtlasForge.TOak, FoliageAtlasForge.TOak + 1 },
                        lean = 0.07f, wobble = 0.5f, barkTile = 1.7f, flare = 0.7f
                    };
                case Species.Street:
                    return new TreeForge.Spec
                    {
                        height = 9.5f + variant, trunkRadius = 0.2f, crownStart = 0.36f, leader = true, mainBranches = 13,
                        branchAngle = 46f, branchAngleVar = 12f, branchLength = 0.36f, upCurve = 0.5f, subBranches = 4, subLength = 0.55f, subAngle = 46f,
                        cardsPerTwig = 2, cardSize = 1.3f, leafSpacing = 0.42f, branchThickness = 0.45f,
                        tiles = variant == 0 ? new[] { FoliageAtlasForge.TBirch, FoliageAtlasForge.TBirch + 1 } : new[] { FoliageAtlasForge.TMaple, FoliageAtlasForge.TBeech },
                        lean = 0.05f, wobble = 0.3f, barkTile = 1.2f, flare = 0.4f
                    };
                case Species.Giant:
                    return new TreeForge.Spec
                    {
                        height = 50f + variant * 6f, heightVar = 0.06f, trunkRadius = 3.1f, crownStart = 0.56f, leader = false, mainBranches = 15,
                        branchAngle = 66f, branchAngleVar = 18f, branchLength = 0.5f, upCurve = 0.4f, subBranches = 8, subLength = 0.58f, subAngle = 54f,
                        cardsPerTwig = 2, cardSize = 3.0f, leafSpacing = 0.95f, branchThickness = 0.5f,
                        tiles = new[] { FoliageAtlasForge.TJungle, FoliageAtlasForge.TJungle + 1, FoliageAtlasForge.TOak, FoliageAtlasForge.TBeech + 1 },
                        lean = 0.04f, wobble = 0.4f, barkTile = 3.0f, flare = 1.25f
                    };
                case Species.Pine:
                    return new TreeForge.Spec
                    {
                        height = 19f + variant * 3f, trunkRadius = 0.32f, crownStart = 0.22f, leader = true, conical = true, mainBranches = 44,
                        branchAngle = 80f, branchAngleVar = 9f, branchLength = 0.27f, upCurve = 0.0f, droop = 0.22f, subBranches = 3, subLength = 0.42f, subAngle = 60f,
                        cardsPerTwig = 2, cardSize = 1.75f, leafSpacing = 0.5f, branchThickness = 0.3f,
                        tiles = variant == 0 ? new[] { FoliageAtlasForge.TConifer, FoliageAtlasForge.TConifer + 1 } : new[] { FoliageAtlasForge.TPine, FoliageAtlasForge.TPine + 1, FoliageAtlasForge.TConifer },
                        lean = 0.03f, wobble = 0.12f, barkTile = 1.5f, flare = 0.35f
                    };
                case Species.Bush:
                    return new TreeForge.Spec
                    {
                        height = 2.3f + variant * 0.5f, trunkRadius = 0.05f, crownStart = 0.2f, leader = true, mainBranches = 4, stems = 5, stemSpread = 0.6f,
                        branchAngle = 46f, branchAngleVar = 16f, branchLength = 0.4f, upCurve = 0.3f, subBranches = 2, subLength = 0.6f, subAngle = 50f,
                        cardsPerTwig = 2, cardSize = 1.0f, leafSpacing = 0.4f, clearance = 0.25f,
                        tiles = variant == 0 ? new[] { FoliageAtlasForge.TBeech, FoliageAtlasForge.TBirch } : new[] { FoliageAtlasForge.TBirch + 1, FoliageAtlasForge.TJungle + 1 },
                        lean = 0.1f, wobble = 0.5f, barkTile = 0.6f, flare = 0f
                    };
                default:
                    return new TreeForge.Spec
                    {
                        height = 11f, trunkRadius = 0.36f, crownStart = 0.45f, leader = false, mainBranches = 8,
                        branchAngle = 60f, branchAngleVar = 22f, branchLength = 0.42f, upCurve = 0.3f, subBranches = 4, subLength = 0.5f, subAngle = 55f,
                        leaves = false, lean = 0.16f, wobble = 0.7f, barkTile = 1.6f, flare = 0.6f
                    };
            }
        }

        static string BarkMat(Species sp) => sp == Species.Pine ? "BaumrindeKiefer" : (sp == Species.Giant ? "BaumrindeMoos" : (sp == Species.Dead ? "BaumrindeTot" : "BaumrindeEiche"));
        static string LeafMat(Species sp) => sp == Species.Pine ? "Nadeln" : (sp == Species.Giant ? "LaubDunkel" : "Laub");

        static int Variant(int index)
        {
            int v = 0;
            for (int i = 0; i < index; i++) if (Protos[i].species == Protos[index].species) v++;
            return v;
        }

        // Stufen 0..3 sichtbar, 4 und 5 nur Schattenwerfer
        class Built { public Mesh[] meshes = new Mesh[TreeForge.ShadowFar + 1]; public Material[][] mats = new Material[TreeForge.ShadowFar + 1][]; public float height, radius; public Bounds bounds; }

        static string LevelName(string tree, int lod) => lod < TreeForge.MeshLevels ? $"{tree} L{lod}" : $"{tree} S{lod - TreeForge.MeshLevels + 1}";

        static Built BuildMeshes(int index)
        {
            var p = Protos[index];
            var spec = SpecFor(p.species, Variant(index));
            var built = new Built();
            for (int lod = 0; lod <= TreeForge.ShadowFar; lod++)
            {
                var mb = new MeshBuilder();
                TreeForge.Build(spec, p.seed, lod, mb, out built.height, out built.radius, out _, out _);
                var mats = new[] { Forge.LoadMat(BarkMat(p.species)), Forge.LoadMat(LeafMat(p.species)) };
                var mesh = mb.ToMeshCompact(LevelName(p.name, lod), mats, out var used);
                mesh.RecalculateTangents();
                if (lod == 0) built.bounds = mesh.bounds;
                // großzügige Grenzen, damit Wind nichts wegschneidet
                var b = mesh.bounds; b.Expand(2f); mesh.bounds = b;
                built.meshes[lod] = Forge.SaveMesh(mesh, MeshFolder, LevelName(p.name, lod));
                built.mats[lod] = used;
            }
            return built;
        }

        static GameObject BuildPrefab(int index, Built built, TreeBaker.Entry far)
        {
            var p = Protos[index];
            var go = new GameObject(p.name);
            // vier Netzstufen aus demselben Gerüst, danach das Fernbild
            const int M = TreeForge.MeshLevels;
            var lods = new LOD[M + 1];
            float[] thresholds = p.species == Species.Giant ? new[] { 0.95f, 0.5f, 0.25f, 0.14f, 0.006f }
                : (p.species == Species.Bush ? new[] { 0.6f, 0.3f, 0.15f, 0.09f, 0.03f } : new[] { 0.9f, 0.42f, 0.2f, 0.11f, 0.008f });
            for (int lod = 0; lod <= M; lod++)
            {
                Mesh mesh; Material[] mats;
                if (lod < M) { mesh = built.meshes[lod]; mats = built.mats[lod]; }
                else
                {
                    var mb = new MeshBuilder();
                    TreeForge.Billboard(mb, built.bounds, far.uvA, far.uvB);
                    mesh = mb.ToMesh($"{p.name} Fern");
                    mesh.RecalculateTangents();
                    var b = mesh.bounds; b.Expand(1f); mesh.bounds = b;
                    mesh = Forge.SaveMesh(mesh, MeshFolder, $"{p.name} Fern");
                    mats = new[] { Forge.LoadMat("Baumbild") };
                }
                var child = Forge.Child(go.transform, lod < M ? "L" + lod : "Fern");
                var mr = Forge.Render(child, mesh, mats);
                mr.shadowCastingMode = lod == M && p.species == Species.Bush ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
                lods[lod] = new LOD(thresholds[lod], new Renderer[] { mr });
            }
            var group = go.AddComponent<LODGroup>();
            group.SetLODs(lods);
            group.fadeMode = LODFadeMode.None;
            group.RecalculateBounds();
            if (p.species != Species.Bush)
            {
                var cap = go.AddComponent<CapsuleCollider>();
                cap.direction = 1;
                cap.radius = built.radius * 1.15f;
                cap.height = built.height * 0.6f;
                cap.center = new Vector3(0, built.height * 0.3f, 0);
            }
            go.layer = LayerMask.NameToLayer("Welt");
            return Forge.SavePrefab(go, Folder, p.name);
        }

        public static GameObject GrassPrefab(string name, string material, float width, float height, int seed)
        {
            var mb = new MeshBuilder();
            var rng = new Rng(seed);
            for (int k = 0; k < 3; k++)
            {
                float a = k * Mathf.PI / 3f + rng.Range(-0.2f, 0.2f);
                Vector3 r = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * width * 0.5f;
                Vector3 lean = new Vector3(rng.Range(-0.12f, 0.12f), 1f, rng.Range(-0.12f, 0.12f)) * height;
                Color bottom = new Color(0f, 0.55f, rng.Value, rng.Value);
                Color top = new Color(1f, 1f, bottom.b, bottom.a);
                int i0 = mb.Vert(-r, Vector3.up, new Vector2(0, 0), bottom);
                int i1 = mb.Vert(-r + lean, Vector3.up, new Vector2(0, 1), top);
                int i2 = mb.Vert(r + lean, Vector3.up, new Vector2(1, 1), top);
                int i3 = mb.Vert(r, Vector3.up, new Vector2(1, 0), bottom);
                mb.Tri(i0, i1, i2);
                mb.Tri(i0, i2, i3);
            }
            var mesh = mb.ToMesh(name);
            var b = mesh.bounds; b.Expand(1f); mesh.bounds = b;
            mesh = Forge.SaveMesh(mesh, MeshFolder, name);
            var go = new GameObject(name);
            var mr = Forge.Render(go, mesh, Forge.LoadMat(material));
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return Forge.SavePrefab(go, Folder, name);
        }

        // ------------------------------------------------------------------ Verteilung

        static GameObject[] treePrefabs;
        static GameObject[] grassPrefabs;

        [MenuItem("Y2555/Vegetation erzeugen")]
        public static void BuildPrefabs()
        {
            // 1) Nah- und Mittelstufe aller Baumformen, 2) Fernbilder backen, 3) Prefabs mit gekreuzten Tafeln als Fernstufe
            var built = new Built[Protos.Length];
            var far = new List<TreeBaker.Entry>();
            for (int i = 0; i < Protos.Length; i++)
            {
                built[i] = BuildMeshes(i);
                far.Add(new TreeBaker.Entry { mesh = built[i].meshes[0], materials = built[i].mats[0], bounds = built[i].bounds });
            }
            TreeBaker.Bake(far, "Baumbilder");
            MaterialLibrary.BuildTreeFar();
            treePrefabs = new GameObject[Protos.Length];
            for (int i = 0; i < Protos.Length; i++) treePrefabs[i] = BuildPrefab(i, built[i], far[i]);
            GrassForge.BuildMeshes();
            AssetDatabase.SaveAssets();
        }

        static void LoadPrefabs()
        {
            if (treePrefabs != null && treePrefabs[0] != null) return;
            treePrefabs = new GameObject[Protos.Length];
            for (int i = 0; i < Protos.Length; i++) treePrefabs[i] = AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{Protos[i].name}.prefab");
            string[] g = { "Grasbueschel", "Hochgras", "Duerrgras", "Farn" };
            grassPrefabs = new GameObject[g.Length];
            for (int i = 0; i < g.Length; i++) grassPrefabs[i] = AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{g[i]}.prefab");
        }

        /// <summary>Richtet den instanzierten Baum-Renderer der Hauptszene ein.</summary>
        public static TreeField PlaceField(Transform parent)
        {
            var go = Forge.Child(parent, "Baumfeld");
            var field = go.AddComponent<TreeField>();
            var list = new List<TreeField.Proto>();
            foreach (var p in Protos)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{p.name}.prefab");
                if (prefab == null) { Forge.Fail("Baum-Prefab fehlt: " + p.name); continue; }
                var lods = prefab.GetComponent<LODGroup>().GetLODs();
                var proto = new TreeField.Proto { name = p.name };
                // Reichweite der Stufen je Meter Baumhöhe (bei 78° Blickfeld etwa mal 0,9): eine 22-m-Kiefer wechselt bei
                // 26 m aufs vereinfachte Astwerk (gleiches Laub), bei 58 m auf weniger Karten, bei 125 m auf die grobe Stufe,
                // bei 235 m aufs Fernbild. Kahle Bäume behalten ihr feines Geäst länger und überspringen die groben Stufen.
                float[] reach = { 1.35f, 3.0f, 6.4f, 12f };
                if (p.species == Species.Bush) { reach = new[] { 4.5f, 9f, 18f, 30f }; proto.cull = 60f; proto.shadowsFar = false; }
                else if (p.species == Species.Giant) { reach = new[] { 0.85f, 1.9f, 4.2f, 7.5f }; proto.cull = 60f; }
                else if (p.species == Species.Dead) { reach = new[] { 5f, 14f, 14f, 14f }; proto.cull = 70f; }
                proto.levels = new TreeField.Level[lods.Length];
                for (int l = 0; l < lods.Length; l++)
                {
                    var r = lods[l].renderers[0];
                    proto.levels[l] = new TreeField.Level
                    {
                        mesh = r.GetComponent<MeshFilter>().sharedMesh,
                        materials = r.sharedMaterials,
                        reach = l < reach.Length ? reach[l] : float.MaxValue,
                    };
                }
                proto.height = Mathf.Max(proto.levels[0].mesh.bounds.max.y, 1f);
                // eigene Schattenwerfer für die Ferne (Materialien wie die Netzstufen: Rinde, Laub)
                proto.shadowLevels = new TreeField.Level[2];
                for (int k = 0; k < 2; k++)
                {
                    var sm = AssetDatabase.LoadAssetAtPath<Mesh>($"{MeshFolder}/{LevelName(p.name, TreeForge.MeshLevels + k)}.asset");
                    if (sm == null) { Forge.Fail("Schattenstufe fehlt: " + LevelName(p.name, TreeForge.MeshLevels + k)); continue; }
                    proto.shadowLevels[k] = new TreeField.Level { mesh = sm, materials = proto.levels[Mathf.Min(2, proto.levels.Length - 1)].materials };
                }
                list.Add(proto);
            }
            field.protos = list.ToArray();
            return field;
        }

        /// <summary>Freiflächen, auf denen nichts wachsen soll.</summary>
        static bool Reserved(float x, float z)
        {
            var p = new Vector2(x, z);
            if (Vector2.Distance(p, WorldMap.PodSite) < 46f) return true;
            // freier Blick vom Landeplatz über die Kante auf die Stadt
            float px = x - WorldMap.PodSite.x, pz = z - WorldMap.PodSite.y;
            if (px > -12f && px < 120f && Mathf.Abs(pz - px * 0.25f) < 46f + px * 0.75f) return true;
            if (WorldMap.DistanceToPolyline(p, WorldMap.CablePath, out _, out _) < LandmarkForge.CableRadius + 6f) return true;
            if (WorldMap.HighwayDistance(x, z) < 11f) return true;
            if (WorldMap.DistanceToPolyline(p, WorldMap.MaglevPath, out _, out _) < 9f) return true;
            if (Vector2.Distance(p, WorldMap.TitanSite) < 150f) return true;
            if (Vector2.Distance(p, WorldMap.LighthouseSite) < 34f) return true;
            if (Vector2.Distance(p, WorldMap.RadioSite) < 40f) return true;
            if (Vector2.Distance(p, WorldMap.SolarFieldSite) < 170f) return true;
            if (Vector2.Distance(p, WorldMap.FreighterSite) < 200f) return true;
            if (Vector2.Distance(p, WorldMap.ClearingSite + new Vector2(46f, 34f)) < 20f) return true;
            // Zuhause: auf der ovalen Lichtung steht kein Stamm
            if (WorldMap.HomeOval(x, z) < 1f) return true;
            for (int i = 0; i < WorldMap.Factories.Length; i++)
                if (Vector2.Distance(p, WorldMap.Factories[i].pos) < 190f) return true;
            return false;
        }

        /// <summary>Wie dicht welcher Bodenbewuchs an einem Ort steht (je 0..1): Gras, Hochgras, Dürrgras, Farn/Unterwuchs.</summary>
        public static void Growth(float wx, float wz, CityPlan plan, out float grass, out float tall, out float dry, out float fern)
        {
            grass = tall = dry = fern = 0f;
            float h = WorldMap.Height(wx, wz);
            if (h < 1.5f) return;
            if (Vector2.Distance(new Vector2(wx, wz), WorldMap.PodSite) < 10f) return;
            // Zuhause: innerhalb des Spiegelrings eine gepflegte Wiese, kein Farn, kein Hochgras
            if (WorldMap.HomeRingOval(wx, wz) < 1.03f)
            {
                grass = 0.5f + 0.2f * Mathf.PerlinNoise(wx * 0.11f + 31f, wz * 0.11f + 17f);
                return;
            }
            var r = WorldMap.Regions(wx, wz);
            float n1 = Mathf.PerlinNoise(wx * 0.021f + 300f, wz * 0.021f + 100f);
            float n2 = Mathf.PerlinNoise(wx * 0.09f + 50f, wz * 0.09f + 700f);
            float n3 = Mathf.PerlinNoise(wx * 0.004f + 900f, wz * 0.004f + 400f);
            float patch = n1 * 0.65f + n2 * 0.35f;
            float city = r.overgrowth + r.neon;
            if (city > 0.5f)
            {
                float sd = plan.StreetDistance(wx, wz);
                float wild = Forge.Smooth(0.5f, 0.75f, patch + n3 * 0.3f - r.neon * 0.5f);
                float crack = Forge.Smooth(0.6f, 0.78f, n2 * 0.6f + n1 * 0.5f - r.neon * 0.3f);
                float onRoad = 1f - Forge.Smooth(-1.2f, 0.6f, sd);
                grass = onRoad > 0.5f ? crack * 0.5f : 0.2f + 0.8f * wild;
                var lot = plan.LotAt(wx, wz, 2.2f);
                if (lot != null && lot.kind != LotKind.Park) grass = 0f;
                else if (lot != null) grass = Mathf.Max(grass, 0.75f);
                tall = grass * Forge.Smooth(0.55f, 0.8f, n1) * 0.8f;
                fern = grass * Forge.Smooth(0.6f, 0.85f, n2) * 0.25f;
            }
            else
            {
                float slope = 1f - WorldMap.Normal(wx, wz).y;
                if (slope > 0.22f) return;
                if (WorldMap.HighwayDistance(wx, wz) < 8f) return;
                float host = WorldMap.Hostility(wx, wz);
                float wood = r.whisperwood, high = r.highlands, dune = r.dunes, coast = r.coast;
                float alt = Mathf.InverseLerp(110f, 300f, h);
                grass = wood * (0.3f + 0.5f * patch) + high * (1f - alt) * (0.6f + 0.3f * patch) + coast * Forge.Smooth(3f, 8f, h) * 0.7f;
                fern = wood * Forge.Smooth(0.4f, 0.68f, patch) * 0.85f;
                tall = (high * (1f - alt) + coast * 0.6f) * Forge.Smooth(0.5f, 0.75f, n1) * 0.7f;
                dry = dune * Forge.Smooth(0.62f, 0.8f, patch) * 0.6f + high * alt * 0.3f;
                float kill = Forge.Smooth(0.62f, 0.95f, host);
                grass *= 1f - kill; fern *= 1f - kill; tall *= 1f - kill;
                dry = Mathf.Max(dry, kill * 0.15f * patch);
            }
        }

        public static void Populate(int tx, int tz)
        {
            LoadPrefabs();
            var data = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainForge.DataPath(tx, tz));
            if (data == null) return;
            var plan = CityPlan.Get();
            var origin = WorldMap.TileOrigin(tx, tz);
            var rng = new Rng(tx * 31 + tz * 977 + 5);

            var protos = new TreePrototype[treePrefabs.Length];
            for (int i = 0; i < protos.Length; i++) protos[i] = new TreePrototype { prefab = treePrefabs[i], bendFactor = 0f };
            data.treePrototypes = protos;

            var trees = new List<TreeInstance>();
            const float step = 7f;
            for (float z = origin.z + step * 0.5f; z < origin.z + WorldMap.TileSize; z += step)
            for (float x = origin.x + step * 0.5f; x < origin.x + WorldMap.TileSize; x += step)
            {
                float px = x + rng.Range(-step, step) * 0.5f, pz = z + rng.Range(-step, step) * 0.5f;
                float roll = rng.Value, pick = rng.Value, scaleRoll = rng.Value;
                float h = WorldMap.Height(px, pz);
                if (h < 1.2f) continue;
                if (Reserved(px, pz)) continue;
                var r = WorldMap.Regions(px, pz);
                float slope = 1f - WorldMap.Normal(px, pz).y;
                if (slope > 0.3f) continue;
                float rd = WorldMap.RiverDistance(px, pz, out float bed);
                if (rd < 16f && h < bed + 3f) continue;
                if (h < WorldMap.LakeLevel + 1.5f && Vector2.Distance(new Vector2(px, pz), WorldMap.LakeCenter) < 330f && Vector2.Dot(new Vector2(px, pz) - WorldMap.DamSite, WorldMap.DamUpstream) > -6f) continue;
                float host = WorldMap.Hostility(px, pz);
                float clump = Mathf.PerlinNoise(px * 0.012f + 40f, pz * 0.012f + 90f);
                float fine = Mathf.PerlinNoise(px * 0.05f + 7f, pz * 0.05f + 3f);

                int proto = -1;
                float scale = 1f;
                float city = r.overgrowth + r.neon;
                if (city > 0.5f)
                {
                    if (r.neon > 0.4f) continue;
                    float sd = plan.StreetDistance(px, pz);
                    var lot = plan.LotAt(px, pz, 4f);
                    if (lot != null && lot.kind != LotKind.Park) continue;
                    bool park = lot != null && lot.kind == LotKind.Park;
                    float density = park ? 0.42f : (sd < 0f ? 0.012f + 0.06f * Forge.Smooth(0.62f, 0.8f, clump) : 0.09f + 0.2f * clump);
                    if (roll > density) continue;
                    proto = pick < 0.32f ? Bush0 + (pick < 0.16f ? 0 : 1) : (pick < 0.72f ? Street0 + (pick < 0.5f ? 0 : 1) : Oak0 + (int)(pick * 97f) % 3);
                    scale = 0.75f + scaleRoll * 0.6f;
                }
                else if (r.whisperwood > 0.45f)
                {
                    // Lichtung um die friedliche Zone
                    float clearing = Vector2.Distance(new Vector2(px, pz), WorldMap.ClearingSite);
                    float density = 0.5f * Forge.Smooth(0.25f, 0.55f, clump + fine * 0.3f) + 0.12f;
                    if (clearing < 70f) density *= 0.05f;
                    density *= 1f - host * 0.35f;
                    // rund um das Zuhause steht der Wald dicht an dicht bis an den Rand der Lichtung
                    float home = WorldMap.HomeOval(px, pz);
                    bool homeWall = home < 1.9f;
                    if (homeWall) density = Mathf.Max(density, Mathf.Lerp(0.92f, 0.5f, Mathf.InverseLerp(1f, 1.9f, home)));
                    if (roll > density) continue;
                    proto = pick < 0.13f && r.whisperwood > 0.7f ? Giant0 + (pick < 0.065f ? 0 : 1) : (pick < 0.3f ? Bush0 + (int)(pick * 31f) % 2 : (pick < 0.86f ? Oak0 + (int)(pick * 97f) % 3 : Pine0 + (int)(pick * 53f) % 2));
                    // am Rand der Lichtung keine Büsche und keine Riesen: eine Wand aus Stämmen und Kronen
                    if (homeWall && home < 1.35f && (proto >= Bush0 || (proto >= Giant0 && proto < Pine0))) proto = pick < 0.6f ? Oak0 + (int)(pick * 97f) % 3 : Pine0 + (int)(pick * 53f) % 2;
                    scale = 0.8f + scaleRoll * 0.6f;
                    if (proto >= Giant0 && proto < Pine0) scale = 0.75f + scaleRoll * 0.55f;
                }
                else if (r.highlands > 0.45f)
                {
                    float alt = Mathf.InverseLerp(60f, 290f, h);
                    float density = (0.3f * Forge.Smooth(0.35f, 0.6f, clump) + 0.03f) * (1f - alt) * (1f - host * 0.5f);
                    if (roll > density) continue;
                    proto = pick < 0.72f ? Pine0 + (int)(pick * 53f) % 2 : (pick < 0.86f ? Bush0 : Oak0 + (int)(pick * 97f) % 3);
                    scale = 0.75f + scaleRoll * 0.6f;
                }
                else if (r.dunes > 0.45f)
                {
                    if (roll > 0.006f + 0.02f * Forge.Smooth(0.7f, 0.85f, clump)) continue;
                    proto = Dead0;
                    scale = 0.7f + scaleRoll * 0.7f;
                }
                else
                {
                    // Übergangsland und Küste: lockere Haine
                    if (h < 3.5f) continue;
                    float density = 0.16f * Forge.Smooth(0.45f, 0.7f, clump) + 0.012f;
                    density *= 1f - host * 0.4f;
                    if (roll > density) continue;
                    proto = pick < 0.3f ? Bush0 + (int)(pick * 31f) % 2 : (pick < 0.85f ? Oak0 + (int)(pick * 97f) % 3 : Pine0);
                    scale = 0.75f + scaleRoll * 0.6f;
                }

                trees.Add(new TreeInstance
                {
                    position = new Vector3((px - origin.x) / WorldMap.TileSize, 0f, (pz - origin.z) / WorldMap.TileSize),
                    prototypeIndex = proto,
                    widthScale = scale * (0.9f + pick * 0.2f),
                    heightScale = scale,
                    rotation = roll * 97f,
                    color = Color.white,
                    lightmapColor = Color.white,
                });
            }
            data.SetTreeInstances(trees.ToArray(), true);

            // Gras
            // Gras zeichnet das Grasfeld (GrassField) aus der Bewuchskarte; das Gelände selbst trägt keine Details mehr
            data.detailPrototypes = new DetailPrototype[0];
            EditorUtility.SetDirty(data);
            Forge.Log($"Kachel {tx},{tz}: {trees.Count} Bäume");
        }

        public static void PopulateAll()
        {
            BuildPrefabs();
            for (int tz = 0; tz < WorldMap.TilesPerSide; tz++)
            for (int tx = 0; tx < WorldMap.TilesPerSide; tx++)
                Populate(tx, tz);
            AssetDatabase.SaveAssets();
            Forge.Log("Vegetation verteilt");
        }
    }
}
