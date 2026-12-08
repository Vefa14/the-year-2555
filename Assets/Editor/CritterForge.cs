using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Y2555.Core;
using Y2555.Robots;
using Y2555.World;
using static Y2555.EditorTools.RobotKit;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Robotertiere (Hirsche aus Schrott, Maschinenvögel, Fische, Krabben) und kleine Umweltgeschichten:
    /// Roboter, die am Meer sitzen, eine Hecke pflegen, an einem Grab stehen.
    /// </summary>
    public static class CritterForge
    {
        public const string MeshFolder = "Assets/Game/Art/Meshes/Tiere";
        public const string PrefabFolder = "Assets/Game/Prefabs/Tiere";

        internal static GameObject Part(Transform parent, string model, string name, MeshBuilder mb, Paint paint, Vector3 pos = default, Quaternion? rot = null)
        {
            var go = Forge.Child(parent, name, pos, rot);
            var mesh = mb.ToMeshCompact($"{model} {name}", paint.mats, out var used);
            mesh = Forge.SaveMesh(mesh, MeshFolder, mesh.name);
            Forge.Render(go, mesh, used);
            return go;
        }

        internal static GameObject Glow(Transform parent, string model, string name, MeshBuilder mb, string mat, Vector3 pos = default)
        {
            var go = Forge.Child(parent, name, pos);
            var mesh = Forge.SaveMesh(mb.ToMesh($"{model} {name}"), MeshFolder, $"{model} {name}");
            Forge.Render(go, mesh, Forge.LoadMat(mat)).shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        internal static GameObject Finish(GameObject root, string name)
        {
            var prefab = Forge.SavePrefab(root, PrefabFolder, name);
            LibraryForge.Prefab(name, prefab);
            return prefab;
        }

        // ------------------------------------------------------------------ Hirsch

        static void BuildDeer(string name, int seed, bool stag)
        {
            var rng = new Rng(seed);
            // Lack in Fellfarben: rostbraun der Hirsch, heller die Kuh; darunter Stahl
            var paint = new Paint(stag ? "RoboRost" : "RoboKupfer", stag ? "RoboKupfer" : "RoboCreme", "RoboCreme", "RoboDunkel", "RoboGummi", "RoboStahl", "RoboLedCyan");
            var root = new GameObject(name);
            var c = root.AddComponent<Critter>();
            c.kind = CritterKind.Deer; c.speed = 1.5f; c.fleeSpeed = 11f; c.roam = 22f; c.legSwing = 30f;
            float k = stag ? 1.15f : 0.95f;
            c.bodyHeight = 1.05f * k;
            var body = Forge.Child(root.transform, "Leib", new Vector3(0, c.bodyHeight, 0));
            c.body = body.transform;
            // Rumpf aus zusammengesetzten Blechen: Brustkorb und Kruppe als Schalen mit aufgenieteten Platten, dazwischen offene Rippen
            var bm = New(rng.Value);
            bm.Wear(0.16f);
            bm.Sub(Main);
            bm.Sphere(new Vector3(0, 0.03f, 0.26f * k), new Vector3(0.19f, 0.25f, 0.34f) * k, 16, 10);
            bm.Sub(Second);
            bm.Sphere(new Vector3(0, 0.02f, -0.32f * k), new Vector3(0.17f, 0.21f, 0.28f) * k, 16, 10);
            // Schulter- und Keulenplatten, mit Schrauben
            for (int s = -1; s <= 1; s += 2)
            {
                bm.Sub(Second);
                bm.Push(); bm.Translate(s * 0.165f * k, 0.0f, 0.34f * k); bm.Rotate(0, s * 12f, s * -8f);
                bm.Box(Vector3.zero, new Vector3(0.05f, 0.3f, 0.24f) * k, 0.02f * k);
                bm.Pop();
                bm.Sub(Main);
                bm.Push(); bm.Translate(s * 0.15f * k, 0.0f, -0.34f * k); bm.Rotate(0, s * -10f, s * -8f);
                bm.Box(Vector3.zero, new Vector3(0.05f, 0.27f, 0.26f) * k, 0.02f * k);
                bm.Pop();
                for (int q = 0; q < 3; q++)
                {
                    Bolt(bm, new Vector3(s * 0.195f * k, (0.1f - q * 0.1f) * k, 0.43f * k), Vector3.right * s, 0.007f * k);
                    Bolt(bm, new Vector3(s * 0.178f * k, (0.09f - q * 0.09f) * k, -0.44f * k), Vector3.right * s, 0.007f * k);
                }
                // Blinker an der Flanke
                bm.Sub(Accent);
                bm.Box(new Vector3(s * 0.196f * k, 0.1f * k, 0.3f * k), new Vector3(0.008f, 0.03f * k, 0.16f * k), 0.003f);
            }
            // Rückgrat aus Wirbelplatten, Bauchleitung, offene Rippen in der Taille
            bm.Sub(Frame);
            bm.Tube(new List<Vector3> { new Vector3(0, 0.2f * k, 0.5f * k), new Vector3(0, 0.22f * k, 0f), new Vector3(0, 0.18f * k, -0.56f * k) }, 0.04f * k, 6, null, true);
            bm.Tube(new List<Vector3> { new Vector3(0, -0.13f * k, 0.2f * k), new Vector3(0, -0.07f * k, -0.05f * k), new Vector3(0, -0.11f * k, -0.3f * k) }, 0.05f * k, 6, null, true);
            for (int i = 0; i < 5; i++)
                for (int s = -1; s <= 1; s += 2)
                    bm.Tube(new List<Vector3> { new Vector3(0, 0.2f * k, (-0.16f + i * 0.07f) * k), new Vector3(s * 0.16f * k, 0.06f * k, (-0.16f + i * 0.07f) * k), new Vector3(s * 0.1f * k, -0.12f * k, (-0.15f + i * 0.07f) * k) }, 0.014f * k, 5, null, false);
            bm.Sub(Metal);
            for (int i = 0; i < 11; i++)
            {
                float z = Mathf.Lerp(0.5f, -0.56f, i / 10f) * k;
                float y = (0.245f - Mathf.Abs(i - 5) * 0.006f) * k;
                bm.Push(); bm.Translate(0, y, z); bm.Rotate(i < 5 ? -8f : 8f, 0, 0);
                bm.Box(Vector3.zero, new Vector3(0.05f, 0.05f, 0.07f) * k, 0.01f * k);
                bm.Pop();
            }
            // Brustlüfter, Bauchtank, Leitungen
            RobotParts.Face(bm, new Vector3(0, -0.02f * k, 0.6f * k), Vector3.forward, Vector3.up); RobotParts.Vent(bm, 0.14f * k, 0.12f * k, 4, k * 0.8f); bm.Pop();
            bm.Push(); bm.Translate(0, -0.2f * k, 0.12f * k); bm.Rotate(90f, 0, 0); RobotParts.Tank(bm, Vector3.zero, 0.05f * k, 0.3f * k, Accent); bm.Pop();
            RobotParts.Hose(bm, new Vector3(0.06f * k, 0.2f * k, 0.44f * k), new Vector3(0.05f * k, 0.2f * k, -0.2f * k), new Vector3(0.05f * k, 0.02f * k, 0), 0.012f * k);
            RobotParts.Hose(bm, new Vector3(-0.06f * k, 0.16f * k, 0.5f * k), new Vector3(-0.03f * k, 0.3f * k, 0.6f * k), new Vector3(0, 0, 0.03f * k), 0.01f * k, RobotKit.Copper);
            // Schwanz: kurzer Stummel mit Leuchtspitze
            bm.Sub(Frame);
            bm.Tube(new List<Vector3> { new Vector3(0, 0.14f * k, -0.58f * k), new Vector3(0, 0.2f * k, -0.66f * k), new Vector3(0, 0.16f * k, -0.74f * k) }, 0.02f * k, 6, t => 1f - t * 0.5f, true);
            bm.Sub(RobotKit.Led);
            bm.Sphere(new Vector3(0, 0.16f * k, -0.75f * k), Vector3.one * 0.016f * k, 8, 6);
            Part(body.transform, name, "Rumpf", bm, paint);
            // Hals: Rohr mit Wirbelringen und zwei Stellzylindern
            var neck = Forge.Child(body.transform, "Hals", new Vector3(0, 0.14f * k, 0.52f * k));
            var nm = New(rng.Value);
            nm.Sub(Frame);
            var neckPath = new List<Vector3> { Vector3.zero, new Vector3(0, 0.26f * k, 0.12f * k), new Vector3(0, 0.46f * k, 0.16f * k) };
            nm.Tube(neckPath, 0.05f * k, 8, t => 1f - t * 0.3f, true);
            nm.Sub(Metal);
            for (int i = 1; i < 7; i++)
            {
                float t = i / 7f;
                Vector3 p = t < 0.5f ? Vector3.Lerp(neckPath[0], neckPath[1], t * 2f) : Vector3.Lerp(neckPath[1], neckPath[2], t * 2f - 1f);
                RobotParts.Torus(nm, p, new Vector3(0, 1f, 0.35f).normalized, 0.058f * k * (1f - t * 0.28f), 0.011f * k, 12);
            }
            for (int s = -1; s <= 1; s += 2) RobotParts.Piston(nm, new Vector3(s * 0.05f * k, 0.02f * k, -0.03f * k), new Vector3(s * 0.04f * k, 0.4f * k, 0.1f * k), 0.012f * k, 0.45f);
            Cable(nm, new Vector3(0.03f, 0.04f, 0.04f), new Vector3(0.02f, 0.42f * k, 0.19f * k), 0.04f, 0.008f);
            Part(neck.transform, name, "Hals", nm, paint);
            var head = Forge.Child(neck.transform, "Kopf", new Vector3(0, 0.48f * k, 0.17f * k));
            c.head = head.transform;
            var hm = New(rng.Value);
            hm.Wear(0.16f);
            // Schädel: hinten breit, zur Schnauze verjüngt; Stirnplatte, Unterkiefer, Nüstern, Ohren
            hm.Sub(Main);
            hm.Box(new Vector3(0, 0, 0.06f * k), new Vector3(0.11f, 0.12f, 0.17f) * k, 0.035f * k);
            hm.Push(); hm.Translate(0, -0.012f * k, 0.2f * k); hm.Rotate(9f, 0, 0);
            hm.Box(Vector3.zero, new Vector3(0.075f, 0.075f, 0.16f) * k, 0.025f * k);
            hm.Pop();
            hm.Sub(Second);
            hm.Push(); hm.Translate(0, 0.058f * k, 0.09f * k); hm.Rotate(-6f, 0, 0);
            hm.Box(Vector3.zero, new Vector3(0.085f, 0.02f, 0.2f) * k, 0.008f * k);
            hm.Pop();
            hm.Box(new Vector3(0, -0.06f * k, 0.16f * k), new Vector3(0.06f, 0.025f, 0.2f) * k, 0.01f * k);          // Unterkiefer
            hm.Sub(Rubber);
            hm.Box(new Vector3(0, -0.02f * k, 0.286f * k), new Vector3(0.05f, 0.04f, 0.02f) * k, 0.008f * k);        // Nase
            hm.Sub(Frame);
            for (int s = -1; s <= 1; s += 2)
            {
                hm.Push(); hm.Translate(s * 0.056f * k, 0.018f * k, 0.12f * k); hm.Rotate(0, s * 90f, 0); hm.Rotate(90f, 0, 0);
                hm.Cylinder(Vector3.zero, 0.024f * k, 0.02f * k, 0.012f * k, 10);                                    // Augenfassung
                hm.Pop();
                Bolt(hm, new Vector3(s * 0.056f * k, 0.04f * k, 0.0f), Vector3.right * s, 0.006f * k);
            }
            hm.Sub(Accent);
            for (int s = -1; s <= 1; s += 2)
            {
                // Ohren: gewölbte Blechlöffel
                hm.Push(); hm.Translate(s * 0.06f * k, 0.06f * k, -0.01f); hm.Rotate(-20f, s * 30f, s * -34f);
                hm.Box(new Vector3(0, 0.06f * k, 0), new Vector3(0.012f, 0.12f * k, 0.05f * k), 0.004f);
                hm.Box(new Vector3(s * 0.008f * k, 0.065f * k, 0.022f * k), new Vector3(0.012f, 0.1f * k, 0.014f * k), 0.003f);
                hm.Pop();
            }
            if (stag)
            {
                // Geweih aus Bewehrungsstahl: Stange, Augspross, Mittelspross, Krone
                hm.Sub(Metal);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 b0 = new Vector3(s * 0.035f, 0.05f, 0.02f) * k, b1 = new Vector3(s * 0.18f, 0.26f, -0.07f) * k, b2 = new Vector3(s * 0.27f, 0.5f, 0.0f) * k, b3 = new Vector3(s * 0.24f, 0.66f, 0.1f) * k;
                    hm.Tube(new List<Vector3> { b0, Vector3.Lerp(b0, b1, 0.5f) + new Vector3(s * 0.03f, 0, -0.02f) * k, b1, Vector3.Lerp(b1, b2, 0.5f) + new Vector3(s * 0.03f, 0, -0.01f) * k, b2, b3 }, 0.02f * k, 6, t => 1f - t * 0.55f, true);
                    hm.Cylinder(b0 - Vector3.up * 0.005f * k, 0.03f * k, 0.026f * k, 0.02f * k, 8);                // Rose
                    hm.Tube(new List<Vector3> { Vector3.Lerp(b0, b1, 0.3f), Vector3.Lerp(b0, b1, 0.3f) + new Vector3(s * 0.04f, 0.06f, 0.14f) * k, Vector3.Lerp(b0, b1, 0.3f) + new Vector3(s * 0.05f, 0.14f, 0.18f) * k }, 0.012f * k, 5, t => 1f - t * 0.5f, true);
                    hm.Tube(new List<Vector3> { b1, b1 + new Vector3(s * 0.08f, 0.1f, 0.1f) * k, b1 + new Vector3(s * 0.1f, 0.2f, 0.13f) * k }, 0.012f * k, 5, t => 1f - t * 0.5f, true);
                    hm.Tube(new List<Vector3> { Vector3.Lerp(b1, b2, 0.55f), Vector3.Lerp(b1, b2, 0.55f) + new Vector3(s * 0.1f, 0.08f, -0.08f) * k, Vector3.Lerp(b1, b2, 0.55f) + new Vector3(s * 0.13f, 0.18f, -0.1f) * k }, 0.011f * k, 5, t => 1f - t * 0.5f, true);
                    hm.Tube(new List<Vector3> { b2, b2 + new Vector3(s * 0.06f, 0.1f, -0.06f) * k, b2 + new Vector3(s * 0.07f, 0.18f, -0.08f) * k }, 0.01f * k, 5, t => 1f - t * 0.5f, true);
                    hm.Tube(new List<Vector3> { b2, b2 + new Vector3(s * -0.07f, 0.1f, 0.02f) * k }, 0.009f * k, 5, t => 1f - t * 0.5f, true);
                }
            }
            Part(head.transform, name, "Schaedel", hm, paint);
            var em = new MeshBuilder();
            for (int s = -1; s <= 1; s += 2) em.Sphere(new Vector3(s * 0.058f * k, 0.018f * k, 0.12f * k), Vector3.one * 0.017f * k, 8, 6);
            Glow(head.transform, name, "Augen", em, "AugeCyan");
            // Beine: Keule mit Schale, Kniegelenk, schlanker Lauf, gespaltener Huf
            var legs = new List<Transform>();
            var knees = new List<Transform>();
            for (int i = 0; i < 4; i++)
            {
                float sx = i % 2 == 0 ? -1f : 1f, sz = i < 2 ? 1f : -1f;
                var hip = Forge.Child(body.transform, "Bein " + i, new Vector3(sx * 0.13f * k, -0.08f * k, sz * 0.36f * k));
                float len = c.bodyHeight - 0.08f * k;
                float upper = len * 0.46f, lower = len - upper;
                Vector3 kneePos = new Vector3(0, -upper, sz * -0.06f * k);
                var um = New(rng.Value);
                um.Wear(0.18f);
                Joint(um, Vector3.zero, 0.045f * k, 0.07f * k);
                um.Sub(Frame);
                um.Tube(new List<Vector3> { Vector3.zero, kneePos * 0.5f + new Vector3(0, 0, sz * 0.01f * k), kneePos }, 0.03f * k, 7, t => 1f - t * 0.3f, true);
                um.Sub(i < 2 ? Second : Main);
                um.Push(); um.Translate(kneePos * 0.42f + new Vector3(sx * 0.012f * k, 0, 0)); um.Rotate(Quaternion.FromToRotation(Vector3.down, kneePos.normalized));
                um.Box(Vector3.zero, new Vector3(0.05f, upper * 0.72f / k, 0.11f) * k, 0.02f * k);
                um.Pop();
                Bolt(um, kneePos * 0.2f + new Vector3(sx * 0.04f * k, 0, 0), Vector3.right * sx, 0.006f * k);
                Bolt(um, kneePos * 0.64f + new Vector3(sx * 0.04f * k, 0, 0), Vector3.right * sx, 0.006f * k);
                RobotParts.Piston(um, new Vector3(0, -0.02f * k, sz * -0.045f * k), kneePos + new Vector3(0, 0.05f * k, sz * -0.03f * k), 0.01f * k, 0.4f);
                Part(hip.transform, name, "Keule " + i, um, paint);
                var knee = Forge.Child(hip.transform, "Knie " + i, kneePos);
                var lm = New(rng.Value);
                Joint(lm, Vector3.zero, 0.034f * k, 0.056f * k);
                Vector3 hoof = new Vector3(0, -lower + 0.04f * k, sz * 0.06f * k);
                lm.Sub(Frame);
                lm.Tube(new List<Vector3> { Vector3.zero, hoof * 0.5f + new Vector3(0, 0, sz * -0.012f * k), hoof }, 0.021f * k, 7, t => 1f - t * 0.35f, true);
                lm.Sub(RobotKit.Chrome);
                lm.Tube(new List<Vector3> { hoof * 0.12f + new Vector3(sx * 0.012f * k, 0, sz * 0.022f * k), hoof * 0.8f + new Vector3(sx * 0.01f * k, 0, sz * 0.02f * k) }, 0.006f * k, 5, null, false);
                lm.Sub(Metal);
                lm.Sphere(hoof, Vector3.one * 0.024f * k, 8, 6);                                                   // Fesselgelenk
                lm.Sub(Rubber);
                for (int toe = -1; toe <= 1; toe += 2)
                {
                    lm.Push(); lm.Translate(hoof + new Vector3(toe * 0.014f * k, -0.022f * k, 0.014f * k)); lm.Rotate(18f, toe * 8f, 0);
                    lm.Box(Vector3.zero, new Vector3(0.022f, 0.04f, 0.05f) * k, 0.008f * k);
                    lm.Pop();
                }
                Part(knee.transform, name, "Lauf " + i, lm, paint);
                legs.Add(hip.transform);
                knees.Add(knee.transform);
            }
            c.knees = knees.ToArray();
            c.legs = legs.ToArray();
            var col = root.AddComponent<CapsuleCollider>();
            col.direction = 2; col.radius = 0.3f * k; col.height = 1.5f * k; col.center = new Vector3(0, c.bodyHeight, 0);
            Animal(root, 30f, c.bodyHeight + 0.3f);
            Finish(root, name);
        }

        /// <summary>Tiere sind Roboter ohne Gehirn: man kann sie treffen, sie melden nichts – aber ihr Tod zählt als Untat.</summary>
        internal static void Animal(GameObject root, float health, float eyeHeight)
        {
            var robot = RobotKit.Core(root, "TIER", RobotClass.Animal, health, eyeHeight);
            robot.isAnimal = true;
            var dmg = root.AddComponent<RobotDamage>();
            dmg.explodeOnDeath = false; dmg.debrisLife = 14f;
            Forge.SetLayerRecursive(root, LayerMask.NameToLayer("Roboter"));
        }

        public static void BuildAll()
        {
            BuildDeer("Hirsch", 311, true);
            BuildDeer("Hirschkuh", 312, false);
            // Vögel: dunkler Greif mit blauen Schwingen, heller Küstenvogel mit grauen
            CritterSmall.BuildBird("Vogel A", 321, new Paint("RoboDunkel", "RoboBlau", "RoboKupfer", "RoboDunkel", "RoboGummi", "RoboStahl"), "AugeGelb", 1f);
            CritterSmall.BuildBird("Vogel B", 322, new Paint("RoboWeiss", "RoboGrau", "RoboOrange", "RoboDunkel", "RoboGummi", "RoboStahl"), "AugeCyan", 0.82f);
            CritterSmall.BuildCrab("Krabbe", 331, new Paint("RoboRost", "RoboKupfer", "RoboOrange", "RoboDunkel", "RoboGummi", "RoboStahl"), "AugeGruen", 0.85f);
            CritterSmall.BuildFish("Fisch A", 341, new Paint("RoboBlau", "RoboStahl", "RoboTeal", "RoboDunkel", "RoboGummi", "RoboStahl"), "PilzCyan", 0.82f);
            CritterSmall.BuildFish("Fisch B", 342, new Paint("RoboOrange", "RoboWeiss", "RoboRot", "RoboDunkel", "RoboGummi", "RoboStahl"), "PilzCyan", 0.7f);
            AssetDatabase.SaveAssets();
            Forge.Log("Tiere gebaut");
        }

        // ------------------------------------------------------------------ Verteilung

        static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{name}.prefab");

        static GameObject Put(Transform group, string name, Vector3 pos, float yaw, int flock = 0, Vector3 flockHome = default)
        {
            var prefab = Load(name);
            if (prefab == null) { Forge.Fail("Tier fehlt: " + name); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            if (flock != 0)
            {
                // Schwarmtiere teilen Nummer und Mittelpunkt: sie ziehen gemeinsam
                var cr = go.GetComponent<Critter>();
                cr.flock = flock; cr.flockHome = flockHome;
            }
            return go;
        }

        public static void BuildTile(SectionContext ctx)
        {
            var plan = CityPlan.Get();
            Transform group = null;
            int deer = 0, birds = 0, crabs = 0, fish = 0;
            const float cell = 128f;
            for (float z = ctx.rect.yMin + cell * 0.5f; z < ctx.rect.yMax; z += cell)
            for (float x = ctx.rect.xMin + cell * 0.5f; x < ctx.rect.xMax; x += cell)
            {
                var rng = new Rng(Mathf.RoundToInt(x) * 7129 + Mathf.RoundToInt(z) * 9173 + 61);
                Vector2 c = new Vector2(x + rng.Range(-50f, 50f), z + rng.Range(-50f, 50f));
                if (!ctx.Contains(c)) continue;
                var reg = WorldMap.Regions(c.x, c.y);
                float host = WorldMap.Hostility(c.x, c.y);
                float h = WorldMap.Height(c.x, c.y);
                if (group == null) group = ctx.Group("Tiere");

                // Vogelschwärme fast überall, wo kein Krieg herrscht
                if (host < 0.6f && h > 1f && rng.Chance(reg.dunes > 0.5f ? 0.12f : 0.34f))
                {
                    int n = rng.Range(4, 9);
                    // an der Küste die hellen Küstenvögel, im Land die dunklen Greife
                    string kind = rng.Chance(reg.coast > 0.4f ? 0.85f : 0.3f) ? "Vogel B" : "Vogel A";
                    int id = Mathf.RoundToInt(x) * 31 + Mathf.RoundToInt(z) * 17 + 1;
                    Vector3 mid = WorldMap.OnGround(c, 14f);
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 p = c + rng.InCircle * 7f;
                        if (Put(group, kind, WorldMap.OnGround(p, rng.Range(10f, 18f)), rng.Range(0f, 360f), id, mid) != null) birds++;
                    }
                }
                // Hirsche im Wald und im Hochland, in kleinen Rudeln
                if (host < 0.3f && h > 2f && (reg.whisperwood > 0.55f || reg.highlands > 0.6f) && WorldMap.Normal(c.x, c.y).y > 0.9f && rng.Chance(0.3f))
                {
                    int n = rng.Range(2, 6);
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 p = c + rng.InCircle * 11f;
                        if (WorldMap.Height(p.x, p.y) < 1.5f) continue;
                        if (Put(group, i == 0 ? "Hirsch" : "Hirschkuh", WorldMap.OnGround(p), rng.Range(0f, 360f)) != null) deer++;
                    }
                }
                // Krabben am Strand
                if (reg.coast > 0.5f && h > 0.2f && h < 2.6f && rng.Chance(0.7f))
                {
                    int n = rng.Range(3, 8);
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 p = c + rng.InCircle * 14f;
                        float ph = WorldMap.Height(p.x, p.y);
                        if (ph < 0.1f || ph > 2.4f) continue;
                        if (Put(group, "Krabbe", WorldMap.OnGround(p), rng.Range(0f, 360f)) != null) crabs++;
                    }
                }
                // Fische im flachen Wasser der Küste
                if (reg.coast > 0.4f && h < -1.6f && h > -9f && rng.Chance(0.6f))
                {
                    int n = rng.Range(5, 11);
                    string kind = rng.Chance(0.5f) ? "Fisch A" : "Fisch B";
                    int id = Mathf.RoundToInt(x) * 29 + Mathf.RoundToInt(z) * 13 + 2;
                    Vector3 mid = new Vector3(c.x, WorldMap.SeaLevel - 0.9f, c.y);
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 p = c + rng.InCircle * 4.5f;
                        if (WorldMap.Height(p.x, p.y) > -1.2f) continue;
                        if (Put(group, kind, new Vector3(p.x, WorldMap.SeaLevel - rng.Range(0.5f, 1.3f), p.y), rng.Range(0f, 360f), id, mid) != null) fish++;
                    }
                }
            }
            // Fische im Stausee
            if (ctx.Contains(WorldMap.LakeCenter))
            {
                var rng = new Rng(4242);
                if (group == null) group = ctx.Group("Tiere");
                // vier Schwärme im Stausee
                for (int school = 0; school < 4; school++)
                {
                    Vector2 sc = WorldMap.LakeCenter + rng.InCircle * 48f;
                    if (WorldMap.Height(sc.x, sc.y) > WorldMap.LakeLevel - 3f) continue;
                    Vector3 mid = new Vector3(sc.x, WorldMap.LakeLevel - 0.9f, sc.y);
                    for (int i = 0; i < 8; i++)
                    {
                        Vector2 p = sc + rng.InCircle * 4.5f;
                        if (WorldMap.Height(p.x, p.y) > WorldMap.LakeLevel - 2f) continue;
                        if (Put(group, school % 2 == 0 ? "Fisch A" : "Fisch B", new Vector3(p.x, WorldMap.LakeLevel - rng.Range(0.5f, 1.2f), p.y), rng.Range(0f, 360f), 9000 + school, mid) != null) fish++;
                    }
                }
            }
            BuildStories(ctx, ref group);
            if (deer + birds + crabs + fish > 0) Forge.Log($"Abschnitt {ctx.tx},{ctx.tz}: {deer} Hirsche, {birds} Vögel, {crabs} Krabben, {fish} Fische");
        }

        // ------------------------------------------------------------------ Umweltgeschichten

        /// <summary>Stellt einen Arbeiter still an einen Ort: Er bleibt dort, schaut, lebt sein kleines Leben.</summary>
        static GameObject Still(Transform group, string prefabName, Vector3 pos, float yaw, float headPitch = 0f)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{RobotKit.PrefabFolder}/{prefabName}.prefab");
            if (prefab == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            var brain = go.GetComponent<RobotBrain>();
            if (brain != null) { brain.routine = Routine.Sentry; brain.homeRadius = 0.5f; }
            var robot = go.GetComponent<Robot>();
            if (robot != null) robot.groupId = 50000 + Mathf.Abs(Mathf.RoundToInt(pos.x * 3f + pos.z * 7f)) % 9000;
            return go;
        }

        static void Bench(MeshBuilder wood, MeshBuilder steel, Vector3 pos, float yaw)
        {
            wood.Push(); wood.Translate(pos); wood.Rotate(0, yaw, 0);
            steel.Push(); steel.Translate(pos); steel.Rotate(0, yaw, 0);
            for (int i = 0; i < 4; i++) wood.Box(new Vector3(0, 0.46f, -0.17f + i * 0.115f), new Vector3(1.8f, 0.035f, 0.1f), 0.008f);
            for (int i = 0; i < 3; i++) { wood.Push(); wood.Translate(0, 0.62f + i * 0.13f, -0.26f - i * 0.03f); wood.Rotate(-12f, 0, 0); wood.Box(Vector3.zero, new Vector3(1.8f, 0.1f, 0.03f), 0.008f); wood.Pop(); }
            for (int s = -1; s <= 1; s += 2)
            {
                steel.Box(new Vector3(s * 0.8f, 0.22f, 0), new Vector3(0.05f, 0.44f, 0.46f), 0.01f);
                steel.Box(new Vector3(s * 0.8f, 0.66f, -0.27f), new Vector3(0.05f, 0.5f, 0.05f), 0.01f);
                steel.Box(new Vector3(s * 0.8f, 0.62f, 0f), new Vector3(0.05f, 0.04f, 0.5f), 0.01f);
            }
            wood.Pop(); steel.Pop();
        }

        static void BuildStories(SectionContext ctx, ref Transform group)
        {
            var wood = new MeshBuilder(); wood.color = new Color(0.2f, 1f, 0.5f, 0.3f);
            var steel = new MeshBuilder(); steel.color = new Color(0.2f, 1f, 0.6f, 0.2f);
            var leaf = new MeshBuilder();
            var stone = new MeshBuilder(); stone.color = new Color(0.2f, 1f, 0.6f, 0.5f);
            var lamp = new MeshBuilder();
            Transform props = null;
            Transform Props() => props != null ? props : (props = ctx.Group("Geschichten"));
            if (group == null) group = ctx.Group("Tiere");

            // 1. Bank am Meer: zwei Roboter sitzen nebeneinander und schauen aufs Wasser
            Vector2 benchSite = WorldMap.LighthouseSite + new Vector2(38f, -64f);
            if (ctx.Contains(benchSite))
            {
                // Blick aufs Meer: in Richtung des Geländegefälles
                Vector2 g = new Vector2(WorldMap.Height(benchSite.x + 10f, benchSite.y) - WorldMap.Height(benchSite.x - 10f, benchSite.y), WorldMap.Height(benchSite.x, benchSite.y + 10f) - WorldMap.Height(benchSite.x, benchSite.y - 10f));
                float yaw = Mathf.Atan2(-g.x, -g.y) * Mathf.Rad2Deg;
                Vector3 p = WorldMap.OnGround(benchSite);
                Bench(wood, steel, p, yaw);
                Quaternion q = Quaternion.Euler(0, yaw, 0);
                Still(group, "Sammler B", p + q * new Vector3(-0.42f, 0.02f, 0.5f), yaw);
                Still(group, "Kehrer B", p + q * new Vector3(0.48f, 0.02f, 0.5f), yaw + 6f);
                lamp.Cylinder(p + q * new Vector3(1.5f, 0f, -0.2f) + Vector3.up * 2.6f, 0.12f, 0.18f, 0.22f, 8);
                steel.Cylinder(p + q * new Vector3(1.5f, 0f, -0.2f), 0.05f, 0.04f, 2.6f, 6);
            }

            // 2. Der Gärtner und seine Hecke: seit dreihundert Jahren schneidet er dieselbe Form
            Vector2 hedgeSite = new Vector2(-168f, 96f);
            if (ctx.Contains(hedgeSite))
            {
                var plan = CityPlan.Get();
                Vector2 hs = hedgeSite;
                for (int i = 0; i < 40 && plan.LotAt(hs.x, hs.y, 6f) != null; i++) hs += new Vector2(7f, 3f);
                Vector3 p = WorldMap.OnGround(hs);
                var rng = new Rng(9911);
                // Hecke in Gestalt eines Menschen mit ausgebreiteten Armen
                leaf.color = new Color(0.3f, 0.8f, 0.5f, 0.2f);
                BuildingForge.Canopy(leaf, p + new Vector3(0, 1.0f, 0), 0.75f, 46, ref rng, 1.3f, 0, 0.5f);
                BuildingForge.Canopy(leaf, p + new Vector3(0, 2.1f, 0), 0.6f, 30, ref rng, 1.1f, 0, 0.45f);
                BuildingForge.Canopy(leaf, p + new Vector3(0, 3.0f, 0), 0.4f, 20, ref rng, 1f, 0, 0.36f);
                for (int s = -1; s <= 1; s += 2) BuildingForge.Canopy(leaf, p + new Vector3(s * 1.0f, 2.2f, 0), 0.5f, 22, ref rng, 0.5f, 0, 0.36f);
                stone.Cylinder(p + Vector3.down * 0.1f, 1.5f, 1.35f, 0.3f, 16);
                Still(group, "Gaertner A", p + new Vector3(1.9f, 0, 1.4f), -126f);
                // abgeschnittene Zweige am Boden
                for (int i = 0; i < 7; i++) { float a = rng.Range(0f, 6.28f); BuildingForge.Canopy(leaf, p + new Vector3(Mathf.Cos(a) * 2.2f, 0.1f, Mathf.Sin(a) * 2.2f), 0.3f, 3, ref rng, 0.2f, 0, 0.3f); }
            }

            // 3. Das Grab: ein Roboter steht vor einem Haufen aufgeschichteter Teile, ein Auge darauf brennt noch
            Vector2 graveSite = WorldMap.ClearingSite + new Vector2(-70f, 48f);
            if (ctx.Contains(graveSite))
            {
                Vector3 p = WorldMap.OnGround(graveSite);
                var rng = new Rng(9922);
                for (int i = 0; i < 14; i++)
                {
                    float t = i / 13f;
                    stone.Sphere(p + new Vector3(rng.Range(-0.9f, 0.9f) * (1f - t), t * 0.9f, rng.Range(-0.6f, 0.6f) * (1f - t)), new Vector3(rng.Range(0.25f, 0.45f), rng.Range(0.16f, 0.3f), rng.Range(0.25f, 0.42f)), 7, 5);
                }
                steel.Push(); steel.Translate(p + new Vector3(0, 1.0f, 0)); steel.Rotate(8f, 20f, 14f);
                steel.Box(Vector3.zero, new Vector3(0.34f, 0.3f, 0.3f), 0.06f);
                steel.Cylinder(new Vector3(0.1f, 0.14f, 0), 0.008f, 0.004f, 0.4f, 4);
                steel.Pop();
                lamp.Sphere(p + new Vector3(0.06f, 1.03f, 0.16f), Vector3.one * 0.05f, 8, 6);
                Still(group, "Flicker C", p + new Vector3(0.3f, 0, 2.1f), 188f);
                // Blumen aus Drahtresten
                for (int i = 0; i < 6; i++) { float a = rng.Range(0f, 6.28f); steel.Cylinder(p + new Vector3(Mathf.Cos(a) * 1.3f, 0, Mathf.Sin(a) * 1.3f), 0.01f, 0.006f, rng.Range(0.3f, 0.5f), 4); }
            }

            // 4. Schach an der Funkstation: zwei Träger sitzen sich an einem Tisch gegenüber
            Vector2 chessSite = WorldMap.RadioSite + new Vector2(-16f, 14f);
            if (ctx.Contains(chessSite))
            {
                Vector3 p = WorldMap.OnGround(chessSite);
                steel.Cylinder(p, 0.07f, 0.07f, 0.7f, 6);
                wood.Box(p + Vector3.up * 0.72f, new Vector3(0.9f, 0.05f, 0.9f), 0.01f);
                var rng = new Rng(9933);
                for (int i = 0; i < 9; i++) steel.Cylinder(p + new Vector3(rng.Range(-0.32f, 0.32f), 0.745f, rng.Range(-0.32f, 0.32f)), 0.03f, 0.018f, rng.Range(0.06f, 0.13f), 6);
                Still(group, "Traeger A", p + new Vector3(-1.35f, 0, 0), 90f);
                Still(group, "Flicker B", p + new Vector3(1.35f, 0, 0), -90f);
            }

            // 5. Der Maler: ein Reiniger, der die Wand nicht säubert, sondern ein Fenster darauf gemalt hat
            Vector2 paintSite = new Vector2(86f, -148f);
            if (ctx.Contains(paintSite))
            {
                var plan = CityPlan.Get();
                Vector2 ps = paintSite;
                for (int i = 0; i < 40 && plan.LotAt(ps.x, ps.y, 4f) != null; i++) ps += new Vector2(5f, 4f);
                Vector3 p = WorldMap.OnGround(ps);
                stone.Box(p + new Vector3(0, 1.5f, -1.6f), new Vector3(4.2f, 3f, 0.35f), 0.06f);
                lamp.Box(p + new Vector3(0, 1.7f, -1.41f), new Vector3(1.5f, 1.3f, 0.02f));
                wood.Box(p + new Vector3(0, 1.7f, -1.4f), new Vector3(1.7f, 0.08f, 0.04f));
                wood.Box(p + new Vector3(0, 1.7f, -1.4f), new Vector3(0.08f, 1.5f, 0.04f));
                wood.Box(p + new Vector3(0, 2.42f, -1.4f), new Vector3(1.74f, 0.1f, 0.05f));
                wood.Box(p + new Vector3(0, 0.98f, -1.4f), new Vector3(1.94f, 0.1f, 0.1f));
                Still(group, "Kehrer A", p + new Vector3(0.4f, 0, 0.4f), 180f);
            }

            // 6. Der Angler am Stausee: seit Jahrhunderten hängt die Schnur im Wasser
            {
                Vector2 dirUp = WorldMap.DamUpstream.normalized, across = new Vector2(-dirUp.y, dirUp.x);
                Vector2 shore = WorldMap.LakeCenter;
                bool found = false;
                for (float t = 0f; t < 300f; t += 2f)
                {
                    Vector2 q = WorldMap.LakeCenter + across * t;
                    if (WorldMap.Height(q.x, q.y) > WorldMap.LakeLevel + 0.5f) { shore = q; found = true; break; }
                }
                if (found && ctx.Contains(shore))
                {
                    Vector3 p = WorldMap.OnGround(shore);
                    float yaw = Mathf.Atan2(-across.x, -across.y) * Mathf.Rad2Deg;
                    Still(group, "Sammler B", p, yaw);
                    Vector3 toLake = new Vector3(-across.x, 0, -across.y);
                    Vector3 hand = p + Vector3.up * 0.9f + toLake * 0.3f, tip = p + Vector3.up * 2.6f + toLake * 3.6f;
                    steel.Tube(new List<Vector3> { hand, Vector3.Lerp(hand, tip, 0.5f) + Vector3.up * 0.25f, tip }, 0.022f, 5, t => 1f - t * 0.6f, false);
                    steel.Tube(new List<Vector3> { tip, new Vector3(tip.x, WorldMap.LakeLevel + 0.05f, tip.z) + toLake * 0.4f }, 0.006f, 3, null, false);
                    lamp.Sphere(new Vector3(tip.x, WorldMap.LakeLevel + 0.1f, tip.z) + toLake * 0.4f, Vector3.one * 0.07f, 6, 5);     // Schwimmer
                    // ein Eimer, leer
                    steel.Cylinder(p + new Vector3(across.x, 0, across.y) * 0.8f, 0.16f, 0.2f, 0.3f, 8, true, false);
                }
            }

            // 7. Die Warteschlange vor dem Frachterwrack: fünf Sammler stehen an, als würde gleich jemand aufmachen
            Vector2 queueSite = WorldMap.FreighterSite + new Vector2(-70f, -96f);
            if (ctx.Contains(queueSite))
            {
                Vector2 dir = (WorldMap.FreighterSite - queueSite).normalized;
                float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                string[] who = { "Sammler A", "Sammler D", "Sammler C", "Sammler B", "Sammler A" };
                for (int i = 0; i < who.Length; i++)
                    Still(group, who[i], WorldMap.OnGround(queueSite - dir * i * 1.7f + new Vector2(dir.y, -dir.x) * ((i * 37 % 5) - 2) * 0.08f), yaw + ((i * 53) % 9 - 4));
                // ein Pfosten mit Kette, wie vor einem Schalter
                Vector3 post = WorldMap.OnGround(queueSite + dir * 1.6f);
                steel.Cylinder(post, 0.05f, 0.05f, 1.1f, 6);
                steel.Cylinder(post + new Vector3(dir.y, 0, -dir.x) * 2.2f, 0.05f, 0.05f, 1.1f, 6);
                steel.Tube(new List<Vector3> { post + Vector3.up * 1.05f, post + new Vector3(dir.y, 0, -dir.x) * 1.1f + Vector3.up * 0.8f, post + new Vector3(dir.y, 0, -dir.x) * 2.2f + Vector3.up * 1.05f }, 0.015f, 4, null, false);
            }

            // 8. Das Windspiel in der Wüste: ein Reparaturbot hat aus Schrott etwas gebaut, das klingt
            Vector2 chimeSite = WorldMap.SolarFieldSite + new Vector2(150f, 70f);
            if (ctx.Contains(chimeSite))
            {
                Vector3 p = WorldMap.OnGround(chimeSite);
                var rng = new Rng(9944);
                steel.Cylinder(p, 0.12f, 0.07f, 6.4f, 7);
                for (int a = 0; a < 5; a++)
                {
                    float ang = a * Mathf.PI * 2f / 5f;
                    Vector3 arm = p + Vector3.up * (6.2f - a * 0.5f) + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * (1.2f + a * 0.25f);
                    steel.Tube(new List<Vector3> { p + Vector3.up * (6.2f - a * 0.5f), arm }, 0.03f, 5, null, false);
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3 top = Vector3.Lerp(p + Vector3.up * (6.2f - a * 0.5f), arm, 0.45f + k * 0.27f);
                        float len = rng.Range(0.5f, 1.5f);
                        steel.Tube(new List<Vector3> { top, top + Vector3.down * 0.4f }, 0.006f, 3, null, false);
                        steel.Cylinder(top + Vector3.down * (0.4f + len), rng.Range(0.025f, 0.05f), rng.Range(0.025f, 0.05f), len, 6);
                    }
                }
                Still(group, "Flicker A", p + new Vector3(2.4f, 0, 1.2f), -116f);
            }

            void Emit(string name, MeshBuilder mb, string mat, bool collider, bool shadows = true)
            {
                if (mb.VertexCount == 0) return;
                var go = Forge.Child(Props(), name);
                var mesh = ctx.Keep(mb.ToMesh($"{name} {ctx.tx} {ctx.tz}"));
                var mr = Forge.Render(go, mesh, Forge.LoadMat(mat));
                if (!shadows) mr.shadowCastingMode = ShadowCastingMode.Off;
                if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
                go.layer = ctx.worldLayer;
            }
            Emit("Holz", wood, "Holz", true);
            Emit("Gestell", steel, "Rost", true);
            Emit("Hecke", leaf, "LaubFest", false);
            Emit("Stein", stone, "Beton", true);
            Emit("Lichter", lamp, "LichtWarm", false, false);
        }
    }
}
