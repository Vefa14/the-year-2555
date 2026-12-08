using System.Collections.Generic;
using UnityEngine;
using Y2555.Core;
using Y2555.Robots;
using Y2555.World;

namespace Y2555.Reputation
{
    /// <summary>
    /// Funknetz und Ruf. Wer Roboter zerstört, wird gemeldet – mit Verzögerung, von Antenne zu Antenne,
    /// sichtbar als rotes Aufblitzen. Wer den Zeugen vorher ausschaltet oder aus der Funkreichweite flieht,
    /// bleibt unerkannt. Friedliches Verhalten heilt den Ruf langsam.
    /// </summary>
    public class RobotNetwork : MonoBehaviour
    {
        public static RobotNetwork Instance { get; private set; }

        public float radioRange = 130f;
        public float hopDelay = 0.55f;
        public float reportDelay = 2.4f;

        /// <summary>Ruf je Region: -100 (gefürchtet) bis +100 (vertraut).</summary>
        readonly float[] reputation = new float[6];
        /// <summary>0..1: wie sehr die ganze Welt den Spieler hasst (sehr böses Spiel).</summary>
        public float WorldAnger { get; private set; }
        public int InnocentKills { get; private set; }
        /// <summary>Solange aktiv, verlässt keine Meldung die Umgebung des Störsenders (NOVA).</summary>
        public float jamUntil;
        public Vector3 jamCenter;
        public float jamRadius = 90f;

        class Pending { public Robot sender; public float time; public Vector3 where; public float weight; public Region region; public int incident; }
        /// <summary>Jede Tat kostet nur einmal Ruf – gleich, wie viele Zeugen sie melden.</summary>
        readonly HashSet<int> reported = new HashSet<int>();
        int incidentCounter;
        class Wave { public Vector3 origin; public float startTime; public HashSet<Robot> reached = new HashSet<Robot>(); public float weight; public Region region; public Queue<(Robot robot, float time)> frontier = new Queue<(Robot, float)>(); }

        readonly List<Pending> pending = new List<Pending>();
        readonly List<Wave> waves = new List<Wave>();
        float peaceTimer;
        float lastViolence = -100f;

        void Awake()
        {
            Instance = this;
            GameEvents.RobotDestroyed += OnRobotDestroyed;
            GameEvents.PlayerAttackedRobot += OnPlayerAttacked;
        }

        void OnDestroy()
        {
            GameEvents.RobotDestroyed -= OnRobotDestroyed;
            GameEvents.PlayerAttackedRobot -= OnPlayerAttacked;
            if (Instance == this) Instance = null;
        }

        public float Reputation(Region r) => reputation[(int)r];
        public float ReputationAt(Vector3 pos) => reputation[(int)WorldMap.Regions(pos.x, pos.z).dominant];

        public void AddReputation(Region r, float amount)
        {
            reputation[(int)r] = Mathf.Clamp(reputation[(int)r] + amount, -100f, 100f);
        }

        public bool Jammed(Vector3 pos) => Time.time < jamUntil && Vector3.Distance(pos, jamCenter) < jamRadius;

        void OnPlayerAttacked(GameObject victim)
        {
            lastViolence = Time.time;
            var robot = victim.GetComponent<Robot>();
            if (robot == null) return;
            var group = RobotGroup.Of(robot);
            if (group != null && !robot.isAnimal)
            {
                group.attackedByPlayer = true;
                group.Alarm(Game.PlayerPosition);
            }
            // das Opfer selbst versucht zu funken
            if (robot.IsAlive && !robot.isAnimal) Queue(robot, 0.35f, -Mathf.Abs(robot.GetHashCode()) - 1);
        }

        void OnRobotDestroyed(GameObject victim, GameObject killer, bool byPlayer)
        {
            if (!byPlayer) return;
            lastViolence = Time.time;
            var robot = victim.GetComponent<Robot>();
            if (robot == null) return;
            if (robot.robotClass == RobotClass.Warden)
            {
                // der Fall des Wächters ist keine Untat: das Netz verstummt, der Zorn verraucht
                pending.Clear();
                WorldAnger = 0f;
                return;
            }
            bool innocent = robot.disposition != Disposition.Hostile || robot.robotClass == RobotClass.Animal;
            if (innocent) InnocentKills++;
            // offene Meldungen des Opfers verfallen: es konnte nicht mehr funken
            pending.RemoveAll(p => p.sender == robot);
            // Zeugen: jeder Roboter, der die Tat sieht oder in der Gruppe ist, meldet sie
            Vector3 pos = victim.transform.position;
            float weight = innocent ? 1.6f : 1f;
            int incident = ++incidentCounter;
            for (int i = 0; i < Robot.All.Count; i++)
            {
                var r = Robot.All[i];
                if (r == null || r == robot || !r.IsAlive || r.isFriend || r.isAnimal) continue;
                float d = Vector3.Distance(r.transform.position, pos);
                bool sameGroup = r.groupId != 0 && r.groupId == robot.groupId;
                bool sees = d < 60f && !Physics.Linecast(r.EyePosition, pos + Vector3.up * 0.8f, Layers.Sight, QueryTriggerInteraction.Ignore);
                if (sameGroup && d < 90f || sees) Queue(r, weight, incident);
            }
        }

        void Queue(Robot sender, float weight, int incident)
        {
            for (int i = 0; i < pending.Count; i++)
                if (pending[i].sender == sender)
                {
                    // ein Zeuge meldet die schwerste Tat, die er gesehen hat
                    if (weight > pending[i].weight) { pending[i].weight = weight; pending[i].incident = incident; }
                    return;
                }
            var reg = WorldMap.Regions(sender.transform.position.x, sender.transform.position.z).dominant;
            pending.Add(new Pending { sender = sender, time = Time.time + reportDelay * Random.Range(0.8f, 1.3f), where = sender.transform.position, weight = weight, region = reg, incident = incident });
        }

        void Update()
        {
            // Meldungen, deren Absender noch lebt, gehen raus
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                var p = pending[i];
                if (p.sender == null || !p.sender.IsAlive) { pending.RemoveAt(i); continue; }
                if (Time.time < p.time) continue;
                pending.RemoveAt(i);
                if (Jammed(p.sender.transform.position)) continue;   // Störsignal: die Meldung verpufft
                Transmit(p);
            }

            // Wellen breiten sich von Antenne zu Antenne aus
            for (int w = waves.Count - 1; w >= 0; w--)
            {
                var wave = waves[w];
                while (wave.frontier.Count > 0 && wave.frontier.Peek().time <= Time.time)
                {
                    var (robot, _) = wave.frontier.Dequeue();
                    if (robot == null || !robot.IsAlive) continue;
                    Receive(robot, wave);
                    Vector3 pos = robot.transform.position;
                    for (int i = 0; i < Robot.All.Count; i++)
                    {
                        var other = Robot.All[i];
                        if (other == null || !other.IsAlive || other.isFriend || other.isAnimal || wave.reached.Contains(other)) continue;
                        if (Vector3.Distance(other.transform.position, pos) > radioRange) continue;
                        wave.reached.Add(other);
                        wave.frontier.Enqueue((other, Time.time + hopDelay * Random.Range(0.7f, 1.4f)));
                    }
                }
                if (wave.frontier.Count == 0) waves.RemoveAt(w);
            }

            // Friedliches Verhalten verbessert den Ruf langsam
            if (Time.time - lastViolence > 25f)
            {
                peaceTimer += Time.deltaTime;
                if (peaceTimer > 12f)
                {
                    peaceTimer = 0f;
                    for (int i = 0; i < reputation.Length; i++) if (reputation[i] < 12f) reputation[i] = Mathf.Min(12f, reputation[i] + 1f);
                    WorldAnger = Mathf.Max(0f, WorldAnger - 0.004f);
                }
            }
            var zone = ZoneSystem.Instance;
            if (zone != null) zone.worldAnger = WorldAnger;
        }

        void Transmit(Pending p)
        {
            var wave = new Wave { origin = p.where, startTime = Time.time, weight = p.weight, region = p.region };
            wave.reached.Add(p.sender);
            wave.frontier.Enqueue((p.sender, Time.time));
            waves.Add(wave);
            // jede Meldung kostet Ruf in der Region; Unschuldige zu töten wiegt schwerer
            if (!reported.Add(p.incident)) return;       // schon gemeldet: die Welle trägt nur die Nachricht weiter
            AddReputation(p.region, -11f * p.weight);
            if (p.weight > 1.2f) WorldAnger = Mathf.Clamp01(WorldAnger + 0.05f);
            if (InnocentKills > 12) WorldAnger = Mathf.Clamp01(WorldAnger + 0.02f);
        }

        void Receive(Robot robot, Wave wave)
        {
            robot.FlashAntenna();
            var senses = robot.GetComponent<RobotSenses>();
            if (senses != null) senses.knowsDanger = true;
        }

        /// <summary>Erfolgreiches Besänftigen spricht sich ebenfalls herum.</summary>
        public void ReportPeace(Vector3 where, float amount)
        {
            AddReputation(WorldMap.Regions(where.x, where.z).dominant, amount);
        }
    }
}
