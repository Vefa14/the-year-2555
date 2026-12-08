using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Y2555.Core;
using Y2555.World;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Logo des Spiels: ein Porträt von UNIT-7 – dem ersten Freund – gegen den Himmel, im Spiel selbst gerendert.
    /// Render() nimmt Bild und Freisteller auf (Screenshots/Logo/roh.png, roh_maske.png), Tools/logo.swift setzt daraus die macOS-Kachel,
    /// Apply() setzt die fertige Kachel (Assets/Game/Art/Logo/AppIcon.png) als Programmsymbol.
    /// Alles in einem Zug: Tools/logo.sh. Einzeln: Tools/unity.sh Y2555.EditorTools.LogoForge.Render [-stunde 17.4] [-abstand 1.0] [-seite -34] [-fov 26] [-datei roh]
    /// </summary>
    public static class LogoForge
    {
        public const string Folder = "Assets/Game/Art/Logo";
        public const string IconPath = Folder + "/AppIcon.png";

        static float Arg(string name, float fallback)
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name && float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out float v)) return v;
            return fallback;
        }

        static string ArgText(string name, string fallback)
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
            return fallback;
        }

        public static void Render()
        {
            float hour = Arg("-stunde", 17.4f);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var atm = SceneKit.CreateEnvironment(hour);
            var root = new GameObject("Logo");
            ScreenshotTool.SkipSections = true;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Forge.Prefabs + "/Roboter/UNIT-7.prefab");
            if (prefab == null)
                foreach (string guid in AssetDatabase.FindAssets("\"UNIT-7\" t:Prefab", new[] { Forge.Prefabs }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (Path.GetFileNameWithoutExtension(path) == "UNIT-7") { prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path); break; }
                }
            if (prefab == null) { Forge.Fail("UNIT-7 fehlt"); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            // hoch über dem Nichts: hinter dem Kopf steht nur Himmel
            go.transform.SetPositionAndRotation(new Vector3(0f, 400f, 0f), Quaternion.Euler(0f, Arg("-drehung", 0f), 0f));
            var motor = go.GetComponent<Y2555.Robots.RobotMotor>();
            if (motor != null) motor.PoseRest();
            var pistons = go.GetComponent<Y2555.Robots.RobotPistons>();
            if (pistons != null) pistons.Apply();

            Transform head = null, eye = null;
            foreach (var t in go.GetComponentsInChildren<Transform>())
            {
                if (t.name == "Kopf") head = t;
                if (t.name == "Auge") eye = t;
            }
            if (head == null) { Forge.Fail("Kopf von UNIT-7 nicht gefunden"); return; }
            // Kopf leicht geneigt und dem Betrachter zugewandt – ein Blick, kein Passbild
            head.localRotation = Quaternion.Euler(Arg("-nicken", -6f), Arg("-wenden", 0f), Arg("-neigen", 7f)) * head.localRotation;

            // Das Auge leuchtet im Spiel so hell, dass es im Porträt weiß ausbrennt: für die Aufnahme gedämpft, damit es grün bleibt
            if (eye != null)
            {
                var er = eye.GetComponent<MeshRenderer>();
                if (er != null && er.sharedMaterial != null)
                {
                    var em = new Material(er.sharedMaterial) { hideFlags = HideFlags.HideAndDontSave };
                    em.SetFloat("_Intensity", Arg("-auge", 1.0f));
                    em.SetFloat("_Rim", Arg("-augenkern", 0.35f));
                    em.SetColor("_Color", new Color(0.12f, 1f, 0.52f));
                    er.sharedMaterial = em;
                }
            }

            Vector3 focus = (eye != null ? eye.position : head.position) + head.TransformVector(new Vector3(Arg("-zielx", -0.05f), Arg("-ziely", 0.045f), Arg("-zielz", -0.1f)));
            float dist = Arg("-abstand", 1.0f), side = Arg("-seite", -34f), lift = Arg("-hoehe", 0f);
            Vector3 dir = Quaternion.AngleAxis(side, Vector3.up) * head.forward;
            Vector3 camPos = focus + dir * dist + Vector3.up * lift;
            // Atelierlicht wie bei einem Porträt: warmes Führungslicht schräg von vorn, kühle Kante von hinten
            Vector3 toCam = (camPos - focus).normalized, right = Vector3.Cross(Vector3.up, toCam).normalized;
            void Lamp(string name, Vector3 at, Color color, float intensity)
            {
                if (intensity <= 0f) return;
                var l = Forge.Child(root.transform, name, at).AddComponent<Light>();
                l.type = LightType.Point; l.color = color; l.intensity = intensity; l.range = 6f; l.shadows = LightShadows.None;
            }
            Lamp("Fuehrungslicht", focus + toCam * 0.55f - right * 0.7f + Vector3.up * 0.45f, new Color(1f, 0.86f, 0.68f), Arg("-licht", 4f));
            Lamp("Aufhellung", focus + toCam * 0.5f + right * 0.8f - Vector3.up * 0.25f, new Color(0.55f, 0.8f, 1f), Arg("-aufhellung", 0.8f));
            Lamp("Kante", focus - toCam * 0.6f + right * 0.5f + Vector3.up * 0.35f, new Color(0.45f, 1f, 0.85f), Arg("-kante", 2.5f));
            if (atm != null) { atm.hour = hour; atm.Apply(); }
            foreach (var r in Object.FindObjectsByType<SkyReflection>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) r.Render();
            if (atm != null) atm.Apply();

            Directory.CreateDirectory("Screenshots/Logo");
            string name = ArgText("-datei", "roh");
            var rot = Quaternion.LookRotation((focus - camPos).normalized, Vector3.up);
            float fov = Arg("-fov", 26f);
            // Bild vor einem dunklen Grund (nah an der späteren Kachel, damit an den Kanten kein heller Saum bleibt) …
            Shoot(camPos, rot, fov, 2048, $"Screenshots/Logo/{name}.png", false, new Color(0.05f, 0.14f, 0.17f, 1f));
            // … und derselbe Blick als Freisteller: Deckung im Alphakanal, ohne Himmel und Nachbearbeitung
            Shoot(camPos, rot, fov, 2048, $"Screenshots/Logo/{name}_maske.png", true, new Color(0f, 0f, 0f, 0f));
            // wo das Auge im Bild sitzt (0..1, Ursprung unten links) – dort setzt die Kachel den Lichtschein
            var probe = new GameObject("Logo-Messkamera") { hideFlags = HideFlags.HideAndDontSave };
            probe.transform.SetPositionAndRotation(camPos, rot);
            var pc = probe.AddComponent<Camera>();
            pc.fieldOfView = fov; pc.aspect = 1f;
            Vector3 ev = pc.WorldToViewportPoint(eye != null ? eye.position : head.position);
            File.WriteAllText($"Screenshots/Logo/{name}.txt", string.Format(CultureInfo.InvariantCulture, "{0:F4} {1:F4}\n", ev.x, ev.y));
            Object.DestroyImmediate(probe);
            Forge.Log("Logo-Aufnahme: Screenshots/Logo/" + name + ".png");
        }

        static void Shoot(Vector3 pos, Quaternion rot, float fov, int size, string file, bool matte, Color back)
        {
            var go = new GameObject("Logo-Aufnahme") { hideFlags = HideFlags.HideAndDontSave };
            go.transform.SetPositionAndRotation(pos, rot);
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 3000f;
            cam.allowHDR = !matte; cam.allowMSAA = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = back;
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = !matte;
            data.antialiasing = AntialiasingMode.None;
            data.renderShadows = true;
            data.requiresDepthTexture = true;
            data.requiresColorTexture = true;
            var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;
            cam.Render();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(size, size, matte ? TextureFormat.RGBA32 : TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(file, tex.EncodeToPNG());
            cam.targetTexture = null;
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(go);
        }

        /// <summary>Setzt die fertige Kachel als Programmsymbol des Spiels.</summary>
        public static void Apply()
        {
            if (!File.Exists(IconPath)) { Forge.Fail("Kachel fehlt: " + IconPath); return; }
            AssetDatabase.ImportAsset(IconPath, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(IconPath);
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = true;
            imp.alphaSource = TextureImporterAlphaSource.FromInput;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.maxTextureSize = 1024;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            // ein Bild für alle Größen: Unity rechnet die kleineren Stufen selbst herunter
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { tex }, IconKind.Any);
            var sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application);
            var icons = new Texture2D[sizes.Length];
            for (int i = 0; i < icons.Length; i++) icons[i] = tex;
            PlayerSettings.SetIcons(NamedBuildTarget.Standalone, icons, IconKind.Application);
            AssetDatabase.SaveAssets();
            Forge.Log($"Programmsymbol gesetzt ({sizes.Length} Größen)");
        }
    }
}
