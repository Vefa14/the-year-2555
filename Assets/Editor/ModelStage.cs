using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Y2555.Core;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Modellschau: stellt einzelne Prefabs auf eine leere Fläche und rendert sie aus mehreren Blickwinkeln
    /// nach Screenshots/Modelle. Aufruf: Tools/unity.sh Y2555.EditorTools.ModelStage.Shoot -modelle "A,B" [-stunde 10] [-form b]
    /// </summary>
    public static class ModelStage
    {
        static string Arg(string name, string fallback)
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
            return fallback;
        }

        public static void Shoot()
        {
            string[] names = Arg("-modelle", "THUNDERHEAD").Split(',');
            float.TryParse(Arg("-stunde", "10"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float hour);
            bool formB = Arg("-form", "a") == "b";
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneKit.CreateEnvironment(hour);
            Vector3 origin = Vector3.zero;
            var root = new GameObject("Modellschau");
            root.transform.position = origin;
            var mb = new MeshBuilder();
            mb.Box(new Vector3(0, -0.5f, 0), new Vector3(600, 1, 600));
            Forge.Render(Forge.Child(root.transform, "Boden"), mb.ToMesh("Boden"), Forge.LoadMat("Beton"));
            Directory.CreateDirectory("Screenshots/Modelle");
            ScreenshotTool.SkipSections = true;

            var lib = LibraryForge.Get();
            foreach (string raw in names)
            {
                string name = raw.Trim();
                var entry = lib.prefabs.Find(p => p.name == name);
                GameObject source = entry != null ? entry.prefab : null;
                if (source == null)
                    foreach (string guid in AssetDatabase.FindAssets($"\"{name}\" t:Prefab", new[] { Forge.Prefabs }))
                    {
                        string path = AssetDatabase.GUIDToAssetPath(guid);
                        if (Path.GetFileNameWithoutExtension(path) == name) { source = AssetDatabase.LoadAssetAtPath<GameObject>(path); break; }
                    }
                // "Teil:Name" zeigt ein Bauteil des Spielers allein (Waffe, Arm)
                GameObject go = null;
                if (name.StartsWith("Teil:"))
                {
                    var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerForge.Folder + "/Spieler.prefab");
                    string partName = name.Substring(5);
                    name = partName;
                    if (player != null)
                        foreach (var t in player.GetComponentsInChildren<Transform>(true))
                            if (t.name == partName) { go = Object.Instantiate(t.gameObject); go.transform.SetParent(null); go.transform.position = origin + Vector3.up * 1.2f; go.transform.rotation = Quaternion.identity; Forge.SetLayerRecursive(go, 0); break; }
                    if (go == null) { Forge.Fail("Bauteil fehlt: " + partName); continue; }
                }
                else
                {
                if (source == null) { Forge.Fail("Modell fehlt: " + name); continue; }
                go = (GameObject)PrefabUtility.InstantiatePrefab(source);
                }
                // Detailstufen: nur die gewünschte zeigen
                int lodWanted = int.Parse(Arg("-stufe", "0"));
                var lodGroup = go.GetComponent<LODGroup>();
                if (lodGroup != null)
                {
                    var ls = lodGroup.GetLODs();
                    for (int li = 0; li < ls.Length; li++) foreach (var lr in ls[li].renderers) if (lr != null) lr.gameObject.SetActive(li == Mathf.Min(lodWanted, ls.Length - 1));
                    lodGroup.enabled = false;
                }
                if (!raw.Trim().StartsWith("Teil:")) { go.transform.position = origin; go.transform.rotation = Quaternion.identity; }
                // Roboter in Ruhehaltung stellen: Beine setzt sonst erst das laufende Spiel
                var poseMotor = go.GetComponent<Y2555.Robots.RobotMotor>();
                if (poseMotor != null)
                {
                    if (poseMotor.mode == Y2555.Robots.Locomotion.Hover) go.transform.position += Vector3.up * 1.2f;
                    poseMotor.PoseRest();
                    var posePistons = go.GetComponent<Y2555.Robots.RobotPistons>();
                    if (posePistons != null) posePistons.Apply();
                }
                if (formB)
                    foreach (var morph in go.GetComponents<Transformation.Transformer>()) { morph.Snap(true); break; }
                // Tiere: Vögel stehen auf ihren Fängen (oder sitzen mit angelegten Schwingen), Fische schweben
                var critter = go.GetComponent<Y2555.World.Critter>();
                if (critter != null)
                {
                    if (critter.kind == Y2555.World.CritterKind.Bird) go.transform.position += Vector3.up * critter.bodyHeight;
                    if (critter.kind == Y2555.World.CritterKind.Fish) go.transform.position += Vector3.up * 0.5f;
                    critter.PoseStill(Arg("-haltung", "") == "sitz");
                }
                if (go.GetComponent<Y2555.Vehicles.Drone>() != null) go.transform.position += Vector3.up * 0.86f;
                bool small = critter != null || raw.Trim().StartsWith("Teil:");
                var bounds = small ? new Bounds(go.transform.position, Vector3.one * 0.02f) : new Bounds(origin + Vector3.up, Vector3.one * 0.2f);
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) { var rb = r.bounds; if (lodGroup != null && critter == null) rb.Expand(-3.6f); bounds.Encapsulate(rb); }
                float size = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                Vector3 c = bounds.center;
                float d = size * 1.25f + 0.6f;
                var shots = new (string tag, Vector3 pos)[]
                {
                    ("vorn", c + new Vector3(d * 0.62f, size * 0.22f, d * 0.78f)),
                    ("seite", c + new Vector3(d, size * 0.1f, 0f)),
                    ("hinten", c + new Vector3(-d * 0.6f, size * 0.35f, -d * 0.8f)),
                    ("oben", c + new Vector3(0.01f, d * 1.05f, -d * 0.25f)),
                };
                if (Arg("-nah", "0") == "1")
                {
                    // Nahaufnahme aus Augenhöhe, zwei Schritte entfernt
                    float reach = Mathf.Max(bounds.extents.x, bounds.extents.z) * 0.25f + 2.4f;
                    float.TryParse(Arg("-zoom", "1"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float zoom);
                    float.TryParse(Arg("-blick", "1.5"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float lookY);
                    var sn = SceneKit.Shot(root.transform, name + " nah", new Vector3(c.x + reach * 0.8f, 1.65f, c.z + reach * 0.6f), new Vector3(c.x, lookY, c.z), hour, 55f / zoom);
                    ScreenshotTool.Render(sn, 1600, 1000, $"Screenshots/Modelle/{name} nah.png");
                    Object.DestroyImmediate(sn.gameObject);
                }
                string wanted = Arg("-ansichten", "");
                foreach (var s in shots)
                {
                    if (wanted.Length > 0 && System.Array.IndexOf(wanted.Split(','), s.tag) < 0) continue;
                    float.TryParse(Arg("-zoom", "1"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float zoomAll);
                    var sp = SceneKit.Shot(root.transform, name + " " + s.tag, s.pos, c, hour, 50f / Mathf.Max(zoomAll, 0.1f));
                    ScreenshotTool.Render(sp, 1600, 1000, $"Screenshots/Modelle/{name} {s.tag}{(formB ? " B" : "")}{(Arg("-haltung", "") == "sitz" ? " sitz" : "")}.png");
                    Object.DestroyImmediate(sp.gameObject);
                }
                // Blick aus dem Sitz, wenn das Modell einen hat
                foreach (Transform t in go.GetComponentsInChildren<Transform>())
                {
                    if (t.name != "Sitz" && t.name != "Augpunkt" && t.name != "Sitzplatz") continue;
                    Vector3 eyePos = t.position + Vector3.up * (t.name == "Sitz" ? 0.74f : (t.name == "Sitzplatz" ? 1.25f : 0f));
                    var sp = SceneKit.Shot(root.transform, name + " sitz", eyePos, eyePos + go.transform.forward * 5f + Vector3.down * 1.2f, hour, 78f);
                    ScreenshotTool.Render(sp, 1600, 900, $"Screenshots/Modelle/{name} sitz.png");
                    Object.DestroyImmediate(sp.gameObject);
                }
                Object.DestroyImmediate(go);
            }
            Forge.Log("Modellschau gerendert");
        }

        /// <summary>
        /// Größenvergleich: mehrere Modelle nebeneinander, davor eine graue Figur von 1,80 m als Maß.
        /// Aufruf: -modelle "A,B,C" -datei Name
        /// </summary>
        public static void Lineup()
        {
            string[] names = Arg("-modelle", "Sentinel A").Split(',');
            float.TryParse(Arg("-stunde", "10"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float hour);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneKit.CreateEnvironment(hour);
            var root = new GameObject("Reihe");
            var mb = new MeshBuilder();
            mb.Box(new Vector3(0, -0.5f, 0), new Vector3(600, 1, 600));
            Forge.Render(Forge.Child(root.transform, "Boden"), mb.ToMesh("Boden"), Forge.LoadMat("Beton"));
            Directory.CreateDirectory("Screenshots/Modelle");
            ScreenshotTool.SkipSections = true;

            // Maßfigur: 1,80 m
            float x = 0f, top = 1.8f;
            var man = Forge.Child(root.transform, "Mensch", new Vector3(x, 0, 0.6f));
            var grey = Forge.LoadMat("Beton");
            void Part(PrimitiveType type, Vector3 pos, Vector3 scale)
            {
                var g = GameObject.CreatePrimitive(type);
                g.transform.SetParent(man.transform, false);
                g.transform.localPosition = pos; g.transform.localScale = scale;
                g.GetComponent<Renderer>().sharedMaterial = grey;
            }
            Part(PrimitiveType.Sphere, new Vector3(0, 1.68f, 0), new Vector3(0.23f, 0.25f, 0.23f));
            Part(PrimitiveType.Capsule, new Vector3(0, 1.22f, 0), new Vector3(0.42f, 0.36f, 0.26f));
            Part(PrimitiveType.Capsule, new Vector3(-0.11f, 0.46f, 0), new Vector3(0.17f, 0.46f, 0.17f));
            Part(PrimitiveType.Capsule, new Vector3(0.11f, 0.46f, 0), new Vector3(0.17f, 0.46f, 0.17f));
            Part(PrimitiveType.Capsule, new Vector3(-0.29f, 1.15f, 0), new Vector3(0.11f, 0.36f, 0.11f));
            Part(PrimitiveType.Capsule, new Vector3(0.29f, 1.15f, 0), new Vector3(0.11f, 0.36f, 0.11f));
            x += 0.9f;

            foreach (string raw in names)
            {
                string name = raw.Trim();
                GameObject source = null;
                foreach (string guid in AssetDatabase.FindAssets($"\"{name}\" t:Prefab", new[] { Forge.Prefabs }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (Path.GetFileNameWithoutExtension(path) == name) { source = AssetDatabase.LoadAssetAtPath<GameObject>(path); break; }
                }
                if (source == null) { Forge.Fail("Modell fehlt: " + name); continue; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(source, root.transform);
                go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity;
                var motor = go.GetComponent<Y2555.Robots.RobotMotor>();
                if (motor != null)
                {
                    if (motor.mode == Y2555.Robots.Locomotion.Hover) go.transform.position += Vector3.up * 1.6f;
                    motor.PoseRest();
                    var pistons = go.GetComponent<Y2555.Robots.RobotPistons>();
                    if (pistons != null) pistons.Apply();
                }
                var b = new Bounds(go.transform.position + Vector3.up, Vector3.one * 0.1f);
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) b.Encapsulate(r.bounds);
                float half = b.extents.x;
                go.transform.position += new Vector3(x + half - b.center.x, 0, 0);
                x += half * 2f + 0.5f;
                top = Mathf.Max(top, b.max.y);
                Forge.Log($"{name}: Höhe {b.max.y:F2} m, Breite {b.size.x:F2} m, Länge {b.size.z:F2} m");
            }
            float width = x;
            // breites Bild: die Reihe füllt es von Rand zu Rand
            const float fov = 16f, aspect = 3.2f;
            float halfH = Mathf.Atan(Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * aspect);
            float dist = Mathf.Max(width * 0.5f / Mathf.Tan(halfH), top * 1.25f / (2f * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad))) * 1.06f + 1f;
            Vector3 c = new Vector3(width * 0.5f - 0.4f, top * 0.47f, 0);
            var sp = SceneKit.Shot(root.transform, "Reihe", c + new Vector3(0f, top * 0.12f, dist), c, hour, fov);
            ScreenshotTool.Render(sp, 3200, 1000, $"Screenshots/Modelle/{Arg("-datei", "Reihe")}.png");
            Forge.Log("Größenvergleich gerendert");
        }
    }
}
