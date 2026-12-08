using UnityEngine;
using Y2555.Audio;
using Y2555.Core;
using Y2555.Player;
using Y2555.Reputation;
using Y2555.Robots;
using Y2555.Transformation;

namespace Y2555.Friends
{
    /// <summary>
    /// ECHO: kleiner schwebender Reparaturroboter, sanft und anhänglich. Repariert den Spieler und die Freunde,
    /// entfaltet sich bei Gefahr zu einem Schutzschild.
    /// </summary>
    public class Echo : Companion
    {
        public LineRenderer beam;
        Transformer morph;
        float shieldLeft, shieldCooldown;
        PlayerHealth playerHealth;

        protected override void Awake()
        {
            base.Awake();
            morph = GetComponent<Transformer>();
            beepSound = "Echo Piep";
            greeting = "Du bist beschädigt. Ich bleibe.";
            followDistance = 2.6f; followSlack = 1.5f;
            curiosity = 0.3f;
            GameEvents.PlayerDamaged += OnPlayerDamaged;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            GameEvents.PlayerDamaged -= OnPlayerDamaged;
        }

        void OnPlayerDamaged(float amount)
        {
            if (!Joined || Robot.Down || shieldCooldown > 0f || morph == null || morph.Busy) return;
            shieldLeft = 6.5f;
            shieldCooldown = 16f;
            morph.SetForm(true);
            Robot.Beep(beepSound, 1.3f);
        }

        protected override bool Fight()
        {
            // ECHO kämpft nicht
            return shieldLeft > 0f;
        }

        protected override void Update()
        {
            base.Update();
            if (!Joined || Game.Player == null) { if (beam != null) beam.enabled = false; return; }
            if (playerHealth == null) playerHealth = Game.Player.GetComponent<PlayerHealth>();
            float dt = Time.deltaTime;
            shieldCooldown -= dt;

            // Schild: schwebt zwischen Spieler und Gefahr
            if (shieldLeft > 0f && !Robot.Down)
            {
                shieldLeft -= dt;
                Transform eye = Game.View != null ? Game.View.Eye : Game.Player.transform;
                Vector3 fwd = eye.forward; fwd.y = 0f; fwd.Normalize();
                Motor.hoverHeight = 1.25f;
                Motor.MoveTo(Game.PlayerPosition + fwd * 1.9f, 1.6f, 0.2f);
                Motor.Face(Game.PlayerPosition + fwd * 10f);
                if (playerHealth != null) playerHealth.Shielding = morph != null && morph.InB ? 0.75f : 0.3f;
                if (shieldLeft <= 0f)
                {
                    if (morph != null) morph.SetForm(false);
                    if (playerHealth != null) playerHealth.Shielding = 0f;
                    Motor.hoverHeight = 1.7f;
                }
                if (beam != null) beam.enabled = false;
                return;
            }
            if (playerHealth != null && shieldLeft <= 0f && playerHealth.Shielding > 0f) playerHealth.Shielding = 0f;

            // Reparatur: erst ausgefallene Freunde, dann der Spieler
            Transform target = null; Vector3 targetPoint = Vector3.zero;
            if (!Robot.Down)
            {
                for (int i = 0; i < Party.Count; i++)
                {
                    var c = Party[i];
                    if (c == null || c == this) continue;
                    if ((c.Robot.Down || c.Robot.Health < c.Robot.maxHealth * 0.6f) && Vector3.Distance(c.transform.position, transform.position) < 14f)
                    {
                        c.Robot.Heal(18f * dt);
                        target = c.transform; targetPoint = c.Robot.Center;
                        break;
                    }
                }
                if (target == null && playerHealth != null && playerHealth.IsAlive && playerHealth.Health < playerHealth.maxHealth - 0.5f && Vector3.Distance(Game.PlayerPosition, transform.position) < 10f)
                {
                    playerHealth.Heal((Combat.Active ? 4f : 9f) * dt);
                    target = Game.Player.transform; targetPoint = Game.PlayerPosition + Vector3.up * 1.1f;
                }
            }
            if (beam != null)
            {
                beam.enabled = target != null;
                if (target != null)
                {
                    beam.SetPosition(0, Robot.EyePosition);
                    beam.SetPosition(1, targetPoint + new Vector3(Mathf.Sin(Time.time * 9f), Mathf.Cos(Time.time * 7f), 0) * 0.05f);
                }
            }
        }
    }
}
