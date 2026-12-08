using UnityEngine;
using Y2555.Audio;
using Y2555.Core;
using Y2555.World;

namespace Y2555.Robots
{
    public enum Locomotion { Wheels, Legs, Hover, Static }

    /// <summary>
    /// Fortbewegung aller Roboter: Rollen, Laufen auf Beinen mit Schrittfolge, Schweben.
    /// Folgt dem Gelände, weicht Hindernissen aus, neigt den Körper in Kurven und setzt Füße per IK.
    /// </summary>
    public class RobotMotor : MonoBehaviour
    {
        [System.Serializable]
        public class Leg
        {
            public Transform hip;       // am Körper befestigt
            public Transform upper;     // Segment, zeigt entlang +Z
            public Transform lower;
            public Transform foot;      // optional: Fuß/Rollenträger am Ende
            public float upperLength = 0.3f;
            public float lowerLength = 0.3f;
            public float footHeight;    // Höhe des Fußgelenks über dem Bodenkontakt
            public Vector3 restOffset;  // Ruhepunkt des Fußes relativ zum Roboter (Bodenhöhe = 0)
            public Vector3 pole = Vector3.forward;
            public int gaitGroup;
            [System.NonSerialized] public Vector3 planted;
            [System.NonSerialized] public Vector3 stepFrom, stepTo;
            [System.NonSerialized] public float stepT = 1f;
            [System.NonSerialized] public bool init;
            [System.NonSerialized] public float footPitch;   // Abrollen des Fußes während des Schritts
        }

        public Locomotion mode = Locomotion.Wheels;
        public float maxSpeed = 5f;
        public float acceleration = 8f;
        public float turnSpeed = 180f;
        public float rideHeight = 0.4f;
        public float hoverHeight = 2f;
        public float bobAmplitude = 0.05f;
        public float bobSpeed = 1.6f;
        public float lean = 0.6f;
        public float avoidDistance = 2.5f;
        public float bodyRadius = 0.5f;
        public float stepLength = 0.5f;
        public float stepHeight = 0.18f;
        public float stepTime = 0.22f;
        public string stepSound;
        public Transform body;
        public Transform[] wheels;
        public float wheelRadius = 0.06f;
        public Leg[] legs;
        public bool alignToGround = true;

        public Vector3 Velocity { get; private set; }
        public float Speed => speed;
        public bool HasTarget { get; private set; }
        public Vector3 Target { get; private set; }
        public bool Arrived => !HasTarget;
        public bool Blocked { get; private set; }
        /// <summary>Zusätzliche Körperneigung/-höhe für Haltungen (lauernd, erhoben).</summary>
        public float crouch;
        public bool frozen;
        /// <summary>Beine werden von der Schrittfolge geführt. Aus, wenn eine Verwandlung die Glieder übernimmt.</summary>
        public bool legsActive = true;
        /// <summary>Kann Wände hochklettern (SPECTER in Spinnenform).</summary>
        public bool canClimb;
        public bool Climbing { get; private set; }

        float speed, speedFactor = 1f, stopDistance = 0.6f;
        float heading;
        float bobPhase;
        float leanRoll, leanPitch;
        Vector3 groundNormal = Vector3.up;
        float groundY;
        Vector3 faceDir;
        bool hasFace;
        int activeGroup;
        float blockedTime;
        float wheelSpin;
        // Gewichtsverlagerung beim Gehen, Federn nach dem Aufsetzen
        float swayX, swayRoll, swayLift, swayXTarget, swayRollTarget, swayLiftTarget, springY, springV;
        AudioSource loop;
        public string loopSound;

        void Start()
        {
            heading = transform.eulerAngles.y;
            SampleGround(transform.position, out groundY, out groundNormal);
            bobPhase = Random.value * 10f;
            if (!string.IsNullOrEmpty(loopSound)) { loop = Sfx.Loop(gameObject, loopSound, 1f); if (loop != null) loop.volume = 0f; }
        }

        public void MoveTo(Vector3 worldPos, float factor = 1f, float stopAt = 0.6f)
        {
            Target = worldPos; HasTarget = true; speedFactor = Mathf.Clamp(factor, 0.05f, 2f); stopDistance = stopAt; hasFace = false;
        }

        public void Stop() { HasTarget = false; }

        public void Face(Vector3 worldPoint)
        {
            Vector3 d = worldPoint - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) { faceDir = d.normalized; hasFace = true; }
        }

        public void Warp(Vector3 pos, float yaw)
        {
            transform.position = pos;
            heading = yaw;
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            speed = 0f;
            if (legs != null) foreach (var l in legs) l.init = false;
        }

        public static bool SampleGround(Vector3 pos, out float y, out Vector3 normal)
        {
            if (Physics.Raycast(pos + Vector3.up * 3f, Vector3.down, out var hit, 12f, Layers.Solid, QueryTriggerInteraction.Ignore))
            {
                y = hit.point.y; normal = hit.normal;
                return true;
            }
            y = WorldMap.Height(pos.x, pos.z);
            normal = Vector3.up;
            return false;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (mode == Locomotion.Static) { Velocity = Vector3.zero; return; }

            Vector3 pos = transform.position;
            Vector3 fwd = Quaternion.Euler(0, heading, 0) * Vector3.forward;
            float wantSpeed = 0f;
            Vector3 wantDir = fwd;
            Blocked = false;

            if (HasTarget && !frozen)
            {
                Vector3 to = Target - pos; to.y = 0f;
                float dist = to.magnitude;
                if (dist <= stopDistance) HasTarget = false;
                else
                {
                    wantDir = to / dist;
                    wantSpeed = maxSpeed * speedFactor * Mathf.Clamp01(dist / (stopDistance + 2.5f) + 0.25f);
                    wantDir = Avoid(pos, wantDir, ref wantSpeed);
                }
            }
            else if (hasFace && !frozen) wantDir = faceDir;

            // Drehen
            float wantHeading = Mathf.Atan2(wantDir.x, wantDir.z) * Mathf.Rad2Deg;
            float delta = Mathf.DeltaAngle(heading, wantHeading);
            float turn = Mathf.Clamp(delta, -turnSpeed * dt, turnSpeed * dt);
            if (HasTarget || hasFace) heading += turn;
            if (hasFace && Mathf.Abs(delta) < 1.5f) hasFace = false;
            // in Kurven langsamer
            if (mode != Locomotion.Hover) wantSpeed *= Mathf.Clamp01(1.15f - Mathf.Abs(delta) / 110f);

            speed = Mathf.MoveTowards(speed, wantSpeed, acceleration * dt);
            fwd = Quaternion.Euler(0, heading, 0) * Vector3.forward;
            Vector3 move = fwd * speed * dt;
            Vector3 next = pos + move;

            // Gelände
            SampleGround(next, out float gy, out Vector3 gn);
            Climbing = false;
            if (canClimb && HasTarget && !frozen && wantSpeed > 0.1f)
            {
                // Wand vor der Nase: senkrecht daran hinauf, oben wieder absetzen
                Vector3 chest = pos + Vector3.up * Mathf.Max(rideHeight, 0.3f);
                if (Physics.Raycast(chest, fwd, out var wall, bodyRadius + 0.9f, Layers.Solid, QueryTriggerInteraction.Ignore) && wall.normal.y < 0.35f)
                {
                    Climbing = true;
                    Vector3 up = pos + Vector3.up * 4.2f * dt;
                    transform.position = up;
                    Velocity = Vector3.up * 4.2f;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(Vector3.up, wall.normal), 1f - Mathf.Exp(-10f * dt));
                    if (body != null) body.localPosition = new Vector3(0, rideHeight, 0);
                    groundY = up.y;
                    UpdateLegs(dt);
                    return;
                }
            }
            if (mode != Locomotion.Hover)
            {
                // zu steil oder ins Wasser: anhalten
                if (gn.y < 0.62f || gy < WorldMap.SeaLevel - 0.35f || gy - groundY > (canClimb ? 3f : 0.9f))
                {
                    next = pos; speed = 0f; Blocked = true;
                    SampleGround(next, out gy, out gn);
                }
            }
            groundY = gy;
            groundNormal = Vector3.Slerp(groundNormal, gn, 1f - Mathf.Exp(-8f * dt));

            bobPhase += dt * bobSpeed * (mode == Locomotion.Hover ? 1f : 0.4f + speed);
            float bob = Mathf.Sin(bobPhase) * bobAmplitude;
            float targetY = mode == Locomotion.Hover ? Mathf.Max(gy, WorldMap.SeaLevel) + hoverHeight + bob : gy;
            next.y = Mathf.Lerp(pos.y, targetY, 1f - Mathf.Exp(-(mode == Locomotion.Hover ? 3.5f : 16f) * dt));

            Velocity = (next - pos) / dt;
            transform.position = next;

            if (Blocked) blockedTime += dt; else blockedTime = 0f;
            if (blockedTime > 1.2f) { HasTarget = false; blockedTime = 0f; }

            // Körperneigung
            float turnRate = turn / Mathf.Max(dt, 1e-4f);
            leanRoll = Mathf.Lerp(leanRoll, Mathf.Clamp(-turnRate * speed * 0.004f * lean, -22f, 22f), 1f - Mathf.Exp(-6f * dt));
            leanPitch = Mathf.Lerp(leanPitch, Mathf.Clamp((wantSpeed - speed) * -2.2f * lean, -12f, 12f), 1f - Mathf.Exp(-5f * dt));
            Quaternion yaw = Quaternion.Euler(0, heading, 0);
            Quaternion ground = alignToGround && mode != Locomotion.Hover ? Quaternion.FromToRotation(Vector3.up, groundNormal) : Quaternion.identity;
            transform.rotation = ground * yaw;
            if (body != null)
            {
                float ride = mode == Locomotion.Hover ? 0f : rideHeight + bob - crouch;
                float ks = 1f - Mathf.Exp(-10f * dt);
                swayX = Mathf.Lerp(swayX, swayXTarget, ks);
                swayRoll = Mathf.Lerp(swayRoll, swayRollTarget, ks);
                swayLift = Mathf.Lerp(swayLift, swayLiftTarget, ks);
                springV += (-170f * springY - 15f * springV) * Mathf.Min(dt, 0.033f);
                springY = Mathf.Clamp(springY + springV * Mathf.Min(dt, 0.033f), -0.5f, 0.5f);
                float extraPitch = 0f, extraRoll = 0f, extraY = 0f;
                if (mode == Locomotion.Hover)
                {
                    // Schwebende halten ihre Lage nie ganz ruhig
                    extraPitch = Mathf.Clamp(speed * 2.5f, 0f, 16f) + Mathf.Sin(Time.time * 0.71f + bobPhase * 1.7f) * 1.6f;
                    extraRoll = Mathf.Sin(Time.time * 0.93f + bobPhase) * 2.2f;
                }
                else if (mode == Locomotion.Wheels && speed > 0.05f)
                {
                    // Fahrwerk rüttelt über den Boden
                    float amount = Mathf.Clamp01(speed / Mathf.Max(maxSpeed, 0.1f));
                    extraY = (Mathf.PerlinNoise(Time.time * 19f, bobPhase) - 0.5f) * 0.012f * amount * Mathf.Max(bodyRadius, 0.3f);
                    extraRoll = (Mathf.PerlinNoise(bobPhase, Time.time * 13f) - 0.5f) * 1.6f * amount;
                    extraPitch = (Mathf.PerlinNoise(Time.time * 11f, bobPhase + 7f) - 0.5f) * 1.2f * amount;
                }
                body.localPosition = new Vector3(swayX, ride + swayLift + springY + extraY, 0);
                body.localRotation = Quaternion.Euler(leanPitch + extraPitch, 0f, leanRoll + swayRoll + extraRoll);
            }

            // Räder
            if (wheels != null && wheels.Length > 0)
            {
                wheelSpin += speed * dt / Mathf.Max(wheelRadius, 0.01f) * Mathf.Rad2Deg;
                for (int i = 0; i < wheels.Length; i++) if (wheels[i] != null) wheels[i].localRotation = Quaternion.Euler(wheelSpin, 0, 0);
            }

            UpdateLegs(dt);

            if (loop != null) loop.volume = Mathf.Lerp(loop.volume, Mathf.Clamp01(speed / Mathf.Max(maxSpeed, 0.1f)) * 0.8f + (mode == Locomotion.Hover ? 0.35f : 0f), 1f - Mathf.Exp(-6f * dt));
        }

        Vector3 Avoid(Vector3 pos, Vector3 dir, ref float wantSpeed)
        {
            if (avoidDistance <= 0f) return dir;
            Vector3 origin = pos + Vector3.up * (mode == Locomotion.Hover ? 0f : Mathf.Max(rideHeight, 0.35f));
            int mask = Layers.Mask(Layers.World, 0, Layers.Robot, Layers.Player);
            float look = avoidDistance + speed * 0.5f;
            if (!Probe(origin, dir, look, mask, out float dC)) return dir;
            Vector3 left = Quaternion.Euler(0, -48f, 0) * dir, right = Quaternion.Euler(0, 48f, 0) * dir;
            bool hl = Probe(origin, left, look, mask, out float dL), hr = Probe(origin, right, look, mask, out float dR);
            wantSpeed *= Mathf.Clamp01(dC / look + 0.25f);
            if (!hl && hr) return left;
            if (!hr && hl) return right;
            if (!hl && !hr) return Vector3.Dot(transform.right, Target - pos) > 0f ? right : left;
            Blocked = dC < bodyRadius + 0.3f;
            return dL > dR ? Quaternion.Euler(0, -85f, 0) * dir : Quaternion.Euler(0, 85f, 0) * dir;
        }

        bool Probe(Vector3 origin, Vector3 dir, float dist, int mask, out float hitDist)
        {
            hitDist = dist;
            var hits = Physics.SphereCastAll(origin, bodyRadius * 0.6f, dir, dist, mask, QueryTriggerInteraction.Ignore);
            bool any = false;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider.transform.IsChildOf(transform)) continue;
                if (hits[i].distance <= 0.001f) continue;
                // flache Rampen zählen nicht als Hindernis
                if (hits[i].normal.y > 0.7f) continue;
                if (hits[i].distance < hitDist) { hitDist = hits[i].distance; any = true; }
            }
            return any;
        }

        // ------------------------------------------------------------------ Beine

        void UpdateLegs(float dt)
        {
            if (legs == null || legs.Length == 0 || !legsActive) return;
            bool wheelsMode = mode == Locomotion.Wheels;
            bool anyStepping = false;
            for (int i = 0; i < legs.Length; i++) if (legs[i].stepT < 1f && legs[i].gaitGroup == activeGroup) anyStepping = true;
            bool groupDone = !anyStepping;

            float worst = 0f; int worstGroup = activeGroup;
            float sideSum = 0f, liftSum = 0f;
            for (int i = 0; i < legs.Length; i++)
            {
                var l = legs[i];
                if (l.hip == null) continue;
                l.footPitch = 0f;
                Vector3 rest = transform.TransformPoint(l.restOffset) + Velocity * (wheelsMode ? 0f : stepTime * 0.9f);
                if (SampleGround(rest, out float gy, out _)) rest.y = gy; else rest.y = transform.position.y;
                if (!l.init) { l.planted = rest; l.init = true; l.stepT = 1f; }

                if (wheelsMode || mode == Locomotion.Hover)
                {
                    // Rollen: Fuß bleibt unter der Hüfte, federt nur
                    l.planted = Vector3.Lerp(l.planted, rest, 1f - Mathf.Exp(-30f * dt));
                    if (mode == Locomotion.Hover) l.planted = transform.TransformPoint(l.restOffset + Vector3.up * (0.12f + 0.05f * Mathf.Sin(bobPhase * 2f + i)));
                }
                else
                {
                    if (l.stepT < 1f)
                    {
                        l.stepT += dt / stepTime;
                        float t = Mathf.Clamp01(l.stepT);
                        l.stepTo = Vector3.Lerp(l.stepTo, rest, 0.5f);
                        float arc = Mathf.Sin(t * Mathf.PI);
                        l.planted = Vector3.Lerp(l.stepFrom, l.stepTo, Mathf.SmoothStep(0f, 1f, t)) + Vector3.up * arc * stepHeight;
                        // Fuß rollt ab: Spitze drückt sich ab, Ferse setzt zuerst auf
                        l.footPitch = 42f * arc * (1f - 2f * t);
                        sideSum += (Mathf.Abs(l.restOffset.x) > 0.01f ? Mathf.Sign(l.restOffset.x) : 0f) * arc;
                        liftSum += arc;
                        if (l.stepT >= 1f)
                        {
                            l.planted = l.stepTo;
                            l.footPitch = 0f;
                            springV -= Mathf.Clamp(stepHeight * 1.5f, 0.05f, 0.6f) * 2f / legs.Length;
                            if (!string.IsNullOrEmpty(stepSound)) Sfx.Play(stepSound, l.planted, Mathf.Clamp01(0.4f + speed / maxSpeed));
                        }
                    }
                    else
                    {
                        float err = Vector3.Distance(new Vector3(l.planted.x, 0, l.planted.z), new Vector3(rest.x, 0, rest.z));
                        if (err > worst) { worst = err; worstGroup = l.gaitGroup; }
                    }
                }
                Solve(l);
            }

            // der Körper verlagert sein Gewicht über die stehenden Beine und hebt sich über den Schritt
            {
                int n = legs.Length;
                float pairs = Mathf.Max(1f, n * 0.5f);
                float share = n <= 2 ? 1f : (n == 4 ? 0.45f : 0.25f);
                swayXTarget = -sideSum / pairs * bodyRadius * 0.24f * share;
                swayRollTarget = sideSum / pairs * (n <= 2 ? 3.4f : 1.7f);
                swayLiftTarget = liftSum / n * stepHeight * 0.2f;
            }

            // Schrittfolge: Beingruppen wechseln sich ab
            if (!wheelsMode && mode != Locomotion.Hover && groupDone && worst > stepLength * (speed > 0.1f ? 0.5f : 0.9f))
            {
                activeGroup = worstGroup;
                for (int i = 0; i < legs.Length; i++)
                {
                    var l = legs[i];
                    if (l.gaitGroup != activeGroup || l.hip == null) continue;
                    Vector3 rest = transform.TransformPoint(l.restOffset) + Velocity * stepTime * 1.4f;
                    if (SampleGround(rest, out float gy, out _)) rest.y = gy;
                    l.stepFrom = l.planted; l.stepTo = rest; l.stepT = 0f;
                }
            }
        }

        /// <summary>Stellt Körper und Glieder in Ruhehaltung, ohne dass das Spiel läuft (Modellschau).</summary>
        public void PoseRest()
        {
            groundNormal = Vector3.up;
            if (body != null) body.localPosition = new Vector3(0, mode == Locomotion.Hover ? 0f : rideHeight, 0);
            if (legs == null) return;
            foreach (var l in legs)
            {
                if (l.hip == null) continue;
                l.planted = transform.TransformPoint(l.restOffset + (mode == Locomotion.Hover ? Vector3.up * 0.12f : Vector3.zero));
                Solve(l);
            }
        }

        void Solve(Leg l)
        {
            if (l.upper == null || l.lower == null) return;
            Vector3 hip = l.hip.position;
            Vector3 target = l.planted + transform.up * l.footHeight;
            Vector3 to = target - hip;
            float a = l.upperLength, b = l.lowerLength;
            float d = Mathf.Clamp(to.magnitude, Mathf.Abs(a - b) + 0.01f, a + b - 0.005f);
            Vector3 dir = to.sqrMagnitude > 1e-6f ? to.normalized : -transform.up;
            float cosA = Mathf.Clamp((a * a + d * d - b * b) / (2f * a * d), -1f, 1f);
            float angA = Mathf.Acos(cosA) * Mathf.Rad2Deg;
            Vector3 pole = transform.TransformDirection(l.pole);
            Vector3 axis = Vector3.Cross(dir, pole);
            if (axis.sqrMagnitude < 1e-5f) axis = transform.right;
            axis.Normalize();
            Vector3 upperDir = Quaternion.AngleAxis(angA, axis) * dir;
            Vector3 knee = hip + upperDir * a;
            Vector3 lowerDir = (hip + dir * d - knee).normalized;
            l.upper.position = hip;
            l.upper.rotation = Quaternion.LookRotation(upperDir, axis);
            l.lower.position = knee;
            l.lower.rotation = Quaternion.LookRotation(lowerDir, axis);
            if (l.foot != null)
            {
                l.foot.position = knee + lowerDir * b;
                l.foot.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.forward, groundNormal).normalized, groundNormal) * Quaternion.Euler(l.footPitch, 0f, 0f);
            }
        }
    }
}
