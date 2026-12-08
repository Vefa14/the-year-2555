using UnityEngine;
using Y2555.Audio;
using Y2555.Core;

namespace Y2555.World
{
    /// <summary>
    /// Wetter je Region: Regen mit nassen, spiegelnden Flächen, Sandstürme in den Dünen,
    /// Küstennebel, Gewitter über den Fabriken.
    /// </summary>
    public class WeatherSystem : MonoBehaviour
    {
        public static WeatherSystem Instance { get; private set; }

        public float Rain { get; private set; }
        public float Sandstorm { get; private set; }
        public float Thunder { get; private set; }
        /// <summary>Für Sequenzen und Aufnahmen: Wetter erzwingen (-1 = frei).</summary>
        public float forceRain = -1f, forceSandstorm = -1f;

        ParticleSystem rainFx, sandFx;
        AudioSource rainLoop, sandLoop;
        float wetness, lightningTimer, flash, seed;

        void Awake()
        {
            Instance = this;
            seed = Random.value * 100f;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        ParticleSystem MakeRain()
        {
            var go = new GameObject("Regen");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = GameLibrary.Material("FxRegen");
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = 5f; r.velocityScale = 0.02f;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var main = ps.main;
            main.loop = true; main.startLifetime = 0.75f; main.startSpeed = 26f; main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.024f);
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 5000;
            main.startColor = new Color(0.8f, 0.87f, 0.95f, 0.5f);
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(34f, 0.5f, 34f);
            var em = ps.emission; em.rateOverTime = 0f;
            go.transform.rotation = Quaternion.Euler(96f, 0f, 0f);
            return ps;
        }

        ParticleSystem MakeSand()
        {
            var go = new GameObject("Sandtreiben");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = GameLibrary.Material("FxSand");
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var main = ps.main;
            main.loop = true; main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 3f); main.startSpeed = new ParticleSystem.MinMaxCurve(14f, 26f);
            main.startSize = new ParticleSystem.MinMaxCurve(3f, 8f); main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 400;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1, 1, 1, 0.18f), new Color(1, 1, 1, 0.32f));
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(50f, 9f, 2f);
            var em = ps.emission; em.rateOverTime = 0f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            return ps;
        }

        void Update()
        {
            var zone = ZoneSystem.Instance;
            var atm = Atmosphere.Instance;
            if (zone == null || atm == null) return;
            float dt = Time.deltaTime;
            var reg = zone.Regions;
            float host = zone.Hostility;
            float t = Time.time;

            // langsam ziehende Wetterfronten
            float front = Mathf.PerlinNoise(t * 0.0045f + seed, 3.3f);
            float front2 = Mathf.PerlinNoise(t * 0.0038f + seed * 1.7f, 9.1f);
            float rainTarget = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.56f, 0.76f, front)) * (reg.overgrowth * 0.8f + reg.neon + reg.whisperwood * 0.7f + reg.coast * 0.65f + reg.highlands * 0.45f);
            // im Neon District regnet es nachts fast immer
            rainTarget = Mathf.Max(rainTarget, reg.neon * atm.NightFactor * 0.75f);
            float sandTarget = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.72f, front2)) * reg.dunes;
            float thunderTarget = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 0.88f, host));
            if (forceRain >= 0f) rainTarget = forceRain;
            if (forceSandstorm >= 0f) sandTarget = forceSandstorm;

            Rain = Mathf.MoveTowards(Rain, rainTarget, dt * 0.06f);
            Sandstorm = Mathf.MoveTowards(Sandstorm, sandTarget, dt * 0.05f);
            Thunder = Mathf.MoveTowards(Thunder, thunderTarget, dt * 0.2f);
            wetness = Mathf.MoveTowards(wetness, Rain > 0.05f ? Mathf.Clamp01(Rain * 1.6f) : 0f, dt * (Rain > 0.05f ? 0.06f : 0.012f));
            // Küstennebel am Morgen
            float coastFog = reg.coast * Mathf.Clamp01(1f - Mathf.Abs(atm.hour - 6.5f) / 3.5f);

            atm.rain = Rain;
            atm.sandstorm = Sandstorm;
            atm.wetness = wetness;
            atm.weatherCloud = Mathf.Max(Rain > 0.02f ? 0.45f + Rain * 0.5f : 0f, Mathf.Max(Thunder * 0.9f, Sandstorm * 0.5f));
            atm.weatherWind = Rain * 0.5f + Sandstorm * 1.6f + Thunder * 0.4f;
            atm.fogDensityScale *= 1f + coastFog * 2.6f;

            // Blitze über den Fabriken
            flash = Mathf.MoveTowards(flash, 0f, dt * 3.2f);
            if (Thunder > 0.3f)
            {
                lightningTimer -= dt * Thunder;
                if (lightningTimer <= 0f)
                {
                    lightningTimer = Random.Range(4f, 13f);
                    flash = Random.Range(0.6f, 1f);
                    Sfx.Play2D("Donner", Random.Range(0.6f, 1f) * Thunder);
                }
            }
            atm.lightning = flash * flash * (0.6f + 0.4f * Mathf.Sin(t * 60f));

            // Partikel folgen der Kamera
            var cam = Game.View != null ? Game.View.Eye : (Camera.main != null ? Camera.main.transform : null);
            if (cam == null) return;
            if (Rain > 0.02f)
            {
                if (rainFx == null) rainFx = MakeRain();
                rainFx.transform.position = cam.position + Vector3.up * 14f + cam.forward * 6f;
                var em = rainFx.emission; em.rateOverTime = Rain * 4200f;
                if (!rainFx.isPlaying) rainFx.Play();
            }
            else if (rainFx != null && rainFx.isPlaying) { var em = rainFx.emission; em.rateOverTime = 0f; }
            if (Sandstorm > 0.03f)
            {
                if (sandFx == null) sandFx = MakeSand();
                Vector3 wind = new Vector3(atm.windDirection.x, 0f, atm.windDirection.y).normalized;
                sandFx.transform.position = cam.position - wind * 28f + Vector3.up * 2.5f;
                sandFx.transform.rotation = Quaternion.LookRotation(wind);
                var em = sandFx.emission; em.rateOverTime = Sandstorm * 110f;
                if (!sandFx.isPlaying) sandFx.Play();
            }
            else if (sandFx != null && sandFx.isPlaying) { var em = sandFx.emission; em.rateOverTime = 0f; }

            if (rainLoop == null) { rainLoop = Sfx.Loop(gameObject, "Regen", 1f, 0f); if (rainLoop != null) rainLoop.volume = 0f; }
            if (rainLoop != null) rainLoop.volume = Mathf.Lerp(rainLoop.volume, Rain * 0.7f, 1f - Mathf.Exp(-2f * dt));
            if (sandLoop == null) { sandLoop = Sfx.Loop(gameObject, "Sandsturm", 1f, 0f); if (sandLoop != null) sandLoop.volume = 0f; }
            if (sandLoop != null) sandLoop.volume = Mathf.Lerp(sandLoop.volume, Sandstorm * 0.8f, 1f - Mathf.Exp(-2f * dt));
        }
    }
}
