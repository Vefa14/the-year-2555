using System;
using System.Collections.Generic;
using UnityEngine;
using Y2555.Audio;
using Y2555.Core;

namespace Y2555.Robots
{
    public enum RobotClass { Collector, Gardener, Cleaner, Carrier, Repair, Animal, Guard, Sentinel, Wasp, Crusher, Watchtower, Warden, Friend }

    /// <summary>
    /// Kern jedes Roboters: Zustand (neutral, freundlich, feindlich), sichtbar an Augenlicht und Haltung,
    /// dazu Leben, Gruppe und Funkantenne. Verhalten kommt von einem Gehirn-Baustein daneben.
    /// </summary>
    public class Robot : MonoBehaviour, IDamageable
    {
        public static readonly List<Robot> All = new List<Robot>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        [Header("Wesen")]
        public string designation = "EINHEIT";
        public RobotClass robotClass = RobotClass.Collector;
        public Disposition disposition = Disposition.Neutral;
        public int groupId;
        public float maxHealth = 60f;
        public bool invulnerable;
        public bool isFriend;
        public bool isAnimal;
        /// <summary>Fällt bei null Leben nur aus, statt zerstört zu werden (Roboterfreunde).</summary>
        public bool immortal;
        public bool Down { get; private set; }
        public event Action<Robot> Downed;
        public event Action<Robot> Revived;

        [Header("Körper")]
        public Transform head;
        public Transform eyePoint;
        public Transform antenna;
        public Renderer[] eyeRenderers;
        public Light eyeLight;
        public Material eyeGreen, eyeYellow, eyeRed, eyeOff;
        public float eyeHeight = 1f;

        public float Health { get; private set; }
        public bool IsAlive { get; private set; } = true;
        /// <summary>Anspannung 0..1: 0 entspannt, 0.5 lauernd, 1 Waffe erhoben. Die Haltung folgt weich.</summary>
        public float Tension { get; private set; }
        /// <summary>Wurde diese Einheit vom Spieler beschossen?</summary>
        public bool AttackedByPlayer { get; private set; }
        public float LastDamageTime { get; private set; } = -100f;
        public Vector3 LastDamageFrom { get; private set; }
        public float StunnedUntil { get; set; }
        /// <summary>Gehackt (SPECTER): sieht den Spieler nicht.</summary>
        public float BlindUntil { get; set; }

        /// <summary>Verändert eingehenden Schaden (Panzerplatten, Schwachstellen).</summary>
        public Func<DamageInfo, float> DamageFilter;
        public event Action<Robot> Changed;
        public event Action<Robot, DamageInfo> Damaged;
        public event Action<Robot, DamageInfo> Destroyed;

        float tensionTarget;
        Disposition shown = (Disposition)(-1);
        float eyeFlicker;

        public Vector3 EyePosition => eyePoint != null ? eyePoint.position : transform.position + Vector3.up * eyeHeight;
        public Vector3 Center => transform.position + Vector3.up * (eyeHeight * 0.6f);
        public bool Stunned => Time.time < StunnedUntil;
        public bool Blind => Time.time < BlindUntil;

        void Awake()
        {
            Health = maxHealth;
        }

        void OnEnable() { if (!All.Contains(this)) All.Add(this); ApplyEye(true); }
        void OnDisable() { All.Remove(this); }

        public void SetDisposition(Disposition d)
        {
            if (!IsAlive || disposition == d) return;
            disposition = d;
            if (d == Disposition.Friendly) AttackedByPlayer = false;
            Changed?.Invoke(this);
        }

        /// <summary>Setzt die gewünschte Anspannung (Haltung). Gelb = lauernd auch ohne Feindschaft.</summary>
        public void SetTension(float value) => tensionTarget = Mathf.Clamp01(value);

        /// <summary>Welche Farbe das Auge gerade zeigt: Rot bei Feindschaft, Gelb bei Misstrauen, sonst Grün.</summary>
        public Disposition ShownState
        {
            get
            {
                if (disposition == Disposition.Hostile) return Disposition.Hostile;
                if (disposition == Disposition.Friendly) return Disposition.Friendly;
                return Disposition.Neutral;
            }
        }

        public bool Wary => disposition == Disposition.Neutral && tensionTarget > 0.3f;

        void Update()
        {
            Tension = Mathf.MoveTowards(Tension, tensionTarget, Time.deltaTime * 1.8f);
            ApplyEye(false);
        }

        void ApplyEye(bool force)
        {
            if (eyeRenderers == null || eyeRenderers.Length == 0) return;
            Material want;
            Color lightColor;
            if (!IsAlive) { want = eyeOff; lightColor = Color.black; }
            else if (disposition == Disposition.Hostile) { want = eyeRed; lightColor = new Color(1f, 0.12f, 0.06f); }
            else if (Wary) { want = eyeYellow; lightColor = new Color(1f, 0.75f, 0.15f); }
            else { want = eyeGreen; lightColor = new Color(0.25f, 1f, 0.5f); }
            if (want == null) return;
            for (int i = 0; i < eyeRenderers.Length; i++)
                if (eyeRenderers[i] != null && (force || eyeRenderers[i].sharedMaterial != want)) eyeRenderers[i].sharedMaterial = want;
            if (eyeLight != null)
            {
                eyeLight.color = lightColor;
                eyeLight.enabled = IsAlive;
            }
        }

        public void Damage(DamageInfo info)
        {
            if (!IsAlive) return;
            LastDamageTime = Time.time;
            LastDamageFrom = info.source != null ? info.source.transform.position : info.point - info.direction * 10f;
            if (info.fromPlayer)
            {
                if (isFriend) return;
                AttackedByPlayer = true;
                GameEvents.RaisePlayerAttackedRobot(gameObject);
            }
            if (DamageFilter != null) info.amount = DamageFilter(info);
            Damaged?.Invoke(this, info);
            if (invulnerable) return;
            if (Down) return;
            Health -= info.amount;
            if (Health <= 0f)
            {
                if (immortal) { Health = 0f; Down = true; Downed?.Invoke(this); }
                else Die(info);
            }
        }

        public void Heal(float amount)
        {
            if (!IsAlive) return;
            Health = Mathf.Min(maxHealth, Health + amount);
            if (Down && Health >= maxHealth * 0.35f) { Down = false; Revived?.Invoke(this); }
        }

        void Die(DamageInfo info)
        {
            IsAlive = false;
            Health = 0f;
            ApplyEye(true);
            Destroyed?.Invoke(this, info);
            GameEvents.RaiseRobotDestroyed(gameObject, info.source, info.fromPlayer);
        }

        /// <summary>Kurzes rotes Aufblitzen der Antenne: eine Meldung läuft durchs Funknetz.</summary>
        public void FlashAntenna()
        {
            Vector3 p = antenna != null ? antenna.position : EyePosition + Vector3.up * 0.3f;
            Fx.Spawn("Funkblitz", p, Quaternion.identity, 0.5f, antenna);
            Sfx.Play("Alarm", p, 0.5f, 1.4f);
        }

        /// <summary>Ein kurzer Satz – höchstens einer. Die meisten Einheiten piepen nur.</summary>
        public void Say(string text, string beep = "Roboter Piep")
        {
            Sfx.Play(beep, EyePosition);
            if (!string.IsNullOrEmpty(text)) GameEvents.RaiseSpoken(head != null ? head : transform, text);
        }

        public void Beep(string beep = "Roboter Piep", float pitch = 1f) => Sfx.Play(beep, EyePosition, 1f, pitch);

        public static Robot FromCollider(Collider c) => c != null ? c.GetComponentInParent<Robot>() : null;
    }
}
