using UnityEngine;

namespace Y2555.World
{
    /// <summary>
    /// Himmelsverdeckung: reicht die gebackene Himmelskarte (höchste Oberkante je Ort) an die Shader weiter
    /// und beantwortet auf der CPU, wie viel Himmel ein Ort sieht (für die Anpassung der Belichtung).
    /// </summary>
    [ExecuteAlways]
    public class SkyOcclusion : MonoBehaviour
    {
        public static SkyOcclusion Instance { get; private set; }

        public const float BaseY = -80f;
        public const float HeightRange = 800f;

        public Texture2D map;
        public Texture2D mapLow;
        [Range(0f, 1f)] public float minAmbient = 0.26f;
        [Range(0f, 1f)] public float strength = 1f;

        static readonly int MapId = Shader.PropertyToID("_Y2555_SkyMap");
        static readonly int ParamsId = Shader.PropertyToID("_Y2555_SkyMapParams");
        static readonly int Params2Id = Shader.PropertyToID("_Y2555_SkyMapParams2");

        ushort[] low;
        int lowSize;

        void OnEnable()
        {
            Instance = this;
            low = null;
            Apply();
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            Shader.SetGlobalVector(Params2Id, new Vector4(1f, 0f, 0f, 0f));
        }

        void Update() => Apply();

        public void Apply()
        {
            if (map == null)
            {
                Shader.SetGlobalVector(Params2Id, new Vector4(1f, 0f, 0f, 0f));
                return;
            }
            Shader.SetGlobalTexture(MapId, map);
            Shader.SetGlobalVector(ParamsId, new Vector4(1f / WorldMap.Size, WorldMap.Half, BaseY, HeightRange));
            Shader.SetGlobalVector(Params2Id, new Vector4(minAmbient, strength, 0f, 0f));
        }

        float HeightLow(float x, float z)
        {
            float fx = Mathf.Clamp01((x + WorldMap.Half) / WorldMap.Size) * lowSize - 0.5f;
            float fz = Mathf.Clamp01((z + WorldMap.Half) / WorldMap.Size) * lowSize - 0.5f;
            int x0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, lowSize - 1), z0 = Mathf.Clamp(Mathf.FloorToInt(fz), 0, lowSize - 1);
            int x1 = Mathf.Min(x0 + 1, lowSize - 1), z1 = Mathf.Min(z0 + 1, lowSize - 1);
            float tx = Mathf.Clamp01(fx - x0), tz = Mathf.Clamp01(fz - z0);
            float a = Mathf.Lerp(low[z0 * lowSize + x0], low[z0 * lowSize + x1], tx);
            float b = Mathf.Lerp(low[z1 * lowSize + x0], low[z1 * lowSize + x1], tx);
            return Mathf.Lerp(a, b, tz) / 65535f * HeightRange + BaseY;
        }

        static readonly float[] Radius = { 8f, 20f, 44f, 100f };

        /// <summary>Sichtbarer Himmelsanteil (0..1) am Ort p – dasselbe Verfahren wie im Shader, auf der kleinen Karte.</summary>
        public float Visibility(Vector3 p)
        {
            if (mapLow == null) return 1f;
            if (low == null)
            {
                if (!mapLow.isReadable) return 1f;
                low = mapLow.GetRawTextureData<ushort>().ToArray();
                lowSize = mapLow.width;
            }
            float vis = 0f;
            for (int d = 0; d < 6; d++)
            {
                float maxS = 0f;
                for (int r = 0; r < 4; r++)
                {
                    float a = (d + r * 0.37f) * 1.0471976f;
                    float h = HeightLow(p.x + Mathf.Cos(a) * Radius[r], p.z + Mathf.Sin(a) * Radius[r]);
                    float e = (h - p.y) / Radius[r];
                    maxS = Mathf.Max(maxS, e / Mathf.Sqrt(1f + e * e));
                }
                vis += 1f - maxS * maxS;
            }
            return vis / 6f;
        }

        public static float VisibilityAt(Vector3 p) => Instance != null ? Instance.Visibility(p) : 1f;

        bool Ready()
        {
            if (mapLow == null) return false;
            if (low == null)
            {
                if (!mapLow.isReadable) return false;
                low = mapLow.GetRawTextureData<ushort>().ToArray();
                lowSize = mapLow.width;
            }
            return true;
        }

        /// <summary>Anteil der Umgebung von p (0..1), den die Sonne erreicht: Strahlen durch die Himmelskarte.</summary>
        public float SunVisibility(Vector3 p, Vector3 toSun)
        {
            if (!Ready() || toSun.y <= 0.01f) return toSun.y <= 0.01f ? 0f : 1f;
            float lit = 0f;
            for (int k = 0; k < 5; k++)
            {
                Vector3 o = p + new Vector3(k == 1 ? 7f : (k == 2 ? -7f : 0f), 1.2f, k == 3 ? 7f : (k == 4 ? -7f : 0f));
                bool blocked = false;
                float step = 9f;
                for (float d = 6f; d < 520f; d += step)
                {
                    Vector3 q = o + toSun * d;
                    if (q.y > BaseY + HeightRange) break;
                    if (HeightLow(q.x, q.z) > q.y + 1.5f) { blocked = true; break; }
                    step *= 1.06f;
                }
                if (!blocked) lit += 0.2f;
            }
            return lit;
        }

        public static float SunVisibilityAt(Vector3 p, Vector3 toSun) => Instance != null ? Instance.SunVisibility(p, toSun) : 1f;
    }
}
