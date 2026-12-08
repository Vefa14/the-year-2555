using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Y2555.Capsules;
using Y2555.Core;
using Y2555.Minimap;
using Y2555.Robots;
using Y2555.Vehicles;
using Y2555.World;
using static Y2555.EditorTools.RobotKit;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Holo- und Nano-Kapseln: die Kapseln selbst (zum Aufheben und Werfen) und was aus ihnen entsteht –
    /// THUNDERHEAD (Maschinengewehr mit Sitz), AEGIS (Schildwand), HORNET (Selbstschussanlage), das Nano-Fahrzeug.
    /// </summary>
    public static class CapsuleForge
    {
        public const string MeshFolder = "Assets/Game/Art/Meshes/Kapseln";
        public const string PrefabFolder = "Assets/Game/Prefabs/Kapseln";

        static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }

        // ------------------------------------------------------------------ Helfer

        static GameObject Part(Transform parent, string model, string name, MeshBuilder mb, Paint paint, Vector3 pos = default, Quaternion? rot = null, bool shadows = true)
        {
            var go = Forge.Child(parent, name, pos, rot);
            var mesh = mb.ToMeshCompact($"{model} {name}", paint.mats, out var used);
            mesh = Forge.SaveMesh(mesh, MeshFolder, mesh.name);
            var mr = Forge.Render(go, mesh, used);
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        static GameObject Simple(Transform parent, string model, string name, MeshBuilder mb, Material mat, Vector3 pos = default, Quaternion? rot = null)
        {
            var go = Forge.Child(parent, name, pos, rot);
            var mesh = mb.ToMesh($"{model} {name}");
            mesh = Forge.SaveMesh(mesh, MeshFolder, mesh.name);
            var mr = Forge.Render(go, mesh, mat);
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        /// <summary>Zylinder entlang +Z ab dem Punkt p.</summary>
        static void Rod(MeshBuilder mb, Vector3 p, float r0, float r1, float length, int segments = 10, bool caps = true)
        {
            mb.Push(); mb.Translate(p); mb.Rotate(90f, 0, 0);
            mb.Cylinder(Vector3.zero, r0, r1, length, segments, caps, caps);
            mb.Pop();
        }

        /// <summary>Zylinder quer (entlang X), mittig um p.</summary>
        static void Axle(MeshBuilder mb, Vector3 p, float r, float length, int segments = 10)
        {
            mb.Push(); mb.Translate(p); mb.Rotate(0, 0, 90f);
            mb.Cylinder(new Vector3(0, -length * 0.5f, 0), r, r, length, segments);
            mb.Pop();
        }

        static List<Vector2> Pill(float radius, float length, int steps = 5)
        {
            var p = new List<Vector2>();
            float half = length * 0.5f - radius;
            for (int i = 0; i <= steps; i++) { float a = (-90f + 90f * i / steps) * Mathf.Deg2Rad; p.Add(new Vector2(Mathf.Cos(a) * radius, -half + Mathf.Sin(a) * radius)); }
            for (int i = 0; i <= steps; i++) { float a = 90f * i / steps * Mathf.Deg2Rad; p.Add(new Vector2(Mathf.Cos(a) * radius, half + Mathf.Sin(a) * radius)); }
            return p;
        }

        /// <summary>Frisch materialisiert: keine abgewetzten Kanten, kein Schmutz.</summary>
        static MeshBuilder Fresh(float seed)
        {
            var mb = New(seed);
            mb.color = new Color(0.02f, 1f, 0.04f, 0f);
            return mb;
        }

        static GameObject Finish(GameObject root, string name)
        {
            var prefab = Forge.SavePrefab(root, PrefabFolder, name);
            LibraryForge.Prefab(name, prefab);
            return prefab;
        }

        // ------------------------------------------------------------------ Werkstoffe

        static Material Structure(string name, Color baseCol, Color second, float metallic, float smooth, float rust, float dirt, float panel, float panelStrength, float detailScale = 1.6f, float bump = 0.45f)
        {
            return Forge.Mat(name, "Y2555/Structure", m =>
            {
                m.SetColor("_BaseColor", baseCol);
                m.SetColor("_SecondColor", second);
                m.SetFloat("_Metallic", metallic);
                m.SetFloat("_Smoothness", smooth);
                m.SetFloat("_RustAmount", rust);
                m.SetFloat("_MossAmount", 0f);
                m.SetFloat("_DirtAmount", dirt);
                m.SetFloat("_PanelSize", panel);
                m.SetFloat("_PanelStrength", panelStrength);
                m.SetFloat("_DetailScale", detailScale);
                m.SetFloat("_BumpStrength", bump);
                m.SetFloat("_ObjectSpace", 1f);
                m.EnableKeyword("_OBJECT_SPACE");
                m.SetColor("_EmissionColor", Color.black);
            });
        }

        static Material GlowMat(string name, Color color, float intensity, float rim = 0.6f, float pulse = 0f, float pulseSpeed = 2f)
        {
            return Forge.Mat(name, "Y2555/Glow", m =>
            {
                m.SetColor("_Color", color);
                m.SetFloat("_Intensity", intensity);
                m.SetFloat("_Rim", rim);
                m.SetFloat("_Pulse", pulse);
                m.SetFloat("_Flicker", 0f);
                m.SetFloat("_PulseSpeed", pulseSpeed);
            });
        }

        public static void BuildMaterials()
        {
            Forge.Mat("HoloAufbau", "Y2555/Holo", m =>
            {
                m.SetTexture("_MainTex", null);
                m.SetFloat("_Pattern", 0f);
                m.SetColor("_Color", new Color(0.035f, 0.3f, 0.44f));
                m.SetColor("_Color2", new Color(0.035f, 0.3f, 0.44f));
                m.SetFloat("_ScanDensity", 14f);
                m.SetFloat("_Flicker", 0.25f);
                m.SetFloat("_Glitch", 0.2f);
                m.SetFloat("_Fresnel", 2.2f);
                m.SetFloat("_BuildWorld", 1f);
                m.SetFloat("_Build", 0f);
                m.SetFloat("_BuildHeight", 2f);
                m.SetFloat("_Crack", 0f);
            });
            Forge.Mat("AegisSchild", "Y2555/Holo", m =>
            {
                m.SetFloat("_Pattern", 0f);
                m.SetTexture("_MainTex", null);
                m.SetColor("_Color", new Color(0.07f, 0.55f, 0.85f));
                m.SetColor("_Color2", new Color(0.07f, 0.55f, 0.85f));
                m.SetFloat("_Hex", 2.7f);
                m.SetFloat("_Fresnel", 0.35f);
                m.SetFloat("_Glitch", 0.02f);
                m.SetFloat("_Flicker", 0.05f);
                m.SetFloat("_ScanDensity", 22f);
                m.SetFloat("_BuildWorld", 0f);
                m.SetFloat("_Build", 1f);
                m.SetFloat("_BuildHeight", 50f);
                m.SetFloat("_Crack", 0f);
                m.SetFloat("_CrackScale", 1.7f);
            });
            // frisch materialisierte Technik: sauber, ohne Rost
            Structure("HoloStahl", Hex("2a2e34"), Hex("1e2126"), 0.85f, 0.5f, 0f, 0.08f, 0.12f, 0.35f);
            Structure("HoloLack", Hex("6b705f"), Hex("5c6152"), 0.3f, 0.42f, 0f, 0.12f, 0.3f, 0.3f);
            Structure("HoloHell", Hex("d6d4cc"), Hex("bdbbb3"), 0.3f, 0.55f, 0f, 0.1f, 0.2f, 0.35f);
            Structure("HoloAkzent", Hex("d4691a"), Hex("b85a18"), 0.3f, 0.5f, 0f, 0.05f, 0.2f, 0.3f);
            Structure("HoloGelb", Hex("d2a31e"), Hex("b88f1c"), 0.3f, 0.5f, 0f, 0.05f, 0.2f, 0.3f);
            Structure("HoloTeal", Hex("1f8f96"), Hex("1a777d"), 0.35f, 0.5f, 0f, 0.05f, 0.2f, 0.3f);
            Structure("HoloBlank", Hex("9a9ea4"), Hex("7c8088"), 0.9f, 0.62f, 0f, 0.05f, 0.3f, 0.3f);
            GlowMat("KapselGlimmen", new Color(0.15f, 0.95f, 1f), 2.2f, 0.3f, 0.4f, 2.5f);
            GlowMat("KapselRing", new Color(0.15f, 0.95f, 1f), 0.7f, 0f, 0.5f, 2.5f);
            Structure("Nanomasse", Hex("0e1114"), Hex("16323a"), 0.95f, 0.8f, 0f, 0f, 0.045f, 1f);
            Structure("NanoLack", Hex("20252b"), Hex("14181c"), 0.85f, 0.62f, 0f, 0.1f, 0.24f, 0.5f);
            Structure("KapselSchale", Hex("dcdad2"), Hex("bdbcb4"), 0.35f, 0.62f, 0.05f, 0.25f, 0.08f, 0.5f, 3f);
            GlowMat("LaufGlut", new Color(1f, 0.26f, 0.05f), 0f, 0f);
            Forge.Mat("NanoGlas", "Y2555/Glass", m => { m.SetColor("_Color", new Color(0.12f, 0.32f, 0.42f, 0.38f)); m.SetColor("_Inner", new Color(0.08f, 0.4f, 0.5f) * 0.8f); m.SetFloat("_Facet", 0.04f); m.SetFloat("_Fresnel", 1.3f); });
            GlowMat("NanoNaht", new Color(0.3f, 0.9f, 1f), 1.3f, 0.2f, 0.6f, 1.2f);
            var lib = LibraryForge.Get();
            lib.SetMaterial("HoloAufbau", Forge.LoadMat("HoloAufbau"));
            lib.SetMaterial("Nanomasse", Forge.LoadMat("Nanomasse"));
            EditorUtility.SetDirty(lib);
        }

        // ------------------------------------------------------------------ Kapseln

        static void CapsuleModel(Transform parent, string model, string accent)
        {
            var paint = new Paint("KapselSchale", "RoboDunkel", accent);
            var mb = Fresh(0.37f);
            mb.Sub(Main);
            mb.Lathe(Pill(0.062f, 0.3f), 14);
            mb.Sub(Frame);
            mb.Cylinder(new Vector3(0, -0.035f, 0), 0.0635f, 0.0635f, 0.07f, 14, false, false);
            mb.Sub(Accent);
            mb.Cylinder(new Vector3(0, 0.06f, 0), 0.0642f, 0.0642f, 0.022f, 14, false, false);
            mb.Cylinder(new Vector3(0, -0.082f, 0), 0.0642f, 0.0642f, 0.022f, 14, false, false);
            mb.Sub(Metal);
            mb.Cylinder(new Vector3(0, 0.146f, 0), 0.02f, 0.016f, 0.012f, 8);
            mb.Cylinder(new Vector3(0, -0.158f, 0), 0.016f, 0.02f, 0.012f, 8);
            for (int i = 0; i < 4; i++)
            {
                float a = (i * 90f + 45f) * Mathf.Deg2Rad;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Bolt(mb, d * 0.063f + Vector3.up * 0.1f, d, 0.006f);
            }
            Part(parent, model, "Schale", mb, paint);
            var g = new MeshBuilder();
            g.Cylinder(new Vector3(0, -0.012f, 0), 0.0655f, 0.0655f, 0.024f, 14, false, false);
            Simple(parent, model, "Glimmen", g, Forge.LoadMat("KapselGlimmen"));
        }

        static void BuildPickup(string name, CapsuleKind kind, string accent)
        {
            var root = new GameObject(name);
            var pickup = root.AddComponent<CapsulePickup>();
            pickup.kind = kind;
            if (kind == CapsuleKind.Nano)
            {
                // sieht aus wie ein Stein – nur eine haarfeine Naht verrät ihn
                var stone = new MeshBuilder();
                stone.Sphere(Vector3.zero, new Vector3(0.12f, 0.078f, 0.15f), 12, 8);
                for (int i = 0; i < stone.positions.Count; i++)
                {
                    Vector3 p = stone.positions[i];
                    float n = Mathf.PerlinNoise(p.x * 14f + 3.1f, p.z * 14f + 7.7f) + Mathf.PerlinNoise(p.y * 22f + 1.3f, p.x * 22f) * 0.5f;
                    stone.positions[i] = p * (0.82f + n * 0.26f);
                }
                var vis = Simple(root.transform, name, "Stein", stone, Forge.LoadMat("FelsDunkel"), new Vector3(0, 0.05f, 0));
                vis.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
                var seam = new MeshBuilder();
                seam.Box(new Vector3(0.005f, 0.074f, 0.01f), new Vector3(0.11f, 0.003f, 0.004f));
                seam.Box(new Vector3(0.05f, 0.07f, 0.035f), new Vector3(0.004f, 0.003f, 0.05f));
                Simple(vis.transform, name, "Naht", seam, Forge.LoadMat("NanoNaht"));
                pickup.visual = vis.transform;
            }
            else
            {
                var vis = Forge.Child(root.transform, "Lage", new Vector3(0, 0.12f, 0), Quaternion.Euler(64f, 0, 0));
                CapsuleModel(vis.transform, name, accent);
                pickup.visual = vis.transform;
                // matter Lichtkreis am Boden
                var ring = new MeshBuilder();
                RobotKit.Ring(ring, 0.17f, 0.19f, 20);
                Simple(root.transform, name, "Bodenring", ring, Forge.LoadMat("KapselRing"), new Vector3(0, 0.015f, 0), Quaternion.Euler(-90f, 0, 0));
                var l = Forge.Child(root.transform, "Schein", new Vector3(0, 0.25f, 0)).AddComponent<Light>();
                l.type = LightType.Point; l.color = new Color(0.25f, 0.95f, 1f); l.intensity = 0.4f; l.range = 2.2f; l.shadows = LightShadows.None;
            }
            var marker = root.AddComponent<MapMarker>();
            marker.kind = MarkerKind.Capsule;
            marker.visible = kind != CapsuleKind.Nano;
            Forge.SetLayerRecursive(root, LayerMask.NameToLayer("Interaktion"));
            Finish(root, name);
        }

        static void BuildThrown()
        {
            var go = new GameObject("Kapselwurf");
            var vis = Forge.Child(go.transform, "Modell", default, Quaternion.Euler(90f, 0, 0));
            CapsuleModel(vis.transform, "Kapselwurf", "RoboTeal");
            var col = go.AddComponent<CapsuleCollider>();
            col.radius = 0.065f; col.height = 0.3f; col.direction = 2;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.6f; rb.linearDamping = 0.15f; rb.angularDamping = 0.9f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var trail = go.AddComponent<TrailRenderer>();
            trail.sharedMaterial = Forge.LoadMat("FxSpurCyan");
            trail.time = 0.22f; trail.startWidth = 0.05f; trail.endWidth = 0f; trail.minVertexDistance = 0.05f;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            go.AddComponent<ThrownCapsule>();
            Forge.SetLayerRecursive(go, LayerMask.NameToLayer("Geschoss"));
            Finish(go, "Kapselwurf");
        }

        /// <summary>Der Projektor, aus dem das Hologramm wächst: flache Scheibe mit Linse und Leuchtring.</summary>
        static Transform Projector(Transform root, string model, float radius)
        {
            var paint = new Paint("HoloHell", "HoloStahl", "HoloTeal", "HoloStahl", "RoboGummi", "HoloBlank");
            var go = Forge.Child(root, "Projektor");
            var mb = Fresh(0.21f);
            mb.Sub(Frame);
            mb.Cylinder(Vector3.zero, radius, radius * 0.86f, 0.045f, 18);
            mb.Sub(Main);
            mb.Cylinder(new Vector3(0, 0.045f, 0), radius * 0.6f, radius * 0.5f, 0.02f, 14);
            mb.Sub(Metal);
            for (int i = 0; i < 3; i++)
            {
                float a = (i * 120f + 30f) * Mathf.Deg2Rad;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                mb.Box(d * radius * 1.05f + Vector3.up * 0.014f, new Vector3(0.07f, 0.028f, 0.07f), 0.008f);
            }
            Part(go.transform, model, "Projektor Sockel", mb, paint, default, null, false);
            var g = new MeshBuilder();
            g.Cylinder(new Vector3(0, 0.02f, 0), radius * 0.88f, radius * 0.88f, 0.012f, 18, false, false);
            g.Disc(new Vector3(0, 0.066f, 0), radius * 0.3f, 12, true);
            Simple(go.transform, model, "Projektor Licht", g, Forge.LoadMat("KapselCyan"));
            return go.transform;
        }

        // ------------------------------------------------------------------ THUNDERHEAD

        static void BuildThunderhead()
        {
            const string M = "Thunderhead";
            var paint = new Paint("HoloLack", "HoloStahl", "HoloAkzent", "HoloStahl", "RoboGummi", "HoloBlank");
            var root = new GameObject("THUNDERHEAD");
            var dep = root.AddComponent<Deployable>();
            var gun = root.AddComponent<Thunderhead>();
            dep.projector = Projector(root.transform, M, 0.3f);
            dep.height = 1.9f; dep.buildTime = 2.6f; dep.lifetime = 70f; dep.maxHealth = 420f;

            // Dreibein
            var tri = Fresh(0.31f);
            tri.Sub(Frame);
            tri.Cylinder(new Vector3(0, 0.6f, 0), 0.19f, 0.15f, 0.26f, 14);
            tri.Sub(Metal);
            tri.Cylinder(new Vector3(0, 0.86f, 0), 0.085f, 0.085f, 0.14f, 12);
            for (int i = 0; i < 3; i++)
            {
                float a = (90f + i * 120f) * Mathf.Deg2Rad;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vector3 foot = d * 1.18f + Vector3.up * 0.07f, hip = d * 0.14f + Vector3.up * 0.74f;
                tri.Sub(Frame);
                tri.Tube(new List<Vector3> { hip, Vector3.Lerp(hip, foot, 0.5f) + Vector3.up * 0.05f, foot }, 0.045f, 8, t => 1f - t * 0.25f, true);
                tri.Sub(Second);
                tri.Tube(new List<Vector3> { Vector3.Lerp(hip, foot, 0.42f) + Vector3.up * 0.04f, Vector3.Lerp(hip, foot, 0.8f) + Vector3.up * 0.02f }, 0.058f, 8, null, true);
                tri.Sub(Rubber);
                tri.Push(); tri.Translate(foot + Vector3.down * 0.04f); tri.Rotate(0, -a * Mathf.Rad2Deg + 90f, 0);
                tri.Box(new Vector3(0, 0, 0.04f), new Vector3(0.26f, 0.05f, 0.34f), 0.015f);
                tri.Pop();
                tri.Sub(Metal);
                // Querstrebe zum Mittelrohr
                tri.Tube(new List<Vector3> { Vector3.Lerp(hip, foot, 0.55f), new Vector3(0, 0.36f, 0) }, 0.016f, 6, null, false);
                Bolt(tri, hip + d * 0.03f + Vector3.up * 0.05f, Vector3.up, 0.014f);
            }
            tri.Sub(Frame);
            tri.Cylinder(new Vector3(0, 0.3f, 0), 0.05f, 0.05f, 0.3f, 8);
            Part(root.transform, M, "Dreibein", tri, paint);

            // Drehkranz mit Sitz
            var yaw = Forge.Child(root.transform, "Drehkranz", new Vector3(0, 1.0f, 0));
            var ym = Fresh(0.44f);
            ym.Sub(Frame);
            ym.Cylinder(Vector3.zero, 0.25f, 0.25f, 0.07f, 18);
            ym.Sub(Metal);
            ym.Cylinder(new Vector3(0, 0.07f, 0), 0.21f, 0.2f, 0.02f, 18);
            for (int i = 0; i < 8; i++) { float a = i * 45f * Mathf.Deg2Rad; Bolt(ym, new Vector3(Mathf.Cos(a) * 0.228f, 0.07f, Mathf.Sin(a) * 0.228f), Vector3.up, 0.011f); }
            for (int s = -1; s <= 1; s += 2)
            {
                // Gabel, in der die Waffe hängt
                ym.Sub(Main);
                ym.Box(new Vector3(s * 0.2f, 0.17f, 0.02f), new Vector3(0.05f, 0.26f, 0.17f), 0.014f);
                ym.Sub(Frame);
                Axle(ym, new Vector3(s * 0.232f, 0.22f, 0.02f), 0.05f, 0.03f, 12);
                ym.Sub(Metal);
                Axle(ym, new Vector3(s * 0.25f, 0.22f, 0.02f), 0.022f, 0.02f, 8);
                // Fußrasten
                ym.Sub(Frame);
                ym.Tube(new List<Vector3> { new Vector3(s * 0.12f, 0.02f, -0.2f), new Vector3(s * 0.3f, -0.3f, -0.5f), new Vector3(s * 0.34f, -0.62f, -0.56f) }, 0.02f, 6, null, false);
                ym.Sub(Rubber);
                ym.Box(new Vector3(s * 0.36f, -0.63f, -0.56f), new Vector3(0.16f, 0.03f, 0.1f), 0.008f);
            }
            // Ausleger zum Sitz
            ym.Sub(Frame);
            ym.Tube(new List<Vector3> { new Vector3(0, 0.03f, -0.2f), new Vector3(0, -0.1f, -0.6f), new Vector3(0, -0.2f, -0.96f) }, 0.04f, 8, null, true);
            ym.Sub(Rubber);
            ym.Box(new Vector3(0, -0.15f, -1.0f), new Vector3(0.38f, 0.07f, 0.36f), 0.03f);
            ym.Push(); ym.Translate(0, 0.12f, -1.21f); ym.Rotate(-12f, 0, 0);
            ym.Box(Vector3.zero, new Vector3(0.36f, 0.42f, 0.06f), 0.025f);
            ym.Pop();
            ym.Sub(Second);
            ym.Box(new Vector3(0, -0.2f, -1.0f), new Vector3(0.3f, 0.04f, 0.3f), 0.01f);
            ym.Push(); ym.Translate(0, 0.12f, -1.25f); ym.Rotate(-12f, 0, 0);
            ym.Box(Vector3.zero, new Vector3(0.3f, 0.36f, 0.02f), 0.008f);
            ym.Pop();
            Part(yaw.transform, M, "Lafette", ym, paint);
            var eye = Forge.Child(yaw.transform, "Augpunkt", new Vector3(0, 0.64f, -0.86f));

            // Waffe
            var pitch = Forge.Child(yaw.transform, "Wiege", new Vector3(0, 0.22f, 0.02f));
            var gm = Fresh(0.63f);
            gm.Sub(Frame);
            gm.Box(new Vector3(0, 0, 0.0f), new Vector3(0.21f, 0.24f, 0.62f), 0.02f);
            gm.Sub(Main);
            gm.Box(new Vector3(0, 0.127f, -0.02f), new Vector3(0.19f, 0.03f, 0.5f), 0.01f);
            gm.Box(new Vector3(0, -0.02f, 0.16f), new Vector3(0.225f, 0.12f, 0.2f), 0.012f);
            gm.Sub(Accent);
            gm.Box(new Vector3(0, 0.145f, -0.2f), new Vector3(0.06f, 0.012f, 0.1f), 0.003f);
            gm.Sub(Metal);
            for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 3; i++) Bolt(gm, new Vector3(s * 0.106f, 0.07f, -0.22f + i * 0.2f), new Vector3(s, 0, 0), 0.011f);
            // Laufmantel
            gm.Sub(Frame);
            Rod(gm, new Vector3(0, 0, 0.31f), 0.105f, 0.095f, 0.2f, 14);
            // Munitionskasten links mit Gurtführung
            gm.Sub(Second);
            gm.Box(new Vector3(-0.235f, -0.03f, 0.04f), new Vector3(0.2f, 0.27f, 0.3f), 0.018f);
            gm.Sub(Accent);
            gm.Box(new Vector3(-0.338f, -0.03f, 0.04f), new Vector3(0.006f, 0.1f, 0.22f));
            gm.Sub(Metal);
            gm.Box(new Vector3(-0.13f, 0.1f, 0.04f), new Vector3(0.12f, 0.03f, 0.09f), 0.006f);
            gm.Box(new Vector3(-0.235f, 0.115f, 0.04f), new Vector3(0.16f, 0.02f, 0.24f), 0.006f);
            // Auswurf rechts
            gm.Sub(Frame);
            gm.Box(new Vector3(0.12f, -0.02f, -0.02f), new Vector3(0.04f, 0.09f, 0.14f), 0.008f);
            // Spatengriffe
            for (int s = -1; s <= 1; s += 2)
            {
                gm.Sub(Metal);
                gm.Tube(new List<Vector3> { new Vector3(s * 0.07f, 0.08f, -0.31f), new Vector3(s * 0.13f, 0.085f, -0.42f), new Vector3(s * 0.13f, -0.085f, -0.42f), new Vector3(s * 0.07f, -0.08f, -0.31f) }, 0.012f, 6, null, false);
                gm.Sub(Rubber);
                gm.Cylinder(new Vector3(s * 0.13f, -0.06f, -0.42f), 0.02f, 0.02f, 0.12f, 10);
            }
            gm.Sub(Accent);
            gm.Box(new Vector3(0, 0, -0.33f), new Vector3(0.05f, 0.05f, 0.03f), 0.008f);        // Abzugsplatte
            // Schutzschilde links und rechts des Laufs, Mitte frei für die Sicht
            for (int s = -1; s <= 1; s += 2)
            {
                gm.Sub(Main);
                gm.Push(); gm.Translate(s * 0.34f, -0.13f, 0.36f); gm.Rotate(0, s * 14f, 0);
                gm.Box(Vector3.zero, new Vector3(0.38f, 0.42f, 0.022f), 0.01f);
                gm.Sub(Frame);
                gm.Box(new Vector3(0, 0, -0.016f), new Vector3(0.3f, 0.05f, 0.012f));
                gm.Sub(Accent);
                gm.Box(new Vector3(s * 0.12f, 0.15f, 0.013f), new Vector3(0.08f, 0.05f, 0.004f));
                gm.Pop();
            }
            // Ringvisier
            gm.Sub(Metal);
            gm.Cylinder(new Vector3(0, 0.14f, 0.2f), 0.007f, 0.006f, 0.245f, 6);
            gm.Push(); gm.Translate(0, 0.42f, 0.2f);
            RobotKit.Ring(gm, 0.03f, 0.036f, 16);
            gm.Box(Vector3.zero, new Vector3(0.06f, 0.003f, 0.003f));
            gm.Box(Vector3.zero, new Vector3(0.003f, 0.06f, 0.003f));
            gm.Pop();
            Part(pitch.transform, M, "Waffe", gm, paint);

            // Rotierendes Laufbündel
            var barrels = Forge.Child(pitch.transform, "Laeufe", new Vector3(0, 0, 0.5f));
            var bm = Fresh(0.82f);
            var glow = new MeshBuilder();
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                Vector3 o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 0.058f;
                bm.Sub(Metal);
                Rod(bm, o, 0.021f, 0.019f, 0.95f, 8);
                bm.Sub(Frame);
                Rod(bm, o + new Vector3(0, 0, 0.93f), 0.026f, 0.026f, 0.05f, 8);
                Rod(glow, o + new Vector3(0, 0, 0.36f), 0.0225f, 0.021f, 0.5f, 8, false);
            }
            bm.Sub(Frame);
            Rod(bm, new Vector3(0, 0, 0.3f), 0.088f, 0.088f, 0.035f, 14);
            Rod(bm, new Vector3(0, 0, 0.84f), 0.088f, 0.088f, 0.035f, 14);
            bm.Sub(Metal);
            Rod(bm, Vector3.zero, 0.02f, 0.02f, 0.9f, 8);
            Part(barrels.transform, M, "Laufbuendel", bm, paint);
            var glowGo = Simple(barrels.transform, M, "Laufglut", glow, Forge.LoadMat("LaufGlut"));

            var muzzle = Forge.Child(pitch.transform, "Muendung", new Vector3(0, 0, 1.52f));
            var ejector = Forge.Child(pitch.transform, "Auswurf", new Vector3(0.16f, -0.02f, -0.02f), Quaternion.LookRotation(new Vector3(1f, 0.3f, -0.2f)));
            var gripL = Forge.Child(pitch.transform, "GriffLinks", new Vector3(-0.13f, 0f, -0.42f), Quaternion.Euler(0, 0, 90f));
            var gripR = Forge.Child(pitch.transform, "GriffRechts", new Vector3(0.13f, 0f, -0.42f), Quaternion.Euler(0, 0, -90f));
            var light = Forge.Child(muzzle.transform, "Feuerschein", new Vector3(0, 0, 0.2f)).AddComponent<Light>();
            light.type = LightType.Point; light.color = new Color(1f, 0.7f, 0.35f); light.range = 12f; light.intensity = 0f; light.shadows = LightShadows.None; light.enabled = false;

            gun.yawPivot = yaw.transform; gun.pitchPivot = pitch.transform; gun.barrels = barrels.transform;
            gun.seatPoint = eye.transform; gun.gripLeft = gripL.transform; gun.gripRight = gripR.transform;
            gun.muzzle = muzzle.transform; gun.ejector = ejector.transform;
            gun.barrelGlow = glowGo.GetComponent<Renderer>(); gun.muzzleLight = light;

            Forge.SetLayerRecursive(root, LayerMask.NameToLayer("Welt"));
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0, 0.72f, 0.25f); box.size = new Vector3(1.0f, 1.44f, 1.5f);
            dep.solidColliders = new Collider[] { box };
            Finish(root, "THUNDERHEAD");
        }

        // ------------------------------------------------------------------ AEGIS

        static void BuildAegis()
        {
            const string M = "Aegis";
            var paint = new Paint("HoloHell", "HoloStahl", "HoloTeal", "HoloStahl", "RoboGummi", "HoloBlank");
            var root = new GameObject("AEGIS");
            var dep = root.AddComponent<Deployable>();
            var aegis = root.AddComponent<Aegis>();
            const float half = 1.95f, top = 2.75f;

            // Projektor: Schiene mit drei Emittern, die das Feld speisen
            var proj = Forge.Child(root.transform, "Projektor");
            var pm = Fresh(0.27f);
            pm.Sub(Frame);
            pm.Box(new Vector3(0, 0.035f, 0), new Vector3(half * 2f + 0.2f, 0.07f, 0.22f), 0.02f);
            pm.Sub(Main);
            for (int i = -1; i <= 1; i++)
            {
                pm.Sub(Main);
                pm.Cylinder(new Vector3(i * half * 0.92f, 0.07f, 0), 0.11f, 0.085f, 0.1f, 12);
                pm.Sub(Metal);
                pm.Box(new Vector3(i * half * 0.92f, 0.03f, 0.2f), new Vector3(0.12f, 0.04f, 0.2f), 0.01f);
                pm.Box(new Vector3(i * half * 0.92f, 0.03f, -0.2f), new Vector3(0.12f, 0.04f, 0.2f), 0.01f);
            }
            Part(proj.transform, M, "Schiene", pm, paint, default, null, false);
            var pg = new MeshBuilder();
            for (int i = -1; i <= 1; i++) pg.Disc(new Vector3(i * half * 0.92f, 0.172f, 0), 0.07f, 12, true);
            pg.Box(new Vector3(0, 0.072f, 0), new Vector3(half * 2f, 0.006f, 0.03f));
            Simple(proj.transform, M, "Schiene Licht", pg, Forge.LoadMat("KapselCyan"));
            dep.projector = proj.transform;

            // Endpfeiler
            var pyl = Fresh(0.52f);
            for (int s = -1; s <= 1; s += 2)
            {
                pyl.Sub(Frame);
                pyl.Box(new Vector3(s * (half + 0.04f), top * 0.5f, 0), new Vector3(0.1f, top, 0.16f), 0.02f);
                pyl.Sub(Main);
                pyl.Box(new Vector3(s * (half + 0.1f), top * 0.5f, 0), new Vector3(0.05f, top * 0.86f, 0.22f), 0.015f);
                pyl.Sub(Accent);
                pyl.Box(new Vector3(s * (half + 0.13f), top * 0.78f, 0), new Vector3(0.012f, 0.3f, 0.12f));
                pyl.Sub(Metal);
                pyl.Box(new Vector3(s * (half + 0.04f), top + 0.03f, 0), new Vector3(0.16f, 0.06f, 0.22f), 0.015f);
                pyl.Tube(new List<Vector3> { new Vector3(s * (half + 0.04f), 0.5f, -0.06f), new Vector3(s * (half + 0.04f), 0.05f, -0.5f) }, 0.02f, 6, null, true);
            }
            Part(root.transform, M, "Pfeiler", pyl, paint);
            var pgl = new MeshBuilder();
            for (int s = -1; s <= 1; s += 2) pgl.Box(new Vector3(s * (half - 0.012f), top * 0.5f, 0), new Vector3(0.012f, top * 0.92f, 0.03f));
            Simple(root.transform, M, "Pfeiler Licht", pgl, Forge.LoadMat("KapselCyan"));

            // Schildfläche: leicht nach vorn gewölbte Wand aus Waben
            var sm = new MeshBuilder();
            sm.Seed(0.6f);
            const int nx = 18, ny = 10;
            for (int iy = 0; iy <= ny; iy++)
            for (int ix = 0; ix <= nx; ix++)
            {
                float u = (float)ix / nx, v = (float)iy / ny;
                float x = (u * 2f - 1f) * (half - 0.03f);
                float bulge = 0.32f * (1f - (u * 2f - 1f) * (u * 2f - 1f));
                Vector3 p = new Vector3(x, 0.09f + v * (top - 0.14f), bulge);
                Vector3 n = new Vector3(0.33f * (u * 2f - 1f), 0, 1f).normalized;
                sm.Vert(p, n, new Vector2(x, p.y));
            }
            for (int iy = 0; iy < ny; iy++)
            for (int ix = 0; ix < nx; ix++)
            {
                int a = iy * (nx + 1) + ix, b = a + 1, c = a + nx + 2, d = a + nx + 1;
                sm.Tri(a, d, c); sm.Tri(a, c, b);
            }
            var shield = Simple(root.transform, M, "Schildflaeche", sm, Forge.LoadMat("AegisSchild"));
            aegis.shield = shield.GetComponent<Renderer>();

            Forge.SetLayerRecursive(root, LayerMask.NameToLayer("Schild"));
            var list = new List<Collider>();
            for (int i = 0; i < 3; i++)
            {
                // drei Flächen folgen der Wölbung
                var c = Forge.Child(root.transform, "Feld " + i, new Vector3((i - 1) * half * 0.66f, top * 0.5f, i == 1 ? 0.27f : 0.12f), Quaternion.Euler(0, (i - 1) * 13f, 0));
                c.layer = LayerMask.NameToLayer("Schild");
                var bc = c.AddComponent<BoxCollider>();
                bc.size = new Vector3(half * 0.72f, top, 0.16f);
                list.Add(bc);
            }
            dep.solidColliders = list.ToArray();
            dep.activateWhenBuilt = new Behaviour[] { aegis };
            dep.height = top; dep.buildTime = 1.8f; dep.lifetime = 45f; dep.maxHealth = 520f;
            Finish(root, "AEGIS");
        }

        // ------------------------------------------------------------------ HORNET

        static void BuildHornet()
        {
            const string M = "Hornet";
            var paint = new Paint("HoloHell", "HoloStahl", "HoloGelb", "HoloStahl", "RoboGummi", "HoloBlank");
            var root = new GameObject("HORNET");
            var robot = RobotKit.Core(root, "HORNET", RobotClass.Friend, 100f, 0.86f);
            robot.isFriend = true;          // bis der Aufbau fertig ist, bleibt das Gehirn still
            robot.invulnerable = true;      // Schaden trägt der Aufbau
            var dep = root.AddComponent<Deployable>();
            dep.projector = Projector(root.transform, M, 0.24f);
            dep.height = 1.15f; dep.buildTime = 1.5f; dep.lifetime = 50f; dep.maxHealth = 160f;

            var tri = Fresh(0.33f);
            tri.Sub(Frame);
            tri.Cylinder(new Vector3(0, 0.42f, 0), 0.11f, 0.085f, 0.2f, 12);
            tri.Sub(Metal);
            tri.Cylinder(new Vector3(0, 0.62f, 0), 0.05f, 0.05f, 0.12f, 10);
            for (int i = 0; i < 3; i++)
            {
                float a = (90f + i * 120f) * Mathf.Deg2Rad;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vector3 hip = d * 0.09f + Vector3.up * 0.52f, knee = d * 0.34f + Vector3.up * 0.42f, foot = d * 0.56f + Vector3.up * 0.03f;
                tri.Sub(Frame);
                tri.Tube(new List<Vector3> { hip, knee, foot }, 0.026f, 7, t => 1f - t * 0.3f, true);
                tri.Sub(Main);
                tri.Tube(new List<Vector3> { Vector3.Lerp(hip, knee, 0.2f), Vector3.Lerp(hip, knee, 0.9f) }, 0.035f, 7, null, true);
                tri.Sub(Metal);
                tri.Cylinder(foot + Vector3.down * 0.03f, 0.05f, 0.035f, 0.025f, 8);
            }
            Part(root.transform, M, "Dreibein", tri, paint);

            // Kopf: schwenkt auf das Ziel
            var head = Forge.Child(root.transform, "Kopf", new Vector3(0, 0.82f, 0));
            var hm = Fresh(0.71f);
            hm.Sub(Main);
            hm.Sphere(new Vector3(0, 0.02f, -0.02f), new Vector3(0.15f, 0.12f, 0.2f), 14, 9);
            hm.Sub(Second);
            hm.Box(new Vector3(0, -0.06f, -0.02f), new Vector3(0.22f, 0.06f, 0.3f), 0.02f);
            hm.Sub(Accent);
            hm.Box(new Vector3(0, 0.125f, -0.06f), new Vector3(0.05f, 0.02f, 0.2f), 0.006f);
            for (int s = -1; s <= 1; s += 2)
            {
                // Waffengondeln
                hm.Sub(Second);
                hm.Box(new Vector3(s * 0.19f, 0, 0.0f), new Vector3(0.09f, 0.1f, 0.26f), 0.018f);
                hm.Sub(Accent);
                hm.Box(new Vector3(s * 0.238f, 0.0f, -0.02f), new Vector3(0.006f, 0.05f, 0.12f));
                hm.Sub(Metal);
                Rod(hm, new Vector3(s * 0.19f, 0.018f, 0.13f), 0.018f, 0.016f, 0.3f, 8);
                Rod(hm, new Vector3(s * 0.19f, -0.022f, 0.13f), 0.012f, 0.012f, 0.22f, 6);
                hm.Sub(Frame);
                Rod(hm, new Vector3(s * 0.19f, 0.018f, 0.4f), 0.024f, 0.024f, 0.045f, 8);
                Axle(hm, new Vector3(s * 0.13f, 0, 0), 0.03f, 0.04f, 8);
            }
            LensBarrel(hm, new Vector3(0, 0.02f, 0.13f), 0.05f, 0.09f);
            Antenna(hm, new Vector3(-0.06f, 0.11f, -0.14f), 0.22f, -0.03f);
            Part(head.transform, M, "Gehaeuse", hm, paint);
            var em = new MeshBuilder();
            RobotKit.Disc(em, 0.04f, 14);
            var eyeGo = Simple(head.transform, M, "Auge", em, Forge.LoadMat("AugeGruen"), new Vector3(0, 0.02f, 0.2f));
            var eyePoint = Forge.Child(head.transform, "Blick", new Vector3(0, 0.02f, 0.22f));
            robot.head = head.transform; robot.eyePoint = eyePoint.transform;
            robot.eyeRenderers = new[] { eyeGo.GetComponent<Renderer>() };
            robot.eyeLight = EyeLight(eyePoint.transform, new Vector3(0, 0, 0.08f), 1.6f, 0.2f);
            robot.antenna = Forge.Child(head.transform, "Spitze", new Vector3(-0.09f, 0.33f, -0.14f)).transform;

            var weapon = head.AddComponent<RobotWeapon>();
            weapon.aimPivot = head.transform;
            weapon.muzzles = new[]
            {
                Forge.Child(head.transform, "Muendung 0", new Vector3(-0.19f, 0.018f, 0.46f)).transform,
                Forge.Child(head.transform, "Muendung 1", new Vector3(0.19f, 0.018f, 0.46f)).transform,
            };
            weapon.damage = 8f; weapon.range = 78f; weapon.spread = 1.3f; weapon.burst = 4; weapon.shotInterval = 0.085f; weapon.burstPause = 0.5f; weapon.aimSpeed = 11f;
            weapon.tracer = "Leuchtspur"; weapon.shotSound = "Karabiner Schuss";

            var brain = root.AddComponent<RobotBrain>();
            brain.temper = Temper.Peaceful; brain.style = CombatStyle.Turret; brain.routine = Routine.Sentry;
            var turret = root.AddComponent<AllyTurret>();
            dep.activateWhenBuilt = new Behaviour[] { turret };
            var marker = root.AddComponent<MapMarker>();
            marker.kind = MarkerKind.Friend; marker.visible = true;

            Forge.SetLayerRecursive(root, LayerMask.NameToLayer("Schild"));
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0, 0.52f, 0); box.size = new Vector3(0.6f, 1.04f, 0.6f);
            dep.solidColliders = new Collider[] { box };
            Finish(root, "HORNET");
        }

        // ------------------------------------------------------------------ Nano-Fahrzeug

        static void BuildNanoVehicle()
        {
            const string M = "Nanofahrzeug";
            var paint = new Paint("NanoLack", "RoboDunkel", "RoboTeal", "RoboDunkel", "RoboGummi", "RoboStahl");
            var root = new GameObject("Nanofahrzeug");
            var dep = root.AddComponent<Deployable>();
            var vehicle = root.AddComponent<HoverVehicle>();
            var nano = root.AddComponent<NanoVehicle>();
            Transform t = root.transform;

            // Rumpf: schlanker Mittelkörper, auf dem der Fahrer sitzt
            var hull = Fresh(0.12f);
            hull.Sub(Main);
            hull.Sphere(new Vector3(0, 0.52f, 0.25f), new Vector3(0.36f, 0.27f, 1.35f), 18, 10);
            hull.Sub(Frame);
            hull.Box(new Vector3(0, 0.3f, 0.1f), new Vector3(0.3f, 0.12f, 1.9f), 0.04f);
            hull.Sub(Accent);
            for (int s = -1; s <= 1; s += 2) hull.Box(new Vector3(s * 0.345f, 0.52f, 0.3f), new Vector3(0.012f, 0.03f, 1.5f));
            Part(t, M, "Rumpf", hull, paint);

            var nose = Fresh(0.18f);
            nose.Sub(Second);
            nose.Push(); nose.Translate(0, 0.5f, 1.45f); nose.Rotate(90f, 0, 0);
            nose.Cylinder(Vector3.zero, 0.2f, 0.03f, 0.5f, 12);
            nose.Pop();
            nose.Sub(Metal);
            nose.Box(new Vector3(0, 0.42f, 1.5f), new Vector3(0.9f, 0.025f, 0.2f), 0.01f);
            Part(t, M, "Bug", nose, paint);

            var seatM = Fresh(0.26f);
            seatM.Sub(Rubber);
            seatM.Box(new Vector3(0, 0.8f, -0.32f), new Vector3(0.32f, 0.1f, 0.72f), 0.04f);
            seatM.Box(new Vector3(0, 0.93f, -0.72f), new Vector3(0.3f, 0.2f, 0.1f), 0.04f);
            seatM.Sub(Second);
            seatM.Box(new Vector3(0, 0.74f, -0.32f), new Vector3(0.36f, 0.04f, 0.78f), 0.012f);
            Part(t, M, "Sitzbank", seatM, paint);

            var barsM = Fresh(0.34f);
            barsM.Sub(Frame);
            barsM.Tube(new List<Vector3> { new Vector3(0, 0.74f, 0.5f), new Vector3(0, 1.08f, 0.44f), new Vector3(0, 1.2f, 0.38f) }, 0.03f, 8, null, true);
            barsM.Tube(new List<Vector3> { new Vector3(-0.36f, 1.21f, 0.3f), new Vector3(-0.12f, 1.2f, 0.38f), new Vector3(0.12f, 1.2f, 0.38f), new Vector3(0.36f, 1.21f, 0.3f) }, 0.017f, 6, null, true);
            barsM.Sub(Rubber);
            for (int s = -1; s <= 1; s += 2) Axle(barsM, new Vector3(s * 0.31f, 1.208f, 0.318f), 0.025f, 0.13f, 8);
            barsM.Sub(Metal);
            barsM.Box(new Vector3(0, 1.24f, 0.41f), new Vector3(0.14f, 0.05f, 0.03f), 0.01f);
            Part(t, M, "Lenker", barsM, paint);
            var gripL = Forge.Child(t, "GriffLinks", new Vector3(-0.31f, 1.208f, 0.318f));
            var gripR = Forge.Child(t, "GriffRechts", new Vector3(0.31f, 1.208f, 0.318f));

            var screen = new MeshBuilder();
            screen.Push(); screen.Translate(0, 1.13f, 0.74f); screen.Rotate(-50f, 0, 0);
            screen.Box(Vector3.zero, new Vector3(0.52f, 0.36f, 0.012f), 0.005f);
            screen.Pop();
            var glassGo = Simple(t, M, "Windschild", screen, Forge.LoadMat("NanoGlas"));

            // Gondeln mit den Schubdüsen
            var glow = new MeshBuilder();
            for (int s = -1; s <= 1; s += 2)
            {
                var nac = Fresh(0.4f + s * 0.1f);
                nac.Sub(Main);
                Rod(nac, new Vector3(s * 0.88f, 0.36f, -0.9f), 0.2f, 0.22f, 0.7f, 14);
                Rod(nac, new Vector3(s * 0.88f, 0.36f, -0.2f), 0.22f, 0.15f, 1.0f, 14);
                nac.Sub(Frame);
                Rod(nac, new Vector3(s * 0.88f, 0.36f, -1.02f), 0.17f, 0.2f, 0.12f, 14);
                Rod(nac, new Vector3(s * 0.88f, 0.36f, 0.78f), 0.16f, 0.16f, 0.05f, 14);
                nac.Sub(Accent);
                nac.Box(new Vector3(s * 1.1f, 0.36f, -0.3f), new Vector3(0.012f, 0.04f, 1.0f));
                nac.Sub(Metal);
                nac.Box(new Vector3(s * 0.88f, 0.14f, -0.3f), new Vector3(0.1f, 0.05f, 1.2f), 0.02f);       // Kufe
                Part(t, M, s < 0 ? "Gondel links" : "Gondel rechts", nac, paint);

                var strut = Fresh(0.6f + s * 0.1f);
                strut.Sub(Frame);
                strut.Box(new Vector3(s * 0.56f, 0.42f, 0.45f), new Vector3(0.5f, 0.06f, 0.26f), 0.02f);
                strut.Box(new Vector3(s * 0.56f, 0.42f, -0.55f), new Vector3(0.5f, 0.06f, 0.3f), 0.02f);
                strut.Sub(Second);
                strut.Box(new Vector3(s * 0.56f, 0.455f, -0.05f), new Vector3(0.42f, 0.02f, 0.7f), 0.008f);
                Part(t, M, s < 0 ? "Strebe links" : "Strebe rechts", strut, paint);

                var fin = Fresh(0.8f + s * 0.1f);
                fin.Sub(Main);
                fin.Push(); fin.Translate(s * 0.88f, 0.72f, -0.82f); fin.Rotate(-24f, 0, s * -16f);
                fin.Box(Vector3.zero, new Vector3(0.03f, 0.46f, 0.4f), 0.01f);
                fin.Sub(Accent);
                fin.Box(new Vector3(0, 0.2f, 0), new Vector3(0.034f, 0.03f, 0.3f));
                fin.Pop();
                Part(t, M, s < 0 ? "Flosse links" : "Flosse rechts", fin, paint);

                // Düsen: hinten und nach unten
                glow.Push(); glow.Translate(s * 0.88f, 0.36f, -1.03f); glow.Rotate(-90f, 0, 0);
                glow.Disc(Vector3.zero, 0.15f, 14, true);
                glow.Pop();
                glow.Disc(new Vector3(s * 0.88f, 0.105f, -0.6f), 0.07f, 10, false);
                glow.Disc(new Vector3(s * 0.88f, 0.105f, 0.1f), 0.07f, 10, false);
            }
            var thr = Simple(t, M, "Duesen", glow, Forge.LoadMat("Triebwerk"));
            var seams = new MeshBuilder();
            seams.Box(new Vector3(0, 0.79f, 0.6f), new Vector3(0.012f, 0.004f, 1.3f));
            for (int s = -1; s <= 1; s += 2) seams.Box(new Vector3(s * 0.2f, 0.715f, 0.7f), new Vector3(0.008f, 0.004f, 0.9f));
            Simple(t, M, "Naehte", seams, Forge.LoadMat("NanoNaht"));

            var seat = Forge.Child(t, "Sitz", new Vector3(0, 0.87f, -0.3f));
            vehicle.seat = seat.transform;
            vehicle.gripLeft = gripL.transform; vehicle.gripRight = gripR.transform;
            vehicle.thrusters = new[] { thr.GetComponent<Renderer>() };
            vehicle.hoverHeight = 0.5f; vehicle.cruiseSpeed = 30f; vehicle.boostSpeed = 46f; vehicle.bodyRadius = 1.05f; vehicle.turnRate = 95f;
            vehicle.engineSound = "Schweben hoch";

            Forge.SetLayerRecursive(root, LayerMask.NameToLayer("Welt"));
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0, 0.5f, 0.1f); box.size = new Vector3(2.1f, 0.8f, 2.8f);
            dep.solidColliders = new Collider[] { box };
            dep.activateWhenBuilt = new Behaviour[] { nano };
            dep.height = 1.3f; dep.buildTime = 2.2f; dep.lifetime = 150f; dep.maxHealth = 380f;
            var marker = root.AddComponent<MapMarker>();
            marker.kind = MarkerKind.Vehicle; marker.visible = true;
            Finish(root, "Nanofahrzeug");
        }

        [MenuItem("Y2555/Kapseln bauen")]
        public static void BuildAll()
        {
            BuildMaterials();
            BuildThrown();
            BuildPickup("Kapsel Thunderhead", CapsuleKind.Thunderhead, "RoboOrange");
            BuildPickup("Kapsel Aegis", CapsuleKind.Aegis, "RoboTeal");
            BuildPickup("Kapsel Hornet", CapsuleKind.Hornet, "RoboGelb");
            BuildPickup("Kapsel Nano", CapsuleKind.Nano, "RoboDunkel");
            BuildThunderhead();
            BuildAegis();
            BuildHornet();
            BuildNanoVehicle();
            AssetDatabase.SaveAssets();
            Forge.Log("Kapseln gebaut");
        }

        // ------------------------------------------------------------------ Verteilung in der Welt

        static readonly string[] Kinds = { "Kapsel Hornet", "Kapsel Aegis", "Kapsel Hornet", "Kapsel Thunderhead", "Kapsel Aegis", "Kapsel Nano", "Kapsel Thunderhead" };

        static GameObject LoadPickup(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{name}.prefab");

        static bool PlacePickup(SectionContext ctx, Transform group, string name, Vector2 p, float yaw)
        {
            if (!ctx.Contains(p)) return false;
            Vector3 pos = WorldMap.OnGround(p);
            if (pos.y < 1.5f || WorldMap.Normal(p.x, p.y).y < 0.9f) return false;
            var prefab = LoadPickup(name);
            if (prefab == null) { Forge.Fail("Kapsel-Prefab fehlt: " + name); return false; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            return true;
        }

        /// <summary>Kapseln liegen überall in der Welt – in feindlichen Zonen dichter.</summary>
        public static void BuildTile(SectionContext ctx)
        {
            var plan = CityPlan.Get();
            Transform group = null;
            int count = 0;
            const float cell = 96f;
            for (float z = ctx.rect.yMin + cell * 0.5f; z < ctx.rect.yMax; z += cell)
            for (float x = ctx.rect.xMin + cell * 0.5f; x < ctx.rect.xMax; x += cell)
            {
                var rng = new Rng(Mathf.RoundToInt(x) * 48611 + Mathf.RoundToInt(z) * 31337 + 505);
                Vector2 c = new Vector2(x + rng.Range(-40f, 40f), z + rng.Range(-40f, 40f));
                float host = WorldMap.Hostility(c.x, c.y);
                float chance = host > 0.72f ? 0.3f : host > 0.34f ? 0.16f : 0.05f;
                if (!rng.Chance(chance)) continue;
                if (plan.LotAt(c.x, c.y, 2f) != null) continue;
                if (WorldMap.RiverDistance(c.x, c.y, out _) < 20f) continue;
                if (group == null) group = ctx.Group("Kapseln");
                if (PlacePickup(ctx, group, rng.Pick(Kinds), c, rng.Range(0f, 360f))) count++;
            }
            // feste Fundorte am Weg vom Landeplatz in die Stadt
            var fixedSpots = new (Vector2 p, string kind)[]
            {
                (WorldMap.PodSite + new Vector2(64f, 18f), "Kapsel Hornet"),
                (WorldMap.StartSite + new Vector2(150f, -6f), "Kapsel Aegis"),
                (WorldMap.StartSite + new Vector2(260f, 40f), "Kapsel Thunderhead"),
                (WorldMap.StartSite + new Vector2(330f, -30f), "Kapsel Nano"),
            };
            foreach (var f in fixedSpots)
            {
                if (!ctx.Contains(f.p)) continue;
                if (group == null) group = ctx.Group("Kapseln");
                if (PlacePickup(ctx, group, f.kind, f.p, 40f)) count++;
            }
            // Dachterrassen mit Feuertreppe: wer hinaufsteigt, findet dort etwas
            Physics.SyncTransforms();
            int roofs = 0, roofLots = 0, roofHits = 0;
            foreach (var lot in plan.lots)
            {
                if (!lot.stairs || !ctx.Contains(lot.Center)) continue;
                roofLots++;
                var rng = new Rng(lot.seed * 17 + 3);
                if (!rng.Chance(0.6f)) continue;
                Vector3 from = new Vector3(lot.Center.x + rng.Range(-0.25f, 0.25f) * lot.rect.width, lot.ground + 90f, lot.rect.yMin + 3.2f);
                if (!Physics.Raycast(from, Vector3.down, out var hit, 120f, 1 << ctx.worldLayer, QueryTriggerInteraction.Ignore)) continue;
                float up = hit.point.y - lot.ground;
                roofHits++;
                if (up < 2.5f || up > 45f || hit.normal.y < 0.95f) continue;
                var prefab = LoadPickup(rng.Pick(Kinds));
                if (prefab == null) continue;
                if (group == null) group = ctx.Group("Kapseln");
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
                go.transform.SetPositionAndRotation(hit.point, Quaternion.Euler(0, rng.Range(0f, 360f), 0));
                count++; roofs++;
            }
            if (count > 0) Forge.Log($"Abschnitt {ctx.tx},{ctx.tz}: {count} Kapseln, davon {roofs} auf Dachterrassen ({roofLots} Bauten mit Treppe, {roofHits} Treffer)");
        }
    }
}
