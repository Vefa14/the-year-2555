using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Y2555.Core;

namespace Y2555.World
{
    /// <summary>
    /// Zeichnet alle Bäume der Welt in wenigen instanzierten Aufrufen. Die Bäume bleiben im Gelände gespeichert
    /// (dort liegen auch ihre Kollisionskörper), das Gelände selbst zeichnet sie aber nicht mehr:
    /// Zehntausend Einzelbäume kosten dort zwei Drittel der Bildzeit.
    /// Die Welt ist in Zellen geteilt; je Zelle entscheidet die Entfernung über die Detailstufe.
    /// Jede Pflanze hat mehrere Netzstufen aus demselben Astgerüst (die Form bleibt beim Umschalten) und ein Fernbild.
    /// Schatten: aus der Nähe wirft die Stufe mit vollständigem Laub, weiter weg eigene Schattenstufen mit einem Bruchteil
    /// der Blattkarten. Eine Krone besteht aus Dutzenden übereinanderliegender Karten – für die Schattenkarte zählt nur ihre
    /// gemeinsame Silhouette, und die ändert sich kaum, wenn zwei Drittel der Karten fehlen. Die Füllarbeit sinkt entsprechend.
    /// Der Lichtdurchlass des Laubs bleibt derselbe wie bei vollständigem Laub – die Lichtflecken am Waldboden bleiben.
    /// Laub wird von nah nach fern gezeichnet (eigene Renderwarteschlange je Stufe): Was eine nahe Krone verdeckt, wird dahinter
    /// gar nicht erst berechnet.
    /// </summary>
    [ExecuteAlways]
    public class TreeField : MonoBehaviour
    {
        public const float CellSize = 48f;

        [System.Serializable]
        public class Level
        {
            public Mesh mesh;
            public Material[] materials;
            /// <summary>Entfernung je Meter Baumhöhe, bis zu der die Stufe gilt.</summary>
            public float reach;
        }

        [System.Serializable]
        public class Proto
        {
            public string name;
            /// <summary>Stufen von fein nach grob; die letzte ist das Fernbild (gekreuzte Tafeln).</summary>
            public Level[] levels;
            public float height = 10f;
            /// <summary>Entfernung je Meter Baumhöhe, ab der die Pflanze ganz entfällt.</summary>
            public float cull = 80f;
            public bool shadowsFar = true;
            /// <summary>Eigene Schattenwerfer für mittlere und große Entfernung (weniger Karten); fehlen sie, werfen die Netzstufen.</summary>
            public Level[] shadowLevels;
        }

        public Proto[] protos;
        public float maxDistance = 2200f;
        public float shadowRange = 105f;
        public float lodBias = 1f;
        /// <summary>Schattenwerfer: bis shadowExact das vollständige Laub (Stufe 1), bis shadowMid die mittlere, dahinter die ferne Schattenstufe.</summary>
        public float shadowExact = 30f, shadowMid = 70f;
        /// <summary>Nur für Messläufe: Stufen ausblenden (Bit je Stufe) bzw. Schattenwerfer (Bit 0 nah, 1 mittel, 2 fern, 3 Fernbild).</summary>
        [System.NonSerialized] public int skipLevels, skipShadowLevels;
        const int Casters = 4;
        const int CastExact = 0, CastMid = 1, CastFar = 2, CastBoard = 3;

        public int LastInstances { get; private set; }
        public int LastCalls { get; private set; }
        public int LastCasters { get; private set; }
        public long LastTriangles { get; private set; }
        public long LastShadowTriangles { get; private set; }
        public readonly int[] LastLevels = new int[8];
        public int TreeCount { get; private set; }

        class Cell
        {
            public Vector3 center;
            public float radius;
            public Bounds bounds;
            public int[] start, count;      // je Prototyp ein Abschnitt in den Zellen-Arrays
        }

        Cell[] cells;
        struct Sector { public int first, count; public Bounds bounds; public Vector3 center; public float radius; }
        Sector[] sectors;
        const float SectorSize = 192f;
        Bounds allBounds;
        Matrix4x4[] matrices;          // alle Bäume, nach Zelle und Prototyp sortiert
        float[] scales;
        Vector3[] positions;
        // Varianten je Prototyp: erst die sichtbaren Stufen (ohne Schattenwurf), dann vier Schattenwerfer (nah, mittel, fern, Fernbild).
        // Sichtbares wird je Zelle am Sichtkegel beschnitten, Schatten gehen mit engen Grenzen hinaus,
        // damit jede Schattenkaskade nur zeichnet, was in ihr liegt.
        Matrix4x4[][][] buffers;       // [Prototyp][Variante][Stapel]
        int[][] fill;
        RenderParams[][][] rparams;     // [Prototyp][Variante][Submesh]
        Mesh[][] vmesh;                 // [Prototyp][Variante]
        int[][] vtris;                  // [Prototyp][Variante] Dreiecke je Pflanze
        readonly Dictionary<(Material, int), Material> copies = new Dictionary<(Material, int), Material>();
        Camera only;
        readonly Plane[] planes = new Plane[6];
        bool ready;
        const int Batch = 1023;
        static readonly int ShadowThinId = Shader.PropertyToID("_ShadowThin");

        void OnEnable() { ready = false; cells = null; }

        void OnDisable()
        {
            foreach (var m in copies.Values) if (m != null) { if (Application.isPlaying) Destroy(m); else DestroyImmediate(m); }
            copies.Clear();
            ready = false;
        }

        /// <summary>
        /// Abwandlung eines Materials für eine Variante. Laub (alles mit Ausschnitt) bekommt je sichtbarer Stufe eine eigene
        /// Renderwarteschlange – nah vor fern. (thin: Faktor auf den Lichtdurchlass der Schatten; derzeit ungenutzt.)
        /// </summary>
        Material Variation(Material src, int key, int queue, float thin)
        {
            if (src == null) return null;
            if (copies.TryGetValue((src, key), out var m) && m != null) return m;
            m = new Material(src) { name = src.name + " (" + key + ")", hideFlags = HideFlags.HideAndDontSave };
            if (queue > 0) m.renderQueue = queue;
            if (thin >= 0f && m.HasProperty(ShadowThinId)) m.SetFloat(ShadowThinId, m.GetFloat(ShadowThinId) * thin);
            copies[(src, key)] = m;
            return m;
        }

        /// <summary>Liest die Bäume aus den Geländekacheln und ordnet sie in Zellen.</summary>
        public void Rebuild()
        {
            ready = false;
            if (protos == null || protos.Length == 0) return;
            var terrains = Terrain.activeTerrains;
            var lists = new Dictionary<long, List<(int proto, Matrix4x4 m, float scale, Vector3 pos)>>();
            int total = 0;
            foreach (var t in terrains)
            {
                var data = t.terrainData;
                if (data == null) continue;
                Vector3 origin = t.transform.position, size = data.size;
                var tp = data.treePrototypes;
                // Zuordnung über den Prefab-Namen
                var map = new int[tp.Length];
                for (int i = 0; i < tp.Length; i++)
                {
                    map[i] = -1;
                    if (tp[i].prefab == null) continue;
                    for (int k = 0; k < protos.Length; k++) if (protos[k].name == tp[i].prefab.name) map[i] = k;
                }
                foreach (var inst in data.treeInstances)
                {
                    if (inst.prototypeIndex < 0 || inst.prototypeIndex >= map.Length) continue;
                    int p = map[inst.prototypeIndex];
                    if (p < 0) continue;
                    Vector3 pos = origin + Vector3.Scale(inst.position, size);
                    var m = Matrix4x4.TRS(pos, Quaternion.Euler(0, inst.rotation * Mathf.Rad2Deg, 0), new Vector3(inst.widthScale, inst.heightScale, inst.widthScale));
                    long key = ((long)Mathf.FloorToInt(pos.x / CellSize) << 32) ^ (uint)Mathf.FloorToInt(pos.z / CellSize);
                    if (!lists.TryGetValue(key, out var list)) { list = new List<(int, Matrix4x4, float, Vector3)>(); lists[key] = list; }
                    list.Add((p, m, inst.heightScale, pos));
                    total++;
                }
                t.treeDistance = 0f;        // das Gelände zeichnet seine Bäume nicht mehr selbst
            }
            TreeCount = total;
            matrices = new Matrix4x4[total];
            scales = new float[total];
            positions = new Vector3[total];
            cells = new Cell[lists.Count];
            int ci = 0, at = 0;
            // Zellen nach Sektoren ordnen: Schattenwerfer werden sektorweise gezeichnet, damit jede Schattenkaskade nur ihre Nachbarschaft sieht
            var keys = new List<long>(lists.Keys);
            int per = Mathf.RoundToInt(SectorSize / CellSize);
            long SectorOf(long key) { int cx = (int)(key >> 32), cz = (int)(uint)(key & 0xffffffff); return ((long)Mathf.FloorToInt((float)cx / per) << 32) ^ (uint)Mathf.FloorToInt((float)cz / per); }
            keys.Sort((a, b) => SectorOf(a).CompareTo(SectorOf(b)));
            var sectorList = new List<Sector>();
            long current = long.MinValue;
            foreach (long key in keys)
            {
                var list = lists[key];
                long sk = SectorOf(key);
                if (sk != current) { sectorList.Add(new Sector { first = ci, count = 0 }); current = sk; }
                var sec = sectorList[sectorList.Count - 1]; sec.count++; sectorList[sectorList.Count - 1] = sec;
                list.Sort((a, b) => a.proto.CompareTo(b.proto));
                var cell = new Cell { start = new int[protos.Length], count = new int[protos.Length] };
                Vector3 min = list[0].pos, max = list[0].pos;
                float top = 0f;
                for (int i = 0; i < list.Count; i++)
                {
                    var e = list[i];
                    if (cell.count[e.proto] == 0) cell.start[e.proto] = at;
                    cell.count[e.proto]++;
                    matrices[at] = e.m; scales[at] = e.scale; positions[at] = e.pos;
                    min = Vector3.Min(min, e.pos); max = Vector3.Max(max, e.pos);
                    top = Mathf.Max(top, protos[e.proto].height * e.scale);
                    at++;
                }
                max.y += top;
                Vector3 pad = new Vector3(top * 0.6f, 2f, top * 0.6f);
                cell.bounds = new Bounds((min + max) * 0.5f, max - min + pad * 2f);
                cell.center = cell.bounds.center;
                cell.radius = cell.bounds.extents.magnitude;
                cells[ci++] = cell;
            }
            sectors = sectorList.ToArray();
            for (int i = 0; i < sectors.Length; i++)
            {
                var b = cells[sectors[i].first].bounds;
                for (int k = 1; k < sectors[i].count; k++) b.Encapsulate(cells[sectors[i].first + k].bounds);
                sectors[i].bounds = b; sectors[i].center = b.center; sectors[i].radius = b.extents.magnitude;
            }
            allBounds = new Bounds(Vector3.zero, new Vector3(WorldMap.Size * 1.2f, 2000f, WorldMap.Size * 1.2f));
            int count = protos.Length;
            sortItems = new Matrix4x4[count][][];
            sortKeys = new float[count][][];
            sortCount = new int[count][];
            buffers = new Matrix4x4[count][][];
            fill = new int[count][];
            rparams = new RenderParams[count][][];
            vmesh = new Mesh[count][];
            vtris = new int[count][];
            int layer = LayerMask.NameToLayer("Welt");
            for (int p = 0; p < count; p++)
            {
                var proto = protos[p];
                int levels = proto.levels != null ? proto.levels.Length : 0;
                int variants = levels + Casters;
                buffers[p] = new Matrix4x4[variants][];
                fill[p] = new int[variants];
                rparams[p] = new RenderParams[variants][];
                vmesh[p] = new Mesh[variants];
                vtris[p] = new int[variants];
                sortItems[p] = new Matrix4x4[levels][];
                sortKeys[p] = new float[levels][];
                sortCount[p] = new int[levels];
                for (int l = 0; l < levels; l++) { sortItems[p][l] = new Matrix4x4[64]; sortKeys[p][l] = new float[64]; }
                if (levels == 0) continue;
                for (int v = 0; v < variants; v++)
                {
                    Level level;
                    int queue = 0; float thin = -1f; int key;
                    if (v < levels) { level = proto.levels[v]; key = v; queue = 2450 + Mathf.Min(v, 9); }
                    else
                    {
                        int c = v - levels;
                        bool own = proto.shadowLevels != null && proto.shadowLevels.Length == 2 && proto.shadowLevels[0] != null && proto.shadowLevels[0].mesh != null && proto.shadowLevels[1] != null && proto.shadowLevels[1].mesh != null;
                        key = 100 + c;
                        if (c == CastExact) level = proto.levels[Mathf.Min(1, levels - 1)];
                        // Der Lichtdurchlass des Laubs (_ShadowThin) bleibt bei allen Werfern derselbe: Er lässt in jeder Schicht dieselben
                        // Punkte der Schattenkarte offen, der Waldboden bekommt also unabhängig von der Kartenzahl denselben Anteil Licht.
                        else if (c == CastMid) level = own ? proto.shadowLevels[0] : proto.levels[Mathf.Clamp(2, 0, levels - 1)];
                        else if (c == CastFar) level = own ? proto.shadowLevels[1] : proto.levels[Mathf.Clamp(3, 0, levels - 1)];
                        else level = proto.levels[levels - 1];
                    }
                    vmesh[p][v] = level.mesh;
                    long t = 0;
                    if (level.mesh != null) for (int sm = 0; sm < level.mesh.subMeshCount; sm++) t += level.mesh.GetIndexCount(sm) / 3;
                    vtris[p][v] = (int)t;
                    buffers[p][v] = new Matrix4x4[Batch];
                    var mats = level.materials;
                    rparams[p][v] = new RenderParams[mats != null ? mats.Length : 0];
                    for (int s = 0; s < rparams[p][v].Length; s++)
                    {
                        var mat = mats[s];
                        if (mat == null) continue;
                        // nur Laub (Ausschnitt-Warteschlange) wird abgewandelt; Rinde bleibt, wie sie ist
                        bool cutout = mat.renderQueue >= 2450 && mat.renderQueue < 2500;
                        if (cutout && (queue > 0 || thin >= 0f)) mat = Variation(mat, key, v < levels ? queue : 0, thin);
                        rparams[p][v][s] = new RenderParams(mat)
                        {
                            layer = layer >= 0 ? layer : 0,
                            shadowCastingMode = v < levels ? ShadowCastingMode.Off : ShadowCastingMode.ShadowsOnly,
                            receiveShadows = true,
                            worldBounds = new Bounds(Vector3.zero, new Vector3(WorldMap.Size * 1.2f, 2000f, WorldMap.Size * 1.2f)),
                        };
                    }
                }
            }
            ready = total > 0;
        }

        readonly Matrix4x4[] single = new Matrix4x4[1];

        // Sichtbare Netzstufen werden je Bild gesammelt und von nah nach fern geordnet abgeschickt: Innerhalb eines Aufrufs
        // zeichnet die Grafikkarte in dieser Reihenfolge, und was eine nahe Krone verdeckt, wird dahinter nicht mehr berechnet.
        Matrix4x4[][][] sortItems;      // [Prototyp][Stufe]
        float[][][] sortKeys;
        int[][] sortCount;

        void Collect(int p, int l, in Matrix4x4 m, float distance)
        {
            int n = sortCount[p][l];
            if (n == sortItems[p][l].Length)
            {
                System.Array.Resize(ref sortItems[p][l], n * 2);
                System.Array.Resize(ref sortKeys[p][l], n * 2);
            }
            sortItems[p][l][n] = m; sortKeys[p][l][n] = distance; sortCount[p][l] = n + 1;
        }

        void SubmitSorted()
        {
            for (int p = 0; p < protos.Length; p++)
            {
                int levels = protos[p].levels.Length;
                for (int l = 0; l < levels - 1; l++)
                {
                    int n = sortCount[p][l];
                    if (n == 0) continue;
                    System.Array.Sort(sortKeys[p][l], sortItems[p][l], 0, n);
                    int at = 0;
                    while (at < n)
                    {
                        int take = Mathf.Min(Batch, n - at);
                        System.Array.Copy(sortItems[p][l], at, buffers[p][l], 0, take);
                        fill[p][l] = take;
                        Flush(p, l, allBounds);
                        at += take;
                    }
                    sortCount[p][l] = 0;
                }
            }
        }

        /// <summary>Alle Materialien, mit denen das Feld zeichnet (für Messläufe).</summary>
        public IEnumerable<Material> DrawnMaterials()
        {
            if (rparams == null) yield break;
            foreach (var perProto in rparams)
                if (perProto != null) foreach (var perVariant in perProto)
                    if (perVariant != null) foreach (var rp in perVariant) if (rp.material != null) yield return rp.material;
        }

        bool Skipped(int p, int v)
        {
            int levels = protos[p].levels.Length;
            return v < levels ? (skipLevels & (1 << v)) != 0 : (skipShadowLevels & (1 << (v - levels))) != 0;
        }

        void Single(int p, int v, Bounds bounds)
        {
            var mesh = vmesh[p][v];
            if (mesh == null || Skipped(p, v)) return;
            var rp = rparams[p][v];
            for (int s = 0; s < rp.Length && s < mesh.subMeshCount; s++)
            {
                if (rp[s].material == null) continue;
                rp[s].camera = only;
                rp[s].worldBounds = bounds;
                Graphics.RenderMeshInstanced(rp[s], mesh, s, single, 1);
                LastCalls++;
            }
            if (v >= protos[p].levels.Length) { LastCasters++; LastShadowTriangles += vtris[p][v]; }
        }

        void Flush(int p, int v, Bounds bounds)
        {
            int n = fill[p][v];
            if (n == 0) return;
            var mesh = Skipped(p, v) ? null : vmesh[p][v];
            if (mesh != null)
            {
                var rp = rparams[p][v];
                for (int s = 0; s < rp.Length && s < mesh.subMeshCount; s++)
                {
                    if (rp[s].material == null) continue;
                    rp[s].camera = only;
                    rp[s].worldBounds = bounds;
                    Graphics.RenderMeshInstanced(rp[s], mesh, s, buffers[p][v], n);
                    LastCalls++;
                }
            }
            if (v < protos[p].levels.Length)
            {
                LastInstances += n; LastTriangles += (long)n * vtris[p][v];
                if (v < LastLevels.Length) LastLevels[v] += n;
            }
            else { LastCasters += n; LastShadowTriangles += (long)n * vtris[p][v]; }
            fill[p][v] = 0;
        }

        /// <summary>Stufe einer Pflanze in der Entfernung dd; h = Höhe mal Blickfeldfaktor.</summary>
        static int LevelAt(Proto proto, float dd, float h)
        {
            var levels = proto.levels;
            int last = levels.Length - 1, l = 0;
            while (l < last && dd >= levels[l].reach * h) l++;
            return l;
        }

        /// <summary>Welcher Schattenwerfer für eine Pflanze: nah (volles Laub), mittel, fern, Fernbild; -1 = wirft keinen.</summary>
        int Caster(Proto proto, int visibleLevel, float dd)
        {
            int last = proto.levels.Length - 1;
            if (visibleLevel >= last) return proto.shadowsFar ? CastBoard : -1;
            // nie feiner als das Sichtbare: eine Pflanze, die schon grob gezeichnet wird, wirft auch grob
            if (dd < shadowExact && visibleLevel <= 1) return CastExact;
            if (dd < shadowMid && visibleLevel <= 2) return CastMid;
            return CastFar;
        }

        void LateUpdate()
        {
            if (!ready)
            {
                if (cells == null || matrices == null) Rebuild();
                if (!ready) return;
            }
            Camera cam = Camera.main;
#if UNITY_EDITOR
            if (!Application.isPlaying) return;      // Aufnahmen im Editor zeichnen über Draw()
#endif
            if (cam == null) return;
            Draw(cam);
        }

        /// <summary>
        /// Zeichnet alle Bäume im Umkreis nur für diese Kamera, ohne Beschnitt am Sichtkegel – für Rundumaufnahmen
        /// (die Spiegelbilder am Zuhause). Schatten werfen die Bäume bis shadowReach.
        /// </summary>
        public void DrawAround(Camera cam, float radius, float shadowReach = 70f)
        {
            if (!ready) { Rebuild(); if (!ready) return; }
            var keep = only;
            only = cam;
            Vector3 eye = cam.transform.position;
            float fovScale = lodBias * QualitySettings.lodBias * 0.6f;
            for (int si = 0; si < sectors.Length; si++)
            {
                var sec = sectors[si];
                if ((sec.center - eye).magnitude - sec.radius > radius) continue;
                for (int c = sec.first; c < sec.first + sec.count; c++)
                {
                    var cell = cells[c];
                    if ((cell.center - eye).magnitude - cell.radius > radius) continue;
                    for (int p = 0; p < protos.Length; p++)
                    {
                        int n = cell.count[p];
                        if (n == 0) continue;
                        var proto = protos[p];
                        int s0 = cell.start[p];
                        float unit = proto.height * fovScale;
                        for (int i = 0; i < n; i++)
                        {
                            int k = s0 + i;
                            float dd = (positions[k] - eye).magnitude;
                            if (dd > radius) continue;
                            float h = unit * scales[k];
                            int l = LevelAt(proto, dd, h);
                            buffers[p][l][fill[p][l]++] = matrices[k];
                            if (fill[p][l] == Batch) Flush(p, l, allBounds);
                            int sl = dd < shadowReach ? Caster(proto, l, dd) : -1;
                            if (sl >= 0)
                            {
                                float th = proto.height * scales[k];
                                single[0] = matrices[k];
                                Single(p, proto.levels.Length + sl, new Bounds(positions[k] + Vector3.up * (th * 0.5f), new Vector3(th * 1.15f, th * 1.06f, th * 1.15f)));
                            }
                        }
                    }
                }
            }
            for (int p = 0; p < protos.Length; p++) for (int v = 0; v < protos[p].levels.Length; v++) Flush(p, v, allBounds);
            only = keep;
        }

        /// <summary>Zeichnet die Bäume aus Sicht einer Kamera (einmal je Bild). onlyThisCamera: nur für diese Kamera sichtbar (Aufnahmen im Editor).</summary>
        public void Draw(Camera cam, bool onlyThisCamera = false)
        {
            if (!ready) { Rebuild(); if (!ready) return; }
            only = onlyThisCamera ? cam : null;
            LastInstances = 0; LastCalls = 0; LastCasters = 0; LastTriangles = 0; LastShadowTriangles = 0;
            System.Array.Clear(LastLevels, 0, LastLevels.Length);
            GeometryUtility.CalculateFrustumPlanes(cam, planes);
            Vector3 eye = cam.transform.position;
            // Entfernungen gelten für 60° Sichtfeld und werden auf das tatsächliche umgerechnet
            float fovScale = Mathf.Tan(30f * Mathf.Deg2Rad) / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * lodBias * QualitySettings.lodBias;
            float max2 = maxDistance * maxDistance;
            for (int si = 0; si < sectors.Length; si++)
            {
                var sec = sectors[si];
                float sd = (sec.center - eye).magnitude - sec.radius;
                if (sd > maxDistance) continue;
                bool secCasts = sd < shadowRange;
                bool secVisible = GeometryUtility.TestPlanesAABB(planes, sec.bounds);
                if (!secCasts && !secVisible) continue;
                for (int c = sec.first; c < sec.first + sec.count; c++)
                {
                    var cell = cells[c];
                    float d2 = (cell.center - eye).sqrMagnitude;
                    if (d2 > max2) continue;
                    float dist = Mathf.Sqrt(d2);
                    float nearest = Mathf.Max(dist - cell.radius, 0f);
                    bool casts = nearest < shadowRange;
                    bool visible = secVisible && GeometryUtility.TestPlanesAABB(planes, cell.bounds);
                    // außerhalb des Sichtkegels nur, was noch Schatten ins Bild werfen kann
                    if (!casts && !visible) continue;
                    bool perTree = nearest < 300f;
                    for (int p = 0; p < protos.Length; p++)
                    {
                        int n = cell.count[p];
                        if (n == 0) continue;
                        var proto = protos[p];
                        int s0 = cell.start[p];
                        float unit = proto.height * fovScale;
                        int levels = proto.levels.Length, last = levels - 1;
                        if (perTree)
                        {
                            // nahe Zellen: jede Pflanze entscheidet selbst
                            for (int i = 0; i < n; i++)
                            {
                                int k = s0 + i;
                                float h = unit * scales[k];
                                float dd = (positions[k] - eye).magnitude;
                                int l = LevelAt(proto, dd, h);
                                if (l == last && dd > proto.cull * h) continue;
                                if (visible)
                                {
                                    if (l < last) Collect(p, l, matrices[k], dd);
                                    else
                                    {
                                        buffers[p][l][fill[p][l]++] = matrices[k];
                                        if (fill[p][l] == Batch) Flush(p, l, sec.bounds);
                                    }
                                }
                                if (!casts || dd >= shadowRange) continue;
                                int sl = Caster(proto, l, dd);
                                if (sl < 0) continue;
                                int sv = levels + sl;
                                if (dd < shadowExact)
                                {
                                    // ganz nah einzeln mit eigenen Grenzen: so lässt jede Schattenkaskade aus,
                                    // was eine nähere bereits vollständig abdeckt (das Bild bleibt dasselbe)
                                    float th = proto.height * scales[k];
                                    single[0] = matrices[k];
                                    Single(p, sv, new Bounds(positions[k] + Vector3.up * (th * 0.5f), new Vector3(th * 1.15f, th * 1.06f, th * 1.15f)));
                                }
                                else
                                {
                                    // weiter weg zellenweise in einem Aufruf
                                    buffers[p][sv][fill[p][sv]++] = matrices[k];
                                    if (fill[p][sv] == Batch) Flush(p, sv, cell.bounds);
                                }
                            }
                        }
                        else if (visible)
                        {
                            if (nearest > proto.cull * unit) continue;
                            int v = LevelAt(proto, dist, unit);
                            int left = n, src = s0;
                            while (left > 0)
                            {
                                int take = Mathf.Min(Batch - fill[p][v], left);
                                System.Array.Copy(matrices, src, buffers[p][v], fill[p][v], take);
                                fill[p][v] += take; src += take; left -= take;
                                if (fill[p][v] == Batch) Flush(p, v, sec.bounds);
                            }
                        }
                    }
                    // Schattenwerfer dieser Zelle mit ihren engen Grenzen abschicken
                    if (casts) for (int p = 0; p < protos.Length; p++) for (int v = protos[p].levels.Length; v < protos[p].levels.Length + Casters; v++) Flush(p, v, cell.bounds);
                }
                // sichtbare Bäume des Sektors (Fernbilder und ferne Zellen)
                for (int p = 0; p < protos.Length; p++) for (int v = 0; v < protos[p].levels.Length; v++) Flush(p, v, sec.bounds);
            }
            SubmitSorted();
        }
    }
}
