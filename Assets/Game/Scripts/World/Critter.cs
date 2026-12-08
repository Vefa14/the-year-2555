using UnityEngine;
using Y2555.Core;
using Y2555.Robots;

namespace Y2555.World
{
    public enum CritterKind { Deer, Bird, Crab, Fish }

    /// <summary>
    /// Robotertiere: Hirsche aus Schrott im Wald, Maschinenvögel in Schwärmen, Fische im Wasser, Krabben am Strand.
    /// Sie leben ihr kleines Leben – und fliehen, sobald irgendwo geschossen wird.
    /// </summary>
    public class Critter : MonoBehaviour
    {
        public CritterKind kind;
        public float speed = 3f;
        public float fleeSpeed = 9f;
        public float roam = 18f;
        public Transform body;
        public Transform[] legs;
        public Transform[] wings;
        public Transform head;
        public float legSwing = 28f;
        /// <summary>Kniegelenke (gleiche Reihenfolge wie legs): beugen sich, wenn das Bein nach vorn schwingt.</summary>
        public Transform[] knees;
        public float kneeBend = 52f;
        public float bodyHeight = 1f;

        /// <summary>Vögel: äußere Schwingen (Hand, Kinder von wings) und Steuerfedern.</summary>
        public Transform[] wingTips;
        public Transform tail;
        /// <summary>Krabben: Scherenarme, bewegliche Scherenfinger, Augenstiele.</summary>
        public Transform[] claws;
        public Transform[] pincers;
        public Transform[] stalks;
        /// <summary>Fische: Gliederkette hinter dem Kopf (das letzte Glied trägt die Schwanzflosse) und Brustflossen.</summary>
        public Transform[] spine;
        public Transform[] fins;
        /// <summary>Schwarm: Tiere mit gleicher Nummer ziehen gemeinsam um flockHome.</summary>
        public int flock;
        public Vector3 flockHome;

        enum Air { Flying, Landing, Perched }

        Vector3 home, target, velocity;
        float wait, phase, fear, heading, fleeUntil, altitude, flap;
        Vector3 threat;
        static int counter;
        int slot;
        Quaternion[] legRest, clawRest, finRest;
        // Vogel
        Air air;
        Vector3 landSpot, hopFrom, hopTo;
        float fold, burst, hopT = 1f, hopWait, flockPhase, flockPeriod, perchYaw;
        bool canPerch;

        void OnEnable()
        {
            GameEvents.Noise += OnNoise;
            slot = counter++;
        }

        void OnDisable() { GameEvents.Noise -= OnNoise; }

        static float Hash(int n, float salt)
        {
            float s = Mathf.Sin(n * 12.9898f + salt * 78.233f) * 43758.5453f;
            return s - Mathf.Floor(s);
        }

        void Start()
        {
            home = transform.position;
            target = home;
            heading = transform.eulerAngles.y;
            phase = Random.value * 10f;
            wait = Random.Range(0f, 4f);
            if (flockHome == Vector3.zero) { flockHome = home; flock = slot; }
            flockPhase = Hash(flock, 1f);
            legRest = Rest(legs); clawRest = Rest(claws); finRest = Rest(fins);
            if (kind == CritterKind.Bird)
            {
                altitude = Mathf.Lerp(10f, 21f, Hash(flock, 2f)) + Random.Range(-1.6f, 1.6f);
                flockPeriod = Mathf.Lerp(55f, 95f, Hash(flock, 3f));
                float gy = WorldMap.Height(flockHome.x, flockHome.z);
                canPerch = gy > 1.2f && WorldMap.Normal(flockHome.x, flockHome.z).y > 0.8f;
                air = Air.Flying;
                if (WantsGround(false) && PickLanding())
                {
                    // der Schwarm sitzt schon, wenn man ankommt
                    transform.SetPositionAndRotation(landSpot, Quaternion.Euler(0, Random.Range(0f, 360f), 0));
                    perchYaw = transform.eulerAngles.y;
                    air = Air.Perched; fold = 1f;
                }
            }
        }

        static Quaternion[] Rest(Transform[] list)
        {
            if (list == null) return null;
            var r = new Quaternion[list.Length];
            for (int i = 0; i < list.Length; i++) r[i] = list[i] != null ? list[i].localRotation : Quaternion.identity;
            return r;
        }

        void OnNoise(Vector3 pos, float radius, GameObject source)
        {
            // Schritte und Fahrgeräusche scheuchen nur aus der Nähe auf, Schüsse weithin
            float d = Vector3.Distance(pos, transform.position);
            float reach = radius > 100f ? radius * 0.9f : radius * 0.25f;
            if (kind == CritterKind.Fish) reach *= 0.3f;
            if (d > reach) return;
            threat = pos;
            fleeUntil = Time.time + Random.Range(4f, 8f);
        }

        void Update()
        {
            // nur in Sichtweite rechnen
            float dp = (Game.PlayerPosition - transform.position).sqrMagnitude;
            if (dp > 170f * 170f && (Time.frameCount + slot) % 12 != 0) return;
            float dt = dp > 170f * 170f ? Time.deltaTime * 12f : Time.deltaTime;
            // der Mensch selbst macht scheu
            if (dp < (kind == CritterKind.Deer ? 100f : 36f) && kind != CritterKind.Fish) { threat = Game.PlayerPosition; fleeUntil = Mathf.Max(fleeUntil, Time.time + 3f); }
            bool fleeing = Time.time < fleeUntil;
            fear = Mathf.MoveTowards(fear, fleeing ? 1f : 0f, dt * 3f);

            switch (kind)
            {
                case CritterKind.Bird: Fly(dt, fleeing); break;
                case CritterKind.Fish: Swim(dt, fleeing); break;
                default: Walk(dt, fleeing); break;
            }
        }

        void PickTarget(bool fleeing)
        {
            if (fleeing)
            {
                Vector3 away = transform.position - threat; away.y = 0f;
                if (away.sqrMagnitude < 0.01f) away = Random.insideUnitSphere;
                target = transform.position + Quaternion.Euler(0, Random.Range(-35f, 35f), 0) * away.normalized * Random.Range(14f, 30f);
            }
            else
            {
                Vector2 r = Random.insideUnitCircle * roam;
                target = home + new Vector3(r.x, 0, r.y);
                wait = Random.Range(2f, 9f);
            }
        }

        // ------------------------------------------------------------------ Läufer (Hirsch, Krabbe)

        void Walk(float dt, bool fleeing)
        {
            Vector3 pos = transform.position;
            Vector3 to = target - pos; to.y = 0f;
            bool arrived = to.magnitude < 0.8f;
            if (arrived && fleeing) { PickTarget(true); to = target - pos; to.y = 0f; arrived = false; }
            float want = 0f;
            if (arrived)
            {
                wait -= dt;
                if (wait <= 0f) PickTarget(false);
            }
            else want = fleeing ? fleeSpeed : speed;
            if (fleeing && (target - threat).sqrMagnitude < (pos - threat).sqrMagnitude) PickTarget(true);
            float cur = velocity.magnitude;
            cur = Mathf.MoveTowards(cur, want, dt * (fleeing ? 22f : 6f));
            if (to.sqrMagnitude > 0.01f && cur > 0.05f)
            {
                float wantYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                if (kind == CritterKind.Crab) wantYaw += 90f;                       // Krabben laufen seitwärts
                heading = Mathf.MoveTowardsAngle(heading, wantYaw, dt * (fleeing ? 420f : 150f));
            }
            Vector3 dir = Quaternion.Euler(0, kind == CritterKind.Crab ? heading - 90f : heading, 0) * Vector3.forward;
            velocity = dir * cur;
            pos += velocity * dt;
            float gy = WorldMap.Height(pos.x, pos.z);
            // nicht ins Wasser (Krabben dürfen bis zur Brandung)
            if (gy < (kind == CritterKind.Crab ? -0.3f : 0.4f)) { pos -= velocity * dt; PickTarget(false); target = home; gy = WorldMap.Height(pos.x, pos.z); }
            pos.y = gy;
            if (kind == CritterKind.Crab)
            {
                // die Krabbe liegt mit dem Leib am Hang an
                Vector3 n = WorldMap.Normal(pos.x, pos.z);
                Quaternion slope = Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, n, 0.8f));
                transform.SetPositionAndRotation(pos, Quaternion.Slerp(transform.rotation, slope * Quaternion.Euler(0, heading, 0), dt * 10f));
                CrabPose(dt, cur, arrived, fleeing);
                return;
            }
            transform.SetPositionAndRotation(pos, Quaternion.Euler(0, heading, 0));

            // Gangbild
            phase += cur * dt * 3.2f;
            if (legs != null)
                for (int i = 0; i < legs.Length; i++)
                {
                    if (legs[i] == null) continue;
                    float legPhase = phase + (i % 2 == 0 ? 0f : Mathf.PI) + (i / 2) * 1.3f;
                    float gait = Mathf.Clamp01(cur / Mathf.Max(speed, 0.1f));
                    float s = Mathf.Sin(legPhase) * legSwing * gait;
                    legs[i].localRotation = Quaternion.Euler(s, 0, 0);
                    // das Bein hebt sich beim Vorschwingen: Unterschenkel klappt nach hinten
                    if (knees != null && i < knees.Length && knees[i] != null)
                        knees[i].localRotation = Quaternion.Euler(Mathf.Max(0f, -Mathf.Cos(legPhase)) * kneeBend * gait * (i < 2 ? 1f : 0.75f), 0, 0);
                }
            if (body != null) body.localPosition = new Vector3(0, bodyHeight + Mathf.Abs(Mathf.Sin(phase)) * 0.04f * Mathf.Clamp01(cur), 0);
            if (head != null)
            {
                // äsen im Stehen, Kopf hoch bei Gefahr
                float graze = arrived && !fleeing && kind == CritterKind.Deer ? Mathf.Clamp01(Mathf.Sin(Time.time * 0.3f + slot) * 2f) : 0f;
                head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(Mathf.Lerp(-8f * fear, 62f, graze), Mathf.Sin(Time.time * 0.7f + slot) * 18f * (1f - graze), 0), dt * 3f);
            }
        }

        /// <summary>
        /// Krabbengang: Die Beine der Laufseite greifen aus und ziehen, die der Gegenseite stemmen. Scheren drohen bei Gefahr,
        /// fressen in Ruhe; die Augenstiele wandern.
        /// </summary>
        void CrabPose(float dt, float cur, bool arrived, bool fleeing)
        {
            float gait = Mathf.Clamp01(cur / Mathf.Max(speed, 0.1f));
            phase += cur * dt * 9f;
            float time = Time.time;
            if (legs != null)
                for (int i = 0; i < legs.Length; i++)
                {
                    if (legs[i] == null) continue;
                    float sx = legs[i].localPosition.x < 0f ? -1f : 1f;
                    int row = i / 2;
                    float ph = phase + ((i + row) % 2 == 0 ? 0f : Mathf.PI) + row * 0.35f;
                    float lift = Mathf.Max(0f, Mathf.Sin(ph)) * legSwing * gait;
                    // Laufseite (links, -x) streckt im Schwung und zieht im Stand; die andere Seite stemmt
                    float open = (sx < 0f ? -1f : 1f) * Mathf.Cos(ph) * gait;
                    // in Ruhe tasten einzelne Beine nach
                    float fidget = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(time * 0.7f + i * 1.9f + slot)), 12f) * (1f - gait) * 9f;
                    legs[i].localRotation = legRest[i] * Quaternion.Euler(0, 0, sx * (lift + fidget - open * 5f));
                    if (knees != null && i < knees.Length && knees[i] != null)
                        knees[i].localRotation = Quaternion.Euler(0, 0, sx * (open * kneeBend - lift * 0.35f - fidget));
                }
            if (body != null)
            {
                float breathe = Mathf.Sin(time * 1.3f + slot) * 0.004f;
                float duck = fear * (1f - gait) * -0.03f;
                body.localPosition = new Vector3(0, bodyHeight + Mathf.Sin(phase * 2f) * 0.007f * gait + breathe + duck, 0);
                body.localRotation = Quaternion.Euler(Mathf.Sin(phase) * 2.2f * gait - fear * 9f, 0, gait * 5f);
            }
            if (claws != null)
                for (int i = 0; i < claws.Length; i++)
                {
                    if (claws[i] == null) continue;
                    float sx = claws[i].localPosition.x < 0f ? -1f : 1f;
                    // Drohen: beide Scheren hoch und gespreizt; Fressen: abwechselnd zum Boden und zum Maul
                    float feed = arrived && !fleeing ? Mathf.Pow(Mathf.Max(0f, Mathf.Sin(time * 0.9f + slot + i * Mathf.PI)), 3f) : 0f;
                    float mouth = arrived && !fleeing ? Mathf.Pow(Mathf.Max(0f, Mathf.Sin(time * 0.9f + slot + i * Mathf.PI - 1.1f)), 3f) : 0f;
                    Quaternion pose = Quaternion.Euler(-52f * fear + Mathf.Sin(time * 6f + i * 2f) * 5f * fear + feed * 24f - mouth * 10f + Mathf.Sin(phase + i * Mathf.PI) * 4f * gait,
                                                       sx * (-22f * fear + mouth * 34f), sx * 12f * fear);
                    claws[i].localRotation = Quaternion.Slerp(claws[i].localRotation, clawRest[i] * pose, dt * 9f);
                    if (pincers != null && i < pincers.Length && pincers[i] != null)
                    {
                        float snap = fleeing ? Mathf.Abs(Mathf.Sin(time * 11f + i * 1.7f + slot)) : Mathf.Pow(Mathf.Max(0f, Mathf.Sin(time * 1.6f + i * 2.3f + slot)), 5f);
                        pincers[i].localRotation = Quaternion.Euler(-Mathf.Lerp(7f, 34f, snap), 0, 0);
                    }
                }
            if (stalks != null)
                for (int i = 0; i < stalks.Length; i++)
                    if (stalks[i] != null)
                        stalks[i].localRotation = Quaternion.Euler(Mathf.Sin(time * 0.8f + i + slot) * 12f + fear * 18f, Mathf.Sin(time * 0.53f + i * 2f + slot) * 32f, 0);
        }

        // ------------------------------------------------------------------ Vögel

        bool WantsGround(bool fleeing)
        {
            if (fleeing || !canPerch) return false;
            // der Schwarm teilt sich eine Uhr: gegen Ende jeder Runde geht er gemeinsam nieder
            float cycle = Mathf.Repeat(Time.time + flockPhase * 200f, flockPeriod);
            return cycle > flockPeriod - 24f + (slot % 5) * 0.7f;
        }

        bool PickLanding()
        {
            Vector3 off = home - flockHome; off.y = 0f;
            for (int tries = 0; tries < 4; tries++)
            {
                Vector2 r = Random.insideUnitCircle * 2.5f;
                Vector3 p = flockHome + off * 0.55f + new Vector3(r.x, 0, r.y);
                float gy = WorldMap.Height(p.x, p.z);
                if (gy < 1f || WorldMap.Normal(p.x, p.z).y < 0.75f) continue;
                landSpot = new Vector3(p.x, gy + bodyHeight, p.z);
                return true;
            }
            return false;
        }

        void Fly(float dt, bool fleeing)
        {
            Vector3 pos = transform.position;
            float time = Time.time;
            float amp = 40f, mean = 5f, tipLag = 1f, legAngle = 78f, tailPitch = 0f, headPitch = 6f, headYaw = 0f, bodyPitch = 0f;
            fold = Mathf.MoveTowards(fold, air == Air.Perched ? 1f : 0f, dt * 4f);
            burst = Mathf.MoveTowards(burst, 0f, dt);

            if (air == Air.Perched)
            {
                if (fleeing || !WantsGround(false))
                {
                    // auffliegen: Sprung, dann hastige Schläge
                    air = Air.Flying; burst = 1.4f;
                    velocity = transform.forward * 3.5f + Vector3.up * 4.5f;
                }
                else
                {
                    // hüpfen, picken, umschauen
                    hopWait -= dt;
                    if (hopT >= 1f && hopWait <= 0f)
                    {
                        perchYaw += Random.Range(-80f, 80f);
                        Vector3 f = Quaternion.Euler(0, perchYaw, 0) * Vector3.forward * Random.Range(0.18f, 0.4f);
                        hopFrom = pos; hopTo = pos + f;
                        float gy = WorldMap.Height(hopTo.x, hopTo.z);
                        if (gy > 0.8f) { hopTo.y = gy + bodyHeight; hopT = 0f; }
                        hopWait = Random.Range(1.2f, 5f);
                    }
                    if (hopT < 1f)
                    {
                        hopT = Mathf.Min(1f, hopT + dt * 4.5f);
                        pos = Vector3.Lerp(hopFrom, hopTo, hopT) + Vector3.up * Mathf.Sin(hopT * Mathf.PI) * 0.07f;
                    }
                    float peck = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(time * 1.15f + slot * 2.1f)), 8f);
                    float nod = peck * (0.6f + 0.4f * Mathf.Sin(time * 14f));
                    bodyPitch = nod * 38f;
                    headPitch = nod * 30f + Mathf.Sin(time * 2f + slot) * 6f * (1f - peck);
                    headYaw = Mathf.Sin(time * 0.9f + slot * 2f) * 46f * (1f - peck);
                    legAngle = 0f; tailPitch = -8f - nod * 20f + Mathf.Pow(Mathf.Max(0f, Mathf.Sin(time * 0.6f + slot)), 20f) * 22f;
                    transform.SetPositionAndRotation(pos, Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, perchYaw, 0), dt * 10f));
                }
            }

            if (air == Air.Landing)
            {
                if (fleeing) { air = Air.Flying; burst = 1f; }
                else
                {
                    Vector3 to = landSpot - pos;
                    float dist = to.magnitude;
                    float flare = Mathf.Clamp01(1f - dist / 4.5f);
                    float sp = Mathf.Clamp(dist * 0.95f + 0.9f, 0.9f, speed);
                    velocity = Vector3.Lerp(velocity, to.normalized * sp, dt * 3.2f);
                    pos += velocity * dt;
                    float gy = WorldMap.Height(pos.x, pos.z) + bodyHeight;
                    if (pos.y < gy) pos.y = gy;
                    Vector3 flat = new Vector3(velocity.x, velocity.y * (1f - flare), velocity.z);
                    if (flat.sqrMagnitude > 0.01f)
                        transform.SetPositionAndRotation(pos, Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat.normalized, Vector3.up) * Quaternion.Euler(-30f * flare, 0, 0), dt * 5f));
                    else transform.position = pos;
                    // bremsen: Schwingen hoch, schnelle kurze Schläge, Fänge nach vorn, Steuer gefächert nach unten
                    flap += dt * Mathf.Lerp(10f, 19f, flare);
                    amp = Mathf.Lerp(40f, 30f, flare); mean = Mathf.Lerp(5f, -22f, flare);
                    legAngle = Mathf.Lerp(78f, -28f, flare); tailPitch = -26f * flare; headPitch = 18f * flare;
                    if (dist < 0.22f)
                    {
                        air = Air.Perched; velocity = Vector3.zero; hopT = 1f; hopWait = Random.Range(0.6f, 3f);
                        perchYaw = transform.eulerAngles.y;
                        transform.SetPositionAndRotation(landSpot, Quaternion.Euler(0, perchYaw, 0));
                    }
                }
            }

            if (air == Air.Flying)
            {
                // der Schwarm zieht gemeinsam eine Schleife um seinen Ort; bei Gefahr steigt er auf und weicht aus
                float sign = (flock & 1) == 0 ? 1f : -1f;
                float T = time * 0.3f * sign + flockPhase * 6.283f + 0.3f * sign;
                float radius = roam * (1f + fear * 1.5f);
                Vector3 away = flockHome - threat; away.y = 0f;
                Vector3 centre = flockHome + (fleeing && away.sqrMagnitude > 0.01f ? away.normalized * 40f * fear : Vector3.zero);
                Vector3 want = centre + new Vector3(Mathf.Cos(T) * radius, 0, Mathf.Sin(T * 1.31f) * radius * 0.8f);
                Vector3 off = home - flockHome; off.y = 0f;
                want += off * (0.7f + 0.3f * Mathf.Sin(time * 0.6f + slot)) + new Vector3(Mathf.Sin(time * 0.9f + slot * 1.7f), 0, Mathf.Cos(time * 0.7f + slot * 2.3f)) * 1.3f;
                float ground = Mathf.Max(WorldMap.Height(want.x, want.z), 0f);
                want.y = ground + altitude * (1f + fear * 0.8f) + Mathf.Sin(T * 2.3f) * 2.5f + Mathf.Sin(time * 0.8f + slot) * 0.6f;
                Vector3 to = want - pos;
                float sp = Mathf.Clamp(to.magnitude * 1.2f + 5f, 6f, fleeing || burst > 0f ? fleeSpeed : speed);
                velocity = Vector3.Lerp(velocity, to.normalized * sp, dt * 1.6f);
                pos += velocity * dt;
                float floor = WorldMap.Height(pos.x, pos.z) + 0.6f;
                if (pos.y < floor) pos.y = floor;
                float bank = 0f;
                if (velocity.sqrMagnitude > 0.1f)
                {
                    Quaternion look = Quaternion.LookRotation(velocity.normalized, Vector3.up);
                    bank = Mathf.Clamp(-Vector3.Dot(to.normalized, transform.right) * 40f, -50f, 50f);
                    transform.SetPositionAndRotation(pos, Quaternion.Slerp(transform.rotation, look * Quaternion.Euler(0, 0, bank), dt * 4f));
                }
                else transform.position = pos;
                // Schlagen und Gleiten wechseln; im Steigen und auf der Flucht wird durchgeschlagen
                float glide = fleeing || burst > 0f || velocity.y > 1.2f ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.6f, Mathf.Sin(time * 0.41f + flockPhase * 20f + (slot % 3) * 0.4f)));
                flap += dt * (fleeing || burst > 0f ? 17f : 10.5f) * (1f - glide * 0.9f);
                amp = Mathf.Lerp(burst > 0f ? 48f : 40f, 4f, glide);
                mean = Mathf.Lerp(5f, -9f, glide);
                tipLag = 1f - glide;
                tailPitch = Mathf.Clamp(-velocity.y * 3f, -16f, 16f);
                headPitch = 6f; headYaw = bank * 0.3f + Mathf.Sin(time * 0.5f + slot) * 12f * glide;
                // landen, wenn die Schwarmuhr es will
                if (WantsGround(fleeing) && burst <= 0f && PickLanding()) air = Air.Landing;
            }

            // Schwingen: der Arm schlägt, die Hand folgt verzögert und klappt im Aufschlag nach hinten ein
            float beat = Mathf.Sin(flap);
            float armAngle = beat * amp + mean;
            float handAngle = Mathf.Sin(flap - 1.05f) * amp * 0.75f * tipLag + mean * 0.4f;
            float sweep = Mathf.Max(0f, -Mathf.Cos(flap)) * 20f * tipLag;
            if (wings != null)
                for (int i = 0; i < wings.Length; i++)
                {
                    var w = wings[i];
                    if (w == null) continue;
                    float sy = w.localPosition.x < 0f ? -1f : 1f;
                    Quaternion open = Quaternion.Euler(0, 0, -sy * armAngle);
                    Quaternion shut = Quaternion.Euler(0, 0, -sy * 13f) * Quaternion.Euler(0, sy * 76f, 0);
                    w.localRotation = Quaternion.Slerp(open, shut, fold);
                    w.localScale = new Vector3(1f, 1f, Mathf.Lerp(1f, 0.46f, fold));
                    if (wingTips != null && i < wingTips.Length && wingTips[i] != null)
                        wingTips[i].localRotation = Quaternion.Slerp(Quaternion.Euler(0, sy * sweep, -sy * handAngle), Quaternion.Euler(0, sy * 17f, 0), fold);
                }
            if (body != null)
            {
                // der Leib wippt gegen den Schlag
                body.localPosition = new Vector3(0, Mathf.Cos(flap) * 0.012f * (1f - fold) * Mathf.Clamp01(amp / 40f), 0);
                body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.Euler(bodyPitch, 0, 0), dt * 14f);
            }
            if (legs != null)
                for (int i = 0; i < legs.Length; i++)
                    if (legs[i] != null) legs[i].localRotation = Quaternion.Slerp(legs[i].localRotation, Quaternion.Euler(legAngle - bodyPitch, 0, 0), dt * 8f);
            if (tail != null) tail.localRotation = Quaternion.Slerp(tail.localRotation, Quaternion.Euler(tailPitch, 0, 0), dt * 8f);
            if (head != null) head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(headPitch, headYaw, 0), dt * 12f);
        }

        /// <summary>Haltung für Standbilder (Modellschau): Vogel mit ausgebreiteten oder angelegten Schwingen.</summary>
        public void PoseStill(bool folded)
        {
            if (kind != CritterKind.Bird || wings == null) return;
            for (int i = 0; i < wings.Length; i++)
            {
                var w = wings[i];
                if (w == null) continue;
                float sy = w.localPosition.x < 0f ? -1f : 1f;
                w.localRotation = folded ? Quaternion.Euler(0, 0, -sy * 13f) * Quaternion.Euler(0, sy * 76f, 0) : Quaternion.Euler(0, 0, sy * 9f);
                w.localScale = new Vector3(1f, 1f, folded ? 0.46f : 1f);
                if (wingTips != null && i < wingTips.Length && wingTips[i] != null) wingTips[i].localRotation = folded ? Quaternion.Euler(0, sy * 17f, 0) : Quaternion.Euler(0, 0, sy * 4f);
            }
        }

        // ------------------------------------------------------------------ Fische

        void Swim(float dt, bool fleeing)
        {
            Vector3 pos = transform.position;
            float time = Time.time;
            if (fleeing)
            {
                if (wait <= 0f || (target - pos).sqrMagnitude < 1f)
                {
                    Vector3 away = pos - threat;
                    if (away.sqrMagnitude < 0.01f) away = Random.insideUnitSphere;
                    target = pos + Quaternion.Euler(0, Random.Range(-40f, 40f), 0) * away.normalized * 14f + Vector3.down * 1.5f;
                    wait = Random.Range(1.5f, 3f);
                }
                wait -= dt;
            }
            else
            {
                // der Schwarm zieht gemeinsam seine Bahn; jedes Tier hält seinen Platz und pendelt leicht
                float T = time * 0.11f + flockPhase * 6.283f;
                Vector3 centre = flockHome + new Vector3(Mathf.Sin(T) * roam, 0, Mathf.Cos(T * 1.27f + 1f) * roam);
                Vector3 off = home - flockHome;
                target = centre + off * 0.55f + new Vector3(Mathf.Sin(time * 0.5f + slot * 1.9f), 0, Mathf.Cos(time * 0.43f + slot * 2.7f)) * 0.7f;
                target.y = home.y - 0.35f + Mathf.Sin(time * 0.31f + slot * 1.3f) * 0.4f;
                wait = 0f;
            }
            Vector3 to = target - pos;
            float sp = fleeing ? fleeSpeed : Mathf.Clamp(to.magnitude * 0.8f + 0.4f, 0.4f, speed * 1.7f);
            velocity = Vector3.Lerp(velocity, to.normalized * sp, dt * (fleeing ? 4f : 2f));
            pos += velocity * dt;
            float bed = WorldMap.Height(pos.x, pos.z);
            // im Wasser bleiben: unter der Oberfläche, über dem Grund
            // die Fische wurden knapp unter dem Spiegel ausgesetzt: höher als ihr Startpunkt schwimmen sie nie
            float surface = home.y + 0.3f;
            pos.y = Mathf.Clamp(pos.y, Mathf.Min(bed + 0.4f, surface - 0.3f), surface - 0.25f);
            if (bed > surface - 0.6f) { velocity = Vector3.Lerp(velocity, (home - pos).normalized * speed, dt * 4f); }
            float cur = velocity.magnitude;
            float turn = 0f;
            if (velocity.sqrMagnitude > 0.02f)
            {
                turn = Vector3.Dot(to.normalized, transform.right);
                Quaternion look = Quaternion.LookRotation(velocity.normalized, Vector3.up) * Quaternion.Euler(0, 0, Mathf.Clamp(-turn * 30f, -30f, 30f));
                transform.SetPositionAndRotation(pos, Quaternion.Slerp(transform.rotation, look, dt * 5f));
            }
            else transform.position = pos;
            // Schwimmbewegung: eine Welle läuft vom Kopf zur Schwanzflosse, hinten weiter ausschlagend
            phase += dt * (5f + cur * 4.5f);
            float amp = Mathf.Lerp(7f, 17f, Mathf.Clamp01(cur / Mathf.Max(fleeSpeed, 0.1f) * 1.6f));
            if (spine != null && spine.Length > 0)
            {
                for (int i = 0; i < spine.Length; i++)
                    if (spine[i] != null) spine[i].localRotation = Quaternion.Euler(0, Mathf.Sin(phase - (i + 1) * 0.95f) * amp * (0.8f + i * 0.45f) + turn * 9f, 0);
                if (body != null) body.localRotation = Quaternion.Euler(0, Mathf.Sin(phase) * amp * 0.3f, 0);
            }
            else
            {
                if (legs != null && legs.Length > 0 && legs[0] != null) legs[0].localRotation = Quaternion.Euler(0, Mathf.Sin(phase) * 26f, 0);     // Schwanzflosse
                if (body != null) body.localRotation = Quaternion.Euler(0, Mathf.Sin(phase - 0.8f) * 6f, 0);
            }
            if (fins != null)
                for (int i = 0; i < fins.Length; i++)
                {
                    if (fins[i] == null) continue;
                    float sx = fins[i].localPosition.x < 0f ? -1f : 1f;
                    // Brustflossen: fächeln im Stand, legen sich bei Fahrt an, steuern in der Kurve gegen
                    float tuck = Mathf.Clamp01(cur / Mathf.Max(speed, 0.1f) - 0.6f);
                    fins[i].localRotation = finRest[i] * Quaternion.Euler(Mathf.Sin(time * 5.5f + i * 2.1f + slot) * 16f * (1f - tuck), sx * (tuck * 38f + turn * sx * 20f), sx * Mathf.Sin(time * 5.5f + i * 2.1f + slot + 1.2f) * 12f * (1f - tuck));
                }
        }
    }
}
