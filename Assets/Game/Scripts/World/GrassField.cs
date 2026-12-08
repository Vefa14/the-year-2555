using UnityEngine;
using UnityEngine.Rendering;

namespace Y2555.World
{
    /// <summary>
    /// Bodenbewuchs als dichtes Feld statt einzelner Büschel: wenige Flickenteppiche (Meshes voller Pflanzenkarten)
    /// werden rund um die Kamera instanziert. Höhe, Dichte und Pflanzenart liest der Vertex-Shader aus zwei
    /// Weltkarten (Geländehöhe, Bewuchs) – auf der CPU bleibt nur das Auslegen der Flicken.
    /// </summary>
    [ExecuteAlways]
    public class GrassField : MonoBehaviour
    {
        public static GrassField Instance { get; private set; }

        public const float NearPatch = 8f, FarPatch = 16f;

        public Mesh nearMesh, farMesh;
        public Material material;
        public Texture2D heightMap;     // R16, auf die Stützstellen des Geländes ausgerichtet
        public Texture2D growthMap;     // R Gras, G Hochgras, B Dürrgras, A Farn/Unterwuchs
        public Texture2D streetMap;     // seitlicher Abstand zur Straßenmitte und halbe Breite, je Richtung (Meter)
        public float nearRange = 30f;
        public float farRange = 95f;
        [Range(0f, 1f)] public float density = 1f;

        public int LastPatches { get; private set; }

        static readonly int HeightId = Shader.PropertyToID("_Y2555_TerrainHeight");
        static readonly int GrowthId = Shader.PropertyToID("_Y2555_Growth");
        static readonly int StreetsId = Shader.PropertyToID("_Y2555_Streets");
        static readonly int ParamsId = Shader.PropertyToID("_Y2555_GrassParams");
        static readonly int FadeId = Shader.PropertyToID("_GrassFade");

        readonly Matrix4x4[] nearBuf = new Matrix4x4[1023], farBuf = new Matrix4x4[1023];
        readonly Plane[] planes = new Plane[6];
        MaterialPropertyBlock nearBlock, farBlock;

        void OnEnable()
        {
            Instance = this;
            Apply();
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
        }

        public void Apply()
        {
            if (heightMap != null) Shader.SetGlobalTexture(HeightId, heightMap);
            if (growthMap != null) Shader.SetGlobalTexture(GrowthId, growthMap);
            if (streetMap != null) Shader.SetGlobalTexture(StreetsId, streetMap);
            // x: 1/(Weltgröße+2 m), y: halbe Weltgröße + 1 m (Höhenkarte), z: Grundhöhe, w: Höhenbereich
            Shader.SetGlobalVector(ParamsId, new Vector4(1f / (WorldMap.Size + 2f), WorldMap.Half + 1f, SkyOcclusion.BaseY, SkyOcclusion.HeightRange));
        }

        /// <summary>Jede Spielkamera bekommt ihr eigenes Feld: Flicken und Ausblendung richten sich nach ihrem Standort.</summary>
        void OnBeginCamera(ScriptableRenderContext context, Camera cam)
        {
            if (!Application.isPlaying) return;      // Aufnahmen im Editor legen die Flicken über BuildStatic() aus
            if (cam.cameraType != CameraType.Game || cam.orthographic) return;
            if ((cam.cullingMask & (1 << gameObject.layer)) == 0) return;
            Draw(cam, true);
        }

        static float Hash(int x, int z)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + z * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        /// <summary>Legt die Flicken um die Kamera aus. onlyThisCamera: nur für diese Kamera sichtbar (Aufnahmen im Editor).</summary>
        public void Draw(Camera cam, bool onlyThisCamera = false)
        {
            if (material == null || nearMesh == null || farMesh == null || heightMap == null || growthMap == null) return;
            Apply();
            if (nearBlock == null) { nearBlock = new MaterialPropertyBlock(); farBlock = new MaterialPropertyBlock(); }
            // x: Beginn des Ausblendens, y: Ende, z: Größenfaktor, w: Einblendbeginn (ferne Flicken beginnen, wo die nahen enden)
            nearBlock.SetVector(FadeId, new Vector4(nearRange * 0.72f, nearRange, 1f, -1f));
            farBlock.SetVector(FadeId, new Vector4(farRange * 0.7f, farRange, 1.55f, nearRange * 0.72f));

            GeometryUtility.CalculateFrustumPlanes(cam, planes);
            Vector3 eye = cam.transform.position;
            // der Flug weit über dem Boden braucht kein Gras
            float ground = WorldMap.Height(eye.x, eye.z);
            if (eye.y - ground > 140f) { LastPatches = 0; return; }

            int nNear = Collect(eye, NearPatch, nearRange, nearBuf);
            int nFar = Collect(eye, FarPatch, farRange, farBuf);
            LastPatches = nNear + nFar;
            var bounds = new Bounds(eye, new Vector3(farRange * 2f + 40f, 400f, farRange * 2f + 40f));
            var rp = new RenderParams(material)
            {
                worldBounds = bounds,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = true,
                layer = gameObject.layer,
                camera = onlyThisCamera ? cam : null,
                matProps = nearBlock,
            };
            if (nNear > 0) Graphics.RenderMeshInstanced(rp, nearMesh, 0, nearBuf, nNear);
            rp.matProps = farBlock;
            if (nFar > 0) Graphics.RenderMeshInstanced(rp, farMesh, 0, farBuf, nFar);
        }

        /// <summary>
        /// Für Aufnahmen im Editor (dort gibt es keine Bildschleife, die instanzierte Aufrufe einsammelt):
        /// legt dieselben Flicken als gewöhnliche Renderer aus. Der Aufrufer zerstört das zurückgegebene Objekt.
        /// </summary>
        public GameObject BuildStatic(Camera cam)
        {
            if (material == null || nearMesh == null || farMesh == null || heightMap == null || growthMap == null) return null;
            Apply();
            var near = new MaterialPropertyBlock();
            var far = new MaterialPropertyBlock();
            near.SetVector(FadeId, new Vector4(nearRange * 0.72f, nearRange, 1f, -1f));
            far.SetVector(FadeId, new Vector4(farRange * 0.7f, farRange, 1.55f, nearRange * 0.72f));
            GeometryUtility.CalculateFrustumPlanes(cam, planes);
            Vector3 eye = cam.transform.position;
            var root = new GameObject("Grasfeld (Aufnahme)") { hideFlags = HideFlags.HideAndDontSave };
            if (eye.y - WorldMap.Height(eye.x, eye.z) > 140f) return root;
            for (int ring = 0; ring < 2; ring++)
            {
                int n = Collect(eye, ring == 0 ? NearPatch : FarPatch, ring == 0 ? nearRange : farRange, ring == 0 ? nearBuf : farBuf);
                var buf = ring == 0 ? nearBuf : farBuf;
                for (int i = 0; i < n; i++)
                {
                    var go = new GameObject("Flicken") { hideFlags = HideFlags.HideAndDontSave };
                    go.transform.SetParent(root.transform, false);
                    Vector3 p = buf[i].GetColumn(3);
                    go.transform.SetPositionAndRotation(p, buf[i].rotation);
                    go.AddComponent<MeshFilter>().sharedMesh = ring == 0 ? nearMesh : farMesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = material;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.SetPropertyBlock(ring == 0 ? near : far);
                    float size = ring == 0 ? NearPatch : FarPatch;
                    mr.localBounds = new Bounds(new Vector3(0f, WorldMap.Height(p.x, p.z) + 1f, 0f), new Vector3(size + 3f, 40f, size + 3f));
                }
            }
            return root;
        }

        int Collect(Vector3 eye, float patch, float range, Matrix4x4[] buf)
        {
            int n = 0;
            int cx = Mathf.FloorToInt(eye.x / patch), cz = Mathf.FloorToInt(eye.z / patch);
            int r = Mathf.CeilToInt(range / patch) + 1;
            float reach = range + patch * 0.75f;
            for (int z = cz - r; z <= cz + r; z++)
            for (int x = cx - r; x <= cx + r; x++)
            {
                Vector3 c = new Vector3((x + 0.5f) * patch, eye.y, (z + 0.5f) * patch);
                float dx = c.x - eye.x, dz = c.z - eye.z;
                if (dx * dx + dz * dz > reach * reach) continue;
                if (Mathf.Abs(c.x) > WorldMap.Half || Mathf.Abs(c.z) > WorldMap.Half) continue;
                float gy = WorldMap.Height(c.x, c.z);
                var b = new Bounds(new Vector3(c.x, gy + 1f, c.z), new Vector3(patch + 2f, 30f, patch + 2f));
                if (!GeometryUtility.TestPlanesAABB(planes, b)) continue;
                // jeder Flicken liegt in einer von vier Drehungen, damit sich das Muster nicht wiederholt
                int rot = (int)(Hash(x, z) * 3.999f);
                buf[n++] = Matrix4x4.TRS(new Vector3(c.x, 0f, c.z), Quaternion.Euler(0f, rot * 90f, 0f), Vector3.one);
                if (n >= buf.Length) return n;
            }
            return n;
        }
    }
}
