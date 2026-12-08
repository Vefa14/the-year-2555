using System.IO;
using UnityEditor;
using UnityEngine;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Baut die Texturstapel der Bodenschichten für den Gelände-Shader:
    /// Stapel A = Farbe + Verdeckung, Stapel N = Normale (xy) + Höhe + Glätte. Reihenfolge wie TerrainForge.Defs.
    /// Quellen: Poly Haven und ambientCG (CC0), Rohdaten in Quellen/ – fehlen sie, bleiben vorhandene Stapel bestehen.
    /// </summary>
    public static class TerrainLayerForge
    {
        public const int Size = 2048;
        public const string AlbedoPath = Forge.Textures + "/Bodenschichten_A.asset";
        public const string NormalPath = Forge.Textures + "/Bodenschichten_N.asset";

        struct Src
        {
            public string name, color, normal, rough, ao, height; public bool armPacked;
        }

        static Src PolyHaven(string id)
        {
            string flat = $"{Forge.Textures}/Boden/{id}_flach_";
            string raw = $"Quellen/polyhaven/{id}/{id}_";
            return new Src
            {
                name = id,
                color = File.Exists(flat + "diff.jpg") ? flat + "diff.jpg" : raw + "diff.jpg",
                normal = File.Exists(flat + "nor.jpg") ? flat + "nor.jpg" : raw + "nor.jpg",
                rough = raw + "arm.jpg", ao = raw + "arm.jpg", height = raw + "disp.jpg", armPacked = true
            };
        }

        static Src AmbientCg(string id) => new Src
        {
            name = id,
            color = PbrForge.Raw(id, "Color"), normal = PbrForge.Raw(id, "NormalGL"), rough = PbrForge.Raw(id, "Roughness"),
            ao = PbrForge.Raw(id, "AmbientOcclusion"), height = PbrForge.Raw(id, "Displacement"), armPacked = false
        };

        static Src[] Sources() => new[]
        {
            PolyHaven("forrest_ground_01"), PolyHaven("forest_leaves_02"), PolyHaven("rock_face"), PolyHaven("rocky_terrain_02"),
            PolyHaven("sand_01"), PolyHaven("coast_sand_01"), AmbientCg("Asphalt018"), PolyHaven("burned_ground_01"), AmbientCg("PavingStones036"),
        };

        static Color32[] Load(string file, bool linear)
        {
            if (string.IsNullOrEmpty(file) || !File.Exists(file)) return null;
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, linear);
            t.LoadImage(File.ReadAllBytes(file));
            if (t.width != Size || t.height != Size)
            {
                var rt = RenderTexture.GetTemporary(Size, Size, 0, RenderTextureFormat.ARGB32, linear ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB);
                Graphics.Blit(t, rt);
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var r = new Texture2D(Size, Size, TextureFormat.RGBA32, false, linear);
                r.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
                r.Apply();
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(t);
                t = r;
            }
            var px = t.GetPixels32();
            Object.DestroyImmediate(t);
            return px;
        }

        /// <summary>Großräumige Schwankungen der Höhenkarte entfernen und spreizen: die Überblendung soll dem Korn folgen, nicht der Beleuchtung des Scans.</summary>
        static byte[] FlattenHeight(Color32[] src)
        {
            const int k = 64;
            int cell = Size / k;
            var low = new float[k * k];
            for (int cy = 0; cy < k; cy++)
            for (int cx = 0; cx < k; cx++)
            {
                float sum = 0f;
                for (int y = 0; y < cell; y += 4)
                for (int x = 0; x < cell; x += 4) sum += src[(cy * cell + y) * Size + cx * cell + x].r;
                low[cy * k + cx] = sum / ((cell / 4) * (cell / 4));
            }
            var res = new float[Size * Size];
            double mean = 0, var = 0;
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float fx = (x + 0.5f) / cell - 0.5f, fy = (y + 0.5f) / cell - 0.5f;
                int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
                float tx = fx - x0, ty = fy - y0;
                int xa = ((x0 % k) + k) % k, xb = (xa + 1) % k, ya = ((y0 % k) + k) % k, yb = (ya + 1) % k;
                float l = Mathf.Lerp(Mathf.Lerp(low[ya * k + xa], low[ya * k + xb], tx), Mathf.Lerp(low[yb * k + xa], low[yb * k + xb], tx), ty);
                float v = src[y * Size + x].r - l;
                res[y * Size + x] = v;
                mean += v;
            }
            mean /= res.Length;
            for (int i = 0; i < res.Length; i += 7) var += (res[i] - mean) * (res[i] - mean);
            float sd = Mathf.Sqrt((float)(var / (res.Length / 7))) + 0.001f;
            var o = new byte[res.Length];
            for (int i = 0; i < res.Length; i++) o[i] = (byte)Mathf.Clamp(128f + (res[i] - (float)mean) / sd * 46f, 0f, 255f);
            return o;
        }

        public static bool Exists() => File.Exists(AlbedoPath) && File.Exists(NormalPath);

        [MenuItem("Y2555/Bodenschichten-Stapel bauen")]
        public static void BuildForced() => Build(true);

        public static void Build(bool force = false)
        {
            if (!force && Exists()) return;
            var srcs = Sources();
            foreach (var s in srcs)
                if (s.color == null || !File.Exists(s.color) || s.normal == null || !File.Exists(s.normal))
                {
                    Forge.Fail($"Bodenquelle fehlt: {s.name} (Tools/fetch_polyhaven.py bzw. fetch_ambientcg.py)");
                    return;
                }
            int n = srcs.Length;
            var arrA = new Texture2DArray(Size, Size, n, TextureFormat.BC7, true, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            var arrN = new Texture2DArray(Size, Size, n, TextureFormat.BC7, true, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            for (int i = 0; i < n; i++)
            {
                var s = srcs[i];
                var col = Load(s.color, false);
                var nor = Load(s.normal, true);
                var rough = Load(s.rough, true);
                var ao = s.ao == s.rough ? rough : Load(s.ao, true);
                var hsrc = Load(s.height, true);
                byte[] height = hsrc != null ? FlattenHeight(hsrc) : null;
                var a = new Color32[Size * Size];
                var nn = new Color32[Size * Size];
                for (int p = 0; p < a.Length; p++)
                {
                    byte aoV = ao != null ? ao[p].r : (byte)255;
                    byte rV = rough != null ? (s.armPacked ? rough[p].g : rough[p].r) : (byte)210;
                    byte hV = height != null ? height[p] : (byte)((col[p].r + col[p].g + col[p].b) / 3);
                    a[p] = new Color32(col[p].r, col[p].g, col[p].b, aoV);
                    nn[p] = new Color32(nor[p].r, nor[p].g, hV, (byte)(255 - rV));
                }
                var ta = new Texture2D(Size, Size, TextureFormat.RGBA32, true, false);
                ta.SetPixels32(a); ta.Apply(true);
                EditorUtility.CompressTexture(ta, TextureFormat.BC7, TextureCompressionQuality.Normal);
                var tn = new Texture2D(Size, Size, TextureFormat.RGBA32, true, true);
                tn.SetPixels32(nn); tn.Apply(true);
                EditorUtility.CompressTexture(tn, TextureFormat.BC7, TextureCompressionQuality.Normal);
                for (int mip = 0; mip < ta.mipmapCount; mip++)
                {
                    arrA.SetPixelData(ta.GetPixelData<byte>(mip), mip, i);
                    arrN.SetPixelData(tn.GetPixelData<byte>(mip), mip, i);
                }
                Object.DestroyImmediate(ta);
                Object.DestroyImmediate(tn);
                Forge.Log($"Bodenschicht {i}: {s.name}");
            }
            arrA.Apply(false, false);
            arrN.Apply(false, false);
            Save(arrA, AlbedoPath);
            Save(arrN, NormalPath);
            AssetDatabase.SaveAssets();
            Forge.Log("Bodenschichten-Stapel gebaut");
        }

        static void Save(Texture2DArray tex, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Texture2DArray>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(tex, existing);
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(tex);
            }
            else AssetDatabase.CreateAsset(tex, path);
        }
    }
}
