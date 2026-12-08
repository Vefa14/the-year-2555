using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Y2555.World;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Rendert alle ShotPoints einer Szene nach Screenshots/.
    /// Batchmode: -executeMethod Y2555.EditorTools.ScreenshotTool.Capture [-scene Pfad] [-shots Filter] [-size 1920x1080]
    /// </summary>
    public static class ScreenshotTool
    {
        public const string DefaultScene = "Assets/Game/Scenes/Welt.unity";

        static string Arg(string name, string fallback)
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
            return fallback;
        }

        [MenuItem("Y2555/Screenshots rendern")]
        public static void Capture()
        {
            string scenePath = Arg("-scene", DefaultScene);
            string filter = Arg("-shots", "");
            string size = Arg("-size", "1920x1080");
            string prefix = Arg("-prefix", "");
            int w = 1920, h = 1080;
            var parts = size.Split('x');
            if (parts.Length == 2) { int.TryParse(parts[0], out w); int.TryParse(parts[1], out h); }

            if (!File.Exists(scenePath)) { Forge.Fail("Szene fehlt: " + scenePath); return; }
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            CaptureOpenScenes(filter, w, h, prefix);
        }

        public static void CaptureOpenScenes(string filter, int w, int h, string prefix)
        {
            var points = Object.FindObjectsByType<ShotPoint>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .OrderBy(p => p.label).ToArray();
            if (points.Length == 0) { Forge.Fail("Keine ShotPoints in der Szene"); return; }
            Directory.CreateDirectory("Screenshots");
            int count = 0;
            foreach (var p in points)
            {
                if (!string.IsNullOrEmpty(filter) && !filter.Split(',').Any(f => p.label.Contains(f))) continue;
                Render(p, w, h, $"Screenshots/{prefix}{p.label}.png");
                count++;
            }
            Forge.Log($"{count} Screenshots gerendert");
        }

        /// <summary>Für die Modellschau: keine Weltabschnitte nachladen.</summary>
        public static bool SkipSections;

        public static void Render(ShotPoint p, int w, int h, string file)
        {
            if (!SkipSections) SectionForge.OpenAround(p.transform.position, 760f);
            var atm = Object.FindFirstObjectByType<Atmosphere>();
            float prevHour = 0f, prevRain = 0f, prevStorm = 0f;
            if (atm != null)
            {
                prevHour = atm.hour; prevRain = atm.rain; prevStorm = atm.sandstorm;
                if (p.hour >= 0f) atm.hour = p.hour;
                if (p.rain >= 0f) { atm.rain = p.rain; atm.wetness = p.rain; }
                if (p.sandstorm >= 0f) atm.sandstorm = p.sandstorm;
                atm.Apply();
            }
            foreach (var r in Object.FindObjectsByType<SkyReflection>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) r.Render();
            foreach (var z in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (z is IShotAware aware) aware.PrepareForShot(p.transform.position);
            if (atm != null) atm.Apply();      // Zonenwerte (Nebel, Stadtglühen) wirken erst nach erneutem Anwenden

            var go = new GameObject("Aufnahme") { hideFlags = HideFlags.HideAndDontSave };
            go.transform.SetPositionAndRotation(p.transform.position, p.transform.rotation);
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = p.fieldOfView;
            cam.nearClipPlane = 0.12f;
            cam.farClipPlane = 9000f;
            cam.allowHDR = true;
            cam.allowMSAA = true;
            cam.clearFlags = CameraClearFlags.Skybox;
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.None;
            data.renderShadows = true;
            data.requiresDepthTexture = true;
            data.requiresColorTexture = true;

            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;
            // zwei Durchläufe: der erste füllt Schatten- und Spiegelungsdaten
            // im Editor zeichnet das Gelände seine Bäume selbst (im Spiel übernimmt das Baumfeld)
            // im Editor zeichnet das Gelände seine Bäume selbst (im Spiel übernimmt das Baumfeld); das Gras liegt als gewöhnliche Renderer aus
            var terrains = Terrain.activeTerrains;
            foreach (var t in terrains) t.treeDistance = 2600f;
            var grassField = Object.FindFirstObjectByType<GrassField>();
            var grass = grassField != null ? grassField.BuildStatic(cam) : null;
            cam.Render();
            cam.Render();
            if (grass != null) Object.DestroyImmediate(grass);
            foreach (var t in terrains) t.treeDistance = 0f;

            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(file, tex.EncodeToPNG());

            cam.targetTexture = null;
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(go);

            if (atm != null)
            {
                atm.hour = prevHour; atm.rain = prevRain; atm.sandstorm = prevStorm;
                if (p.rain >= 0f) atm.wetness = prevRain;
                atm.Apply();
            }
        }
    }
}
