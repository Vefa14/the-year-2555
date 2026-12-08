using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Y2555.Core;

namespace Y2555.World
{
    /// <summary>
    /// Macht Regionen und Zonen spürbar – ohne ein einziges Wort: Jede Region hat eigenes Licht, eigene Farbe,
    /// eigenen Dunst. Grenzgebiete entsättigen und vergilben, feindliche Regionen färben Himmel und Nebel rostrot.
    /// </summary>
    [ExecuteAlways]
    public class ZoneSystem : MonoBehaviour, IShotAware
    {
        public static ZoneSystem Instance { get; private set; }

        [System.Serializable]
        public struct Look
        {
            public Color fogTint; public float fogTintStrength; public float fogScale; public float groundFog; public float groundFogHeight;
            public float saturation; public float contrast; public Color filter; public float temperature; public float exposure;
            public float cloud; public float wind; public float bloom;
        }

        public Transform focus;
        public Volume volume;

        public RegionSample Regions { get; private set; }
        public float Hostility { get; private set; }
        public ZoneKind Kind { get; private set; }
        public Region Dominant => Regions.dominant;
        /// <summary>Zusätzliche Feindseligkeit der Welt durch sehr schlechten Ruf (0..1).</summary>
        public float worldAnger;

        VolumeProfile runtimeProfile;
        /// <summary>Grundbelichtung des ganzen Spiels in Blendenstufen.</summary>
        public const float ExposureBias = -0.8f;
        /// <summary>So viele Blendenstufen öffnet sich das Auge an ganz verschatteten Orten.</summary>
        /// <summary>Helligkeit eines offenen Platzes in der Mittagssonne – dort gilt die Grundbelichtung.</summary>
        public const float ReferenceLight = 4.1f;
        float shadeAdapt;

        ColorAdjustments color;
        WhiteBalance balance;
        Bloom bloom;
        Look current;
        bool initialized;

        static Look L(Color tint, float tintStrength, float fogScale, float groundFog, float gfHeight, float sat, float contrast, Color filter, float temp, float exposure, float cloud, float wind, float bloom)
        {
            return new Look { fogTint = tint, fogTintStrength = tintStrength, fogScale = fogScale, groundFog = groundFog, groundFogHeight = gfHeight, saturation = sat, contrast = contrast, filter = filter, temperature = temp, exposure = exposure, cloud = cloud, wind = wind, bloom = bloom };
        }

        // Overgrowth, Neon, Whisperwood, Highlands, Dunes, Coast
        static readonly Look[] RegionLooks =
        {
            L(new Color(0.52f, 0.56f, 0.44f), 0.18f, 1.0f, 0.0006f, 14f, 10f, 6f, new Color(1f, 0.99f, 0.95f), 4f, 0.35f, 0.3f, 0.35f, 0.75f),
            L(new Color(0.5f, 0.32f, 0.62f), 0.4f, 1.5f, 0.0022f, 10f, 18f, 14f, new Color(0.93f, 0.95f, 1.06f), -10f, 0.5f, 0.75f, 0.25f, 1.25f),
            L(new Color(0.42f, 0.56f, 0.46f), 0.2f, 1.35f, 0.004f, 7f, 8f, 5f, new Color(0.97f, 1.01f, 0.97f), -3f, 0.3f, 0.45f, 0.2f, 0.9f),
            L(new Color(0.5f, 0.56f, 0.66f), 0.15f, 0.7f, 0.0004f, 30f, 10f, 7f, new Color(1f, 1f, 1.02f), -2f, 0.35f, 0.25f, 0.55f, 0.7f),
            L(new Color(0.72f, 0.44f, 0.26f), 0.3f, 1.25f, 0f, 10f, 4f, 16f, new Color(1.06f, 0.98f, 0.9f), 14f, 0.42f, 0.08f, 0.7f, 0.8f),
            L(new Color(0.5f, 0.6f, 0.64f), 0.3f, 1.6f, 0.003f, 12f, -4f, 5f, new Color(0.96f, 1f, 1.03f), -8f, 0.3f, 0.6f, 0.5f, 0.75f),
        };

        static readonly Look HostileLook = L(new Color(0.7f, 0.2f, 0.1f), 0.55f, 1.9f, 0.003f, 16f, -18f, 22f, new Color(1.08f, 0.9f, 0.84f), 16f, 0.2f, 0.85f, 0.45f, 1.1f);
        static readonly Look BorderLook = L(new Color(0.62f, 0.52f, 0.28f), 0.3f, 1.25f, 0.001f, 12f, -12f, 14f, new Color(1.03f, 1f, 0.9f), 8f, 0.3f, 0.55f, 0.4f, 0.8f);

        void OnEnable()
        {
            Instance = this;
            EnsureProfile();
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            if (runtimeProfile != null)
            {
                if (Application.isPlaying) Destroy(runtimeProfile); else DestroyImmediate(runtimeProfile);
                runtimeProfile = null;
            }
        }

        void EnsureProfile()
        {
            if (volume == null) return;
            if (runtimeProfile == null)
            {
                runtimeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                runtimeProfile.hideFlags = HideFlags.HideAndDontSave;
                color = runtimeProfile.Add<ColorAdjustments>(true);
                balance = runtimeProfile.Add<WhiteBalance>(true);
                bloom = runtimeProfile.Add<Bloom>(true);
                bloom.threshold.Override(1.05f);
                bloom.scatter.Override(0.74f);
                bloom.highQualityFiltering.Override(true);
            }
            volume.profile = runtimeProfile;
            volume.isGlobal = true;
            volume.priority = 5;
        }

        static Look Blend(Look a, Look b, float t)
        {
            return new Look
            {
                fogTint = Color.Lerp(a.fogTint, b.fogTint, t), fogTintStrength = Mathf.Lerp(a.fogTintStrength, b.fogTintStrength, t),
                fogScale = Mathf.Lerp(a.fogScale, b.fogScale, t), groundFog = Mathf.Lerp(a.groundFog, b.groundFog, t), groundFogHeight = Mathf.Lerp(a.groundFogHeight, b.groundFogHeight, t),
                saturation = Mathf.Lerp(a.saturation, b.saturation, t), contrast = Mathf.Lerp(a.contrast, b.contrast, t), filter = Color.Lerp(a.filter, b.filter, t),
                temperature = Mathf.Lerp(a.temperature, b.temperature, t), exposure = Mathf.Lerp(a.exposure, b.exposure, t), cloud = Mathf.Lerp(a.cloud, b.cloud, t),
                wind = Mathf.Lerp(a.wind, b.wind, t), bloom = Mathf.Lerp(a.bloom, b.bloom, t),
            };
        }

        public Look Evaluate(Vector3 pos, out RegionSample reg, out float hostility)
        {
            reg = WorldMap.Regions(pos.x, pos.z);
            hostility = Mathf.Clamp01(WorldMap.Hostility(pos.x, pos.z) + worldAnger * 0.25f);
            float[] w = { reg.overgrowth, reg.neon, reg.whisperwood, reg.highlands, reg.dunes, reg.coast };
            float sum = 0f; foreach (float f in w) sum += f;
            Look look = default;
            look.fogTint = Color.black; look.filter = Color.black;
            for (int i = 0; i < 6; i++)
            {
                float k = w[i] / Mathf.Max(sum, 1e-4f);
                var r = RegionLooks[i];
                look.fogTint += r.fogTint * k; look.fogTintStrength += r.fogTintStrength * k; look.fogScale += r.fogScale * k;
                look.groundFog += r.groundFog * k; look.groundFogHeight += r.groundFogHeight * k; look.saturation += r.saturation * k;
                look.contrast += r.contrast * k; look.filter += r.filter * k; look.temperature += r.temperature * k; look.exposure += r.exposure * k;
                look.cloud += r.cloud * k; look.wind += r.wind * k; look.bloom += r.bloom * k;
            }
            float border = Mathf.Clamp01(Mathf.InverseLerp(0.3f, 0.55f, hostility)) * (1f - Mathf.Clamp01(Mathf.InverseLerp(0.6f, 0.8f, hostility)));
            float hostile = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.58f, 0.86f, hostility));
            look = Blend(look, BorderLook, border * 0.8f);
            look = Blend(look, HostileLook, hostile * 0.9f);
            return look;
        }

        void Update()
        {
            if (focus == null)
            {
                if (Game.Player != null) focus = Game.Player.transform;
                else if (Camera.main != null) focus = Camera.main.transform;
            }
            if (focus == null) return;
            Step(focus.position, Application.isPlaying ? Time.deltaTime : 1f, !Application.isPlaying);
        }

        public void PrepareForShot(Vector3 cameraPosition) => Step(cameraPosition, 1f, true);

        void Step(Vector3 pos, float dt, bool snap)
        {
            EnsureProfile();
            Look target = Evaluate(pos, out var reg, out float host);
            Regions = reg; Hostility = host;
            Kind = host > 0.72f ? ZoneKind.Hostile : (host > 0.34f ? ZoneKind.Border : ZoneKind.Peaceful);
            float k = snap || !initialized ? 1f : 1f - Mathf.Exp(-0.55f * dt);
            current = initialized ? Blend(current, target, k) : target;
            initialized = true;

            var atm = Atmosphere.Instance != null ? Atmosphere.Instance : FindFirstObjectByType<Atmosphere>();
            if (atm != null)
            {
                atm.cityGlow = snap ? reg.neon : Mathf.MoveTowards(atm.cityGlow, reg.neon, dt * 0.4f);
                atm.zoneTint = current.fogTint;
                atm.zoneTintStrength = current.fogTintStrength;
                atm.fogDensityScale = current.fogScale;
                atm.groundFogDensity = current.groundFog;
                atm.groundFogHeight = current.groundFogHeight;
                atm.baseCloudCover = current.cloud;
                atm.baseWind = current.wind;
                atm.sunDimming = Mathf.SmoothStep(0f, 0.55f, Mathf.InverseLerp(0.55f, 0.9f, host));
                // Bodennebel folgt dem Gelände unter dem Betrachter
                // Dunst sammelt sich in den Niederungen der Umgebung, nicht auf Höhe des Betrachters
                float low = WorldMap.Height(pos.x, pos.z);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f;
                    float r = i % 2 == 0 ? 160f : 420f;
                    low = Mathf.Min(low, WorldMap.Height(pos.x + Mathf.Cos(a) * r, pos.z + Mathf.Sin(a) * r));
                }
                atm.fogBaseHeight = Mathf.Lerp(atm.fogBaseHeight, Mathf.Max(low - 2f, 0f), k);
                if (snap) atm.Apply();
            }
            if (color != null)
            {
                color.saturation.Override(current.saturation);
                color.contrast.Override(current.contrast);
                color.colorFilter.Override(current.filter);
                // Das Auge passt sich der Helligkeit des Orts an: geschätzt aus Sonnenstand, Schattenlage und sichtbarem Himmel.
                // Im Schatten der Schluchten, in Hallen, im Wald und nachts öffnet sich die Blende – aber nie ganz, Schatten bleibt Schatten.
                float adaptTarget = 0f;
                if (atm != null)
                {
                    Vector3 eye = pos + Vector3.up * 0.8f;
                    float vis = SkyOcclusion.VisibilityAt(eye);
                    float sunUp = Mathf.Clamp01(atm.SunDirection.y);
                    float sunHere = atm.DayFactor > 0.01f ? SkyOcclusion.SunVisibilityAt(eye, atm.SunDirection) : 0f;
                    float sunPower = atm.sun != null ? atm.sun.intensity * (atm.sun.color.r * 0.3f + atm.sun.color.g * 0.6f + atm.sun.color.b * 0.1f) : 0f;
                    Color amb = RenderSettings.ambientSkyColor;
                    float skyPower = amb.r * 0.3f + amb.g * 0.6f + amb.b * 0.1f;
                    float light = sunHere * sunPower * Mathf.Max(sunUp, 0.12f) * (atm.DayFactor > 0.01f ? 1f : 0.6f) + skyPower * Mathf.Lerp(0.26f, 1f, vis) + 0.02f;
                    adaptTarget = Mathf.Clamp(Mathf.Log(ReferenceLight / light, 2f) * 0.72f, -0.4f, 3.2f);
                    // wo die Stadt selbst leuchtet, braucht es nachts keine weit offene Blende
                    adaptTarget *= 1f - 0.8f * Mathf.Clamp01(reg.neon * 1.4f) * atm.NightFactor;
                    adaptTarget += reg.whisperwood * atm.NightFactor * 0.5f;
                }
                shadeAdapt = snap ? adaptTarget : Mathf.Lerp(shadeAdapt, adaptTarget, 1f - Mathf.Exp(-0.9f * dt));
                color.postExposure.Override(current.exposure + ExposureBias + shadeAdapt);
                balance.temperature.Override(current.temperature);
                bloom.intensity.Override(current.bloom);
            }
        }
    }
}
