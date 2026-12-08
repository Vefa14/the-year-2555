using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Übernimmt CC0-PBR-Sätze (ambientCG, siehe CREDITS.md) aus Quellen/ambientCG ins Projekt.
    /// Je Satz entstehen drei Texturen: _A Albedo (ggf. mit Deckkraft), _N Normale, _M Maske (R Metall, G Verdeckung, B Höhe, A Glätte).
    /// Die Rohdaten lädt Tools/fetch_ambientcg.py; liegen sie nicht vor, bleiben vorhandene Projekt-Texturen unberührt.
    /// </summary>
    public static class PbrForge
    {
        public const string Source = "Quellen/ambientCG";
        public const string Folder = Forge.Textures + "/PBR";

        public class Set
        {
            public Texture2D albedo, normal, mask;
            public Color mean = Color.gray;
        }

        struct Entry
        {
            public string name, id; public int size; public bool alpha; public float metal; public bool clamp;
            public Entry(string name, string id, int size, bool alpha = false, float metal = 0f, bool clamp = false)
            { this.name = name; this.id = id; this.size = size; this.alpha = alpha; this.metal = metal; this.clamp = clamp; }
        }

        static readonly Entry[] Entries =
        {
            new Entry("BetonPlatte", "Concrete007", 2048),
            new Entry("Planken", "Planks012", 1024),
            new Entry("PlankenGrau", "Planks023A", 1024),
            new Entry("Segeltuch", "Fabric045", 1024),
            new Entry("Ziegel", "Bricks059", 1024),
            new Entry("BetonSchalung", "Concrete029", 2048),
            new Entry("BetonRoh", "Concrete016", 1024),
            new Entry("BetonBruch", "Concrete041C", 1024),
            new Entry("BetonHell", "Concrete034", 1024),
            new Entry("AsphaltBruch", "Asphalt018", 2048),
            new Entry("AsphaltRiss", "Asphalt011", 1024),
            new Entry("Fahrbahn", "Road008B", 2048),
            new Entry("FahrbahnFlick", "Road010B", 1024),
            new Entry("PflasterMoos", "PavingStones036", 2048),
            new Entry("Platten", "PavingStones029", 1024),
            new Entry("PflasterFisch", "PavingStones040", 1024),
            new Entry("BlechNieten", "MetalPlates002", 2048, false, 1f),
            new Entry("BlechRostig", "MetalPlates013", 2048, false, 1f),
            new Entry("BlechDunkel", "MetalPlates006", 1024, false, 1f),
            new Entry("BlechRost", "MetalPlates011", 1024, false, 1f),
            new Entry("BlechWabe", "MetalPlates015A", 1024, false, 1f),
            new Entry("Wellblech", "CorrugatedSteel005", 1024, false, 1f),
            new Entry("WellblechRost", "CorrugatedSteel007B", 1024, false, 1f),
            new Entry("Rolltor", "CorrugatedSteel009", 1024, false, 1f),
            new Entry("LackAbgeplatzt", "PaintedMetal010", 2048, false, 0f),
            new Entry("LackFleckig", "PaintedMetal012", 1024, false, 0f),
            new Entry("Warnstreifen", "PaintedMetal016", 1024, false, 0f),
            new Entry("RostA", "Rust004", 1024, false, 0f),
            new Entry("RostB", "Rust007", 1024, false, 0f),
            new Entry("Riffelblech", "DiamondPlate005D", 1024, false, 1f),
            new Entry("Gitterrost", "MetalWalkway004", 1024, true, 1f),
            new Entry("Gitterzaun", "Fence007B", 1024, true, 1f),
            new Entry("Maschendraht", "Fence003", 1024, true, 1f),
            new Entry("Solarmodul", "SolarPanel002", 1024, false, 0f),
            new Entry("Kacheln", "Tiles018", 1024),
            new Entry("Putz", "PaintedPlaster008", 1024),
            new Entry("RindeEiche", "Bark001", 2048),
            new Entry("RindeKiefer", "Bark012", 2048),
            new Entry("RindeMoos", "Bark014", 1024),
            new Entry("Moos", "Moss002", 1024),
            new Entry("Laufspur1", "Leaking001", 2048, true, 0f, true),
            new Entry("Laufspur2", "Leaking003", 2048, true, 0f, true),
            new Entry("Laufspur3", "Leaking004", 2048, true, 0f, true),
            new Entry("Schachtdeckel", "ManholeCover005", 1024, true, 1f, true),
            new Entry("Schachtdeckel2", "ManholeCover002", 1024, false, 1f, true),
            new Entry("Gully", "Grate001", 1024, true, 1f, true),
            new Entry("WarnschildAchtung", "Sign002", 1024, true, 0f, true),
            new Entry("WarnschildStrahlung", "Sign007", 1024, true, 0f, true),
            new Entry("WarnschildStrom", "Sign009", 1024, true, 0f, true),
            new Entry("Graffiti", "GraffitiSet001", 2048, true, 0f, true),
            new Entry("Asphaltschaden", "AsphaltDamageSet001", 2048, true, 0f, true),
            new Entry("Laubstreu", "ScatteredLeaves008", 1024, true),
            new Entry("Waffenstahl", "Metal031", 1024, false, 1f),
            new Entry("StahlGeschwaerzt", "Metal046B", 1024, false, 1f),
            new Entry("StahlBlank", "Metal009", 1024, false, 1f),
            new Entry("StahlMatt", "Metal038", 1024, false, 1f),
            new Entry("Messing", "Metal042B", 1024, false, 1f),
            new Entry("Kupfer", "Metal047B", 1024, false, 1f),
            new Entry("Chrom", "Metal049A", 1024, false, 1f),
            new Entry("Polymer", "Plastic012A", 1024),
            new Entry("PolymerGlatt", "Plastic006", 1024),
            new Entry("Gummi", "Rubber004", 1024),
            new Entry("Carbon", "Fabric004", 1024),
            new Entry("Gewebe", "Fabric031", 1024),
            new Entry("Leder", "Leather002", 1024),
            new Entry("Polster", "Leather010", 1024),
            // Zuhause: warme Böden, Stoffe, Leder, Dachwiese
            new Entry("Parkett", "WoodFloor051", 1024),
            new Entry("Fischgrat", "WoodFloor034", 1024),
            new Entry("Edelholz", "Wood092", 1024),
            new Entry("Teppich", "Carpet016", 1024),
            new Entry("Wolle", "Fabric085", 1024),
            new Entry("Leinen", "Fabric061", 1024),
            new Entry("Rasen", "Grass004", 1024),
            new Entry("Terrazzo", "Terrazzo013", 1024),
            new Entry("Geflecht", "Wicker013", 1024),
            new Entry("LederWeich", "Leather037", 1024),
        };

        static string Find(string dir, string suffix)
        {
            foreach (var f in Directory.GetFiles(dir))
            {
                string n = Path.GetFileNameWithoutExtension(f);
                if (n.EndsWith("_" + suffix)) return f;
            }
            return null;
        }

        static Color32[] Pixels(string file, bool linear, out int w, out int h)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, linear);
            t.LoadImage(File.ReadAllBytes(file));
            w = t.width; h = t.height;
            var px = t.GetPixels32();
            Object.DestroyImmediate(t);
            return px;
        }

        /// <summary>Rohdatei eines Satzes (z. B. "Color", "Opacity", "NormalGL") – für Generatoren, die selbst komponieren.</summary>
        public static string Raw(string id, string suffix)
        {
            string dir = $"{Source}/{id}";
            return Directory.Exists(dir) ? Find(dir, suffix) : null;
        }

        public static Color32[] RawPixels(string id, string suffix, bool linear, out int w, out int h)
        {
            string f = Raw(id, suffix);
            if (f == null) { w = h = 0; return null; }
            return Pixels(f, linear, out w, out h);
        }

        [MenuItem("Y2555/PBR-Sätze übernehmen")]
        public static void ImportAll()
        {
            Forge.EnsureFolder(Folder);
            int made = 0, missing = 0;
            foreach (var e in Entries)
            {
                int r = Import(e);
                if (r > 0) made++;
                if (r < 0) missing++;
            }
            AssetDatabase.SaveAssets();
            Forge.Log($"PBR-Sätze: {made} neu übernommen, {Entries.Length - made - missing} vorhanden, {missing} ohne Quelle");
        }

        static int Import(Entry e)
        {
            string aJpg = $"{Folder}/{e.name}_A.jpg", aPng = $"{Folder}/{e.name}_A.png";
            string nPath = $"{Folder}/{e.name}_N.jpg", mPath = $"{Folder}/{e.name}_M.png";
            string aPath = e.alpha ? aPng : aJpg;
            if (File.Exists(aPath) && File.Exists(nPath) && File.Exists(mPath)) return 0;
            string dir = $"{Source}/{e.id}";
            if (!Directory.Exists(dir)) { Forge.Fail($"PBR-Quelle fehlt: {e.id} (Tools/fetch_ambientcg.py)"); return -1; }
            string color = Find(dir, "Color"), normal = Find(dir, "NormalGL"), rough = Find(dir, "Roughness");
            string metal = Find(dir, "Metalness"), ao = Find(dir, "AmbientOcclusion"), disp = Find(dir, "Displacement"), opacity = Find(dir, "Opacity");
            if (color == null || normal == null) { Forge.Fail($"PBR-Quelle unvollständig: {e.id}"); return -1; }

            var cpx = Pixels(color, false, out int w, out int h);
            // mittlere Farbe (linear) zum späteren Umfärben
            double mr = 0, mg = 0, mb = 0, mw = 0;
            Color32[] opx = null;
            if (e.alpha && opacity != null)
            {
                opx = Pixels(opacity, true, out int ow, out int oh);
                if (ow != w || oh != h) opx = null;
            }
            for (int i = 0; i < cpx.Length; i += 7)
            {
                float wgt = opx != null ? opx[i].r / 255f : 1f;
                mr += Mathf.GammaToLinearSpace(cpx[i].r / 255f) * wgt;
                mg += Mathf.GammaToLinearSpace(cpx[i].g / 255f) * wgt;
                mb += Mathf.GammaToLinearSpace(cpx[i].b / 255f) * wgt;
                mw += wgt;
            }
            if (mw < 1e-6) mw = 1;
            string mean = string.Format(CultureInfo.InvariantCulture, "{0:F4},{1:F4},{2:F4}", mr / mw, mg / mw, mb / mw);

            if (e.alpha)
            {
                if (opx != null) for (int i = 0; i < cpx.Length; i++) cpx[i].a = opx[i].r;
                var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
                t.SetPixels32(cpx); t.Apply();
                File.WriteAllBytes(aPng, t.EncodeToPNG());
                Object.DestroyImmediate(t);
            }
            else File.Copy(color, aJpg, true);
            File.Copy(normal, nPath, true);

            // Maske
            var mpx = new Color32[w * h];
            Color32[] rpx = rough != null ? Pixels(rough, true, out _, out _) : null;
            Color32[] mepx = metal != null ? Pixels(metal, true, out _, out _) : null;
            Color32[] apx = ao != null ? Pixels(ao, true, out _, out _) : null;
            Color32[] dpx = disp != null ? Pixels(disp, true, out _, out _) : null;
            byte metalDefault = (byte)Mathf.RoundToInt(e.metal * 255f);
            bool sameR = rpx != null && rpx.Length == mpx.Length, sameM = mepx != null && mepx.Length == mpx.Length;
            bool sameA = apx != null && apx.Length == mpx.Length, sameD = dpx != null && dpx.Length == mpx.Length;
            for (int i = 0; i < mpx.Length; i++)
            {
                mpx[i] = new Color32(
                    sameM ? mepx[i].r : metalDefault,
                    sameA ? apx[i].r : (byte)255,
                    sameD ? dpx[i].r : (byte)128,
                    sameR ? (byte)(255 - rpx[i].r) : (byte)90);
            }
            var mt = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
            mt.SetPixels32(mpx); mt.Apply();
            File.WriteAllBytes(mPath, mt.EncodeToPNG());
            Object.DestroyImmediate(mt);

            AssetDatabase.ImportAsset(aPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(nPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(mPath, ImportAssetOptions.ForceUpdate);

            var wrap = e.clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            var ia = (TextureImporter)AssetImporter.GetAtPath(aPath);
            ia.textureType = TextureImporterType.Default;
            ia.sRGBTexture = true;
            ia.alphaSource = e.alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            ia.alphaIsTransparency = e.alpha;
            ia.mipMapsPreserveCoverage = e.alpha;
            ia.alphaTestReferenceValue = 0.4f;
            ia.wrapMode = wrap;
            ia.maxTextureSize = e.size;
            ia.anisoLevel = 8;
            ia.mipmapEnabled = true;
            ia.textureCompression = TextureImporterCompression.Compressed;
            ia.userData = "mittel=" + mean;
            ia.SaveAndReimport();

            var inr = (TextureImporter)AssetImporter.GetAtPath(nPath);
            inr.textureType = TextureImporterType.NormalMap;
            inr.wrapMode = wrap;
            inr.maxTextureSize = e.size;
            inr.anisoLevel = 8;
            inr.mipmapEnabled = true;
            inr.textureCompression = TextureImporterCompression.Compressed;
            inr.SaveAndReimport();

            var im = (TextureImporter)AssetImporter.GetAtPath(mPath);
            im.textureType = TextureImporterType.Default;
            im.sRGBTexture = false;
            im.alphaSource = TextureImporterAlphaSource.FromInput;
            im.alphaIsTransparency = false;
            im.wrapMode = wrap;
            im.maxTextureSize = e.size;
            im.anisoLevel = 4;
            im.mipmapEnabled = true;
            im.textureCompression = TextureImporterCompression.Compressed;
            im.SaveAndReimport();
            return 1;
        }

        static readonly Dictionary<string, Set> cache = new Dictionary<string, Set>();

        public static Set Load(string name)
        {
            if (cache.TryGetValue(name, out var s) && s.albedo != null) return s;
            s = new Set();
            string aPath = $"{Folder}/{name}_A.jpg";
            if (!File.Exists(aPath)) aPath = $"{Folder}/{name}_A.png";
            s.albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(aPath);
            s.normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/{name}_N.jpg");
            s.mask = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/{name}_M.png");
            if (s.albedo == null) { Forge.Fail("PBR-Satz fehlt: " + name); return s; }
            var imp = AssetImporter.GetAtPath(aPath);
            if (imp != null && imp.userData.StartsWith("mittel="))
            {
                var p = imp.userData.Substring(7).Split(',');
                if (p.Length == 3)
                    s.mean = new Color(float.Parse(p[0], CultureInfo.InvariantCulture), float.Parse(p[1], CultureInfo.InvariantCulture), float.Parse(p[2], CultureInfo.InvariantCulture), 1f);
            }
            cache[name] = s;
            return s;
        }
    }
}
