using UnityEngine;
using Y2555.Core;
using Y2555.World;

namespace Y2555.Audio
{
    /// <summary>
    /// Klangwelt und adaptive Musik: Jede Region klingt eigen, die Musik ist beim Erkunden weit und ruhig,
    /// steigert sich im Kampf und kippt an Zonengrenzen in eine drohende Fläche.
    /// </summary>
    public class AudioDirector : MonoBehaviour
    {
        class Layer { public AudioSource source; public float target; public float speed = 0.5f; public float max = 1f; }

        /// <summary>Der Kampf gegen THE WARDEN hat seine eigene Musik.</summary>
        public static bool Boss;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Boss = false;

        Layer wind, city, wood, coast, dunes, factory, neon, explore, combat, tension, boss;
        float combatLevel, bossLevel;
        public float musicVolume = 0.8f;
        public float ambienceVolume = 0.9f;

        Layer Make(string clip, float speed = 0.5f)
        {
            var l = new Layer { speed = speed };
            var go = new GameObject(clip);
            go.transform.SetParent(transform, false);
            l.source = Sfx.Loop(go, clip, 1f, 0f);
            if (l.source != null) { l.max = l.source.volume; l.source.volume = 0f; l.source.priority = 10; l.source.ignoreListenerPause = false; }
            return l;
        }

        void Start()
        {
            wind = Make("Wind"); city = Make("Stadt"); wood = Make("Wald"); coast = Make("Kueste"); dunes = Make("Wind Wueste");
            factory = Make("Fabrik"); neon = Make("Neon");
            explore = Make("Musik Erkunden", 0.25f); combat = Make("Musik Kampf", 1.2f); tension = Make("Musik Spannung", 0.3f);
            boss = Make("Musik Warden", 0.7f);
        }

        void Update()
        {
            var zone = ZoneSystem.Instance;
            if (zone == null || wind == null) return;
            float dt = Time.unscaledDeltaTime;
            var r = zone.Regions;
            float host = zone.Hostility;
            float indoor = 0f;
            Combat.Tick();

            wind.target = 0.35f + r.highlands * 0.5f + r.coast * 0.25f;
            city.target = r.overgrowth * 0.9f + r.neon * 0.35f;
            wood.target = r.whisperwood;
            coast.target = r.coast;
            dunes.target = r.dunes * 0.9f;
            neon.target = r.neon;
            factory.target = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.9f, host));

            combatLevel = Mathf.MoveTowards(combatLevel, Combat.Heat, dt * (Combat.Heat > combatLevel ? 1.4f : 0.22f));
            float tensionLevel = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.7f, host)) * (1f - combatLevel);
            bossLevel = Mathf.MoveTowards(bossLevel, Boss ? 1f : 0f, dt * 0.6f);
            // läuft das Bordradio, weicht die Spielmusik zurück; im Haus und in der Kanzel ist die Welt draußen leiser
            float mv = musicVolume * (1f - 0.92f * Vehicles.DroneRadio.Level);
            float av = ambienceVolume * (1f - 0.55f * Home.HomeZone.Inside) * (1f - 0.35f * Vehicles.DroneRadio.Level);
            explore.target = (1f - combatLevel) * (1f - tensionLevel * 0.85f) * mv * (1f - bossLevel);
            tension.target = tensionLevel * mv * (1f - bossLevel);
            combat.target = combatLevel * mv * (1f - bossLevel);
            boss.target = bossLevel * mv;

            Step(wind, dt, av); Step(city, dt, av); Step(wood, dt, av); Step(coast, dt, av);
            Step(dunes, dt, av); Step(neon, dt, av); Step(factory, dt, av);
            Step(explore, dt, 1f); Step(tension, dt, 1f); Step(combat, dt, 1f); Step(boss, dt, 1f);
            _ = indoor;
        }

        static void Step(Layer l, float dt, float scale)
        {
            if (l == null || l.source == null) return;
            l.source.volume = Mathf.MoveTowards(l.source.volume, Mathf.Clamp01(l.target) * l.max * scale, dt * l.speed);
        }
    }
}
