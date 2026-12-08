using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Backt Fernbilder der Bäume: jede Baumform wird von vorn und von der Seite in einen Atlas gezeichnet.
    /// In der Ferne stehen dann zwei gekreuzte Tafeln mit genau der Silhouette des echten Baums.
    /// </summary>
    public static class TreeBaker
    {
        public const int Cols = 8, Rows = 4, TileW = 256, TileH = 512;
        public const int Width = Cols * TileW, Height = Rows * TileH;

        public class Entry
        {
            public Mesh mesh;
            public Material[] materials;
            public Bounds bounds;
            public Vector4 uvA, uvB;
        }

        static Vector4 TileUV(int tile)
        {
            int col = tile % Cols, row = tile / Cols;
            const float pad = 1.5f;
            return new Vector4((col * TileW + pad) / Width, (row * TileH + pad) / Height, (TileW - 2 * pad) / Width, (TileH - 2 * pad) / Height);
        }

        public static void Bake(List<Entry> entries, string name)
        {
            var shader = Shader.Find("Hidden/Y2555/TreeBake");
            if (shader == null) { Forge.Fail("Shader für die Baumbilder fehlt"); return; }
            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.Create();
            var cmd = new CommandBuffer { name = "Baumbilder" };
            cmd.SetRenderTarget(rt);
            cmd.ClearRenderTarget(true, true, new Color(0, 0, 0, 0));
            var temp = new List<Material>();
            for (int e = 0; e < entries.Count && e * 2 + 1 < Cols * Rows; e++)
            {
                var en = entries[e];
                var b = en.bounds;
                Vector3 c = new Vector3(b.center.x, 0f, b.center.z);
                float half = Mathf.Max(b.extents.x, b.extents.z);
                float depth = half * 2f + 2f;
                for (int view = 0; view < 2; view++)
                {
                    int tile = e * 2 + view;
                    Vector3 forward = view == 0 ? Vector3.forward : Vector3.left;
                    Vector3 eye = c - forward * (half + 1f);
                    var viewM = Matrix4x4.Scale(new Vector3(1, 1, -1)) * Matrix4x4.TRS(eye, Quaternion.LookRotation(forward, Vector3.up), Vector3.one).inverse;
                    var proj = GL.GetGPUProjectionMatrix(Matrix4x4.Ortho(-half, half, b.min.y, b.max.y, 0.05f, depth + 2f), false);
                    cmd.SetViewProjectionMatrices(viewM, proj);
                    cmd.SetViewport(new Rect((tile % Cols) * TileW, (tile / Cols) * TileH, TileW, TileH));
                    for (int s = 0; s < en.mesh.subMeshCount && s < en.materials.Length; s++)
                    {
                        var src = en.materials[s];
                        var m = new Material(shader);
                        temp.Add(m);
                        m.SetTexture("_MainTex", src.GetTexture("_MainTex"));
                        m.SetColor("_Tint", src.HasProperty("_Tint") ? src.GetColor("_Tint") : Color.white);
                        bool leaf = src.shader.name == "Y2555/Foliage";
                        m.SetFloat("_Clip", leaf ? 1f : 0f);
                        var st = src.mainTextureScale;
                        m.SetVector("_Scale", leaf ? new Vector4(1, 1, 0, 0) : new Vector4(st.x, st.y, 0, 0));
                        cmd.DrawMesh(en.mesh, Matrix4x4.identity, m, s, 0);
                    }
                    if (view == 0) en.uvA = TileUV(tile); else en.uvB = TileUV(tile);
                }
            }
            Graphics.ExecuteCommandBuffer(cmd);
            cmd.Release();
            RenderTexture.active = rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            foreach (var m in temp) Object.DestroyImmediate(m);
            rt.Release();
            Object.DestroyImmediate(rt);

            // Farbe in die durchsichtigen Bereiche ausdehnen
            var px = tex.GetPixels32();
            int n = px.Length;
            var filled = new bool[n];
            for (int i = 0; i < n; i++) filled[i] = px[i].a > 10;
            for (int pass = 0; pass < 12; pass++)
            {
                var next = (bool[])filled.Clone();
                for (int y = 1; y < Height - 1; y++)
                for (int x = 1; x < Width - 1; x++)
                {
                    int i = y * Width + x;
                    if (filled[i]) continue;
                    int r = 0, g = 0, bl = 0, cnt = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        int j = k == 0 ? i - 1 : (k == 1 ? i + 1 : (k == 2 ? i - Width : i + Width));
                        if (!filled[j]) continue;
                        r += px[j].r; g += px[j].g; bl += px[j].b; cnt++;
                    }
                    if (cnt == 0) continue;
                    px[i] = new Color32((byte)(r / cnt), (byte)(g / cnt), (byte)(bl / cnt), 0);
                    next[i] = true;
                }
                filled = next;
            }
            for (int i = 0; i < n; i++) if (!filled[i]) px[i] = new Color32(40, 60, 30, 0);
            tex.SetPixels32(px);
            tex.Apply();
            string path = $"{Forge.Textures}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = true;
            imp.alphaSource = TextureImporterAlphaSource.FromInput;
            imp.alphaIsTransparency = false;
            imp.mipMapsPreserveCoverage = true;
            imp.alphaTestReferenceValue = 0.4f;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.maxTextureSize = 2048;
            imp.anisoLevel = 2;
            imp.mipmapEnabled = true;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
        }
    }
}
