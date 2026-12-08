using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Y2555.Core;

namespace Y2555.EditorTools
{
    /// <summary>Kleine Prüfszene für Shader und Licht. Nicht Teil des Spiels.</summary>
    public static class TestStage
    {
        public const string ScenePath = "Assets/Game/Scenes/Pruefstand.unity";

        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneKit.CreateEnvironment(6.35f);
            var root = new GameObject("Pruefstand");

            // Boden
            var mb = new MeshBuilder();
            mb.Box(new Vector3(0, -0.5f, 0), new Vector3(400, 1, 400));
            Forge.Render(Forge.Child(root.transform, "Boden"), mb.ToMesh("Boden"), Forge.LoadMat("Beton"));

            // Körper mit Fasen
            mb.Clear();
            mb.Box(new Vector3(0, 1, 0), new Vector3(2, 2, 2), 0.12f);
            mb.Cylinder(new Vector3(3, 0, 0), 0.8f, 0.6f, 2.4f, 20);
            mb.Sphere(new Vector3(-3, 1, 0), Vector3.one, 24, 14);
            Forge.Render(Forge.Child(root.transform, "Stahl"), mb.ToMesh("Koerper"), Forge.LoadMat("Stahl"));

            mb.Clear();
            mb.Box(new Vector3(0, 1, 4), new Vector3(2, 2, 2), 0.12f);
            mb.Cylinder(new Vector3(3, 0, 4), 0.8f, 0.6f, 2.4f, 20);
            mb.Sphere(new Vector3(-3, 1, 4), Vector3.one, 24, 14);
            Forge.Render(Forge.Child(root.transform, "Lack"), mb.ToMesh("Koerper2"), Forge.LoadMat("LackOrange"));

            mb.Clear();
            mb.Box(new Vector3(6, 1, 2), new Vector3(2, 2, 2), 0.12f);
            mb.Sphere(new Vector3(6, 3, 2), Vector3.one * 0.8f, 24, 14);
            Forge.Render(Forge.Child(root.transform, "Rost"), mb.ToMesh("Koerper3"), Forge.LoadMat("Rost"));

            mb.Clear();
            mb.Sphere(new Vector3(-6, 1.2f, 2), Vector3.one * 0.5f, 20, 12);
            Forge.Render(Forge.Child(root.transform, "Auge"), mb.ToMesh("Auge"), Forge.LoadMat("AugeGruen"));

            // Türme mit Fassade
            string[] fac = { "FassadeHell", "FassadeDunkel", "FassadeWarm", "FassadeGlas", "FassadeNeon" };
            for (int i = 0; i < 9; i++)
            {
                mb.Clear();
                float w = 22 + (i * 7 % 13), d = 20 + (i * 5 % 11), h = 60 + (i * 37 % 150);
                Tower(mb, w, d, h, i * 0.137f + 0.05f);
                var go = Forge.Child(root.transform, "Turm " + i, new Vector3(-120 + i * 34, 0, 70 + (i % 3) * 40));
                Forge.Render(go, mb.ToMesh("Turm" + i), Forge.LoadMat(fac[i % fac.Length]));
            }

            // Wasserbecken
            mb.Clear();
            mb.Quad(new Vector3(-30, 0.05f, -40), new Vector3(-30, 0.05f, -8), new Vector3(30, 0.05f, -8), new Vector3(30, 0.05f, -40));
            Forge.Render(Forge.Child(root.transform, "Wasser"), mb.ToMesh("Wasser"), Forge.LoadMat("Wasser"));
            mb.Clear();
            mb.Box(new Vector3(0, -2, -24), new Vector3(60, 3.9f, 32));
            // Becken: Boden abgesenkt -> einfache Wanne aus dunklem Beton unter dem Wasser
            Forge.Render(Forge.Child(root.transform, "Becken"), mb.ToMesh("Becken"), Forge.LoadMat("BetonDunkel"));

            // Blattkarten
            mb.Clear();
            var rng = new Rng(5);
            for (int i = 0; i < 60; i++)
            {
                Vector3 c = new Vector3(-9, 2.2f, 3) + rng.OnSphere * rng.Range(0.2f, 1.6f);
                mb.Push();
                mb.Translate(c);
                mb.Rotate(Quaternion.LookRotation(rng.OnSphere));
                mb.color = new Color(1f, rng.Range(0.5f, 1f), rng.Value, rng.Value);
                mb.Quad(new Vector3(-0.7f, -0.7f, 0), new Vector3(-0.7f, 0.7f, 0), new Vector3(0.7f, 0.7f, 0), new Vector3(0.7f, -0.7f, 0));
                mb.Pop();
            }
            var leafMesh = mb.ToMesh("Blaetter");
            // Normalen kugelförmig
            var ns = leafMesh.normals; var ps = leafMesh.vertices;
            for (int i = 0; i < ns.Length; i++) ns[i] = (ps[i] - new Vector3(-9, 1.8f, 3)).normalized;
            leafMesh.normals = ns;
            Forge.Render(Forge.Child(root.transform, "Laub"), leafMesh, Forge.LoadMat("LaubFest"));

            // Hologramm
            mb.Clear();
            mb.Quad(new Vector3(9, 1, 6), new Vector3(9, 7, 6), new Vector3(13, 7, 6), new Vector3(13, 1, 6));
            Forge.Render(Forge.Child(root.transform, "Holo"), mb.ToMesh("Holo"), Forge.LoadMat("HoloReklame"));

            SceneKit.Shot(root.transform, "P1 Materialien", new Vector3(-1, 2.2f, -7.5f), new Vector3(0, 1.2f, 2));
            SceneKit.Shot(root.transform, "P2 Gegenlicht", new Vector3(-60, 3f, 20), new Vector3(60, 40f, 110));
            SceneKit.Shot(root.transform, "P3 Mittag", new Vector3(-1, 2.2f, -9.5f), new Vector3(0, 1.2f, 2), 12f);
            SceneKit.Shot(root.transform, "P4 Nacht", new Vector3(-60, 3f, 20), new Vector3(60, 40f, 110), 23f);
            SceneKit.Shot(root.transform, "P5 Wasser", new Vector3(-20, 3f, -50), new Vector3(30, 0f, -10));

            Forge.EnsureFolder(Forge.Scenes);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Forge.Log("Prüfstand gebaut");
        }

        static void Tower(MeshBuilder mb, float w, float d, float h, float seed)
        {
            mb.extra = new Vector2(seed, h);
            float hw = w / 2, hd = d / 2;
            Vector3[] c = { new Vector3(-hw, 0, -hd), new Vector3(hw, 0, -hd), new Vector3(hw, 0, hd), new Vector3(-hw, 0, hd) };
            float u = 0;
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = c[i], b = c[(i + 1) % 4];
                float len = Vector3.Distance(a, b);
                Vector3 n = Vector3.Cross(Vector3.up, (b - a).normalized);
                mb.Quad(a, a + Vector3.up * h, b + Vector3.up * h, b, -n,
                    new Vector2(u, 0), new Vector2(u, h), new Vector2(u + len, h), new Vector2(u + len, 0));
                u += len;
            }
            mb.Quad(c[0] + Vector3.up * h, c[3] + Vector3.up * h, c[2] + Vector3.up * h, c[1] + Vector3.up * h);
        }

        public static void BuildAndShoot()
        {
            Build();
            ScreenshotTool.CaptureOpenScenes("", 1920, 1080, "");
        }
    }
}
