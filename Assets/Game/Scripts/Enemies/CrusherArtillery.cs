using UnityEngine;
using Y2555.Core;
using Y2555.Robots;
using Y2555.Transformation;

namespace Y2555.Enemies
{
    /// <summary>
    /// CRUSHER als Artillerie: Ist der Mensch weit weg, stemmt er die Stützen in den Boden, richtet das Rohr auf
    /// und schießt im Bogen. Kommt der Mensch nah heran, klappt er zurück und geht wieder auf die Jagd.
    /// </summary>
    [RequireComponent(typeof(Robot), typeof(Transformer))]
    public class CrusherArtillery : MonoBehaviour
    {
        public Transform muzzle;
        public float deployBeyond = 44f;
        public float packBelow = 24f;
        public float maxRange = 190f;
        public float interval = 3.6f;
        public float shellDamage = 34f;
        public float shellRadius = 7f;

        public bool Deployed => morph != null && morph.InB;

        Robot robot;
        RobotBrain brain;
        RobotMotor motor;
        Transformer morph;
        float timer, switchTime = -10f;

        void Awake()
        {
            robot = GetComponent<Robot>();
            brain = GetComponent<RobotBrain>();
            motor = GetComponent<RobotMotor>();
            morph = GetComponent<Transformer>();
            timer = Random.Range(1.5f, 3f);
        }

        void Update()
        {
            if (robot == null || !robot.IsAlive || morph == null || Game.Player == null) return;
            if (morph.Busy) return;
            bool hostile = robot.disposition == Disposition.Hostile && !robot.Stunned;
            float dist = Vector3.Distance(transform.position, Game.PlayerPosition);
            bool fighting = hostile && brain != null && (brain.Mode == BrainMode.Combat || Deployed);

            if (!Deployed)
            {
                if (fighting && dist > deployBeyond && dist < maxRange && Time.time - switchTime > 7f)
                {
                    switchTime = Time.time;
                    if (motor != null) motor.Stop();
                    if (brain != null) brain.enabled = false;
                    morph.SetForm(true);
                }
                return;
            }

            // aufgebaut: im Bogen feuern
            if (!hostile || dist < packBelow || dist > maxRange * 1.15f)
            {
                if (Time.time - switchTime > 4f || !hostile)
                {
                    switchTime = Time.time;
                    morph.SetForm(false);
                    if (brain != null) brain.enabled = true;
                }
                return;
            }
            Combat.Report(0.02f);
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = interval * Random.Range(0.85f, 1.2f);
            Vector3 target = Game.PlayerPosition;
            var pm = Game.Player.GetComponent<Player.PlayerMotor>();
            float flight = Mathf.Clamp(dist / 34f, 1.7f, 3.4f);
            if (pm != null) target += new Vector3(pm.Velocity.x, 0, pm.Velocity.z) * flight * Random.Range(0.5f, 1f);
            target += new Vector3(Random.Range(-3.5f, 3.5f), 0, Random.Range(-3.5f, 3.5f));
            Vector3 from = muzzle != null ? muzzle.position : robot.Center + Vector3.up * 2f;
            MortarShell.Launch(from, target, flight, shellRadius, shellDamage, gameObject);
            Game.View?.Shake(Mathf.Clamp01(1f - dist / 80f) * 0.5f, 0.3f);
        }
    }
}
