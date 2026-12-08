using System.Collections;
using UnityEngine;
using Y2555.Audio;
using Y2555.Core;
using Y2555.Robots;
using Y2555.World;

namespace Y2555.Enemies
{
    /// <summary>
    /// Die Gießhalle der größten Fabrik: Betritt der Mensch den Ring, erwacht THE WARDEN.
    /// Fällt er, verstummt das Fließband, das Warnlicht wird ruhig und die Maschinen ringsum senken die Waffen.
    /// </summary>
    public class WardenArena : MonoBehaviour
    {
        public Warden warden;
        public Light[] lights;
        public Renderer[] beacons;
        public FactoryLine line;
        public float radius = 32f;
        public float leash = 130f;

        public bool Fighting { get; private set; }
        public bool Cleared { get; private set; }

        float away, pulse;
        MaterialPropertyBlock block;
        static readonly Color Alarm = new Color(1f, 0.16f, 0.06f), Calm = new Color(1f, 0.86f, 0.66f), Sleep = new Color(1f, 0.45f, 0.16f);

        void Start()
        {
            block = new MaterialPropertyBlock();
            if (warden != null) warden.Defeated += OnDefeated;
            SetLights(Sleep, 0.25f);
        }

        void SetLights(Color c, float k)
        {
            if (lights != null) foreach (var l in lights) if (l != null) { l.color = c; l.intensity = 260f * k; }
            if (beacons != null)
                foreach (var r in beacons)
                {
                    if (r == null) continue;
                    r.GetPropertyBlock(block);
                    block.SetColor("_Color", c);
                    block.SetFloat("_Intensity", 1f + 8f * k);
                    r.SetPropertyBlock(block);
                }
        }

        void Update()
        {
            if (Cleared || warden == null || Game.Player == null) return;
            Vector3 p = Game.PlayerPosition;
            float dist = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(transform.position.x, transform.position.z));
            bool level = Mathf.Abs(p.y - transform.position.y) < 16f;
            if (!Fighting)
            {
                if (dist < radius && level)
                {
                    Fighting = true;
                    away = 0f;
                    warden.Wake();
                    AudioDirector.Boss = true;
                }
                return;
            }
            // Warnlicht pulsiert im Takt des Kampfes
            pulse += Time.deltaTime * (warden.State == Warden.Phase.Storm ? 5f : 2.6f);
            SetLights(Alarm, 0.62f + 0.38f * Mathf.Sin(pulse));
            Combat.Report(0.01f);
            away = dist > leash || !level ? away + Time.deltaTime : 0f;
            var health = Game.Player.GetComponent<Player.PlayerHealth>();
            if (away > 5f || (health != null && !health.IsAlive))
            {
                // der Mensch ist fort: der Wächter kehrt in den Ruhezustand zurück
                Fighting = false;
                AudioDirector.Boss = false;
                warden.Sleep(transform.position);
                SetLights(Sleep, 0.25f);
            }
        }

        void OnDefeated()
        {
            Cleared = true;
            Fighting = false;
            AudioDirector.Boss = false;
            StartCoroutine(Aftermath());
        }

        IEnumerator Aftermath()
        {
            // Stille nach dem Sturm
            float t = 0f;
            while (t < 3f)
            {
                t += Time.deltaTime;
                SetLights(Color.Lerp(Alarm, Calm, t / 3f), Mathf.Lerp(0.8f, 0.45f, t / 3f));
                yield return null;
            }
            Sfx.Play2D("Warden Ende", 0.9f);
            if (line != null) line.Halt();
            // die Fabrik hat ihren Herrn verloren: die Maschinen ringsum werden ruhig
            Vector3 c = transform.position;
            foreach (var r in Robot.All.ToArray())
            {
                if (r == null || !r.IsAlive || r.isFriend) continue;
                if (Vector3.Distance(r.transform.position, c) > 320f) continue;
                var g = RobotGroup.Of(r);
                if (g != null) { g.pacified = true; g.attackedByPlayer = false; }
                r.SetDisposition(Disposition.Neutral);
                r.SetTension(0f);
                yield return null;
            }
            var net = Reputation.RobotNetwork.Instance;
            if (net != null) net.ReportPeace(c, 35f);
        }
    }
}
