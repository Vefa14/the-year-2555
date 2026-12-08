using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Y2555.Core;
using Y2555.Robots;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Modularer Baukasten für Roboter: Rümpfe, Glieder, Gelenke, Köpfe, Sensoren, Räder.
    /// Submesh-Belegung jedes Teils: 0 Hauptlack, 1 Zweitlack, 2 Akzent, 3 dunkler Rahmen, 4 Gummi, 5 blankes Metall.
    /// </summary>
    public static class RobotKit
    {
        public const int Main = 0, Second = 1, Accent = 2, Frame = 3, Rubber = 4, Metal = 5;
        /// <summary>Weitere Werkstoffe: verchromte Kolbenstangen, Kupfer, Warnlack, dunkles Linsenglas, Leuchtdioden.</summary>
        public const int Chrome = 6, Copper = 7, Hazard = 8, Glass = 9, Led = 10;
        public const string MeshFolder = "Assets/Game/Art/Meshes/Roboter";
        public const string PrefabFolder = "Assets/Game/Prefabs/Roboter";

        public class Paint
        {
            public Material[] mats;
            public Paint(string main, string second, string accent, string frame = "RoboDunkel", string rubber = "RoboGummi", string metal = "RoboStahl", string led = "RoboLed")
            {
                mats = new[]
                {
                    Forge.LoadMat(main), Forge.LoadMat(second), Forge.LoadMat(accent), Forge.LoadMat(frame), Forge.LoadMat(rubber), Forge.LoadMat(metal),
                    Forge.LoadMat("RoboChrom"), Forge.LoadMat("RoboKupferBlank"), Forge.LoadMat("RoboWarn"), Forge.LoadMat("RoboGlas"), Forge.LoadMat(led),
                };
            }
        }

        public static MeshBuilder New(float seed)
        {
            var mb = new MeshBuilder();
            mb.Sub(5); mb.Sub(0);
            mb.Seed(seed);
            mb.color = new Color(0.15f, 1f, 0.3f, 0f);
            mb.fineBevel = 0.006f;
            return mb;
        }

        static int partCounter;

        /// <summary>Hängt ein Mesh als Kindobjekt an und speichert es als Asset.</summary>
        public static GameObject Attach(Transform parent, string name, MeshBuilder mb, Paint paint, string robot, Vector3 pos = default, Quaternion? rot = null, bool shadows = true)
        {
            var go = Forge.Child(parent, name, pos, rot);
            var mesh = mb.ToMeshCompact($"{robot} {name} {partCounter++}", paint.mats, out var used);
            mesh = Forge.SaveMesh(mesh, MeshFolder + "/" + robot, mesh.name);
            var mr = Forge.Render(go, mesh, used);
            mr.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        public static GameObject AttachSimple(Transform parent, string name, MeshBuilder mb, Material mat, string robot, Vector3 pos = default, Quaternion? rot = null)
        {
            var go = Forge.Child(parent, name, pos, rot);
            var mesh = mb.ToMesh($"{robot} {name} {partCounter++}");
            mesh = Forge.SaveMesh(mesh, MeshFolder + "/" + robot, mesh.name);
            var mr = Forge.Render(go, mesh, mat);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        /// <summary>Hängt ein bereits gebautes Teil noch einmal an (gleiches Mesh, gleiche Werkstoffe).</summary>
        public static GameObject AttachCopy(Transform parent, string name, GameObject source, Vector3 pos = default)
        {
            var go = Forge.Child(parent, name, pos);
            var src = source.GetComponent<MeshRenderer>();
            var mr = Forge.Render(go, source.GetComponent<MeshFilter>().sharedMesh, src.sharedMaterials);
            mr.shadowCastingMode = src.shadowCastingMode;
            return go;
        }

        // ------------------------------------------------------------------ Bausteine

        /// <summary>Gelenk: Trommel quer zur X-Achse mit Deckeln, Schraubenkranz und Achsbolzen.</summary>
        public static void Joint(MeshBuilder mb, Vector3 pos, float radius, float width, int slot = Frame)
        {
            mb.Push(); mb.Translate(pos); mb.Rotate(0, 0, 90f);
            Drum(mb, radius, width, slot);
            mb.Pop();
        }

        /// <summary>Gelenknabe um die Y-Achse (so liegen die Achsen der vom Motor geführten Beine).</summary>
        public static void Hub(MeshBuilder mb, Vector3 pos, float radius, float width, int slot = Frame)
        {
            mb.Push(); mb.Translate(pos);
            Drum(mb, radius, width, slot);
            mb.Pop();
        }

        static void Drum(MeshBuilder mb, float radius, float width, int slot)
        {
            float cap = width * 0.07f + 0.0015f;
            mb.Sub(slot);
            mb.Cylinder(new Vector3(0, -width / 2f, 0), radius, radius, width, 16);
            mb.Sub(Metal);
            mb.Cylinder(new Vector3(0, width / 2f, 0), radius * 0.76f, radius * 0.72f, cap, 14);
            mb.Cylinder(new Vector3(0, -width / 2f - cap, 0), radius * 0.72f, radius * 0.76f, cap, 14);
            mb.Sub(Chrome);
            mb.Cylinder(new Vector3(0, -width / 2f - cap * 2.2f, 0), radius * 0.3f, radius * 0.3f, width + cap * 4.4f, 8);
            if (radius < 0.028f) return;
            mb.Sub(Metal);
            float br = radius * 0.075f;
            for (int i = 0; i < 6; i++)
            {
                float a = (i + 0.5f) * Mathf.PI / 3f;
                Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius * 0.56f;
                mb.Cylinder(p + Vector3.up * (width / 2f + cap), br, br * 0.9f, br * 0.8f, 6);
                mb.Cylinder(p - Vector3.up * (width / 2f + cap + br * 0.8f), br * 0.9f, br, br * 0.8f, 6);
            }
        }

        /// <summary>Glied entlang +Z, Gelenkachse Y, +X ist die Außenseite (Knie): Holme, Panzerschalen, Hydraulik.</summary>
        public static void Limb(MeshBuilder mb, float length, float width, float height, float joint, int slot = Main, bool shell = true)
        {
            float m = Mathf.Min(width, height);
            mb.Sub(Frame);
            for (int s = -1; s <= 1; s += 2) mb.Box(new Vector3(0, s * width * 0.36f, length / 2f), new Vector3(height * 0.56f, width * 0.14f, length), m * 0.05f);
            mb.Box(new Vector3(0, 0, length * 0.5f), new Vector3(height * 0.3f, width * 0.58f, length * 0.88f), m * 0.05f);
            if (shell)
            {
                mb.Sub(slot);
                mb.Box(new Vector3(height * 0.3f, 0, length * 0.36f), new Vector3(height * 0.36f, width * 1.06f, length * 0.42f), m * 0.12f);
                mb.Box(new Vector3(height * 0.27f, 0, length * 0.72f), new Vector3(height * 0.3f, width * 0.94f, length * 0.2f), m * 0.1f);
                Bolt(mb, new Vector3(height * 0.3f, width * 0.53f, length * 0.2f), Vector3.up, m * 0.06f);
                Bolt(mb, new Vector3(height * 0.3f, width * 0.53f, length * 0.52f), Vector3.up, m * 0.06f);
                Bolt(mb, new Vector3(height * 0.3f, -width * 0.53f, length * 0.2f), Vector3.down, m * 0.06f);
                Bolt(mb, new Vector3(height * 0.3f, -width * 0.53f, length * 0.52f), Vector3.down, m * 0.06f);
            }
            Hub(mb, Vector3.zero, joint, width * 1.2f);
            RobotParts.Piston(mb, new Vector3(-height * 0.36f, 0, length * 0.14f), new Vector3(-height * 0.36f, 0, length * 0.84f), m * 0.1f);
        }

        /// <summary>Rad quer zur X-Achse, Mittelpunkt im Ursprung: Reifen mit Profilstollen, Felge mit Speichen, Radmuttern.</summary>
        public static void Wheel(MeshBuilder mb, float radius, float width)
        {
            mb.Push(); mb.Rotate(0, 0, 90f);
            float hw = width / 2f;
            mb.Sub(Rubber);
            mb.Lathe(new List<Vector2>
            {
                new Vector2(radius * 0.6f, -hw * 0.82f), new Vector2(radius * 0.9f, -hw), new Vector2(radius * 0.985f, -hw * 0.72f), new Vector2(radius, -hw * 0.3f),
                new Vector2(radius, hw * 0.3f), new Vector2(radius * 0.985f, hw * 0.72f), new Vector2(radius * 0.9f, hw), new Vector2(radius * 0.6f, hw * 0.82f),
            }, 18);
            // Stollen
            int lugs = radius > 0.08f ? 18 : 12;
            for (int i = 0; i < lugs; i++)
            {
                float a = i * Mathf.PI * 2f / lugs;
                mb.Push(); mb.Rotate(0, a * Mathf.Rad2Deg, 0); mb.Translate(radius * 1.005f, (i % 2 == 0 ? -1f : 1f) * hw * 0.34f, 0);
                mb.Box(Vector3.zero, new Vector3(radius * 0.05f, hw * 0.78f, radius * 0.15f));
                mb.Pop();
            }
            // Felge
            mb.Sub(Metal);
            mb.Cylinder(new Vector3(0, -hw * 0.7f, 0), radius * 0.62f, radius * 0.62f, hw * 1.4f, 14);
            mb.Lathe(new List<Vector2> { new Vector2(radius * 0.6f, hw * 0.7f), new Vector2(radius * 0.68f, hw * 0.86f), new Vector2(radius * 0.62f, hw * 0.92f) }, 14);
            mb.Lathe(new List<Vector2> { new Vector2(radius * 0.62f, -hw * 0.92f), new Vector2(radius * 0.68f, -hw * 0.86f), new Vector2(radius * 0.6f, -hw * 0.7f) }, 14);
            mb.Sub(Frame);
            for (int s = -1; s <= 1; s += 2)
            {
                // Speichenstern
                for (int i = 0; i < 5; i++)
                {
                    mb.Push(); mb.Rotate(0, i * 72f, 0);
                    mb.Box(new Vector3(radius * 0.32f, s * hw * 0.74f, 0), new Vector3(radius * 0.5f, hw * 0.08f, radius * 0.13f), radius * 0.01f);
                    mb.Pop();
                }
                mb.Cylinder(new Vector3(0, s > 0 ? hw * 0.7f : -hw * 0.86f, 0), radius * 0.24f, radius * 0.24f, hw * 0.16f, 10);
            }
            mb.Sub(Metal);
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 5; i++)
                {
                    float a = (i + 0.5f) * Mathf.PI * 0.4f;
                    Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius * 0.15f;
                    mb.Cylinder(p + Vector3.up * (s > 0 ? hw * 0.86f : -hw * 0.86f - radius * 0.03f), radius * 0.028f, radius * 0.028f, radius * 0.03f, 6);
                }
            mb.Sub(Chrome);
            mb.Cylinder(new Vector3(0, -hw * 0.95f, 0), radius * 0.07f, radius * 0.07f, hw * 1.9f, 8);
            mb.Pop();
        }

        /// <summary>Schraube: Unterlegscheibe und Sechskantkopf.</summary>
        public static void Bolt(MeshBuilder mb, Vector3 pos, Vector3 normal, float radius = 0.008f)
        {
            mb.Sub(Metal);
            mb.Push(); mb.Translate(pos); mb.Rotate(Quaternion.FromToRotation(Vector3.up, normal));
            mb.Cylinder(Vector3.zero, radius * 1.35f, radius * 1.35f, radius * 0.2f, 8);
            mb.Cylinder(new Vector3(0, radius * 0.2f, 0), radius, radius * 0.9f, radius * 0.6f, 6);
            mb.Pop();
        }

        /// <summary>Durchhängendes Kabel zwischen zwei Punkten, an beiden Enden verschraubt.</summary>
        public static void Cable(MeshBuilder mb, Vector3 a, Vector3 b, float sag, float radius, int slot = Rubber)
        {
            mb.Sub(slot);
            var pts = new List<Vector3>();
            for (int i = 0; i <= 8; i++)
            {
                float t = i / 8f;
                pts.Add(Vector3.Lerp(a, b, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * sag);
            }
            mb.Tube(pts, radius, 6, null, false);
            mb.Sub(Metal);
            for (int e = 0; e < 2; e++)
            {
                Vector3 p = e == 0 ? pts[0] : pts[8];
                Vector3 d = e == 0 ? pts[1] - pts[0] : pts[7] - pts[8];
                if (d.sqrMagnitude < 1e-8f) continue;
                mb.Push(); mb.Translate(p); mb.Rotate(Quaternion.FromToRotation(Vector3.up, d.normalized));
                mb.Cylinder(new Vector3(0, -radius * 0.4f, 0), radius * 1.5f, radius * 1.35f, radius * 2.2f, 6);
                mb.Pop();
            }
        }

        /// <summary>Kameraobjektiv entlang +Z: Flansch, Tubus mit Stellringen, Gegenlichtblende, Frontring.</summary>
        public static void LensBarrel(MeshBuilder mb, Vector3 pos, float radius, float length)
        {
            mb.Push(); mb.Translate(pos); mb.Rotate(90f, 0, 0);
            mb.Sub(Metal);
            mb.Cylinder(new Vector3(0, -length * 0.02f, 0), radius * 1.3f, radius * 1.3f, length * 0.07f, 16);
            mb.Sub(Frame);
            mb.Cylinder(new Vector3(0, length * 0.05f, 0), radius * 1.15f, radius * 1.02f, length * 0.55f, 18);
            mb.Cylinder(new Vector3(0, length * 0.6f, 0), radius, radius * 1.04f, length * 0.4f, 18, false, false);
            // Innenwand der Blende
            mb.Cylinder(new Vector3(0, length * 0.62f, 0), radius * 0.9f, radius * 0.94f, length * 0.38f, 18, true, false);
            // geriffelte Stellringe
            mb.Sub(Rubber);
            mb.Cylinder(new Vector3(0, length * 0.14f, 0), radius * 1.2f, radius * 1.2f, length * 0.1f, 20, false, false);
            mb.Cylinder(new Vector3(0, length * 0.36f, 0), radius * 1.14f, radius * 1.14f, length * 0.12f, 20, false, false);
            mb.Sub(Metal);
            mb.Cylinder(new Vector3(0, length * 0.26f, 0), radius * 1.16f, radius * 1.16f, length * 0.03f, 18, false, false);
            mb.Cylinder(new Vector3(0, length * 0.94f, 0), radius * 1.08f, radius * 1.08f, length * 0.06f, 18, false, false);
            mb.Sub(Chrome);
            mb.Cylinder(new Vector3(0, length * 0.5f, 0), radius * 1.1f, radius * 1.1f, length * 0.02f, 18, false, false);
            mb.Pop();
        }

        /// <summary>Flacher Ring in der XY-Ebene (Iris, Leuchtring), blickt nach +Z.</summary>
        public static void Ring(MeshBuilder mb, float inner, float outer, int segments = 20)
        {
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0), d1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0);
                mb.Quad(d0 * inner, d0 * outer, d1 * outer, d1 * inner, Vector3.forward, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                mb.Quad(d1 * inner, d1 * outer, d0 * outer, d0 * inner, Vector3.back, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            }
        }

        /// <summary>Kreisscheibe in der XY-Ebene, blickt nach +Z.</summary>
        public static void Disc(MeshBuilder mb, float radius, int segments = 18)
        {
            int c = mb.Vert(Vector3.zero, Vector3.forward, new Vector2(0.5f, 0.5f));
            int first = mb.VertexCount;
            for (int i = 0; i <= segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                mb.Vert(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * radius, Vector3.forward, Vector2.zero);
            }
            for (int i = 0; i < segments; i++) mb.Tri(c, first + i, first + i + 1);
        }

        /// <summary>Antenne entlang +Y: Fuß mit Federwendel, Stab, Kugelspitze.</summary>
        public static void Antenna(MeshBuilder mb, Vector3 pos, float height, float bend = 0f)
        {
            mb.Sub(Metal);
            var pts = new List<Vector3>();
            for (int i = 0; i <= 6; i++)
            {
                float t = i / 6f;
                pts.Add(pos + new Vector3(bend * t * t, height * t, 0));
            }
            mb.Tube(pts, 0.0055f, 5, t => 1f - 0.5f * t, false);
            mb.Sub(Accent);
            mb.Sphere(pts[6], Vector3.one * 0.012f, 8, 6);
            mb.Sub(Frame);
            mb.Cylinder(pos, 0.016f, 0.012f, 0.014f, 8);
            mb.Sub(Chrome);
            RobotParts.Spring(mb, pos + Vector3.up * 0.014f, pos + Vector3.up * 0.05f, 0.0085f, 0.0022f, 5);
        }

        // ------------------------------------------------------------------ Zusammenbau

        public static Robot Core(GameObject root, string designation, RobotClass cls, float health, float eyeHeight)
        {
            root.layer = LayerMask.NameToLayer("Roboter");
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            var robot = root.AddComponent<Robot>();
            robot.designation = designation;
            robot.robotClass = cls;
            robot.maxHealth = health;
            robot.eyeHeight = eyeHeight;
            robot.eyeGreen = Forge.LoadMat("AugeGruen");
            robot.eyeYellow = Forge.LoadMat("AugeGelb");
            robot.eyeRed = Forge.LoadMat("AugeRot");
            robot.eyeOff = Forge.LoadMat("RoboDunkel");
            return robot;
        }

        public static Light EyeLight(Transform parent, Vector3 pos, float range = 2.5f, float intensity = 1.4f)
        {
            var go = Forge.Child(parent, "Augenlicht", pos);
            var l = go.AddComponent<Light>();
            // Blick als Lichtkegel: färbt, worauf die Maschine schaut, statt sie selbst zu überstrahlen
            l.type = LightType.Spot;
            l.spotAngle = 78f;
            l.innerSpotAngle = 28f;
            l.range = range * 2.4f;
            l.intensity = intensity * 6f;
            l.color = new Color(0.25f, 1f, 0.5f);
            l.shadows = LightShadows.None;
            return l;
        }

        public static GameObject Finish(GameObject root, string name)
        {
            Forge.SetLayerRecursive(root, LayerMask.NameToLayer("Roboter"));
            var prefab = Forge.SavePrefab(root, PrefabFolder, name);
            LibraryForge.Prefab(name, prefab);
            return prefab;
        }
    }
}
