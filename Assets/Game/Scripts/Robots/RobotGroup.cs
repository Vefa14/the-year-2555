using System.Collections.Generic;
using UnityEngine;

namespace Y2555.Robots
{
    /// <summary>
    /// Roboter treten in Gruppen auf. Eine Gruppe teilt ihren Zustand: Wurde sie beschossen, besänftigt, alarmiert?
    /// </summary>
    public class RobotGroup
    {
        static readonly Dictionary<int, RobotGroup> groups = new Dictionary<int, RobotGroup>();
        static int nextId = 1000;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { groups.Clear(); nextId = 1000; HelpCalls = 0; HelpAnswers = 0; lastCallTime = -100f; }

        public int id;
        public readonly List<Robot> members = new List<Robot>();
        /// <summary>Der Spieler hat auf diese Gruppe geschossen – Besänftigen ist fast aussichtslos.</summary>
        public bool attackedByPlayer;
        /// <summary>Bis dahin bleibt die Gruppe ruhig.</summary>
        public float appeasedUntil = -1f;
        public int appeaseFailures;
        public float lastAppeaseTry = -100f;
        /// <summary>Dauerhaft besänftigt – bis der Spieler die Gruppe erneut angreift.</summary>
        public bool pacified;
        public bool alarmed;
        public Vector3 alarmPosition;
        /// <summary>Bewaffnet und außer Kontrolle: Solche Gruppen eilen einander zu Hilfe.</summary>
        public bool feral;
        /// <summary>Bewaffnete Wächter alter Ordnung: stehen einander ebenfalls bei.</summary>
        public bool guards;
        /// <summary>Der Funkruf um Verstärkung ist für diesen Kampf schon abgesetzt.</summary>
        public bool helpCalled;
        /// <summary>Der Befehl zum Ausschwärmen ist für diese Suche schon gegeben.</summary>
        public bool searchCalled;
        public float lastHelpReceived = -100f;
        /// <summary>Zähler für Probeläufe: abgesetzte Funkrufe und Gruppen, die ihnen gefolgt sind.</summary>
        public static int HelpCalls, HelpAnswers;

        public bool Appeased => Time.time < appeasedUntil;

        public static int NewId() => nextId++;

        public static RobotGroup Of(Robot robot)
        {
            if (robot == null) return null;
            if (robot.groupId == 0) robot.groupId = NewId();
            if (!groups.TryGetValue(robot.groupId, out var g))
            {
                g = new RobotGroup { id = robot.groupId };
                groups[robot.groupId] = g;
            }
            if (!g.members.Contains(robot)) g.members.Add(robot);
            return g;
        }

        public static IEnumerable<RobotGroup> All => groups.Values;

        public int AliveCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < members.Count; i++) if (members[i] != null && members[i].IsAlive) n++;
                return n;
            }
        }

        public Vector3 Center
        {
            get
            {
                Vector3 sum = Vector3.zero; int n = 0;
                for (int i = 0; i < members.Count; i++)
                    if (members[i] != null && members[i].IsAlive) { sum += members[i].transform.position; n++; }
                return n > 0 ? sum / n : Vector3.zero;
            }
        }

        /// <summary>Anführer: die schwerste lebende Maschine (bei Gleichstand die erste). Streifen halten Formation zu ihr.</summary>
        public Robot Leader
        {
            get
            {
                Robot best = null;
                for (int i = 0; i < members.Count; i++)
                {
                    var m = members[i];
                    if (m == null || !m.IsAlive) continue;
                    if (best == null || m.maxHealth > best.maxHealth + 0.5f) best = m;
                }
                return best;
            }
        }

        /// <summary>Gruppen, die dem Funkruf dieser Gruppe gefolgt sind.</summary>
        public readonly List<RobotGroup> helpers = new List<RobotGroup>();

        /// <summary>
        /// Lagemeldung: Wer den Menschen im Blick hat, gibt dessen Standort an die herbeigerufenen Gruppen weiter –
        /// die Verstärkung läuft so nicht zum Ort des ersten Schusses, sondern dorthin, wo der Mensch jetzt ist.
        /// </summary>
        public void Report(Vector3 at)
        {
            for (int h = 0; h < helpers.Count; h++)
            {
                var g = helpers[h];
                if (g == null || g.pacified) continue;
                g.alarmPosition = at;
                for (int i = 0; i < g.members.Count; i++)
                {
                    var m = g.members[i];
                    if (m == null || !m.IsAlive) continue;
                    var s = m.GetComponent<RobotSenses>();
                    if (s != null && !s.SeesPlayer) s.Alert(at);
                }
            }
        }

        /// <summary>
        /// Funkruf um Verstärkung: Gruppen derselben Art im Umkreis erfahren, wo der Mensch zuletzt gesehen wurde, und rücken an.
        /// Jede Gruppe folgt höchstens alle halbe Minute einem Ruf – sonst riefe die ganze Welt im Kreis.
        /// </summary>
        public int CallHelp(Vector3 at, float radius, int most = 2)
        {
            Vector3 here = Center;
            // Der Funk ist belegt: Im selben Gebiet folgt frühestens nach einer halben Minute der nächste Ruf –
            // sonst zöge jede Gruppe, die den Menschen selbst entdeckt, wieder zwei weitere nach.
            if (Time.time - lastCallTime < 30f && (here - lastCallPos).sqrMagnitude < 280f * 280f) return 0;
            lastCallTime = Time.time; lastCallPos = here;
            HelpCalls++;
            // die nächsten Gruppen zuerst; mehr als „most“ rücken nicht an – ein Gefecht soll hart sein, nicht aussichtslos
            callBuffer.Clear();
            foreach (var g in groups.Values)
            {
                if (g == this || g.pacified || g.alarmed) continue;
                if (!(feral && g.feral) && !(guards && g.guards)) continue;
                if (Time.time - g.lastHelpReceived < 30f || g.AliveCount == 0) continue;
                float d2 = (g.Center - here).sqrMagnitude;
                if (d2 > radius * radius) continue;
                g.callDistance = d2;
                callBuffer.Add(g);
            }
            callBuffer.Sort((a, b) => a.callDistance.CompareTo(b.callDistance));
            int n = 0;
            for (int i = 0; i < callBuffer.Count && n < most; i++)
            {
                var g = callBuffer[i];
                g.lastHelpReceived = Time.time;
                g.helpCalled = true;          // wer gerufen wurde, ruft nicht selbst weiter
                if (attackedByPlayer) g.attackedByPlayer = true;
                g.Alarm(at);
                if (!helpers.Contains(g)) helpers.Add(g);
                n++;
            }
            callBuffer.Clear();
            HelpAnswers += n;
            return n;
        }

        static readonly List<RobotGroup> callBuffer = new List<RobotGroup>();
        static float lastCallTime = -100f;
        static Vector3 lastCallPos;
        float callDistance;

        public void Alarm(Vector3 at)
        {
            alarmed = true;
            alarmPosition = at;
            for (int i = 0; i < members.Count; i++)
            {
                var m = members[i];
                if (m == null || !m.IsAlive) continue;
                var s = m.GetComponent<RobotSenses>();
                if (s != null) s.Alert(at);
            }
        }
    }
}
