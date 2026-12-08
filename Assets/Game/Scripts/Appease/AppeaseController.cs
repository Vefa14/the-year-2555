using System.Collections.Generic;
using UnityEngine;
using Y2555.Audio;
using Y2555.Core;
using Y2555.Friends;
using Y2555.Player;
using Y2555.Reputation;
using Y2555.Robots;
using Y2555.UI;
using Y2555.Weapons;

namespace Y2555.Appease
{
    /// <summary>
    /// Besänftigen statt schießen (B): Der Spieler hebt die Hände, der Anzug sendet ein Signal.
    /// Das dauert ein paar Sekunden – so lange bleibt er verwundbar. Die Chance hängt davon ab, wie er auf die Maschinen wirkt.
    /// </summary>
    public class AppeaseController : MonoBehaviour
    {
        public float duration = 3.2f;
        public float signalRadius = 55f;

        public bool Channeling { get; private set; }
        public float Progress { get; private set; }
        public float CurrentChance { get; private set; }
        public int Successes { get; private set; }
        public int Failures { get; private set; }

        PlayerArsenal arsenal;
        PlayerMotor motor;
        PlayerHands hands;
        PlayerHealth health;
        float cooldown, pulseTimer;
        bool weaponWasDrawn;
        readonly List<RobotGroup> candidates = new List<RobotGroup>();

        static readonly Vector3 RaisedRight = new Vector3(0.25f, -0.1f, 0.43f);
        static readonly Vector3 RaisedLeft = new Vector3(-0.25f, -0.1f, 0.43f);

        void Awake()
        {
            arsenal = GetComponent<PlayerArsenal>();
            motor = GetComponent<PlayerMotor>();
            health = GetComponent<PlayerHealth>();
            hands = GetComponentInChildren<PlayerHands>();
        }

        /// <summary>Erfolgschance gegenüber einer Gruppe, 0..1.</summary>
        public float Chance(RobotGroup group, bool weaponDrawn)
        {
            if (group == null) return 0f;
            float c = 0.6f;
            if (weaponDrawn) c -= 0.2f;
            var net = RobotNetwork.Instance;
            float rep = net != null ? net.ReputationAt(transform.position) : 0f;
            if (rep < -8f) c -= Mathf.Lerp(0.1f, 0.4f, Mathf.InverseLerp(-8f, -80f, rep));
            bool friendNear = false;
            for (int i = 0; i < Companion.Party.Count; i++)
                if (Companion.Party[i] != null && Vector3.Distance(Companion.Party[i].transform.position, transform.position) < 25f) friendNear = true;
            if (rep > 20f || friendNear) c += 0.2f;

            // Wer bewacht, lässt sich schwerer überzeugen; harmlose Sammler leichter
            bool guard = false, harmless = false;
            for (int i = 0; i < group.members.Count; i++)
            {
                var m = group.members[i];
                if (m == null || !m.IsAlive) continue;
                if (m.robotClass == RobotClass.Guard || m.robotClass == RobotClass.Warden) guard = true;
                if (m.robotClass == RobotClass.Collector || m.robotClass == RobotClass.Gardener || m.robotClass == RobotClass.Cleaner) harmless = true;
            }
            if (guard) c -= 0.15f; else if (harmless) c += 0.15f;
            c -= group.appeaseFailures * 0.07f;
            c = Mathf.Clamp(c, 0.02f, 0.95f);
            // Wer schon auf die Gruppe geschossen hat, hat kaum noch eine Chance
            if (group.attackedByPlayer) c = Mathf.Min(c, 0.04f);
            return c;
        }

        void Collect()
        {
            candidates.Clear();
            Vector3 pos = transform.position;
            for (int i = 0; i < Robot.All.Count; i++)
            {
                var r = Robot.All[i];
                if (r == null || !r.IsAlive || r.isFriend || r.isAnimal || r.disposition == Disposition.Friendly) continue;
                if (Vector3.Distance(r.transform.position, pos) > signalRadius) continue;
                var senses = r.GetComponent<RobotSenses>();
                if (senses == null || !senses.Noticed) continue;
                var brain = r.GetComponent<RobotBrain>();
                // Besänftigen bietet sich an, wo Spannung herrscht: feindlich oder lauernd
                bool tense = r.disposition == Disposition.Hostile || r.Wary || (brain != null && brain.temper != Temper.Peaceful);
                if (!tense) continue;
                var g = RobotGroup.Of(r);
                if (g == null || g.pacified && !g.attackedByPlayer) continue;
                if (!candidates.Contains(g)) candidates.Add(g);
            }
        }

        void Update()
        {
            var input = Game.Input;
            var hud = Hud.Instance;
            if (input == null || health == null || !health.IsAlive) { Stop(); if (hud != null) hud.SetAppease(false, 0f, 0f); return; }
            cooldown -= Time.deltaTime;
            Collect();

            if (candidates.Count == 0)
            {
                if (Channeling) Stop();
                if (hud != null) hud.SetAppease(false, 0f, 0f);
                return;
            }

            // angezeigt wird die Chance bei der nächstgelegenen Gruppe
            RobotGroup nearest = null; float best = float.MaxValue;
            foreach (var g in candidates)
            {
                float d = Vector3.Distance(g.Center, transform.position);
                if (d < best) { best = d; nearest = g; }
            }
            bool drawn = Channeling ? weaponWasDrawn : (arsenal != null && (arsenal.Drawn || Time.time - arsenal.LastShotTime < 4f));
            CurrentChance = Chance(nearest, drawn);
            if (hud != null) hud.SetAppease(true, CurrentChance, Progress);

            if (!Channeling)
            {
                if (input.AppeasePressed && cooldown <= 0f) Begin(drawn);
                return;
            }

            // Schießen bricht ab – das geht jederzeit
            if (input.FirePressed) { Stop(); return; }

            Progress += Time.deltaTime / duration;
            pulseTimer -= Time.deltaTime;
            if (pulseTimer <= 0f)
            {
                pulseTimer = 0.62f;
                Sfx.Play2D("Anzug Signal", 0.8f, 0.9f + Progress * 0.5f);
                Fx.Spawn("Signalring", transform.position + Vector3.up * 1.2f, Quaternion.LookRotation(Vector3.up), 1f);
            }
            if (hands != null)
            {
                float tremble = Mathf.Sin(Time.time * 23f) * 0.004f;
                hands.Free(true, RaisedRight + new Vector3(tremble, tremble, 0), Quaternion.Euler(-78f, -12f, 8f), 0.05f);
                hands.Free(false, RaisedLeft + new Vector3(-tremble, tremble, 0), Quaternion.Euler(-78f, 12f, -8f), 0.05f);
            }
            if (Progress >= 1f) Resolve();
        }

        void Begin(bool drawn)
        {
            Channeling = true;
            Progress = 0f;
            pulseTimer = 0f;
            weaponWasDrawn = drawn;
            PlayerState.Appeasing = true;
            if (arsenal != null) { arsenal.Suppressed = true; arsenal.HandsOverride = true; }
            if (motor != null) motor.SpeedScale = 0.38f;
        }

        void Stop()
        {
            if (!Channeling) return;
            Channeling = false;
            Progress = 0f;
            PlayerState.Appeasing = false;
            if (arsenal != null) { arsenal.Suppressed = false; arsenal.HandsOverride = false; }
            if (motor != null) motor.SpeedScale = 1f;
        }

        void Resolve()
        {
            bool any = false;
            foreach (var g in candidates)
            {
                float c = Chance(g, weaponWasDrawn);
                float roll = Random.value;
                g.lastAppeaseTry = Time.time;
                if (roll < c)
                {
                    any = true;
                    g.pacified = true;
                    g.attackedByPlayer = false;
                    g.alarmed = false;
                    g.appeaseFailures = 0;
                    // ein besonders gutes Ergebnis macht aus Fremden Freunde
                    bool befriend = roll < c * 0.4f;
                    for (int i = 0; i < g.members.Count; i++)
                    {
                        var m = g.members[i];
                        if (m == null || !m.IsAlive) continue;
                        m.SetDisposition(befriend ? Disposition.Friendly : Disposition.Neutral);
                        var s = m.GetComponent<RobotSenses>();
                        if (s != null) { s.knowsDanger = false; s.Calm(); }
                        m.Beep("Roboter Piep", 1.25f);
                    }
                    Successes++;
                    if (RobotNetwork.Instance != null) RobotNetwork.Instance.ReportPeace(transform.position, 6f);
                }
                else
                {
                    g.appeaseFailures++;
                    Failures++;
                    for (int i = 0; i < g.members.Count; i++)
                        if (g.members[i] != null && g.members[i].IsAlive && i == 0) g.members[i].Beep("Roboter Feind", 0.8f);
                }
            }
            Fx.Spawn("Lichtpixel", transform.position + Vector3.up * 1.3f, Quaternion.identity, 2f);
            Sfx.Play2D(any ? "Einrasten" : "Waffe leer", 0.7f, any ? 1.6f : 0.7f);
            cooldown = any ? 1f : 2.5f;
            Stop();
        }
    }
}
