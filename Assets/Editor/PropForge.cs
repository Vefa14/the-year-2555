using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Gescannte Requisiten und Felsen (Poly Haven, CC0): übernimmt die mit Tools/prepare_props.sh vereinfachten FBX-Dateien
    /// samt Texturen ins Projekt und baut daraus Prefabs mit zwei Detailstufen. Fehlen die Rohdaten, bleiben vorhandene Prefabs bestehen.
    /// </summary>
    public static class PropForge
    {
        public const string SourceModels = "Quellen/polyhaven_modelle";
        public const string SourceFbx = "Quellen/polyhaven_fbx";
        public const string ModelFolder = "Assets/Game/Art/Modelle";
        public const string PrefabFolder = "Assets/Game/Prefabs/Requisiten";
        public const string MaterialFolder = "Assets/Game/Art/Materials/Requisiten";

        public class Def
        {
            public string name, id, parts;   // parts: "*" = jedes Objekt ein eigenes Prefab (Name + Nummer), sonst Liste der Objektnamen
            public int texSize = 1024;
            public float moss = -1f;         // -1: kein Moos
            public bool collider = true;
            public float scale = 1f;
            public Color tint = Color.white;
            /// <summary>Felsartig: runder Kollisionskörper aus der groben Stufe, dazu eine feine Gesteinsschicht für die Nahsicht.</summary>
            public bool rock;
            public Def(string name, string id, string parts, int texSize = 1024, float moss = -1f, bool collider = true, float scale = 1f)
            { this.name = name; this.id = id; this.parts = parts; this.texSize = texSize; this.moss = moss; this.collider = collider; this.scale = scale; }
        }

        public static readonly List<Def> Defs = new List<Def>
        {
            new Def("Moosfels", "rock_moss_set_01", "*", 1024, 0.35f) { rock = true },
            new Def("Moosstein", "rock_moss_set_02", "*", 1024, 0.35f) { rock = true },
            new Def("Findling", "boulder_01", "*", 2048, 0.25f) { rock = true },
            new Def("Felswand A", "rock_face_01", "*", 2048, 0.2f) { rock = true },
            new Def("Felswand B", "rock_face_02", "*", 2048, 0.2f) { rock = true },
            new Def("Wuestenfels A", "namaqualand_boulder_02", "*", 1024) { rock = true },
            new Def("Wuestenfels B", "namaqualand_boulder_03", "*", 1024) { rock = true },
            new Def("Wuestenfels C", "namaqualand_boulder_04", "*", 1024) { rock = true },
            new Def("Wuestenfels D", "namaqualand_boulder_05", "*", 1024) { rock = true },
            new Def("Baumstumpf A", "tree_stump_01", "*", 1024, 0.4f),
            new Def("Baumstumpf B", "tree_stump_02", "*", 1024, 0.4f),
            new Def("Totstamm", "dead_tree_trunk", "*", 1024, 0.4f),
            new Def("Wurzelstock", "root_cluster_01", "*", 1024, 0.4f),
            new Def("Klimageraet", "exterior_aircon_unit", "exterior_aircon_unit", 1024, -1f, false),
            new Def("Klimageraet rostig", "exterior_aircon_unit", "exterior_aircon_unit_rusted", 1024, -1f, false),
            new Def("Muelltonne", "metal_trash_can", "metal_trash_can_rust,metal_trash_can_rust_lid,metal_trash_can_rust_handle_left,metal_trash_can_rust_handle_right", 512),
            new Def("Schaltkasten A", "utility_box_01", "*", 512),
            new Def("Schaltkasten B", "utility_box_02", "*", 512),
            new Def("Stromkasten", "power_box_01", "+", 512, -1f, false),
            new Def("Muellsack", "trashbag", "*", 512, -1f, false),
            new Def("Fass A", "Barrel_01", "*", 512),
            new Def("Fass B", "barrel_03", "*", 512),
            new Def("Betonsperre A", "concrete_road_barrier", "*", 1024, 0.2f),
            new Def("Betonsperre B", "concrete_road_barrier_02", "*", 1024, 0.2f),
            new Def("Hydrant", "fire_hydrant", "fire_hydrant_aged,fire_hydrant_cap_01_aged,fire_hydrant_cap_02_aged,fire_hydrant_cap_03_aged,fire_hydrant_chain_aged", 512),
            new Def("Sitzbank", "modular_street_seating", "*", 1024),
            new Def("Wagen unter Plane", "covered_car", "+", 2048, 0.15f),
            new Def("Altreifen", "old_tyre", "*", 512, -1f, false),
            new Def("Karton", "cardboard_box_01", "*", 512, -1f, false),
            new Def("Holzkiste", "wooden_crate_02", "+", 512),
            new Def("Plastikkiste", "plastic_crate_02", "*", 512, -1f, false),
            new Def("Zementsack", "cement_bag", "*", 512, -1f, false),
            new Def("Rolltor", "rollershutter_door", "*", 1024, -1f, false),
            new Def("Rollladen", "rollershutter_window_01", "*", 1024, -1f, false),
            new Def("Kamera", "security_camera_01", "*", 512, -1f, false),
            new Def("Wandleuchte", "industrial_wall_lamp", "*", 512, -1f, false),
            new Def("Feuertreppe", "modular_fire_escape", "*", 1024, -1f, false),
            new Def("Rohre", "modular_pipes", "*", 1024, -1f, false),
            new Def("Luftkanal", "modular_airduct_rectangular_01", "*", 1024, -1f, false),
            new Def("Kanaldeckel", "water_manhole_cover", "+", 512, -1f, false),
            new Def("Generator", "portable_generator", "+", 1024),
            new Def("Sackkarre", "hand_truck", "*", 512, -1f, false),
            new Def("Kanister", "metal_jerrycan", "*", 512, -1f, false),
            new Def("Gasflasche", "propane_tank", "*", 512, -1f, false),
            new Def("Maschendrahtzaun", "modular_chainlink_fence", "*", 1024, -1f, false),
            new Def("Plastikstuhl", "plastic_monobloc_chair_01", "*", 512, -1f, false),
            new Def("Altlaterne", "street_lamp_01", "*", 1024, -1f, false),
            new Def("Fernsprecher", "korean_public_payphone_01", "*", 1024, -1f, false),
            new Def("Flutlicht", "flood_lights", "*", 1024, -1f, false),
            new Def("Regenrinne", "modular_metal_gutter", "*", 1024, -1f, false),
            new Def("Kabelstrang", "modular_electric_cables", "*", 1024, -1f, false),
        };

        [System.Serializable] class GltfImage { public string uri; }
        [System.Serializable] class GltfTexture { public int source; }
        [System.Serializable] class GltfTexRef { public int index = -1; }
        [System.Serializable] class GltfPbr { public GltfTexRef baseColorTexture = new GltfTexRef(); public GltfTexRef metallicRoughnessTexture = new GltfTexRef(); }
        [System.Serializable] class GltfMaterial { public string name; public GltfPbr pbrMetallicRoughness = new GltfPbr(); public GltfTexRef normalTexture = new GltfTexRef(); public string alphaMode; }
        [System.Serializable] class GltfRoot { public GltfImage[] images; public GltfTexture[] textures; public GltfMaterial[] materials; }

        static string Safe(string s)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in s) sb.Append(char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '_');
            return sb.ToString();
        }

        static Color32[] Pixels(string file, out int w, out int h)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            t.LoadImage(File.ReadAllBytes(file));
            w = t.width; h = t.height;
            var px = t.GetPixels32();
            Object.DestroyImmediate(t);
            return px;
        }

        static void SetupTexture(string path, bool normal, bool linear, int size, bool alpha)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp == null) return;
            imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = !linear && !normal;
            imp.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.maxTextureSize = size;
            imp.anisoLevel = 4;
            imp.mipmapEnabled = true;
            imp.textureCompression = TextureImporterCompression.Compressed;
            imp.SaveAndReimport();
        }

        /// <summary>Texturen und Materialien eines Modells übernehmen; liefert Materialname (aus der Datei) → Material.</summary>
        static Dictionary<string, Material> ImportMaterials(string id, int texSize, float moss, bool rock = false)
        {
            var result = new Dictionary<string, Material>();
            string src = $"{SourceModels}/{id}";
            string dst = $"{ModelFolder}/{id}";
            Forge.EnsureFolder(dst);
            Forge.EnsureFolder(MaterialFolder);
            string[] gltfs = Directory.Exists(src) ? Directory.GetFiles(src, "*.gltf") : new string[0];
            if (gltfs.Length == 0) return result;
            var root = JsonUtility.FromJson<GltfRoot>(File.ReadAllText(gltfs[0]));
            if (root.materials == null) return result;
            var mossSet = PbrForge.Load("Moos");
            foreach (var gm in root.materials)
            {
                string mname = Safe(gm.name ?? "Material");
                string Image(GltfTexRef r)
                {
                    if (r == null || r.index < 0 || root.textures == null || r.index >= root.textures.Length) return null;
                    int si = root.textures[r.index].source;
                    if (root.images == null || si < 0 || si >= root.images.Length) return null;
                    string uri = root.images[si].uri;
                    if (string.IsNullOrEmpty(uri) || uri.Contains("..")) return null;
                    string f = Path.Combine(src, uri);
                    return File.Exists(f) ? f : null;
                }
                string color = Image(gm.pbrMetallicRoughness.baseColorTexture), normal = Image(gm.normalTexture), orm = Image(gm.pbrMetallicRoughness.metallicRoughnessTexture);
                if (color == null) continue;
                string aPath = $"{dst}/{mname}_A{Path.GetExtension(color)}", nPath = $"{dst}/{mname}_N{(normal != null ? Path.GetExtension(normal) : ".jpg")}", mPath = $"{dst}/{mname}_M.png";
                if (!File.Exists(aPath)) { File.Copy(color, aPath, true); SetupTexture(aPath, false, false, texSize, false); }
                if (normal != null && !File.Exists(nPath)) { File.Copy(normal, nPath, true); SetupTexture(nPath, true, true, texSize, false); }
                if (!File.Exists(mPath))
                {
                    Color32[] px;
                    int w = 4, h = 4;
                    if (orm != null)
                    {
                        var o = Pixels(orm, out w, out h);
                        bool arm = Path.GetFileName(orm).Contains("_arm_");
                        px = new Color32[o.Length];
                        for (int i = 0; i < o.Length; i++)
                            px[i] = arm ? new Color32(o[i].b, o[i].r, 128, (byte)(255 - o[i].g)) : new Color32(0, 255, 128, (byte)(255 - o[i].g));
                    }
                    else
                    {
                        px = new Color32[16];
                        for (int i = 0; i < px.Length; i++) px[i] = new Color32(0, 255, 128, 60);
                    }
                    var t = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
                    t.SetPixels32(px); t.Apply();
                    File.WriteAllBytes(mPath, t.EncodeToPNG());
                    Object.DestroyImmediate(t);
                    SetupTexture(mPath, false, true, texSize, true);
                }
                var mat = Forge.Mat($"{Safe(id)}_{mname}", "Y2555/Prop", m =>
                {
                    m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(aPath));
                    m.SetTexture("_NormalTex", normal != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(nPath) : null);
                    m.SetTexture("_MaskTex", AssetDatabase.LoadAssetAtPath<Texture2D>(mPath));
                    m.SetTexture("_MossTex", mossSet.albedo);
                    m.mainTextureScale = Vector2.one;
                    m.SetColor("_Tint", Color.white);
                    m.SetColor("_MossColor", new Color(0.7f, 0.74f, 0.56f));
                    m.SetFloat("_MossAmount", moss);
                    m.SetFloat("_NormalStrength", 1f);
                    m.SetFloat("_WindAmount", 0f);
                    m.SetFloat("_TreeSway", 0f);
                    m.SetFloat("_Smoothness", 1f);
                    // Felsen werden stark vergrößert: eine fein gekachelte Gesteinsschicht hält sie aus der Nähe scharf
                    m.SetTexture("_DetailTex", rock ? AssetDatabase.LoadAssetAtPath<Texture2D>(Forge.Textures + "/Boden/rock_face_flach_diff.jpg") : null);
                    m.SetTexture("_DetailNormal", rock ? AssetDatabase.LoadAssetAtPath<Texture2D>(Forge.Textures + "/Boden/rock_face_flach_nor.jpg") : null);
                    m.SetFloat("_DetailAmount", rock ? 0.65f : 0f);
                    m.SetFloat("_DetailTile", 2.4f);
                }, MaterialFolder);
                result[gm.name ?? "Material"] = mat;
                result[mname] = mat;
            }
            return result;
        }

        static GameObject ImportModel(string id)
        {
            string src = $"{SourceFbx}/{id}.fbx";
            string dst = $"{ModelFolder}/{id}/{Safe(id)}.fbx";
            if (!File.Exists(dst))
            {
                if (!File.Exists(src)) return null;
                Forge.EnsureFolder($"{ModelFolder}/{id}");
                File.Copy(src, dst, true);
                AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceUpdate);
                var imp = (ModelImporter)AssetImporter.GetAtPath(dst);
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
                imp.importBlendShapes = false;
                imp.importAnimation = false;
                imp.importCameras = false;
                imp.importLights = false;
                imp.isReadable = false;
                imp.meshCompression = ModelImporterMeshCompression.Off;
                imp.importNormals = ModelImporterNormals.Import;
                imp.importTangents = ModelImporterTangents.CalculateMikk;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(dst);
        }

        public static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{name}.prefab");

        /// <summary>Alle Prefabs, deren Name mit prefix beginnt (z. B. alle "Moosfels …").</summary>
        public static List<GameObject> LoadAll(string prefix)
        {
            var list = new List<GameObject>();
            if (!AssetDatabase.IsValidFolder(PrefabFolder)) return list;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string n = Path.GetFileNameWithoutExtension(path);
                if (n == prefix || n.StartsWith(prefix + " ")) list.Add(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            }
            list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return list;
        }

        [MenuItem("Y2555/Requisiten übernehmen")]
        public static void BuildAll()
        {
            Forge.EnsureFolder(PrefabFolder);
            int built = 0, missing = 0;
            foreach (var d in Defs)
            {
                var model = ImportModel(d.id);
                if (model == null) { missing++; continue; }
                var mats = ImportMaterials(d.id, d.texSize, d.moss, d.rock);
                // Objekte der Datei: Name → (Stufe 0, Stufe 1)
                var parts = new Dictionary<string, (Transform l0, Transform l1)>();
                foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true))
                {
                    string n = mf.name;
                    bool l1 = n.EndsWith("_L1");
                    string key = l1 ? n.Substring(0, n.Length - 3) : n;
                    parts.TryGetValue(key, out var e);
                    if (l1) e.l1 = mf.transform; else e.l0 = mf.transform;
                    parts[key] = e;
                }
                var groups = new List<(string prefab, List<string> names)>();
                var keys = new List<string>(parts.Keys);
                keys.Sort(string.CompareOrdinal);
                if (d.parts == "*")
                {
                    // jedes Objekt ein eigenes Prefab; bei Bausätzen trägt es den Namen des Teils
                    foreach (string k in keys)
                    {
                        string shortName = k.StartsWith(d.id + "_") ? k.Substring(d.id.Length + 1) : k;
                        groups.Add((keys.Count == 1 ? d.name : $"{d.name} {shortName}", new List<string> { k }));
                    }
                }
                else if (d.parts == "+") groups.Add((d.name, keys));
                else groups.Add((d.name, new List<string>(d.parts.Split(','))));

                foreach (var g in groups)
                {
                    var root = new GameObject(g.prefab);
                    var r0 = new List<Renderer>(); var r1 = new List<Renderer>();
                    foreach (string n in g.names)
                    {
                        if (!parts.TryGetValue(n.Trim(), out var e) || e.l0 == null) continue;
                        for (int lod = 0; lod < 2; lod++)
                        {
                            var srcT = lod == 0 ? e.l0 : e.l1;
                            if (srcT == null) continue;
                            var smf = srcT.GetComponent<MeshFilter>();
                            var smr = srcT.GetComponent<MeshRenderer>();
                            var child = Forge.Child(root.transform, srcT.name);
                            child.transform.SetPositionAndRotation(srcT.position * d.scale, srcT.rotation);
                            child.transform.localScale = srcT.lossyScale * d.scale;
                            var use = new Material[smr.sharedMaterials.Length];
                            for (int m = 0; m < use.Length; m++)
                            {
                                string mn = smr.sharedMaterials[m] != null ? smr.sharedMaterials[m].name : "";
                                if (!mats.TryGetValue(mn, out use[m]) && !mats.TryGetValue(Safe(mn), out use[m]))
                                    foreach (var kv in mats) { use[m] = kv.Value; break; }
                            }
                            var mr = Forge.Render(child, smf.sharedMesh, use);
                            (lod == 0 ? r0 : r1).Add(mr);
                        }
                    }
                    if (r0.Count == 0) { Object.DestroyImmediate(root); continue; }
                    // Ursprung auf die Standfläche legen
                    var b = r0[0].bounds;
                    foreach (var r in r0) b.Encapsulate(r.bounds);
                    Vector3 shift = new Vector3(-b.center.x, -b.min.y, -b.center.z);
                    foreach (Transform c in root.transform) c.position += shift;
                    b.center += shift;
                    if (r1.Count > 0)
                    {
                        var lg = root.AddComponent<LODGroup>();
                        float size = Mathf.Max(b.size.x, b.size.y, b.size.z);
                        lg.SetLODs(new[] { new LOD(Mathf.Clamp(size * 0.07f, 0.06f, 0.35f), r0.ToArray()), new LOD(Mathf.Clamp(size * 0.006f, 0.006f, 0.03f), r1.ToArray()) });
                        lg.fadeMode = LODFadeMode.None;
                        lg.RecalculateBounds();
                    }
                    if (d.rock)
                    {
                        var src = (r1.Count > 0 ? r1[0] : r0[0]).GetComponent<MeshFilter>();
                        var mc = src.gameObject.AddComponent<MeshCollider>();
                        mc.sharedMesh = src.sharedMesh;
                        mc.convex = true;
                    }
                    else if (d.collider)
                    {
                        var bc = root.AddComponent<BoxCollider>();
                        bc.center = b.center;
                        bc.size = Vector3.Scale(b.size, new Vector3(0.82f, 0.92f, 0.82f));
                    }
                    Forge.SetLayerRecursive(root, LayerMask.NameToLayer("Welt"));
                    Forge.SavePrefab(root, PrefabFolder, g.prefab);
                    built++;
                }
            }
            AssetDatabase.SaveAssets();
            Forge.Log($"Requisiten: {built} Prefabs gebaut, {missing} Modelle ohne Quelle");
        }
    }
}
