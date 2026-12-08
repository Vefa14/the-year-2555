using UnityEditor;
using UnityEngine;
using Y2555.Core;
using Y2555.World;

namespace Y2555.EditorTools
{
    /// <summary>Erzeugt die Flickenteppiche des Grasfelds und setzt das Feld in die Hauptszene.</summary>
    public static class GrassForge
    {
        public const string MeshFolder = "Assets/Game/Art/Meshes/Natur";

        /// <summary>
        /// Ein Flicken: gleichmäßig gestreute Pflanzen, jede als ein oder zwei gekreuzte Karten.
        /// Alle Ecken einer Karte sitzen auf dem Wurzelpunkt; der Shader zieht sie auseinander.
        /// </summary>
        static Mesh Patch(string name, float size, float perSquareMeter, int quads, float minW, float maxW, float minH, float maxH, int seed)
        {
            var mb = new MeshBuilder();
            var rng = new Rng(seed);
            int count = Mathf.RoundToInt(size * size * perSquareMeter);
            // geschichtete Streuung: je Zelle ein Punkt, damit keine Löcher und Klumpen entstehen
            int grid = Mathf.CeilToInt(Mathf.Sqrt(count));
            float cell = size / grid;
            for (int gz = 0; gz < grid; gz++)
            for (int gx = 0; gx < grid; gx++)
            {
                Vector3 root = new Vector3(-size * 0.5f + (gx + rng.Value) * cell, 0f, -size * 0.5f + (gz + rng.Value) * cell);
                float w = rng.Range(minW, maxW), h = rng.Range(minH, maxH);
                var col = new Color(rng.Value, rng.Value, rng.Value, rng.Value);
                float a0 = rng.Range(0f, Mathf.PI);
                for (int q = 0; q < quads; q++)
                {
                    float a = a0 + q * Mathf.PI / quads + rng.Range(-0.25f, 0.25f);
                    Vector3 right = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    mb.extra = new Vector2(w, h);
                    int i0 = mb.Vert(root, right, new Vector2(0, 0), col);
                    int i1 = mb.Vert(root, right, new Vector2(0, 1), col);
                    int i2 = mb.Vert(root, right, new Vector2(1, 1), col);
                    int i3 = mb.Vert(root, right, new Vector2(1, 0), col);
                    mb.Tri(i0, i1, i2);
                    mb.Tri(i0, i2, i3);
                }
            }
            var mesh = mb.ToMesh(name);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(size + 3f, 400f, size + 3f));
            return Forge.SaveMesh(mesh, MeshFolder, name);
        }

        public static void BuildMeshes()
        {
            Patch("Grasflicken nah", GrassField.NearPatch, 11f, 2, 0.5f, 0.85f, 0.32f, 0.62f, 71);
            Patch("Grasflicken fern", GrassField.FarPatch, 2.6f, 1, 0.75f, 1.2f, 0.4f, 0.72f, 73);
            Forge.Mat("Grasfeld", "Y2555/Grass", m =>
            {
                m.SetTexture("_MainTex", Forge.LoadTex("Bodenatlas"));
                m.SetTexture("_NormalTex", Forge.LoadTex("Bodenatlas_N"));
                m.SetColor("_Tint", new Color(0.66f, 0.69f, 0.52f));
                m.SetFloat("_SkyGlow", 0.17f);
                m.SetColor("_ColorVar", new Color(0.62f, 0.55f, 0.3f));
                m.SetFloat("_Photo", 1f);
                m.SetFloat("_Spherical", 0.82f);
                m.SetFloat("_NormalStrength", 1f);
                m.SetFloat("_TreeSway", 0f);
                m.SetFloat("_WindAmount", 1f);
                m.SetFloat("_Translucency", 0.75f);
                m.SetFloat("_Smoothness", 0.05f);
                m.SetFloat("_Cutoff", 0.36f);
                m.SetFloat("_AlphaTest", 1f);
                m.SetFloat("_TexStrength", 0f);
                m.SetColor("_EmissionColor", Color.black);
                m.renderQueue = 2460;
                m.enableInstancing = true;
            });
        }

        public static GrassField PlaceField(Transform parent)
        {
            var near = AssetDatabase.LoadAssetAtPath<Mesh>($"{MeshFolder}/Grasflicken nah.asset");
            if (near == null) BuildMeshes();
            var go = Forge.Child(parent, "Grasfeld");
            go.layer = LayerMask.NameToLayer("Welt");
            var field = go.AddComponent<GrassField>();
            field.nearMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{MeshFolder}/Grasflicken nah.asset");
            field.farMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{MeshFolder}/Grasflicken fern.asset");
            field.material = Forge.LoadMat("Grasfeld");
            field.heightMap = AssetDatabase.LoadAssetAtPath<Texture2D>(SkyMapForge.HeightPath);
            field.growthMap = AssetDatabase.LoadAssetAtPath<Texture2D>(SkyMapForge.GrowthPath);
            field.streetMap = AssetDatabase.LoadAssetAtPath<Texture2D>(SkyMapForge.StreetPath);
            return field;
        }
    }
}
