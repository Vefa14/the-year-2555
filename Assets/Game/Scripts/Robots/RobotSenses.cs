using UnityEngine;
using Y2555.Core;

namespace Y2555.Robots
{
    /// <summary>
    /// Wahrnehmung: Sichtkegel mit Sichtlinie, Gehör für Schritte und Schüsse.
    /// "Awareness" steigt, solange der Spieler sichtbar ist – wer als gefährlich gemeldet wurde, wird schneller erkannt.
    /// </summary>
    public class RobotSenses : MonoBehaviour
    {
        public float viewRange = 46f;
        public float viewAngle = 115f;
        public float hearing = 1f;
        public float noticeRate = 0.9f;

        public float Awareness { get; private set; }
        public bool SeesPlayer { get; private set; }
        public Vector3 LastKnown { get; private set; }
        public float LastSeenTime { get; private set; } = -100f;
        public bool HeardSomething { get; private set; }
        public Vector3 HeardAt { get; private set; }
        public float PlayerDistance { get; private set; } = 9999f;
        /// <summary>Der Mensch ist nah und nichts steht dazwischen – gleich, wohin die Einheit gerade blickt (Schritte hört man auch im Rücken).</summary>
        public bool NearClear { get; private set; }
        /// <summary>Hat den Spieler bemerkt (Besänftigen wird möglich).</summary>
        public bool Noticed => Awareness > 0.45f;
        public bool Detected => Awareness >= 1f;
        /// <summary>Diese Einheit weiß aus dem Funknetz, dass der Mensch gefährlich ist.</summary>
        public bool knowsDanger;
        /// <summary>UNIT-7s Infrarot oder ein Störsignal können die Sinne von außen beeinflussen.</summary>
        public float boost = 1f;
        /// <summary>So lange bleibt eine Einheit nach einem gehörten Schuss aufmerksam (Bewaffnete sehen in der Zeit nach, was los war).</summary>
        public float alertHold;
        public float HeardTime { get; private set; } = -100f;

        Robot robot;
        float timer;
        float seed;

        void Awake()
        {
            robot = GetComponent<Robot>();
            seed = Random.value;
            timer = seed * 0.2f;
        }

        void OnEnable() { GameEvents.Noise += OnNoise; }
        void OnDisable() { GameEvents.Noise -= OnNoise; }

        void OnNoise(Vector3 pos, float radius, GameObject source)
        {
            if (robot == null || !robot.IsAlive || source == gameObject) return;
            float d = Vector3.Distance(pos, transform.position);
            if (d > radius * hearing) return;
            HeardSomething = true;
            HeardAt = pos;
            if (source != null && source == Game.Player)
            {
                // laute Geräusche des Spielers machen aufmerksam, verraten ihn aber nicht sofort
                Awareness = Mathf.Max(Awareness, Mathf.Min(0.6f, Awareness + 0.25f * (1f - d / (radius * hearing))));
                if (!SeesPlayer) LastKnown = pos;
                HeardTime = Time.time;
            }
        }

        public void ConsumeHeard() { HeardSomething = false; }

        /// <summary>Sofort alarmiert (Treffer, Funkspruch aus der eigenen Gruppe).</summary>
        public void Alert(Vector3 at)
        {
            Awareness = 1f;
            LastKnown = at;
            LastSeenTime = Time.time;
        }

        public void Calm() { Awareness = 0f; }

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            const float tick = 0.12f;
            timer = tick;
            var player = Game.Player;
            SeesPlayer = false;
            NearClear = false;
            if (player == null || robot == null || !robot.IsAlive) return;
            Vector3 eye = robot.EyePosition;
            Vector3 target = Game.View != null ? Game.View.Eye.position - Vector3.up * 0.25f : player.transform.position + Vector3.up * 1.4f;
            Vector3 to = target - eye;
            float dist = to.magnitude;
            PlayerDistance = dist;
            bool alive = true;
            var hp = player.GetComponent<IDamageable>();
            if (hp != null) alive = hp.IsAlive;

            if (alive && !robot.Blind && dist < viewRange)
            {
                Vector3 fwd = robot.head != null ? robot.head.forward : transform.forward;
                float angle = Vector3.Angle(fwd, to);
                bool inCone = angle < viewAngle * 0.5f || dist < 4f;
                if (inCone && !Physics.Linecast(eye, target, Layers.Sight, QueryTriggerInteraction.Ignore)) SeesPlayer = true;
                if (dist < 19f) NearClear = SeesPlayer || (!inCone && !Physics.Linecast(eye, target, Layers.Sight, QueryTriggerInteraction.Ignore));
            }

            if (SeesPlayer)
            {
                float near = Mathf.Clamp01(1.25f - dist / viewRange);
                float rate = noticeRate * (0.35f + near * 1.6f) * boost * (knowsDanger ? 2.4f : 1f);
                Awareness = Mathf.Min(1f, Awareness + rate * tick);
                LastKnown = player.transform.position;
                LastSeenTime = Time.time;
            }
            else
            {
                float decay = Time.time - LastSeenTime > 6f ? 0.12f : 0.03f;
                Awareness = Mathf.Max(0f, Awareness - decay * tick);
                if (alertHold > 0f && Time.time - HeardTime < alertHold) Awareness = Mathf.Max(Awareness, 0.5f);
            }
        }
    }
}
