using UnityEngine;
using Y2555.Core;

namespace Y2555.World
{
    /// <summary>
    /// Schwebendes Leben in der Luft rund um den Betrachter: Glühwürmchen im Wald bei Dämmerung und Nacht,
    /// Pollen und Samen am Tag über Wiesen und im Wald, Ascheflocken in der Nähe der Fabriken.
    /// </summary>
    public class AmbientLife : MonoBehaviour
    {
        ParticleSystem fireflies, pollen, ash;

        ParticleSystem Make(string name, string material, int max, float size0, float size1, float life0, float life1, Color a, Color b, Vector3 box, float noise, float noiseFreq)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = GameLibrary.Material(material);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life0, life1);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.15f);
            main.startSize = new ParticleSystem.MinMaxCurve(size0, size1);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = box;
            var em = ps.emission; em.rateOverTime = 0f;
            var n = ps.noise; n.enabled = true; n.strength = noise; n.frequency = noiseFreq; n.scrollSpeed = 0.2f; n.damping = true;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            return ps;
        }

        void Update()
        {
            var zone = ZoneSystem.Instance;
            var atm = Atmosphere.Instance;
            var cam = Game.View != null ? Game.View.Eye : (Camera.main != null ? Camera.main.transform : null);
            if (zone == null || atm == null || cam == null) return;
            var reg = zone.Regions;
            float night = atm.NightFactor;
            float calm = Mathf.Clamp01(1f - atm.rain * 2f) * Mathf.Clamp01(1f - atm.sandstorm * 3f);
            float ground = WorldMap.Height(cam.position.x, cam.position.z);
            float low = Mathf.Clamp01(1f - (cam.position.y - ground - 12f) / 20f);      // nicht hoch oben auf Dächern

            // Glühwürmchen: Wald, feuchte Niederungen der überwucherten Stadt
            float flies = Mathf.Clamp01(reg.whisperwood + reg.overgrowth * 0.25f) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.8f, night)) * calm * low;
            if (flies > 0.02f)
            {
                if (fireflies == null)
                {
                    fireflies = Make("Gluehwuermchen", "FxGluehwurm", 320, 0.05f, 0.11f, 5f, 11f, new Color(0.75f, 1f, 0.35f, 1f), new Color(0.35f, 1f, 0.75f, 1f), new Vector3(46f, 5f, 46f), 0.9f, 0.22f);
                    // Blinken: Größe pulsiert je Teilchen
                    var sol = fireflies.sizeOverLifetime; sol.enabled = true;
                    var curve = new AnimationCurve();
                    for (int i = 0; i <= 12; i++) curve.AddKey(i / 12f, i % 2 == 0 ? 0.15f : 1f);
                    sol.size = new ParticleSystem.MinMaxCurve(1f, curve);
                }
                fireflies.transform.position = new Vector3(cam.position.x, ground + 2.2f, cam.position.z) + cam.forward * 8f;
                var em = fireflies.emission; em.rateOverTime = flies * 34f;
                if (!fireflies.isPlaying) fireflies.Play();
            }
            else if (fireflies != null) { var em = fireflies.emission; em.rateOverTime = 0f; }

            // Pollen und Flugsamen im Gegenlicht
            float seeds = Mathf.Clamp01(reg.whisperwood + reg.overgrowth * 0.6f + reg.highlands * 0.4f) * (1f - night) * calm * low;
            if (seeds > 0.02f)
            {
                if (pollen == null)
                    pollen = Make("Pollen", "FxPollen", 260, 0.012f, 0.03f, 6f, 12f, new Color(1f, 0.98f, 0.85f, 0.75f), new Color(1f, 0.95f, 0.7f, 0.45f), new Vector3(30f, 7f, 30f), 0.35f, 0.3f);
                pollen.transform.position = new Vector3(cam.position.x, cam.position.y + 1.5f, cam.position.z) + cam.forward * 6f;
                var em = pollen.emission; em.rateOverTime = seeds * 22f;
                var vel = pollen.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                vel.x = atm.windDirection.x * atm.windStrength * 1.2f; vel.z = atm.windDirection.y * atm.windStrength * 1.2f; vel.y = -0.04f;
                if (!pollen.isPlaying) pollen.Play();
            }
            else if (pollen != null) { var em = pollen.emission; em.rateOverTime = 0f; }

            // Asche und Funkenflug im Feindgebiet
            float soot = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.85f, zone.Hostility)) * calm;
            if (soot > 0.02f)
            {
                if (ash == null)
                {
                    ash = Make("Asche", "FxAsche", 300, 0.02f, 0.06f, 5f, 9f, new Color(0.14f, 0.13f, 0.12f, 0.8f), new Color(0.3f, 0.26f, 0.22f, 0.9f), new Vector3(40f, 12f, 40f), 0.6f, 0.18f);
                    var tsa = ash.textureSheetAnimation; tsa.enabled = true; tsa.numTilesX = 2; tsa.numTilesY = 2;
                    tsa.frameOverTime = new ParticleSystem.MinMaxCurve(0f); tsa.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.999f);
                    var rot = ash.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
                }
                ash.transform.position = cam.position + Vector3.up * 5f + cam.forward * 8f;
                var em = ash.emission; em.rateOverTime = soot * 30f;
                var vel = ash.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                vel.x = atm.windDirection.x * 1.4f; vel.z = atm.windDirection.y * 1.4f; vel.y = -0.5f;
                if (!ash.isPlaying) ash.Play();
            }
            else if (ash != null) { var em = ash.emission; em.rateOverTime = 0f; }
        }
    }
}
