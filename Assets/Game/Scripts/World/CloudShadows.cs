using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Y2555.World
{
    /// <summary>
    /// Wolkenschatten: ein kachelbares Schattenmuster als Lichtmaske der Sonne. Es zieht mit dem Wind über das Land
    /// und richtet sich nach der Bewölkung – bei klarem Himmel einzelne Flecken, bei dichter Decke kaum noch Sonne.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Light))]
    public class CloudShadows : MonoBehaviour
    {
        public float tileSize = 1500f;
        public float drift = 9f;
        [Range(0f, 1f)] public float darkness = 0.46f;

        const int Res = 256;
        Texture2D mask;
        Light sun;
        UniversalAdditionalLightData data;
        float bakedCover = -1f;
        Vector2 offset;
        float[] field;

        void OnEnable()
        {
            sun = GetComponent<Light>();
            data = GetComponent<UniversalAdditionalLightData>();
            if (data == null) data = gameObject.AddComponent<UniversalAdditionalLightData>();
            Build();
            Refresh(true);
        }

        void OnDisable()
        {
            if (sun != null && sun.cookie == mask) sun.cookie = null;
            if (mask != null) { if (Application.isPlaying) Destroy(mask); else DestroyImmediate(mask); mask = null; }
        }

        /// <summary>Kachelbares Wolkenfeld (vier versetzte Rauschfelder ineinandergeblendet).</summary>
        void Build()
        {
            field = new float[Res * Res];
            for (int y = 0; y < Res; y++)
                for (int x = 0; x < Res; x++)
                {
                    float u = (float)x / Res, v = (float)y / Res;
                    float w00 = (1f - u) * (1f - v), w10 = u * (1f - v), w01 = (1f - u) * v, w11 = u * v;
                    float n = Fbm(u, v) * w00 + Fbm(u - 1f, v) * w10 + Fbm(u, v - 1f) * w01 + Fbm(u - 1f, v - 1f) * w11;
                    // das Ineinanderblenden mittelt die Felder und nimmt ihnen den Kontrast: um den Mittelwert wieder aufspreizen
                    float spread = Mathf.Sqrt(w00 * w00 + w10 * w10 + w01 * w01 + w11 * w11);
                    field[y * Res + x] = Mathf.Clamp01(0.47f + (n - 0.47f) / Mathf.Max(spread, 0.5f));
                }
            mask = new Texture2D(Res, Res, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.HideAndDontSave, name = "Wolkenschatten" };
        }

        static float Fbm(float u, float v)
        {
            float s = 0f, a = 0.5f, f = 3.1f;
            for (int i = 0; i < 4; i++) { s += a * Mathf.PerlinNoise(u * f + 11.3f * i + 40f, v * f + 7.7f * i + 40f); a *= 0.5f; f *= 2.07f; }
            return s / 0.9375f;
        }

        void Refresh(bool force)
        {
            var atm = Atmosphere.Instance;
            float cover = atm != null ? Mathf.Clamp01(atm.cloudCover) : 0.3f;
            if (!force && Mathf.Abs(cover - bakedCover) < 0.03f) return;
            bakedCover = cover;
            if (mask == null || field == null) return;
            var px = new Color32[Res * Res];
            // Schwelle wandert mit der Bewölkung; Ränder weich
            float threshold = Mathf.Lerp(0.66f, 0.34f, cover);
            float depth = darkness * Mathf.Lerp(0.75f, 1f, cover);
            for (int i = 0; i < px.Length; i++)
            {
                float c = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(threshold - 0.07f, threshold + 0.13f, field[i]));
                byte b = (byte)Mathf.RoundToInt(Mathf.Lerp(1f, 1f - depth, c) * 255f);
                px[i] = new Color32(b, b, b, 255);
            }
            mask.SetPixels32(px);
            mask.Apply(true, false);
            if (sun != null) sun.cookie = mask;
            if (data != null) data.lightCookieSize = new Vector2(tileSize, tileSize);
        }

        void Update()
        {
            if (sun == null || data == null) return;
            Refresh(false);
            var atm = Atmosphere.Instance;
            Vector2 wind = atm != null ? new Vector2(atm.windDirection.x, atm.windDirection.y) : new Vector2(0.8f, 0.6f);
            if (wind.sqrMagnitude < 0.01f) wind = new Vector2(0.8f, 0.6f);
            float strength = atm != null ? Mathf.Max(atm.windStrength, 0.2f) : 0.5f;
            if (Application.isPlaying) offset += wind.normalized * (drift * strength * Time.deltaTime);
            data.lightCookieOffset = offset;
        }
    }
}
