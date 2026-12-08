using UnityEngine;
using Y2555.Audio;
using Y2555.Core;
using Y2555.Reputation;
using Y2555.World;

namespace Y2555.Robots
{
    /// <summary>Grundhaltung gegenüber dem Menschen.</summary>
    public enum Temper { Peaceful, Watchful, Guard, Feral }
    public enum CombatStyle { None, Flee, Shooter, Swarm, Heavy, Turret }
    public enum Routine { Idle, Wander, Gardener, Cleaner, Carrier, Collector, Repair, Patrol, Sentry, Sit }
    public enum BrainMode { Routine, Wary, Combat, Flee, Calm }

    /// <summary>
    /// Verhalten eines Roboters: Routine im Frieden, Lauern im Grenzgebiet, Kampf oder Flucht.
    /// Ob er feindlich wird, hängt davon ab, wie der Spieler auf ihn wirkt: Waffe gezogen, Ruf, Abstand.
    /// Maschinen sind keine Einzelgänger: Streifen ziehen in Formation hinter ihrem Anführer her, wer beisammensteht,
    /// „bespricht“ sich (abwechselnde Tonfolgen, Blick von Auge zu Auge), Trupps teilen sich im Gefecht auf
    /// (einer hält, die anderen umgehen), rufen per Funk Verstärkung und durchkämmen die Gegend, wenn der Mensch entwischt.
    /// </summary>
    [RequireComponent(typeof(Robot))]
    public class RobotBrain : MonoBehaviour
    {
        public Temper temper = Temper.Peaceful;
        public CombatStyle style = CombatStyle.None;
        public Routine routine = Routine.Wander;
        public float homeRadius = 14f;
        public float preferredRange = 24f;
        public float warnRadius = 26f;
        public Transform tool;
        public Vector3[] route;
        public bool useGrenades;
        public float workTimeMin = 5f, workTimeMax = 11f;
        public string voice = "Roboter Piep";
        public string hostileVoice = "Roboter Feind";
        /// <summary>Teil einer Streife: hält Formation zum Anführer der Gruppe (dem ersten lebenden Mitglied).</summary>
        public bool squad;

        /// <summary>Zähler für Probeläufe.</summary>
        public static int Chats, Searches;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCounters() { Chats = 0; Searches = 0; Greetings = 0; Investigations = 0; Retreats = 0; }
        public static int Investigations;
        public bool Chatting => chatPartner != null;
        public bool Working => working;

        public BrainMode Mode { get; protected set; }
        public Robot Robot { get; private set; }
        public RobotMotor Motor { get; private set; }
        public RobotSenses Senses { get; private set; }
        public RobotHead Head { get; private set; }
        public RobotWeapon Weapon { get; private set; }
        public Vector3 Home { get; set; }
        /// <summary>Gehackt: kämpft für den Spieler (Geschütze unter SPECTERs Kontrolle).</summary>
        public float HackedUntil { get; set; }
        public bool Hacked => Time.time < HackedUntil;

        protected RobotGroup group;
        protected float stateTime;
        float workTimer, threatTime, strafeTimer, strafeDir = 1f, coverTimer, grenadeTimer, lostTimer, fleeTimer, diveTimer, orbitAngle, beepTimer;
        int routeIndex;
        bool working, inCover, diving, underway;
        Vector3 workPoint, coverPoint, fleePoint;
        float flankSide;
        Quaternion toolRest;
        bool warned;
        static int flankCounter;
        // Gespräch
        RobotBrain chatPartner;
        float chatTimer, chatNext, chatBeat, chatPitch = 1f;
        bool chatLead, chatSpeaker;
        // Suche nach dem entwischten Menschen
        bool searching, investigating;
        int searchStep;
        float scanPhase;
        // Trupp
        int groupIndex;
        float sanctuaryHold;
        Robot followed;
        RobotMotor followedMotor;
        Vector3 marchDir = Vector3.forward;
        float reportTimer;
        // Neugier
        float curiousNext, curiousTimer;
        bool spoke;

        static readonly string[] GardenerLines = { "Bitte nicht auf die Beete.", "Wächst gut dieses Jahrhundert.", "Die Hecke ist gleich fertig." };
        static readonly string[] CleanerLines = { "Vorsicht, frisch gefegt.", "Hier wird noch gekehrt.", "Sie hinterlassen Spuren." };
        static readonly string[] CarrierLines = { "Platz da, schwere Last.", "Lieferung ohne Empfänger.", "Ich bin im Zeitplan." };
        static readonly string[] CollectorLines = { "Haben Sie etwas verloren?", "Das hier nehme ich mit.", "Fundsache: ein Mensch." };
        static readonly string[] RepairLines = { "Sie sind nicht defekt. Schade.", "Alles hält. Noch.", "Wartung überfällig." };
        static readonly string[] CommonLines = { "Ein Mensch. Tatsächlich.", "Lange keinen gesehen.", "Guten Tag." };

        string Remark()
        {
            string[] pool;
            switch (Robot.robotClass)
            {
                case RobotClass.Gardener: pool = GardenerLines; break;
                case RobotClass.Cleaner: pool = CleanerLines; break;
                case RobotClass.Carrier: pool = CarrierLines; break;
                case RobotClass.Collector: pool = CollectorLines; break;
                case RobotClass.Repair: pool = RepairLines; break;
                default: pool = CommonLines; break;
            }
            if (Random.value < 0.3f) pool = CommonLines;
            return pool[Random.Range(0, pool.Length)];
        }
        public static int Greetings;

        protected virtual void Awake()
        {
            Robot = GetComponent<Robot>();
            Motor = GetComponent<RobotMotor>();
            Senses = GetComponent<RobotSenses>();
            Head = GetComponent<RobotHead>();
            Weapon = GetComponentInChildren<RobotWeapon>();
            if (tool != null) toolRest = tool.localRotation;
            flankSide = (flankCounter++ % 2 == 0) ? 1f : -1f;
            orbitAngle = Random.value * 360f;
            grenadeTimer = Random.Range(5f, 10f);
            beepTimer = Random.Range(6f, 20f);
            chatNext = Random.Range(6f, 40f);
            scanPhase = Random.value * 10f;
            curiousNext = Random.Range(0f, 8f);
        }

        protected virtual void Start()
        {
            Home = transform.position;
            group = RobotGroup.Of(Robot);
            Robot.Damaged += OnDamaged;
            bool armed = style == CombatStyle.Shooter || style == CombatStyle.Swarm || style == CombatStyle.Heavy || style == CombatStyle.Turret;
            if (group != null)
            {
                groupIndex = Mathf.Max(0, group.members.IndexOf(Robot));
                if (armed && temper == Temper.Feral) group.feral = true;
                if (armed && (temper == Temper.Guard || temper == Temper.Watchful)) group.guards = true;
            }
            // große Maschinen klingen tiefer
            chatPitch = Mathf.Clamp(1.55f - Robot.eyeHeight * 0.32f, 0.62f, 1.4f);
            // Bewaffnete bleiben nach einem gehörten Schuss eine Weile aufmerksam und sehen nach
            if (armed && Senses != null && routine != Routine.Sentry) Senses.alertHold = temper == Temper.Feral ? 16f : 11f;
        }

        void OnDestroy()
        {
            if (Robot != null) Robot.Damaged -= OnDamaged;
        }

        void OnDamaged(Robot r, DamageInfo info)
        {
            if (Senses != null) Senses.Alert(info.source != null ? info.source.transform.position : info.point);
            if (group != null && info.fromPlayer) { group.attackedByPlayer = true; group.pacified = false; group.Alarm(Game.PlayerPosition); }
        }

        protected void Enter(BrainMode mode)
        {
            if (Mode == mode) return;
            Mode = mode;
            stateTime = 0f;
            working = false;
            underway = false;
            inCover = false;
            diving = false;
            searching = false;
            investigating = false;
            curiousTimer = 0f;
            EndChat();
            if (mode == BrainMode.Combat) { Robot.Beep(hostileVoice); Combat.Report(0.2f); }
        }

        // ------------------------------------------------------------------ Entscheidung

        /// <summary>Wie bedrohlich wirkt der Spieler gerade auf diese Einheit? 0 harmlos .. 1 Feind.</summary>
        protected float Threat()
        {
            var net = RobotNetwork.Instance;
            float rep = net != null ? net.ReputationAt(transform.position) : 0f;
            float anger = net != null ? net.WorldAnger : 0f;
            bool drawn = PlayerState.WeaponDrawn;
            float dist = Senses != null ? Senses.PlayerDistance : 999f;
            float t = 0f;
            if (drawn) t += 0.3f;
            if (PlayerState.RecentlyFired) t += 0.35f;
            if (rep < -40f) t += 0.5f; else if (rep < -15f) t += 0.3f; else if (rep > 25f) t -= 0.25f;
            if (Senses != null && Senses.knowsDanger) t += 0.35f;
            if (dist < warnRadius * 0.5f) t += 0.3f; else if (dist < warnRadius) t += 0.12f;
            t += anger * 0.5f;
            if (Friends.Companion.Party.Count > 0) t -= 0.1f;
            return Mathf.Clamp01(t);
        }

        protected virtual void Update()
        {
            if (!Robot.IsAlive) { if (Weapon != null) Weapon.Rest(); return; }
            float dt = Time.deltaTime;
            stateTime += dt;
            if (Robot.Stunned) { if (Motor != null) Motor.Stop(); if (Weapon != null) Weapon.Rest(); return; }
            if (Robot.isFriend) return;
            if (Hacked) { HackedCombat(dt); return; }
            if (Robot.disposition == Disposition.Friendly)
            {
                // besänftigt und zugetan: geht seiner Arbeit nach und hilft, wenn Feinde nahen
                bool attackedNow = Robot.AttackedByPlayer || (group != null && group.attackedByPlayer);
                if (!attackedNow)
                {
                    Robot.SetTension(0f);
                    if (Weapon != null && AllyTarget() != null) HackedCombat(dt); else { if (Mode != BrainMode.Routine && Mode != BrainMode.Calm) Enter(BrainMode.Calm); if (Mode == BrainMode.Calm && stateTime > 5f) Enter(BrainMode.Routine); if (Mode == BrainMode.Calm) UpdateCalm(dt); else UpdateRoutine(dt); }
                    return;
                }
                Robot.SetDisposition(Disposition.Neutral);
            }

            Decide();
            switch (Mode)
            {
                case BrainMode.Routine: UpdateRoutine(dt); break;
                case BrainMode.Wary: UpdateWary(dt); break;
                case BrainMode.Combat: UpdateCombat(dt); break;
                case BrainMode.Flee: UpdateFlee(dt); break;
                case BrainMode.Calm: UpdateCalm(dt); break;
            }
        }

        /// <summary>Das Zuhause des Menschen ist tabu: Dorthin verfolgt ihn keine Maschine außer Kontrolle.</summary>
        public const float SanctuaryRadius = 185f;
        public static int Retreats;
        static bool InSanctuary(Vector3 p)
        {
            float dx = p.x - WorldMap.HomeSite.x, dz = p.z - WorldMap.HomeSite.y;
            return dx * dx + dz * dz < SanctuaryRadius * SanctuaryRadius;
        }

        void Decide()
        {
            // An der Grenze des Zuhauses brechen Verfolger ab und kehren um – ganz gleich, was vorher war.
            if (temper == Temper.Feral && !Hacked && InSanctuary(transform.position))
            {
                if (Mode == BrainMode.Combat || Mode == BrainMode.Wary) Retreats++;
                if (Senses != null) Senses.Calm();
                if (group != null) { group.alarmed = false; group.helpCalled = false; }
                Robot.SetDisposition(Disposition.Neutral);
                Robot.SetTension(0f);
                lostTimer = 0f;
                if (Mode != BrainMode.Routine) Enter(BrainMode.Routine);
                if (Weapon != null) Weapon.Rest();
                if (Motor != null && (!Motor.HasTarget || InSanctuary(Motor.Target)))
                {
                    // geradewegs hinaus: zurück zum eigenen Revier
                    Vector3 away = transform.position - new Vector3(WorldMap.HomeSite.x, transform.position.y, WorldMap.HomeSite.y);
                    away.y = 0f;
                    Vector3 exit = transform.position + (away.sqrMagnitude > 0.01f ? away.normalized : transform.forward) * 40f;
                    Motor.MoveTo(InSanctuary(Home) ? exit : Home, 1f, 3f);
                }
                sanctuaryHold = 6f;
                return;
            }
            if (sanctuaryHold > 0f)
            {
                // erst ein Stück vom Zuhause weg, bevor wieder irgendetwas anderes zählt
                sanctuaryHold -= Time.deltaTime;
                if (Senses != null) Senses.Calm();
                return;
            }
            bool attacked = Robot.AttackedByPlayer || (group != null && group.attackedByPlayer);
            bool pacified = group != null && group.pacified && !attacked;
            bool noticed = Senses != null && Senses.Noticed;
            bool detected = Senses != null && Senses.Detected;
            bool armed = style == CombatStyle.Shooter || style == CombatStyle.Swarm || style == CombatStyle.Heavy || style == CombatStyle.Turret;

            if (pacified)
            {
                Robot.SetDisposition(Disposition.Neutral);
                Robot.SetTension(0f);
                if (Mode == BrainMode.Combat || Mode == BrainMode.Wary || Mode == BrainMode.Flee) Enter(BrainMode.Calm);
                else if (Mode == BrainMode.Calm && stateTime > 6f) Enter(BrainMode.Routine);
                return;
            }

            bool hostile = false, wary = false;
            if (attacked) hostile = true;
            else
            {
                float threat = noticed ? Threat() : 0f;
                switch (temper)
                {
                    case Temper.Feral:
                        hostile = detected || (group != null && group.alarmed && noticed);
                        wary = noticed;
                        break;
                    case Temper.Guard:
                        wary = noticed;
                        if (noticed && threat >= 0.62f) threatTime += Time.deltaTime; else threatTime = Mathf.Max(0f, threatTime - Time.deltaTime * 0.5f);
                        if (threatTime > 0.4f && !warned) { warned = true; Robot.Beep("Alarm"); }
                        if (threatTime < 0.05f) warned = false;
                        hostile = threatTime > 2.6f || (detected && threat >= 0.95f);
                        break;
                    case Temper.Watchful:
                        wary = noticed && (threat > 0.25f || WorldMap.Hostility(transform.position.x, transform.position.z) > 0.34f);
                        if (noticed && threat >= 0.8f) threatTime += Time.deltaTime; else threatTime = Mathf.Max(0f, threatTime - Time.deltaTime * 0.5f);
                        hostile = threatTime > 3.5f;
                        break;
                    default:
                        wary = noticed && threat > 0.6f;
                        break;
                }
            }

            if (hostile)
            {
                if (armed)
                {
                    Robot.SetDisposition(Disposition.Hostile);
                    Robot.SetTension(1f);
                    if (group != null && !group.alarmed) group.Alarm(Game.PlayerPosition);
                    if (Mode != BrainMode.Combat) Enter(BrainMode.Combat);
                }
                else
                {
                    // Unbewaffnete fliehen und funken
                    Robot.SetTension(0.6f);
                    if (Mode != BrainMode.Flee) { Enter(BrainMode.Flee); fleeTimer = Random.Range(7f, 12f); }
                }
            }
            else if (wary)
            {
                Robot.SetDisposition(Disposition.Neutral);
                Robot.SetTension(0.5f + 0.4f * Mathf.Clamp01(threatTime / 2.6f));
                if (Mode != BrainMode.Wary && Mode != BrainMode.Flee) Enter(BrainMode.Wary);
            }
            else
            {
                if (Mode == BrainMode.Combat)
                {
                    // Ziel verloren: eine Weile suchen, dann beruhigen
                    lostTimer += Time.deltaTime;
                    if (lostTimer > (temper == Temper.Feral ? 26f : 14f))
                    {
                        Robot.SetDisposition(Disposition.Neutral);
                        Enter(BrainMode.Routine);
                        if (group != null) { group.alarmed = false; group.helpCalled = false; group.searchCalled = false; }
                    }
                }
                else
                {
                    lostTimer = 0f;
                    Robot.SetTension(0f);
                    if (Mode == BrainMode.Wary && stateTime > 2.5f) Enter(BrainMode.Routine);
                    if (Mode == BrainMode.Flee && fleeTimer <= 0f) Enter(BrainMode.Routine);
                }
            }
            if (Mode == BrainMode.Combat && (Senses == null || Senses.SeesPlayer)) lostTimer = 0f;
        }

        // ------------------------------------------------------------------ Routine

        Vector3 RandomHomePoint(float radius)
        {
            for (int i = 0; i < 6; i++)
            {
                Vector2 c = Random.insideUnitCircle * radius;
                Vector3 p = Home + new Vector3(c.x, 0, c.y);
                float y = WorldMap.Height(p.x, p.z);
                if (y < WorldMap.SeaLevel + 0.3f) continue;
                p.y = y;
                return p;
            }
            return Home;
        }

        protected virtual void UpdateRoutine(float dt)
        {
            if (Weapon != null) Weapon.Rest();
            if (Motor != null) Motor.crouch = Mathf.MoveTowards(Motor.crouch, 0f, dt);
            // Neugier: wer den Menschen bemerkt, sieht ihm nach
            if (Head != null)
            {
                if (Senses != null && Senses.SeesPlayer && Senses.PlayerDistance < 16f && Game.View != null) Head.LookAt(Game.View.Eye);
                else if (working) Head.LookAt(workPoint);
                else Head.Release();
            }
            beepTimer -= dt;
            if (beepTimer <= 0f) { beepTimer = Random.Range(10f, 30f); if (Senses == null || Senses.PlayerDistance < 40f) Robot.Beep(voice, Random.Range(0.9f, 1.15f)); }

            if (UpdateCurious(dt)) return;
            if (UpdateChat(dt)) return;
            if (squad && FollowLeader(dt)) return;

            if (routine == Routine.Sit || routine == Routine.Sentry || routine == Routine.Idle || Motor == null)
            {
                AnimateTool(false, dt);
                return;
            }

            if (working)
            {
                workTimer -= dt;
                AnimateTool(true, dt);
                if (workTimer <= 0f) working = false;
                return;
            }
            AnimateTool(false, dt);
            if (!Motor.HasTarget)
            {
                // Wer nicht unterwegs ist, bricht zum nächsten Halt auf – wer ankommt, arbeitet dort eine Weile.
                // (Früher blieb jede Maschine nach ihrem ersten Halt für immer stehen: Nach der Arbeit galt sie sofort wieder als „angekommen“.)
                if (!underway) { NextStop(); return; }
                underway = false;
                working = true;
                workTimer = Random.Range(workTimeMin, workTimeMax) * (routine == Routine.Patrol || routine == Routine.Carrier ? 0.25f : 1f);
                if (routine == Routine.Wander) workTimer *= 0.4f;
            }
        }

        void NextStop()
        {
            Vector3 dest;
            if (route != null && route.Length > 0)
            {
                routeIndex = (routeIndex + 1) % route.Length;
                dest = route[routeIndex];
            }
            else dest = RandomHomePoint(homeRadius);
            workPoint = dest + Vector3.up * 0.4f;
            underway = true;
            Motor.MoveTo(dest, routine == Routine.Carrier || routine == Routine.Patrol ? 0.72f : 0.55f, routine == Routine.Gardener || routine == Routine.Repair ? 1.6f : 0.8f);
        }

        // ------------------------------------------------------------------ Trupp: Formation hinter dem Anführer

        /// <summary>
        /// Hält den eigenen Platz schräg hinter dem Anführer (Keil: links, rechts, zweite Reihe …) und dessen Tempo.
        /// Liefert false, wenn diese Einheit selbst führt.
        /// </summary>
        bool FollowLeader(float dt)
        {
            if (group == null || Motor == null) return false;
            var leader = group.Leader;
            if (leader == null || leader == Robot) return false;
            if (leader != followed) { followed = leader; followedMotor = leader.GetComponent<RobotMotor>(); marchDir = leader.transform.forward; }
            int slot = Mathf.Max(1, groupIndex + (group.members.IndexOf(leader) > groupIndex ? 1 : 0));
            int row = (slot + 1) / 2;
            float leadRadius = followedMotor != null ? followedMotor.bodyRadius : 0.5f;
            float spacing = 1.6f + (Motor.bodyRadius + leadRadius) * 1.5f;
            // Marschrichtung: die Bewegung des Anführers, nicht sein Blick – dreht er sich im Stand um, bleibt der Keil stehen
            float leadSpeed = followedMotor != null ? followedMotor.Speed : 0f;
            if (followedMotor != null && leadSpeed > 0.35f)
            {
                Vector3 v = followedMotor.Velocity; v.y = 0f;
                if (v.sqrMagnitude > 0.05f) marchDir = Vector3.Slerp(marchDir, v.normalized, 1f - Mathf.Exp(-2.2f * dt));
            }
            Vector3 lf = marchDir; lf.y = 0f;
            lf = lf.sqrMagnitude > 0.01f ? lf.normalized : Vector3.forward;
            Vector3 lr = Vector3.Cross(Vector3.up, lf);
            Vector3 dest = leader.transform.position - lf * (spacing * row) + lr * ((slot % 2 == 1 ? -1f : 1f) * spacing * (0.55f + row * 0.45f));
            Vector3 to = dest - transform.position; to.y = 0f;
            float d = to.magnitude;
            if (d > 1.3f)
            {
                // so schnell wie der Anführer, plus Aufholen je nach Rückstand
                float want = Mathf.Max(leadSpeed, 0.6f) + Mathf.Max(0f, d - 2f) * 0.55f;
                Motor.MoveTo(dest, Mathf.Clamp(want / Mathf.Max(Motor.maxSpeed, 0.1f), 0.2f, 1.35f), 0.7f);
                if (Head != null && !(Senses != null && Senses.SeesPlayer && Senses.PlayerDistance < 16f)) Head.Release();
            }
            else if (leadSpeed < 0.3f)
            {
                // steht die Streife, sichert jeder einen anderen Sektor
                scanPhase += dt;
                float yaw = slot * 97f + Mathf.Sin(scanPhase * 0.6f) * 55f;
                Vector3 look = Quaternion.Euler(0f, yaw, 0f) * lf;
                if (!Motor.HasTarget) Motor.Face(transform.position + look * 5f);
                if (Head != null && !(Senses != null && Senses.SeesPlayer && Senses.PlayerDistance < 16f)) Head.LookAt(Robot.EyePosition + look * 12f);
            }
            AnimateTool(false, dt);
            return true;
        }

        // ------------------------------------------------------------------ Neugier

        /// <summary>
        /// Friedliche Maschinen bemerken den Menschen: Wer ihn zum ersten Mal in der Nähe sieht, hält inne, wendet sich ihm zu,
        /// rollt ein Stück heran und mustert ihn – dann geht die Arbeit weiter. Mit gezogener Waffe bleibt man lieber auf Abstand.
        /// </summary>
        bool UpdateCurious(float dt)
        {
            if (temper != Temper.Peaceful || Motor == null || Senses == null) return false;
            if (curiousTimer > 0f)
            {
                curiousTimer -= dt;
                float dist = Senses.PlayerDistance;
                if (dist > 24f || PlayerState.WeaponDrawn) { curiousTimer = 0f; return false; }
                Vector3 me = transform.position, pl = Game.PlayerPosition;
                float keep = 4.4f + Motor.bodyRadius * 2f;
                if (dist > keep + 2.5f)
                {
                    Vector3 dir = (me - pl); dir.y = 0f;
                    Motor.MoveTo(pl + dir.normalized * keep, 0.45f, 0.8f);
                }
                else { Motor.Stop(); Motor.Face(pl); }
                if (Head != null && Game.View != null) Head.LookAt(Game.View.Eye);
                AnimateTool(false, dt);
                return true;
            }
            curiousNext -= dt;
            if (curiousNext > 0f) return false;
            if (!Senses.NearClear || Senses.PlayerDistance > 17f || PlayerState.WeaponDrawn || PlayerState.RecentlyFired) { curiousNext = 0.5f; return false; }
            curiousNext = Random.Range(70f, 150f);
            curiousTimer = Random.Range(3.5f, 6f);
            working = false;
            underway = false;
            // Der erste Mensch seit Langem: Manche sagen dazu einen Satz – einen, und nur beim ersten Mal.
            if (!spoke && Random.value < 0.5f) { spoke = true; Robot.Say(Remark(), voice); }
            else Robot.Beep(voice, chatPitch * 1.12f);
            if (Head != null) Head.Refocus();
            Greetings++;
            // nicht alle auf einmal: Die anderen aus dem Trupp warten, bis dieser fertig geschaut hat
            if (group != null)
                for (int i = 0; i < group.members.Count; i++)
                {
                    var m = group.members[i];
                    if (m == null || m == Robot) continue;
                    var b = m.GetComponent<RobotBrain>();
                    if (b != null && b.curiousTimer <= 0f) b.curiousNext = Mathf.Max(b.curiousNext, Random.Range(6f, 16f));
                }
            return true;
        }

        // ------------------------------------------------------------------ Gespräch

        void EndChat()
        {
            if (chatPartner == null) return;
            var other = chatPartner;
            chatPartner = null;
            chatLead = false;
            underway = false;
            if (other.chatPartner == this) { other.chatPartner = null; other.chatLead = false; other.underway = false; }
        }

        static bool FreeToChat(RobotBrain b)
        {
            return b != null && b.chatPartner == null && b.Mode == BrainMode.Routine && b.Robot != null && b.Robot.IsAlive
                && !b.Robot.Stunned && !b.Robot.isFriend && !b.Robot.isAnimal && b.Motor != null;
        }

        /// <summary>
        /// Wer beisammensteht, bespricht sich: Die beiden wenden sich einander zu, sehen sich ins Auge und wechseln
        /// kurze Tonfolgen – jeder in seiner Stimmlage, die Antenne blitzt dazu. Liefert true, solange das Gespräch läuft.
        /// </summary>
        bool UpdateChat(float dt)
        {
            if (chatPartner != null)
            {
                chatTimer -= dt;
                var other = chatPartner;
                if (chatTimer <= 0f || other.chatPartner != this || other.Mode != BrainMode.Routine || !other.Robot.IsAlive
                    || (Senses != null && Senses.Noticed && temper != Temper.Peaceful))
                {
                    EndChat();
                    return false;
                }
                Vector3 gap = other.transform.position - transform.position; gap.y = 0f;
                float want = 2.2f + (Motor != null ? Motor.bodyRadius : 0.5f) + (other.Motor != null ? other.Motor.bodyRadius : 0.5f);
                if (Motor != null)
                {
                    // der Anstoßende tritt heran, dann stehen beide
                    if (chatLead && gap.magnitude > want + 1.5f) Motor.MoveTo(other.transform.position, 0.5f, want);
                    else { Motor.Stop(); Motor.Face(other.transform.position); }
                }
                if (Head != null) Head.LookAt(other.Robot.EyePosition);
                AnimateTool(false, dt);
                if (chatLead && gap.magnitude < want + 2.5f)
                {
                    chatBeat -= dt;
                    if (chatBeat <= 0f)
                    {
                        chatBeat = Random.Range(0.5f, 1.2f);
                        var who = chatSpeaker ? this : other;
                        chatSpeaker = !chatSpeaker;
                        bool audible = Senses == null || Senses.PlayerDistance < 55f;
                        if (audible)
                        {
                            who.Robot.Beep(who.voice, who.chatPitch * Random.Range(0.88f, 1.14f));
                            if (who.Head != null) who.Head.Refocus();
                            if (Random.value < 0.4f)
                            {
                                Vector3 ap = who.Robot.antenna != null ? who.Robot.antenna.position : who.Robot.EyePosition + Vector3.up * 0.3f;
                                Fx.Spawn("Funkblitz", ap, Quaternion.identity, 0.5f, who.Robot.antenna);
                            }
                        }
                    }
                }
                return true;
            }

            chatNext -= dt;
            if (chatNext > 0f) return false;
            chatNext = Random.Range(24f, 60f);
            if (!FreeToChat(this) || (Senses != null && Senses.PlayerDistance > 140f)) return false;
            // nur Streifenführer und Einzelne stoßen an; wer in Formation folgt, wird angesprochen
            if (squad && group != null && group.Leader != Robot) return false;
            RobotBrain best = null; float bd = 16f * 16f;
            for (int i = 0; i < Robot.All.Count; i++)
            {
                var r = Robot.All[i];
                if (r == null || r == Robot || r.isAnimal || r.isFriend || !r.IsAlive) continue;
                float d2 = (r.transform.position - transform.position).sqrMagnitude;
                if (d2 > bd) continue;
                var b = r.GetComponent<RobotBrain>();
                if (!FreeToChat(b)) continue;
                // Maschinen außer Kontrolle sprechen nur untereinander
                if ((temper == Temper.Feral) != (b.temper == Temper.Feral)) continue;
                bd = d2; best = b;
            }
            if (best == null) return false;
            chatPartner = best; best.chatPartner = this;
            chatLead = true; best.chatLead = false;
            chatTimer = best.chatTimer = Random.Range(5f, 9f);
            chatBeat = 0.6f; chatSpeaker = true;
            working = false; best.working = false;
            Chats++;
            return true;
        }

        float toolPhase, toolFx;

        void AnimateTool(bool active, float dt)
        {
            if (tool == null) return;
            if (!active) { tool.localRotation = Quaternion.Slerp(tool.localRotation, toolRest, 1f - Mathf.Exp(-4f * dt)); return; }
            toolPhase += dt;
            switch (routine)
            {
                case Routine.Gardener:
                    // Heckenschere: schnelles Schnippen, langsames Schwenken
                    tool.localRotation = toolRest * Quaternion.Euler(Mathf.Sin(toolPhase * 1.3f) * 22f, Mathf.Sin(toolPhase * 0.7f) * 35f, Mathf.Abs(Mathf.Sin(toolPhase * 9f)) * 18f);
                    toolFx -= dt;
                    if (toolFx <= 0f) { toolFx = Random.Range(0.35f, 0.8f); Sfx.Play("Servo", tool.position, 0.35f, 1.7f); }
                    break;
                case Routine.Repair:
                    tool.localRotation = toolRest * Quaternion.Euler(Mathf.Sin(toolPhase * 2.1f) * 12f, Mathf.Sin(toolPhase * 1.1f) * 16f, 0f);
                    toolFx -= dt;
                    if (toolFx <= 0f)
                    {
                        toolFx = Random.Range(0.25f, 0.9f);
                        Fx.Spawn("Treffer Funken", tool.position + tool.forward * 0.3f, -tool.forward, 1.2f, 0.6f);
                        Sfx.Play("Funken", tool.position, 0.6f);
                    }
                    break;
                default:
                    tool.localRotation = toolRest * Quaternion.Euler(30f + Mathf.Sin(toolPhase * 2.4f) * 20f, Mathf.Sin(toolPhase * 0.9f) * 20f, 0f);
                    break;
            }
        }

        // ------------------------------------------------------------------ Lauern

        protected virtual void UpdateWary(float dt)
        {
            bool armed = Weapon != null && (style == CombatStyle.Shooter || style == CombatStyle.Heavy || style == CombatStyle.Swarm);
            bool blind = Senses != null && !Senses.SeesPlayer;
            if (armed && blind && Motor != null && routine != Routine.Sentry && temper != Temper.Peaceful && Senses.PlayerDistance > 12f && Time.time - Senses.HeardTime < Senses.alertHold)
            {
                // etwas gehört, nichts gesehen: geduckt zur Quelle des Geräuschs vorrücken und nachsehen
                if (!investigating) { investigating = true; Investigations++; Robot.Beep(voice, chatPitch * 0.85f); }
                Vector3 at = Senses.LastKnown;
                Vector3 to = at - transform.position; to.y = 0f;
                if (to.magnitude > 9f)
                {
                    Vector3 side = Vector3.Cross(Vector3.up, to.normalized) * flankSide * Mathf.Min(6f, to.magnitude * 0.25f) * (groupIndex % 3);
                    if (!Motor.HasTarget || Vector3.Distance(Motor.Target, at + side) > 5f) Motor.MoveTo(at + side, temper == Temper.Feral ? 0.7f : 0.5f, 5f);
                }
                Motor.crouch = Mathf.MoveTowards(Motor.crouch, Motor.rideHeight * 0.18f, dt * 0.6f);
                scanPhase += dt;
                if (Head != null) Head.LookAt(Robot.EyePosition + Quaternion.Euler(0f, Mathf.Sin(scanPhase * 1.2f) * 60f, 0f) * (to.sqrMagnitude > 0.1f ? to.normalized : transform.forward) * 14f);
                Weapon.Engage(at + Vector3.up * 1.2f, null, false);
                return;
            }
            investigating = false;
            if (Motor != null)
            {
                Motor.Stop();
                Motor.Face(Game.PlayerPosition);
                Motor.crouch = Mathf.MoveTowards(Motor.crouch, Motor.rideHeight * 0.18f, dt * 0.6f);
            }
            if (Head != null && Game.View != null) Head.LookAt(Game.View.Eye);
            if (Weapon != null)
            {
                // Waffe halb erhoben, noch kein Feuer
                if (Robot.Tension > 0.7f && Game.View != null) Weapon.Engage(Game.View.Eye.position, null, false); else Weapon.Rest();
            }
            // Friedliche, die den Menschen fürchten, weichen zurück
            if (temper == Temper.Peaceful && Senses != null && Senses.PlayerDistance < 9f && Motor != null)
            {
                Vector3 away = (transform.position - Game.PlayerPosition).normalized;
                Motor.MoveTo(transform.position + away * 8f, 0.6f);
            }
        }

        protected virtual void UpdateCalm(float dt)
        {
            if (Weapon != null) Weapon.Rest();
            if (Motor != null) { Motor.Stop(); Motor.Face(Game.PlayerPosition); Motor.crouch = Mathf.MoveTowards(Motor.crouch, 0f, dt); }
            if (Head != null && Game.View != null) Head.LookAt(Game.View.Eye);
        }

        protected virtual void UpdateFlee(float dt)
        {
            fleeTimer -= dt;
            if (Weapon != null) Weapon.Rest();
            if (Motor == null) return;
            if (!Motor.HasTarget || stateTime < 0.1f)
            {
                Vector3 away = (transform.position - Game.PlayerPosition); away.y = 0f;
                away = Quaternion.Euler(0, Random.Range(-40f, 40f), 0) * away.normalized;
                fleePoint = transform.position + away * 30f;
                Motor.MoveTo(fleePoint, 1.3f, 2f);
            }
            if (Head != null && Game.View != null) Head.LookAt(Game.View.Eye);
        }

        // ------------------------------------------------------------------ Kampf

        protected bool LineOfFire(Vector3 from, Vector3 to)
        {
            return !Physics.Linecast(from, to, Layers.Sight, QueryTriggerInteraction.Ignore);
        }

        protected Vector3 AimPoint()
        {
            if (Game.View != null) return Game.View.Eye.position - Vector3.up * 0.35f;
            return Game.PlayerPosition + Vector3.up * 1.2f;
        }

        /// <summary>Ziel der Einheit: meist der Spieler; ATLAS kann das Feuer auf sich ziehen.</summary>
        protected Vector3 TargetPoint(out GameObject target)
        {
            target = Game.Player;
            var taunt = Friends.Companion.Taunter;
            if (taunt != null && Vector3.Distance(taunt.transform.position, transform.position) < 45f)
            {
                target = taunt.gameObject;
                return taunt.Robot.Center;
            }
            return AimPoint();
        }

        protected virtual void UpdateCombat(float dt)
        {
            Combat.Report(0.02f * dt * 30f);
            // Funkruf: Nach den ersten Sekunden des Gefechts ruft die Gruppe einmal Verstärkung aus dem Umkreis.
            if (group != null && !group.helpCalled && stateTime > 2.4f && (group.feral || group.guards) && group.Leader == Robot)
            {
                group.helpCalled = true;
                Robot.FlashAntenna();
                int coming = group.CallHelp(Senses != null ? Senses.LastKnown : Game.PlayerPosition, 210f);
                if (coming > 0 && temper == Temper.Feral) Robot.Say("Verstärkung.", "Alarm"); else Robot.Beep("Alarm", 0.8f);
            }
            // Lagemeldung: Wer den Menschen sieht, hält die Verstärkung auf dem Laufenden.
            if (group != null && group.helpers.Count > 0 && Senses != null && Senses.SeesPlayer)
            {
                reportTimer -= dt;
                if (reportTimer <= 0f) { reportTimer = 3f; group.Report(Senses.LastKnown); }
            }
            Vector3 aim = TargetPoint(out GameObject target);
            Vector3 muzzle = Robot.EyePosition;
            bool sees = Senses != null && Senses.SeesPlayer || target != Game.Player;
            bool los = sees && LineOfFire(muzzle, aim);
            if (Head != null) Head.LookAt(aim);

            switch (style)
            {
                case CombatStyle.Turret:
                    if (Weapon != null) Weapon.Engage(aim, target, los);
                    break;
                case CombatStyle.Swarm:
                    SwarmCombat(dt, aim, target, los);
                    break;
                case CombatStyle.Heavy:
                case CombatStyle.Shooter:
                    ShooterCombat(dt, aim, target, los);
                    break;
            }
        }

        void ShooterCombat(float dt, Vector3 aim, GameObject target, bool los)
        {
            if (Motor == null) { if (Weapon != null) Weapon.Engage(aim, target, los); return; }
            Vector3 targetPos = target != null ? target.transform.position : Game.PlayerPosition;
            Vector3 known = Senses != null && !los ? Senses.LastKnown : targetPos;
            float dist = Vector3.Distance(transform.position, targetPos);
            Motor.crouch = Mathf.MoveTowards(Motor.crouch, 0f, dt);

            // Rückzug bei Schaden: Deckung suchen, sammeln, wiederkommen
            float healthFrac = Robot.Health / Robot.maxHealth;
            coverTimer -= dt;
            if (style == CombatStyle.Shooter && !inCover && healthFrac < 0.45f && coverTimer < -9f && FindCover(targetPos, out coverPoint))
            {
                inCover = true;
                coverTimer = Random.Range(3.5f, 6f);
                Motor.MoveTo(coverPoint, 1.25f, 0.8f);
            }
            if (inCover)
            {
                if (Weapon != null) { if (los && Motor.Arrived) Weapon.Engage(aim, target, true); else Weapon.Rest(); }
                if (coverTimer <= 0f) inCover = false;
                return;
            }

            if (los)
            {
                if (Weapon != null) Weapon.Engage(aim, target, true);
                searching = false;
                // Abstand halten und seitlich ausweichen. Im Trupp hat jeder seine Aufgabe: Der Erste hält die Stellung
                // und gibt Feuerschutz, die anderen holen weit nach links und rechts aus, bis der Mensch umstellt ist.
                strafeTimer -= dt;
                if (strafeTimer <= 0f)
                {
                    int role = group != null && group.AliveCount >= 3 ? groupIndex % 3 : -1;
                    strafeTimer = role == 0 ? Random.Range(3f, 5.5f) : Random.Range(1.6f, 3.6f);
                    strafeDir = role == 1 ? -1f : (role == 2 ? 1f : (Random.value < 0.5f ? -1f : 1f));
                    Vector3 toMe = (transform.position - targetPos); toMe.y = 0f;
                    Vector3 dir = toMe.sqrMagnitude > 0.1f ? toMe.normalized : transform.forward;
                    float sweep = role == 0 ? Random.Range(1.5f, 4f) : (role > 0 ? Random.Range(9f, 17f) : Random.Range(4f, 10f));
                    // die Umgehenden wandern Schritt für Schritt um den Menschen herum
                    if (role > 0) dir = Quaternion.Euler(0f, strafeDir * Random.Range(28f, 46f), 0f) * dir;
                    Vector3 side = Vector3.Cross(Vector3.up, dir) * strafeDir;
                    float want = preferredRange * (role == 0 ? Random.Range(1.0f, 1.25f) : Random.Range(0.75f, 1.1f));
                    Vector3 dest = targetPos + dir * want + side * sweep * (style == CombatStyle.Heavy ? 0.4f : 1f);
                    Motor.MoveTo(dest, style == CombatStyle.Heavy ? 0.6f : (role > 0 ? 1f : 0.85f), 1f);
                }
                if (Motor.Arrived) Motor.Face(targetPos);
            }
            else
            {
                if (Weapon != null) Weapon.Engage(aim, target, false);
                Vector3 to = known - transform.position; to.y = 0f;
                if (!searching && (to.magnitude < 7f || lostTimer > 6f))
                {
                    // am letzten bekannten Ort ist niemand: die Gegend durchkämmen
                    searching = true; searchStep = 0; Searches++;
                    if (group != null && !group.searchCalled && group.Leader == Robot) { group.searchCalled = true; Robot.Say("Ausschwärmen.", hostileVoice); }
                    else Robot.Beep(voice, chatPitch * 0.9f);
                }
                if (searching)
                {
                    // jeder nimmt sich einen anderen Sektor vor und arbeitet sich in wachsenden Bögen nach außen
                    if (Motor.Arrived || !Motor.HasTarget)
                    {
                        searchStep++;
                        float ang = groupIndex * 137.5f + searchStep * 71f;
                        float reach = Mathf.Min(8f + searchStep * 5f, 34f);
                        Vector3 sp = known + Quaternion.Euler(0f, ang, 0f) * Vector3.forward * reach;
                        RobotMotor.SampleGround(sp, out float sy, out _);
                        sp.y = sy;
                        Motor.MoveTo(sp, 0.75f, 2f);
                    }
                    // der Kopf sucht mit
                    scanPhase += dt;
                    if (Head != null) Head.LookAt(Robot.EyePosition + Quaternion.Euler(0f, Mathf.Sin(scanPhase * 1.4f) * 75f, 0f) * transform.forward * 14f);
                }
                else
                {
                    // flankieren: nicht geradewegs, sondern seitlich versetzt auf die letzte bekannte Position
                    Vector3 side = Vector3.Cross(Vector3.up, to.normalized) * flankSide;
                    Vector3 dest = known + side * Mathf.Min(12f, to.magnitude * 0.5f);
                    if (!Motor.HasTarget || Vector3.Distance(Motor.Target, dest) > 6f) Motor.MoveTo(dest, 1f, 3f);
                }

                // Granate hinter die Deckung
                grenadeTimer -= dt;
                if (useGrenades && grenadeTimer <= 0f && dist < 42f && dist > 8f && Senses != null && Time.time - Senses.LastSeenTime < 8f)
                {
                    grenadeTimer = Random.Range(8f, 14f);
                    Grenade.Throw(Robot.EyePosition + transform.forward * 0.5f, Senses.LastKnown + Vector3.up * 0.3f, gameObject);
                    Robot.Beep(hostileVoice, 1.3f);
                }
            }
        }

        bool FindCover(Vector3 threat, out Vector3 point)
        {
            point = transform.position;
            float best = float.MaxValue;
            bool found = false;
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36f + Random.Range(-10f, 10f);
                Vector3 p = transform.position + Quaternion.Euler(0, a, 0) * Vector3.forward * Random.Range(7f, 16f);
                RobotMotor.SampleGround(p, out float gy, out _);
                p.y = gy;
                Vector3 eye = p + Vector3.up * Robot.eyeHeight;
                if (!Physics.Linecast(eye, threat + Vector3.up * 1.4f, Layers.Sight, QueryTriggerInteraction.Ignore)) continue;
                float d = Vector3.Distance(p, transform.position);
                if (d < best) { best = d; point = p; found = true; }
            }
            return found;
        }

        void SwarmCombat(float dt, Vector3 aim, GameObject target, bool los)
        {
            if (Motor == null) return;
            Vector3 targetPos = target != null ? target.transform.position : Game.PlayerPosition;
            diveTimer -= dt;
            if (!diving)
            {
                // kreisen
                orbitAngle += dt * 55f * flankSide;
                float radius = preferredRange * 0.55f;
                Vector3 orbit = targetPos + Quaternion.Euler(0, orbitAngle, 0) * Vector3.forward * radius;
                Motor.hoverHeight = Mathf.Lerp(Motor.hoverHeight, 5.5f + Mathf.Sin(Time.time * 1.3f + orbitAngle) * 1.5f, dt * 2f);
                Motor.MoveTo(orbit, 1f, 0.5f);
                if (Weapon != null) Weapon.Rest();
                if (diveTimer <= 0f && los)
                {
                    diving = true;
                    diveTimer = Random.Range(1.3f, 1.9f);
                    Robot.Beep(hostileVoice, 1.6f);
                }
            }
            else
            {
                // Sturzangriff: geradewegs aufs Ziel, feuernd, dann hochziehen
                Motor.hoverHeight = Mathf.Lerp(Motor.hoverHeight, 1.8f, dt * 4f);
                Vector3 past = targetPos + (targetPos - transform.position).normalized * 7f;
                Motor.MoveTo(past, 1.9f, 1f);
                if (Weapon != null) Weapon.Engage(aim, target, los);
                if (diveTimer <= 0f)
                {
                    diving = false;
                    diveTimer = Random.Range(2.4f, 5f);
                }
            }
        }

        // ------------------------------------------------------------------ gehackt

        Robot AllyTarget()
        {
            if (Weapon == null) return null;
            Robot best = null; float bd = Weapon.range;
            for (int i = 0; i < Robot.All.Count; i++)
            {
                var r = Robot.All[i];
                if (r == null || r == Robot || !r.IsAlive || r.disposition != Disposition.Hostile) continue;
                float d = Vector3.Distance(r.transform.position, transform.position);
                if (d < bd && LineOfFire(Robot.EyePosition, r.Center)) { bd = d; best = r; }
            }
            return best;
        }

        void HackedCombat(float dt)
        {
            if (Weapon == null) return;
            // nächstes feindliches Ziel suchen
            Robot best = AllyTarget();
            if (best != null)
            {
                if (Head != null) Head.LookAt(best.Center);
                Weapon.Engage(best.Center, best.gameObject, true);
            }
            else Weapon.Rest();
        }
    }

    /// <summary>Was Roboter vom Spieler sehen können: Waffe gezogen? Gerade geschossen?</summary>
    public static class PlayerState
    {
        public static bool WeaponDrawn;
        public static float LastShot = -100f;
        public static bool Appeasing;
        public static bool RecentlyFired => Time.time - LastShot < 4f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { WeaponDrawn = false; LastShot = -100f; Appeasing = false; }
    }
}
