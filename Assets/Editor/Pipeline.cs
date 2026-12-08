using UnityEditor;
using UnityEngine;

namespace Y2555.EditorTools
{
    /// <summary>Einstiegspunkte für den Batchmode.</summary>
    public static class Pipeline
    {
        /// <summary>Grundlagen: Einstellungen, Texturen, Materialien.</summary>
        public static void Foundation()
        {
            ProjectSetup.Run();
            TextureForge.BuildAll();
            MaterialLibrary.BuildAll();
            AssetDatabase.SaveAssets();
            Forge.Log("Grundlagen fertig");
        }

        public static void WorldAndShots()
        {
            MaterialLibrary.BuildAll();
            WorldForge.Build();
            ScreenshotTool.CaptureOpenScenes(Arg("-shots", ""), 1920, 1080, "");
        }

        /// <summary>Abschnitte + Hauptszene neu bauen, dann Aufnahmen.</summary>
        public static void SectionsWorldShots()
        {
            MaterialLibrary.BuildAll();
            SectionForge.BuildAll();
            WorldForge.Build();
            ScreenshotTool.CaptureOpenScenes(Arg("-shots", ""), 1920, 1080, "");
        }

        /// <summary>Bäume neu erzeugen (alle Netzstufen, Fernbilder, Prefabs), dann die Hauptszene neu zusammensetzen.</summary>
        public static void TreesAndWorld()
        {
            VegetationForge.BuildPrefabs();
            WorldForge.Build();
            string shots = Arg("-shots", "");
            if (shots.Length > 0) ScreenshotTool.CaptureOpenScenes(shots, 1920, 1080, "");
        }

        /// <summary>Roboter, Weltkarte (Feindzonen), alle Abschnitte und die Hauptszene neu – Gelände und Bewuchs bleiben.</summary>
        public static void LifeAndWorld()
        {
            RobotForge.BuildRoster();
            UiForge.BuildAll();
            MapForge.Build();
            AssetDatabase.SaveAssets();
            SectionForge.BuildAll();
            WorldForge.Build();
        }

        /// <summary>Hauptszene und Abschnitte sind Erzeugnisse und liegen nicht im Repository. Sind sie auf diesem Rechner schon gebaut?</summary>
        public static bool WorldReady =>
            System.IO.File.Exists(WorldForge.ScenePath) && System.IO.File.Exists(SectionForge.ScenePath(0, 0))
            && System.IO.File.Exists(SectionForge.ScenePath(Y2555.World.WorldMap.TilesPerSide - 1, Y2555.World.WorldMap.TilesPerSide - 1));

        /// <summary>
        /// Erster Start nach dem Klonen: baut die 16 Abschnitte und die Hauptszene aus den Editor-Skripten und trägt die Szenen in die Build-Liste ein.
        /// Alles andere (Gelände, Bewuchs, Texturen, Klänge, Modelle, Roboter) liegt fertig im Repository.
        /// </summary>
        [MenuItem("Y2555/Welt erzeugen (nach dem Klonen)")]
        public static void Bootstrap()
        {
            SectionForge.BuildAll();
            WorldForge.Build();
            EditorBuildSettings.scenes = SectionForge.BuildSettingsScenes();
            AssetDatabase.SaveAssets();
            Forge.Log("Welt erzeugt – bereit zum Spielen und Bauen");
        }

        /// <summary>Nur die Hauptszene neu zusammensetzen (Abschnitte und Gelände bleiben).</summary>
        public static void WorldOnly()
        {
            WorldForge.Build();
        }

        /// <summary>Himmelskarte (großräumige Verschattung) neu backen; nötig, wenn sich Bauten oder Gelände geändert haben.</summary>
        public static void SkyMap()
        {
            SkyMapForge.BakeFromScene();
        }

        public static void ContentAndWorld()
        {
            Content();
            WorldForge.Build();
        }

        /// <summary>Alles neu: erst Inhalte (Prefabs), dann Gelände, Abschnitte und Hauptszene.</summary>
        public static void Everything()
        {
            ProjectSetup.Run();
            TextureForge.BuildAll();
            Content();
            TerrainForge.BuildAll();
            VegetationForge.PopulateAll();
            SectionForge.BuildAll();
            WorldForge.Build();
            SkyMapForge.Bake();
        }

        /// <summary>Inhalte, Vegetation, Abschnitte neu (Höhen und Bodenschichten bleiben).</summary>
        public static void ContentVegetationSectionsWorld()
        {
            Content();
            VegetationForge.PopulateAll();
            SectionForge.BuildAll();
            WorldForge.Build();
            SkyMapForge.Bake();
        }

        /// <summary>Nur die Kapseln neu bauen.</summary>
        public static void Capsules()
        {
            FxForge.BuildAll();
            CapsuleForge.BuildAll();
        }

        /// <summary>Zwei Geländekacheln (Zuhause im Wald, Sonnenkraftwerk) samt Bewuchs neu, dann alle Abschnitte, Hauptszene und Himmelskarte.</summary>
        public static void HomeTerrain()
        {
            MaterialLibrary.BuildAll();
            CritterForge.BuildAll();
            foreach (var t in new[] { new Vector2Int(1, 3), new Vector2Int(2, 0) })
            {
                TerrainForge.BuildTile(t.x, t.y);
                TerrainForge.TileMaterial(t.x, t.y);
                VegetationForge.Populate(t.x, t.y);
            }
            AssetDatabase.SaveAssets();
            Forge.Log("Gelände und Bewuchs der zwei Kacheln neu");
            SectionForge.BuildAll();
            WorldForge.Build();
            SkyMapForge.Bake();
        }

        /// <summary>Klänge, Radiomusik, Symbole und Drohne neu, dann die Hauptszene.</summary>
        public static void DroneAndWorld()
        {
            MaterialLibrary.BuildAll();
            UiForge.BuildAll();
            AudioForge.BuildAll();
            RadioForge.Import();
            PlayerForge.Build();
            LandmarkForge.BuildDrone();
            WorldForge.Build();
            ScreenshotTool.CaptureOpenScenes(Arg("-shots", ""), 1920, 1080, "");
        }

        /// <summary>Renderer-Einstellungen, die Abschnitte des Neon-Viertels und die Hauptszene neu, dann Aufnahmen.</summary>
        public static void NeonAndLook()
        {
            ProjectSetup.Run();
            MaterialLibrary.BuildAll();
            LandmarkForge.BuildDrone();
            SectionForge.BuildTile(2, 1);
            SectionForge.BuildTile(2, 2);
            AssetDatabase.SaveAssets();
            WorldForge.Build();
            ScreenshotTool.CaptureOpenScenes(Arg("-shots", ""), 1920, 1080, "");
        }

        /// <summary>Inhalte und Abschnitte neu (Gelände bleibt).</summary>
        public static void ContentSectionsWorld()
        {
            Content();
            SectionForge.BuildAll();
            WorldForge.Build();
            SkyMapForge.Bake();
        }

        public static void VegetationWorldShots()
        {
            MaterialLibrary.BuildAll();
            VegetationForge.PopulateAll();
            WorldForge.Build();
            ScreenshotTool.CaptureOpenScenes(Arg("-shots", ""), 1920, 1080, "");
        }

        public static void TerrainWorldShots()
        {
            MaterialLibrary.BuildAll();
            TerrainForge.BuildAll();
            WorldForge.Build();
            ScreenshotTool.CaptureOpenScenes(Arg("-shots", ""), 1920, 1080, "");
        }

        static string Arg(string name, string fallback)
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
            return fallback;
        }

        /// <summary>Spielinhalte: Oberfläche, Klänge, Effekte, Spieler, Roboter.</summary>
        public static void Content()
        {
            MaterialLibrary.BuildAll();
            PropForge.BuildAll();
            MapForge.Build();
            UiForge.BuildAll();
            AudioForge.BuildAll();
            FxForge.BuildAll();
            PlayerForge.Build();
            RobotForge.BuildAll();
            CapsuleForge.BuildAll();
            CritterForge.BuildAll();
            PodForge.Build();
            RadioForge.Import();
            LandmarkForge.BuildDrone();
            AssetDatabase.SaveAssets();
            Forge.Log("Inhalte fertig");
        }

        public static void TestStageShots()
        {
            MaterialLibrary.BuildAll();
            TestStage.BuildAndShoot();
        }
    }
}
