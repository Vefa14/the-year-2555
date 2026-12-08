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
    /// ATLAS: drei Meter großer Lastenroboter, ruhig und beschützend. Zieht das Feuer auf sich, rammt Gegner um.
    /// Verwandelt sich in eine mobile Panzerdeckung.
    /// </summary>
    public class Atlas : Companion
    {
        public bool trapped = true;
        public Transform wreckBeam;
        Transformer morph;
        float ramTimer = 3f;
        bool charging;

        protected override void Awake()
        {
            base.Awake();
            morph = GetComponent<Transformer>();
            beepSound = "Atlas Piep";
            greeting = "Danke. Ich trage dich.";
            followDistance = 8.5f;
            engageRange = 34f;
        }

        void Start()
        {
            if (trapped) { Motor.frozen = true; Motor.enabled = false; }
        }

        /// <summary>Der Spieler stemmt den Träger weg – ATLAS ist frei.</summary>
        public void Free()
        {
            if (!trapped) return;
            trapped = false;
            if (wreckBeam != null)
            {
                var rb = wreckBeam.GetComponent<Rigidbody>();
                if (rb == null) rb = wreckBeam.gameObject.AddComponent<Rigidbody>();
                rb.isKinematic = false; rb.mass = 400f;
                rb.AddForce((wreckBeam.position - transform.position).normalized * 2600f + Vector3.up * 2200f, ForceMode.Impulse);
                rb.AddTorque(Random.insideUnitSphere * 900f, ForceMode.Impulse);
            }
            Sfx.Play("Einrasten schwer", transform.position);
            Fx.Spawn("Staubstoss", transform.position, Vector3.up, 5f, 0.5f);
            Motor.enabled = true; Motor.frozen = false;
            Robot.Say(greeting, beepSound);
            Join();
        }

        protected override bool Fight()
        {
            var e = FindEnemy(engageRange);
            taunting = e != null && !morph.InB;
            if (e == null)
            {
                if (morph != null && morph.InB && !morph.Busy) morph.SetForm(false);
                return false;
            }
            // Deckung: duckt sich der Spieler in der Nähe, wird ATLAS zur Panzerwand
            var motor = Game.Player.GetComponent<PlayerMotor>();
            bool wantCover = motor != null && motor.Crouching && Vector3.Distance(Game.PlayerPosition, transform.position) < 9f;
            if (morph != null && !morph.Busy && wantCover != morph.InB) morph.SetForm(wantCover);
            if (morph != null && (morph.InB || morph.Busy))
            {
                Motor.Stop();
                // Breitseite zum Feind
                Motor.Face(transform.position + Vector3.Cross(Vector3.up, e.transform.position - transform.position));
                return true;
            }
            if (Head != null) Head.LookAt(e.Center);
            ramTimer -= Time.deltaTime;
            float dist = Vector3.Distance(transform.position, e.transform.position);
            if (!charging && ramTimer <= 0f && dist < 30f) { charging = true; Robot.Beep(beepSound, 0.8f); }
            if (charging)
            {
                Motor.MoveTo(e.transform.position, 1.7f, 1.5f);
                if (dist < 3.6f)
                {
                    charging = false;
                    ramTimer = 6f;
                    e.StunnedUntil = Time.time + 2.2f;
                    e.Damage(new DamageInfo { amount = 70f, point = e.Center, direction = (e.transform.position - transform.position).normalized, source = gameObject });
                    Fx.Spawn("Treffer Funken", e.Center, Vector3.up, 2f, 3f);
                    Sfx.Play("Einrasten schwer", e.Center);
                    Game.View?.Shake(0.4f, 0.25f);
                }
            }
            else
            {
                // stellt sich zwischen Spieler und Feind
                Vector3 between = Vector3.Lerp(Game.PlayerPosition, e.transform.position, 0.35f);
                Motor.MoveTo(between, 1f, 1.5f);
            }
            return true;
        }
    }
}
