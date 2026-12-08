using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Y2555.Core;
using Y2555.World;

namespace Y2555.EditorTools
{
    /// <summary>Arbeitskontext eines Abschnitts: Wurzel, Rechteck, Mesh-Ablage, Fern-Stellvertreter.</summary>
    public class SectionContext
    {
        public int tx, tz;
        public Rect rect;
        public Transform root;
        public readonly MeshBuilder proxy = new MeshBuilder();
        public readonly List<Mesh> meshes = new List<Mesh>();
        public int worldLayer;

        /// <summary>Liegt der Punkt in diesem Abschnitt? Das Zuhause des Spielers bleibt frei von gestreuten Dingen, Tieren und Robotern.</summary>
        public bool Contains(Vector2 p) => p.x >= rect.xMin && p.x < rect.xMax && p.y >= rect.yMin && p.y < rect.yMax && Y2555.World.WorldMap.HomeOval(p.x, p.y) > 1.5f;
        public bool Contains(Vector3 p) => Contains(new Vector2(p.x, p.z));

        public Mesh Keep(Mesh m) { meshes.Add(m); return m; }

        public Transform Group(string name)
        {
            var t = root.Find(name);
            if (t != null) return t;
            return Forge.Child(root, name).transform;
        }
    }

    /// <summary>
    /// Baut die 16 Abschnitts-Szenen. Inhalte kommen von den eingehängten Generatoren (Stadt, Natur, Leben …).
    /// </summary>
    public static class SectionForge
    {
        public const string SceneFolder = "Assets/Game/Scenes/Abschnitte";
        public const string MeshFolder = "Assets/Game/Art/Meshes/Abschnitte";

        // Stellvertreter-Submeshes: 0..5 Fassaden, 6 Dach, 7 Beton, 8 Stahl dunkel, 9 Laub (flächig), 10 Rost
        public const int PRoof = 6, PConcrete = 7, PMetal = 8, PLeaf = 9, PRust = 10, PSlots = 11;

        public static readonly List<System.Action<SectionContext>> Generators = new List<System.Action<SectionContext>>();

        public static string ScenePath(int tx, int tz) => $"{SceneFolder}/{WorldStreamer.SceneName(tx, tz)}.unity";
        public static string ProxyPath(int tx, int tz) => $"{MeshFolder}/Fern_{tx}_{tz}.asset";
        public static string ContainerPath(int tx, int tz) => $"{MeshFolder}/Abschnitt_{tx}_{tz}.asset";

        public static Material[] ProxyMaterials()
        {
            var mats = new Material[PSlots];
            for (int i = 0; i < 6; i++) mats[i] = Forge.LoadMat(BuildingForge.FacadeMats[i]);
            mats[PRoof] = Forge.LoadMat("Dach");
            mats[PConcrete] = Forge.LoadMat("Beton");
            mats[PMetal] = Forge.LoadMat("StahlDunkel");
            mats[PLeaf] = Forge.LoadMat("LaubFern");
            mats[PRust] = Forge.LoadMat("Rost");
            return mats;
        }

        static void RegisterDefaults()
        {
            if (Generators.Count > 0) return;
            Generators.Add(CityForge.BuildTile);
            Generators.Add(LifeForge.BuildTile);
            Generators.Add(CapsuleForge.BuildTile);
            Generators.Add(CritterForge.BuildTile);
            Generators.Add(StreetForge.BuildTile);
            Generators.Add(WildForge.BuildTile);
        }

        public static void BuildTile(int tx, int tz)
        {
            RegisterDefaults();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var ctx = new SectionContext
            {
                tx = tx, tz = tz,
                rect = new Rect(-WorldMap.Half + tx * WorldMap.TileSize, -WorldMap.Half + tz * WorldMap.TileSize, WorldMap.TileSize, WorldMap.TileSize),
                root = new GameObject($"Abschnitt {tx} {tz}").transform,
                worldLayer = LayerMask.NameToLayer("Welt"),
            };
            ctx.proxy.Sub(PSlots - 1); ctx.proxy.Sub(0);

            foreach (var gen in Generators) gen(ctx);

            // Meshes in einen Container schreiben
            Forge.EnsureFolder(MeshFolder);
            string container = ContainerPath(tx, tz);
            AssetDatabase.DeleteAsset(container);
            if (ctx.meshes.Count > 0)
            {
                AssetDatabase.CreateAsset(ctx.meshes[0], container);
                for (int i = 1; i < ctx.meshes.Count; i++) AssetDatabase.AddObjectToAsset(ctx.meshes[i], container);
            }

            // Stellvertreter
            string proxyPath = ProxyPath(tx, tz);
            AssetDatabase.DeleteAsset(proxyPath);
            if (ctx.proxy.VertexCount > 0)
            {
                var pm = ctx.proxy.ToMesh($"Fern_{tx}_{tz}");
                AssetDatabase.CreateAsset(pm, proxyPath);
            }

            Forge.EnsureFolder(SceneFolder);
            EditorSceneManager.SaveScene(scene, ScenePath(tx, tz));
        }

        [MenuItem("Y2555/Abschnitte bauen")]
        public static void BuildAll()
        {
            for (int tz = 0; tz < WorldMap.TilesPerSide; tz++)
            for (int tx = 0; tx < WorldMap.TilesPerSide; tx++)
                BuildTile(tx, tz);
            AssetDatabase.SaveAssets();
            Forge.Log("Abschnitte gebaut");
        }

        /// <summary>Setzt Stellvertreter und Streamer in die Hauptszene.</summary>
        public static void PlaceInWorld(Transform parent)
        {
            var go = Forge.Child(parent, "Streaming");
            var streamer = go.AddComponent<WorldStreamer>();
            var mats = ProxyMaterials();
            int far = LayerMask.NameToLayer("Fernsicht");
            for (int tz = 0; tz < WorldMap.TilesPerSide; tz++)
            for (int tx = 0; tx < WorldMap.TilesPerSide; tx++)
            {
                var section = new WorldStreamer.Section { tx = tx, tz = tz, sceneName = WorldStreamer.SceneName(tx, tz) };
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ProxyPath(tx, tz));
                if (mesh != null)
                {
                    var p = Forge.Child(go.transform, $"Fern {tx} {tz}");
                    var mr = Forge.Render(p, mesh, mats);
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    p.layer = far;
                    section.proxy = p;
                }
                streamer.sections.Add(section);
            }
        }

        public static EditorBuildSettingsScene[] BuildSettingsScenes()
        {
            var list = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(WorldForge.ScenePath, true) };
            for (int tz = 0; tz < WorldMap.TilesPerSide; tz++)
            for (int tx = 0; tx < WorldMap.TilesPerSide; tx++)
                if (System.IO.File.Exists(ScenePath(tx, tz))) list.Add(new EditorBuildSettingsScene(ScenePath(tx, tz), true));
            return list.ToArray();
        }

        /// <summary>Für Aufnahmen im Editor: lädt die Abschnitte um einen Punkt additiv und blendet deren Stellvertreter aus.</summary>
        public static void OpenAround(Vector3 pos, float radius)
        {
            var streamer = Object.FindFirstObjectByType<WorldStreamer>();
            for (int tz = 0; tz < WorldMap.TilesPerSide; tz++)
            for (int tx = 0; tx < WorldMap.TilesPerSide; tx++)
            {
                string path = ScenePath(tx, tz);
                if (!System.IO.File.Exists(path)) continue;
                bool want = WorldStreamer.DistanceToTile(pos, tx, tz) < radius;
                var sc = EditorSceneManager.GetSceneByPath(path);
                if (want && !sc.isLoaded) EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                else if (!want && sc.isLoaded) EditorSceneManager.CloseScene(sc, true);
                if (streamer != null)
                    foreach (var s in streamer.sections)
                        if (s.tx == tx && s.tz == tz && s.proxy != null) s.proxy.SetActive(!want);
            }
        }
    }
}
