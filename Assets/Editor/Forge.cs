using System.IO;
using UnityEditor;
using UnityEngine;

namespace Y2555.EditorTools
{
    /// <summary>Gemeinsame Helfer für alle Editor-Generatoren.</summary>
    public static class Forge
    {
        public const string Art = "Assets/Game/Art";
        public const string Meshes = "Assets/Game/Art/Meshes";
        public const string Materials = "Assets/Game/Art/Materials";
        public const string Textures = "Assets/Game/Art/Textures";
        public const string Audio = "Assets/Game/Art/Audio";
        public const string Prefabs = "Assets/Game/Prefabs";
        public const string Scenes = "Assets/Game/Scenes";
        public const string Settings = "Assets/Settings";

        /// <summary>Wie smoothstep im Shader: 0 unter a, 1 über b.</summary>
        public static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        public static void Log(string msg) => Debug.Log("Y2555: " + msg);
        public static void Fail(string msg) => Debug.LogError("Y2555-FEHLER: " + msg);

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        public static Mesh SaveMesh(Mesh mesh, string folder, string name)
        {
            EnsureFolder(folder);
            string path = $"{folder}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            mesh.name = name;
            if (existing != null)
            {
                existing.Clear();
                EditorUtility.CopySerialized(mesh, existing);
                existing.name = name;
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(mesh);
                return existing;
            }
            MeshUtility.Optimize(mesh);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        public static Material Mat(string name, string shader, System.Action<Material> setup = null, string folder = null)
        {
            folder = folder ?? Materials;
            EnsureFolder(folder);
            string path = $"{folder}/{name}.mat";
            var sh = Shader.Find(shader);
            if (sh == null) { Fail("Shader fehlt: " + shader); sh = Shader.Find("Universal Render Pipeline/Lit"); }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(sh) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != sh) mat.shader = sh;
            mat.enableInstancing = true;
            setup?.Invoke(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static Material LoadMat(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{Materials}/{name}.mat");

        public static Texture2D SavePng(Texture2D tex, string name, bool linear, bool alpha, TextureWrapMode wrap = TextureWrapMode.Repeat, int maxSize = 2048, bool mips = true, bool readable = false, TextureImporterType type = TextureImporterType.Default)
        {
            EnsureFolder(Textures);
            string path = $"{Textures}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = type;
            imp.sRGBTexture = !linear;
            imp.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            imp.alphaIsTransparency = alpha && !linear;
            imp.wrapMode = wrap;
            imp.mipmapEnabled = mips;
            imp.maxTextureSize = maxSize;
            imp.anisoLevel = 4;
            imp.isReadable = readable;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static Texture2D LoadTex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Textures}/{name}.png");

        public static GameObject SavePrefab(GameObject go, string folder, string name)
        {
            EnsureFolder(folder);
            string path = $"{folder}/{name}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        public static GameObject LoadPrefab(string relative) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}/{relative}.prefab");

        public static GameObject Child(Transform parent, string name, Vector3 localPos = default, Quaternion? localRot = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot ?? Quaternion.identity;
            return go;
        }

        public static MeshRenderer Render(GameObject go, Mesh mesh, params Material[] mats)
        {
            var mf = go.GetComponent<MeshFilter>();
            if (mf == null) mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr == null) mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            return mr;
        }

        public static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetLayerRecursive(t.gameObject, layer);
        }

        public static void SetStaticRecursive(GameObject go, StaticEditorFlags flags)
        {
            GameObjectUtility.SetStaticEditorFlags(go, flags);
            foreach (Transform t in go.transform) SetStaticRecursive(t.gameObject, flags);
        }
    }
}
