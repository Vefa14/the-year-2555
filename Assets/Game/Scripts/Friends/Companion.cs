using System.Collections.Generic;
using UnityEngine;
using Y2555.Core;
using Y2555.Robots;

namespace Y2555.Friends
{
    /// <summary>
    /// Gemeinsames Verhalten aller Roboterfreunde: dem Spieler folgen, auf die Umgebung reagieren,
    /// im Kampf selbstständig helfen. Persönlichkeit kommt aus Bewegung, Pieptönen und höchstens einem Satz.
    /// </summary>
    [RequireComponent(typeof(Robot), typeof(RobotMotor))]
    public class Companion : MonoBehaviour
    {
        public static readonly List<Companion> Party = new List<Companion>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Party.Clear();

        /// <summary>Begleiter, der gerade das Feuer auf sich zieht (ATLAS).</summary>
        public static Companion Taunter
        {
            get
            {
                for (int i = 0; i < Party.Count; i++) if (Party[i] != null && Party[i].taunting && Party[i].Robot.IsAlive) return Party[i];
                return null;
            }
        }

        [System.NonSerialized] public bool taunting;
        public string beepSound = "Roboter Piep";
        public float followDistance = 3.5f;
        public float followSlack = 2.5f;
        public Vector3 formationOffset = new Vector3(-1.6f, 0f, -1.4f);
        public float curiosity = 0.5f;

        public bool Joined { get; protected set; }
        public Robot Robot { get; private set; }
        public RobotMotor Motor { get; private set; }
        public RobotHead Head { get; private set; }
        /// <summary>Vom Spieler mit F zugewiesenes Ziel.</summary>
        public Robot OrderedTarget { get; set; }
        /// <summary>Unterklassen sperren das Folgen (Sequenzen, Verwandlungen, Fähigkeiten).</summary>
        protected bool busy;

        public RobotWeapon Weapon { get; private set; }
        public float engageRange = 46f;
        public float keepDistance = 12f;
        public string greeting;
        float downTimer, sparkTimer;
        protected Robot enemy;
        float enemyTimer;

        float idleTimer, beepTimer, wanderTimer;
        Vector3 wanderPoint;
        bool wandering;

        protected virtual void Awake()
        {
            Robot = GetComponent<Robot>();
            Motor = GetComponent<RobotMotor>();
            Head = GetComponent<RobotHead>();
            Weapon = GetComponentInChildren<RobotWeapon>();
            Robot.isFriend = true;
            Robot.immortal = true;
        }

        /// <summary>Nächster Feind in Reichweite; ein mit F zugewiesenes Ziel hat Vorrang.</summary>
        protected Robot FindEnemy(float range)
        {
            if (OrderedTarget != null && OrderedTarget.IsAlive) return OrderedTarget;
            OrderedTarget = null;
            Robot best = null; float bd = range;
            Vector3 origin = Game.Player != null ? Game.PlayerPosition : transform.position;
            for (int i = 0; i < Robot.All.Count; i++)
            {
                var r = Robot.All[i];
                if (r == null || !r.IsAlive || r.isFriend || r.disposition != Disposition.Hostile) continue;
                float d = Vector3.Distance(r.transform.position, origin);
                if (d < bd) { bd = d; best = r; }
            }
            return best;
        }

        /// <summary>Ausgefallen: liegt funkensprühend still und startet nach einer Weile neu.</summary>
        protected bool HandleDown()
        {
            if (!Robot.Down) { downTimer = 0f; return false; }
            Motor.Stop();
            if (Weapon != null) Weapon.Rest();
            downTimer += Time.deltaTime;
            sparkTimer -= Time.deltaTime;
            if (sparkTimer <= 0f) { sparkTimer = Random.Range(0.6f, 1.6f); Fx.Spawn("Treffer Funken", Robot.Center, Vector3.up, 1.2f, 0.8f); }
            if (downTimer > 7f) Robot.Heal(Robot.maxHealth * 0.07f * Time.deltaTime);
            return true;
        }

        /// <summary>Standardkampf: Abstand halten und feuern. Unterklassen ergänzen ihre Fähigkeiten.</summary>
        protected virtual bool Fight()
        {
            enemyTimer -= Time.deltaTime;
            if (enemyTimer <= 0f || enemy == null || !enemy.IsAlive) { enemyTimer = 0.5f; enemy = FindEnemy(engageRange); }
            if (enemy == null) { if (Weapon != null) Weapon.Rest(); return false; }
            if (Head != null) Head.LookAt(enemy.Center);
            Vector3 toMe = transform.position - enemy.transform.position; toMe.y = 0f;
            float dist = toMe.magnitude;
            if (Weapon != null)
            {
                bool los = !Physics.Linecast(Robot.EyePosition, enemy.Center, Layers.Sight, QueryTriggerInteraction.Ignore);
                Weapon.Engage(enemy.Center, enemy.gameObject, los && dist < Weapon.range);
                if (dist > keepDistance * 1.6f || !los) Motor.MoveTo(enemy.transform.position + toMe.normalized * keepDistance, 1.1f, 1.5f);
                else if (Motor.Arrived) Motor.Face(enemy.transform.position);
            }
            return true;
        }

        protected virtual void OnDestroy() { Party.Remove(this); }

        /// <summary>Schließt sich dem Spieler an.</summary>
        public virtual void Join()
        {
            if (Joined) return;
            Joined = true;
            Robot.SetDisposition(Disposition.Friendly);
            if (!Party.Contains(this)) Party.Add(this);
            // jeder Begleiter bekommt seinen Platz in der Formation
            int index = Party.IndexOf(this);
            float side = index % 2 == 0 ? -1f : 1f;
            formationOffset = new Vector3(side * (1.5f + index * 0.5f), 0f, -1.2f - index * 0.8f);
        }

        protected virtual void Update()
        {
            if (!Robot.IsAlive || Game.Player == null) return;
            if (HandleDown()) return;
            if (!Joined || busy) return;
            if (Fight()) return;
            FollowPlayer();
        }

        protected void FollowPlayer()
        {
            Transform player = Game.Player.transform;
            Vector3 anchor = player.TransformPoint(formationOffset);
            float dist = Vector3.Distance(transform.position, player.position);

            // weit abgehängt: außer Sicht aufschließen
            if (dist > 95f)
            {
                Vector3 behind = player.position - player.forward * 9f + player.right * formationOffset.x;
                RobotMotor.SampleGround(behind, out float gy, out _);
                behind.y = gy;
                Motor.Warp(behind, player.eulerAngles.y);
                return;
            }

            float slack = followDistance + followSlack;
            if (dist > slack || wandering && dist > slack + 6f)
            {
                wandering = false;
                float hurry = Mathf.Clamp(dist / 9f, 0.55f, 1.5f);
                Motor.MoveTo(anchor, hurry, 1.2f);
                if (Head != null) Head.Release();
            }
            else if (Motor.Arrived)
            {
                Idle(player);
            }
        }

        void Idle(Transform player)
        {
            idleTimer -= Time.deltaTime;
            beepTimer -= Time.deltaTime;
            wanderTimer -= Time.deltaTime;
            if (idleTimer <= 0f)
            {
                idleTimer = Random.Range(2f, 5f);
                if (Head != null)
                {
                    if (Random.value < 0.55f) Head.LookAt(Game.View != null ? Game.View.Eye : player);
                    else Head.Release();
                }
            }
            if (beepTimer <= 0f)
            {
                beepTimer = Random.Range(9f, 24f);
                Robot.Beep(beepSound, Random.Range(0.92f, 1.1f));
            }
            // Neugier: kurze Abstecher in die Umgebung
            if (wanderTimer <= 0f)
            {
                wanderTimer = Random.Range(5f, 12f) / Mathf.Max(curiosity, 0.1f);
                Vector2 c = Random.insideUnitCircle.normalized * Random.Range(3f, 7f);
                wanderPoint = player.position + new Vector3(c.x, 0f, c.y);
                wandering = true;
                Motor.MoveTo(wanderPoint, 0.5f, 0.8f);
            }
        }
    }
}
