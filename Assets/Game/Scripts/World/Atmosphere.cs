using UnityEngine;
using UnityEngine.Rendering;

namespace Y2555.World
{
    /// <summary>
    /// Tag-Nacht-Zyklus, Sonne/Mond, Himmel, Nebel. Setzt alle globalen Shader-Werte.
    /// Zonen und Wetter greifen über die öffentlichen Felder ein.
    /// </summary>
    [ExecuteAlways]
    public class Atmosphere : MonoBehaviour
    {
        public static Atmosphere Instance { get; private set; }

        [Header("Zeit")]
        [Range(0f, 24f)] public float hour = 7.2f;
        public float dayLengthMinutes = 48f;
        public bool running = true;

        [Header("Verweise")]
        public Light sun;
        public Texture2D noiseTexture;
        public Material skyMaterial;

        [Header("Nebel")]
        public float fogDensity = 0.00042f;
        public float fogHeightFalloff = 0.012f;
        public float fogBaseHeight = 0f;
        [Range(0f, 1f)] public float fogMaxOpacity = 0.9f;
        public float groundFogDensity = 0f;
        public float groundFogHeight = 6f;
        public float shaftStrength = 1.6f;
        /// <summary>Verstärkung des Umgebungslichts bei Nacht (damit man sich zurechtfindet) und am Tag (deutlich unter dem Sonnenlicht, sonst wirkt alles flach).</summary>
        public float ambientBoost = 1.75f;
        public float ambientDay = 1.15f;
        /// <summary>Anteil des Sonnenlichts, den der Boden als warmes Streulicht zurückwirft.</summary>
        public float bounceStrength = 0.13f;
        /// <summary>Streulicht der Reklamen (Neon District): hellt die Nacht violett-blau auf. 0..1, von den Zonen gesetzt.</summary>
        [Range(0f, 1f)] public float cityGlow;
        public float shaftDistance = 260f;
        public int shaftSteps = 22;

        [Header("Eingriffe von Zone und Wetter")]
        public Color zoneTint = Color.white;
        [Range(0f, 1f)] public float zoneTintStrength;
        public float fogDensityScale = 1f;
        [Range(0f, 1f)] public float rain;
        [Range(0f, 1f)] public float sandstorm;
        [Range(0f, 1f)] public float cloudCover = 0.25f;
        [Range(0f, 1f)] public float baseCloudCover = 0.25f;
        [Range(0f, 1f)] public float weatherCloud;
        public float baseWind = 0.35f;
        public float weatherWind;
        /// <summary>Blitz: hellt Himmel und Umgebung für einen Augenblick auf.</summary>
        [Range(0f, 1f)] public float lightning;
        [Range(0f, 1f)] public float wetness;
        public Vector2 windDirection = new Vector2(0.8f, 0.6f);
        public float windStrength = 0.35f;
        [Range(0f, 1f)] public float sunDimming;

        public Vector3 SunDirection { get; private set; } = Vector3.up;
        public float DayFactor { get; private set; } = 1f;
        public float NightFactor { get; private set; }

        struct Key
        {
            public float hour;
            public Color sun, zenith, horizon, ground, fog, fogSun, ambSky, ambEquator, ambGround;
            public float sunIntensity;
        }

        static Color C(float r, float g, float b) => new Color(r, g, b, 1f);

        static readonly Key[] keys =
        {
            new Key { hour = 0f,   sun = C(0.45f,0.58f,1f),   sunIntensity = 0.62f, zenith = C(0.008f,0.014f,0.04f), horizon = C(0.03f,0.05f,0.1f),  ground = C(0.012f,0.017f,0.026f),  fog = C(0.022f,0.036f,0.07f), fogSun = C(0.04f,0.065f,0.13f),   ambSky = C(0.11f,0.16f,0.3f), ambEquator = C(0.075f,0.1f,0.18f), ambGround = C(0.035f,0.045f,0.07f) },
            new Key { hour = 4.6f, sun = C(0.45f,0.58f,1f),   sunIntensity = 0.55f,  zenith = C(0.014f,0.024f,0.065f),  horizon = C(0.07f,0.08f,0.14f),    ground = C(0.022f,0.027f,0.04f), fog = C(0.04f,0.05f,0.09f), fogSun = C(0.055f,0.07f,0.13f),  ambSky = C(0.12f,0.165f,0.3f), ambEquator = C(0.08f,0.1f,0.17f), ambGround = C(0.04f,0.045f,0.065f) },
            new Key { hour = 5.5f, sun = C(1f,0.42f,0.2f),    sunIntensity = 0.5f,  zenith = C(0.05f,0.085f,0.22f),   horizon = C(0.62f,0.33f,0.26f),    ground = C(0.08f,0.07f,0.08f),   fog = C(0.2f,0.17f,0.2f),     fogSun = C(0.9f,0.42f,0.2f),    ambSky = C(0.16f,0.2f,0.36f),   ambEquator = C(0.2f,0.16f,0.17f),   ambGround = C(0.05f,0.045f,0.05f) },
            new Key { hour = 6.3f, sun = C(1f,0.7f,0.44f),     sunIntensity = 2.8f,  zenith = C(0.12f,0.22f,0.48f),    horizon = C(1.05f,0.66f,0.36f),    ground = C(0.22f,0.17f,0.14f),   fog = C(0.42f,0.36f,0.36f),   fogSun = C(0.78f,0.47f,0.22f),  ambSky = C(0.42f,0.5f,0.74f),   ambEquator = C(0.6f,0.46f,0.36f),  ambGround = C(0.22f,0.17f,0.13f) },
            new Key { hour = 7.6f, sun = C(1f,0.86f,0.7f),   sunIntensity = 3.3f,  zenith = C(0.11f,0.27f,0.62f),    horizon = C(0.86f,0.76f,0.66f),    ground = C(0.26f,0.24f,0.21f),   fog = C(0.5f,0.52f,0.56f),    fogSun = C(0.66f,0.54f,0.4f),    ambSky = C(0.46f,0.58f,0.84f),  ambEquator = C(0.56f,0.5f,0.45f),   ambGround = C(0.22f,0.19f,0.16f) },
            new Key { hour = 12f,  sun = C(1f,0.95f,0.88f),   sunIntensity = 3.6f,  zenith = C(0.08f,0.25f,0.68f),    horizon = C(0.56f,0.72f,0.92f),    ground = C(0.28f,0.29f,0.3f),    fog = C(0.52f,0.62f,0.76f),   fogSun = C(0.6f,0.6f,0.58f),   ambSky = C(0.4f,0.55f,0.85f),   ambEquator = C(0.42f,0.46f,0.5f),   ambGround = C(0.16f,0.15f,0.13f) },
            new Key { hour = 16.8f,sun = C(1f,0.87f,0.7f),    sunIntensity = 3.2f,  zenith = C(0.1f,0.26f,0.62f),     horizon = C(0.82f,0.74f,0.64f),    ground = C(0.26f,0.24f,0.21f),   fog = C(0.5f,0.5f,0.54f),     fogSun = C(0.66f,0.52f,0.36f),    ambSky = C(0.36f,0.47f,0.72f),  ambEquator = C(0.42f,0.39f,0.36f),  ambGround = C(0.14f,0.12f,0.1f) },
            new Key { hour = 18.6f,sun = C(1f,0.5f,0.22f),    sunIntensity = 2.4f,  zenith = C(0.13f,0.17f,0.42f),    horizon = C(1.1f,0.5f,0.26f),      ground = C(0.2f,0.14f,0.12f),    fog = C(0.42f,0.3f,0.32f),    fogSun = C(0.8f,0.36f,0.16f),   ambSky = C(0.3f,0.3f,0.52f),    ambEquator = C(0.45f,0.3f,0.24f),   ambGround = C(0.11f,0.08f,0.07f) },
            new Key { hour = 19.5f,sun = C(0.9f,0.35f,0.3f),  sunIntensity = 0.5f,  zenith = C(0.05f,0.06f,0.19f),    horizon = C(0.5f,0.24f,0.32f),     ground = C(0.07f,0.06f,0.08f),   fog = C(0.16f,0.12f,0.2f),    fogSun = C(0.6f,0.25f,0.3f),    ambSky = C(0.14f,0.15f,0.32f),  ambEquator = C(0.17f,0.12f,0.17f),  ambGround = C(0.04f,0.035f,0.05f) },
            new Key { hour = 20.6f,sun = C(0.45f,0.58f,1f),   sunIntensity = 0.55f,  zenith = C(0.014f,0.022f,0.06f),  horizon = C(0.06f,0.065f,0.13f),   ground = C(0.022f,0.025f,0.038f), fog = C(0.036f,0.044f,0.085f),  fogSun = C(0.05f,0.065f,0.12f),  ambSky = C(0.12f,0.16f,0.3f),  ambEquator = C(0.08f,0.095f,0.17f),  ambGround = C(0.04f,0.044f,0.065f) },
            new Key { hour = 24f,  sun = C(0.45f,0.58f,1f),   sunIntensity = 0.62f, zenith = C(0.008f,0.014f,0.04f), horizon = C(0.03f,0.05f,0.1f),  ground = C(0.012f,0.017f,0.026f),  fog = C(0.022f,0.036f,0.07f), fogSun = C(0.04f,0.065f,0.13f),   ambSky = C(0.11f,0.16f,0.3f), ambEquator = C(0.075f,0.1f,0.18f), ambGround = C(0.035f,0.045f,0.07f) },
        };

        static readonly int SunDirId = Shader.PropertyToID("_Y2555_SunDir");
        static readonly int MoonDirId = Shader.PropertyToID("_Y2555_MoonDir");
        static readonly int SunColorId = Shader.PropertyToID("_Y2555_SunColor");
        static readonly int SkyZenithId = Shader.PropertyToID("_Y2555_SkyZenith");
        static readonly int SkyHorizonId = Shader.PropertyToID("_Y2555_SkyHorizon");
        static readonly int SkyGroundId = Shader.PropertyToID("_Y2555_SkyGround");
        static readonly int FogColorId = Shader.PropertyToID("_Y2555_FogColor");
        static readonly int FogSunColorId = Shader.PropertyToID("_Y2555_FogSunColor");
        static readonly int FogParamsId = Shader.PropertyToID("_Y2555_FogParams");
        static readonly int FogParams2Id = Shader.PropertyToID("_Y2555_FogParams2");
        static readonly int ZoneTintId = Shader.PropertyToID("_Y2555_ZoneTint");
        static readonly int WeatherId = Shader.PropertyToID("_Y2555_Weather");
        static readonly int DampId = Shader.PropertyToID("_Y2555_Damp");
        static readonly int WindDirId = Shader.PropertyToID("_Y2555_WindDir");
        static readonly int NoiseTexId = Shader.PropertyToID("_Y2555_NoiseTex");
        static readonly int NightLightsId = Shader.PropertyToID("_Y2555_NightLights");
        static readonly int ShaftDistanceId = Shader.PropertyToID("_Y2555_ShaftDistance");
        static readonly int ShaftStepsId = Shader.PropertyToID("_Y2555_ShaftSteps");

        float windTime;

        void OnEnable()
        {
            Instance = this;
            Apply();
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (Application.isPlaying && running && dayLengthMinutes > 0.01f)
            {
                hour += Time.deltaTime * 24f / (dayLengthMinutes * 60f);
                if (hour >= 24f) hour -= 24f;
            }
            windTime += Time.deltaTime * windStrength;
            Apply();
        }

        public static Vector3 SunDirectionAt(float h)
        {
            float a = (h - 6f) / 12f * Mathf.PI;
            Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            return (Quaternion.AngleAxis(26f, Vector3.up) * (Quaternion.AngleAxis(-34f, Vector3.right) * dir)).normalized;
        }

        static Key Sample(float h)
        {
            h = Mathf.Repeat(h, 24f);
            int i = 0;
            while (i < keys.Length - 2 && h > keys[i + 1].hour) i++;
            Key a = keys[i], b = keys[i + 1];
            float t = Mathf.InverseLerp(a.hour, b.hour, h);
            t = t * t * (3f - 2f * t);
            return new Key
            {
                hour = h,
                sun = Color.Lerp(a.sun, b.sun, t),
                zenith = Color.Lerp(a.zenith, b.zenith, t),
                horizon = Color.Lerp(a.horizon, b.horizon, t),
                ground = Color.Lerp(a.ground, b.ground, t),
                fog = Color.Lerp(a.fog, b.fog, t),
                fogSun = Color.Lerp(a.fogSun, b.fogSun, t),
                ambSky = Color.Lerp(a.ambSky, b.ambSky, t),
                ambEquator = Color.Lerp(a.ambEquator, b.ambEquator, t),
                ambGround = Color.Lerp(a.ambGround, b.ambGround, t),
                sunIntensity = Mathf.Lerp(a.sunIntensity, b.sunIntensity, t),
            };
        }

        public void Apply()
        {
            Key k = Sample(hour);
            cloudCover = Mathf.Clamp01(Mathf.Max(baseCloudCover, weatherCloud));
            windStrength = baseWind + weatherWind;
            Vector3 sunDir = SunDirectionAt(hour);
            Vector3 moonDir = (Quaternion.AngleAxis(24f, Vector3.forward) * -sunDir).normalized;
            SunDirection = sunDir;

            float day = Mathf.Clamp01(Mathf.InverseLerp(-0.1f, 0.18f, sunDir.y));
            float night = Mathf.Clamp01(Mathf.InverseLerp(0.06f, -0.16f, sunDir.y));
            DayFactor = day;
            NightFactor = night;

            float overcast = Mathf.Clamp01(cloudCover * 0.75f + rain * 0.5f + sandstorm * 0.6f + sunDimming);
            Color sunColor = k.sun * k.sunIntensity * Mathf.Lerp(1f, 0.28f, overcast);

            // Hauptlicht: Sonne, unter dem Horizont der Mond – die Stärke geht beim Wechsel durch null
            bool useSun = sunDir.y > -0.035f;
            Vector3 lightDir = useSun ? sunDir : moonDir;
            if (lightDir.y < 0.04f) lightDir = new Vector3(lightDir.x, 0.04f, lightDir.z).normalized;
            float cross = useSun ? Mathf.Clamp01(Mathf.InverseLerp(-0.035f, 0.02f, sunDir.y)) : Mathf.Clamp01(Mathf.InverseLerp(-0.035f, -0.12f, sunDir.y));
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.LookRotation(-lightDir, Vector3.up);
                Color lc = k.sun * Mathf.Lerp(1f, 0.28f, overcast);
                sun.color = new Color(lc.r, lc.g, lc.b, 1f);
                sun.intensity = k.sunIntensity * cross * (useSun ? 1f : Mathf.Clamp01(moonDir.y * 3f + 0.25f));
            }

            Color fog = k.fog;
            Color fogSun = k.fogSun * Mathf.Lerp(1f, 0.3f, overcast);
            Color zenith = k.zenith, horizon = k.horizon;
            if (overcast > 0f)
            {
                float lum = horizon.r * 0.3f + horizon.g * 0.5f + horizon.b * 0.2f;
                Color grey = new Color(lum * 0.72f, lum * 0.76f, lum * 0.82f);
                zenith = Color.Lerp(zenith, grey * 0.7f, overcast * 0.8f);
                horizon = Color.Lerp(horizon, grey, overcast * 0.7f);
                fog = Color.Lerp(fog, grey * 0.8f, overcast * 0.6f);
            }
            if (sandstorm > 0f)
            {
                Color sand = new Color(0.72f, 0.46f, 0.24f) * (0.25f + 0.75f * day);
                fog = Color.Lerp(fog, sand, sandstorm);
                horizon = Color.Lerp(horizon, sand, sandstorm * 0.8f);
            }

            if (lightning > 0.001f)
            {
                Color flash = new Color(0.75f, 0.82f, 1f) * lightning;
                // der Blitz erhellt die Wolken, blendet aber nicht das ganze Bild weiß
                zenith += flash * 0.3f; horizon += flash * 0.34f; fog += flash * 0.1f;
            }
            float density = fogDensity * fogDensityScale * (1f + rain * 2.2f + sandstorm * 5f);

            Shader.SetGlobalVector(SunDirId, new Vector4(sunDir.x, sunDir.y, sunDir.z, day));
            Shader.SetGlobalVector(MoonDirId, new Vector4(moonDir.x, moonDir.y, moonDir.z, night));
            Shader.SetGlobalVector(SunColorId, sunColor);
            Shader.SetGlobalVector(SkyZenithId, zenith);
            Shader.SetGlobalVector(SkyHorizonId, horizon);
            Shader.SetGlobalVector(SkyGroundId, k.ground);
            Shader.SetGlobalVector(FogColorId, fog);
            Shader.SetGlobalVector(FogSunColorId, fogSun);
            Shader.SetGlobalVector(FogParamsId, new Vector4(density, fogHeightFalloff, fogBaseHeight, fogMaxOpacity));
            Shader.SetGlobalVector(FogParams2Id, new Vector4(0.72f, shaftStrength, groundFogDensity, groundFogHeight));
            Shader.SetGlobalVector(ZoneTintId, new Vector4(zoneTint.r, zoneTint.g, zoneTint.b, zoneTintStrength));
            // im Neon-Viertel trocknet der Asphalt nie ganz: Dampf, Kühlwasser, Dauerniesel
            float damp = cityGlow * 0.8f;
            // am Tag nur feucht (keine Pfützenflächen im Gelände), nachts glänzt der Belag stärker
            Shader.SetGlobalVector(WeatherId, new Vector4(rain, sandstorm, cloudCover, Mathf.Max(wetness, damp * Mathf.Lerp(0.42f, 0.8f, NightFactor))));
            Shader.SetGlobalFloat(DampId, damp);
            Vector2 wd = windDirection.sqrMagnitude > 1e-4f ? windDirection.normalized : Vector2.right;
            Shader.SetGlobalVector(WindDirId, new Vector4(wd.x, wd.y, windStrength, Application.isPlaying ? Time.time : 0f));
            Shader.SetGlobalFloat(NightLightsId, night);
            Shader.SetGlobalFloat(ShaftDistanceId, shaftDistance);
            Shader.SetGlobalFloat(ShaftStepsId, shaftSteps);
            if (noiseTexture != null) Shader.SetGlobalTexture(NoiseTexId, noiseTexture);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            float amb = Mathf.Lerp(1f, 0.85f, overcast) * Mathf.Lerp(ambientBoost, ambientDay * Mathf.Lerp(1f, 1.5f, overcast), day);
            Color flashAmb = new Color(0.6f, 0.68f, 0.9f) * lightning;
            float glow = cityGlow * NightFactor;
            // vom besonnten Boden zurückgeworfenes Licht hellt Wände und Unterseiten warm auf
            Color bounce = sunColor * (Mathf.Clamp01(sunDir.y) * day * bounceStrength);
            bounce = new Color(bounce.r * 1.0f, bounce.g * 0.9f, bounce.b * 0.72f);
            RenderSettings.ambientSkyColor = k.ambSky * amb + flashAmb + new Color(0.2f, 0.13f, 0.3f) * glow;
            RenderSettings.ambientEquatorColor = k.ambEquator * amb + bounce * 0.55f + flashAmb * 0.8f + new Color(0.26f, 0.13f, 0.3f) * glow;
            RenderSettings.ambientGroundColor = k.ambGround * amb + bounce + flashAmb * 0.4f + new Color(0.12f, 0.1f, 0.17f) * glow;
            RenderSettings.fog = false;
            if (skyMaterial != null && RenderSettings.skybox != skyMaterial) RenderSettings.skybox = skyMaterial;
            if (sun != null) RenderSettings.sun = sun;
        }
    }
}
