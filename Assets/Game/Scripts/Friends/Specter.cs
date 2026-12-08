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
    /// SPECTER: schlanker Hacker auf vier Läufen. Blendet feindliche Maschinen, übernimmt Geschütze.
    /// Verwandelt sich in eine Spinnenform, die Wände hochklettert.
    /// </summary>
    public class Specter : Companion
    {
        public float hackInterval = 11f;
        Transformer morph;
        float hackTimer = 4f, spiderTime;

        protected override void Awake()
        {
            base.Awake();
            morph = GetComponent<Transformer>();
            beepSound = "Specter Piep";
            greeting = "Leise. Ich sehe sie alle.";
            followDistance = 4f;
        }

        void Hack(Robot target)
        {
            var brain = target.GetComponent<RobotBrain>();
            Vector3 from = Robot.EyePosition, to = target.Center;
            var beam = Fx.Spawn("Hackstrahl", from, Quaternion.identity, 0.5f);
            if (beam != null) { var t = beam.GetComponent<Weapons.Tracer>(); if (t != null) t.Launch(from, to); }
            Fx.Spawn("Lichtpixel", to, Quaternion.identity, 1.5f, null, 0.6f);
            Robot.Beep(beepSound, 1.4f);
            if (target.robotClass == RobotClass.Watchtower && brain != null)
            {
                // Geschütze kämpfen ab jetzt für den Spieler
                brain.HackedUntil = Time.time + 30f;
                target.SetDisposition(Disposition.Neutral);
            }
            else
            {
                target.BlindUntil = Time.time + 9f;
                target.StunnedUntil = Time.time + 1.2f;
                var s = target.GetComponent<RobotSenses>();
                if (s != null) s.Calm();
            }
        }

        protected override bool Fight()
        {
            var e = FindEnemy(engageRange);
            if (e == null) return false;
            hackTimer -= Time.deltaTime;
            if (Head != null) Head.LookAt(e.Center);
            // umkreist das Ziel in sicherem Abstand
            Vector3 toMe = (transform.position - e.transform.position); toMe.y = 0f;
            Vector3 side = Vector3.Cross(Vector3.up, toMe.normalized);
            Motor.MoveTo(e.transform.position + toMe.normalized * 14f + side * 6f, 1.2f, 1f);
            if (hackTimer <= 0f && Vector3.Distance(transform.position, e.transform.position) < 40f)
            {
                hackTimer = hackInterval;
                // Geschütze zuerst
                Robot pick = e;
                for (int i = 0; i < Robot.All.Count; i++)
                {
                    var r = Robot.All[i];
                    if (r != null && r.IsAlive && r.robotClass == RobotClass.Watchtower && r.disposition == Disposition.Hostile && Vector3.Distance(r.transform.position, transform.position) < 45f) { pick = r; break; }
                }
                Hack(pick);
            }
            return true;
        }

        protected override void Update()
        {
            base.Update();
            if (morph == null || !Joined || Robot.Down) return;
            // Spinnenform, sobald es senkrecht hinaufgeht oder der Weg versperrt ist
            bool needClimb = Game.Player != null && Game.PlayerPosition.y - transform.position.y > 2.6f || Motor.Blocked || Motor.Climbing;
            if (needClimb) spiderTime = 5f; else spiderTime -= Time.deltaTime;
            bool want = spiderTime > 0f;
            if (want != morph.InB && !morph.Busy) morph.SetForm(want);
            Motor.canClimb = morph.InB && !morph.Busy;
        }
    }
}
