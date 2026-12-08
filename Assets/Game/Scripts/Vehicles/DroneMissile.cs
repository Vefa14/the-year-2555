using UnityEngine;
using Y2555.Audio;
using Y2555.Core;
using Y2555.Robots;

namespace Y2555.Vehicles
{
    /// <summary>
    /// „Wespe“: fingerlange Zielsuchrakete der Drohne. Sie hält vor, weicht Hindernissen nach oben aus, sucht sich ein neues Ziel,
    /// wenn das alte fällt, und gibt erst auf, wenn ihr Treibsatz leer ist. Klein – aber der Einschlag räumt einen Platz leer.
    /// </summary>
    public class DroneMissile : MonoBehaviour
    {
        public float speed = 105f;
        public float acceleration = 170f;
        public float turnRate = 300f;
        public float fuel = 15f;
        public float blastRadius = 12f;
        public float damage = 900f;
        public TrailRenderer trail;
        public GameObject body;
        public Light glow;

        /// <summary>Fliegt noch? Und wo ist die letzte eingeschlagen (für Probeläufe).</summary>
        public bool Live => live;
        public Vector3 LastBlast { get; private set; }
        public float Age => age;

        Vector3 velocity, fallback, lastTargetPos, targetVel;
        Transform target;
        Robot targetRobot;
        GameObject source;
        float age, swirl;
        bool live;
        AudioSource whine;

        public void Launch(Vector3 startVelocity, Transform lockedTarget, Vector3 aimPoint, GameObject owner)
        {
            velocity = startVelocity;
            target = lockedTarget;
            targetRobot = target != null ? target.GetComponent<Robot>() : null;
            fallback = aimPoint;
            source = owner;
            age = 0f; live = true;
            swirl = Random.value * 6.28f;
            lastTargetPos = target != null ? target.position : aimPoint;
            targetVel = Vector3.zero;
            if (body != null) body.SetActive(true);
            if (glow != null) glow.enabled = true;
            if (trail != null) { trail.Clear(); trail.emitting = true; }
            if (whine == null) whine = Sfx.Loop(gameObject, "Rakete Flug", 0.6f, 1f);
            if (whine != null) whine.volume = 0.6f;
        }

        void Update()
        {
            if (!live) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            age += dt;
            Vector3 pos = transform.position;

            // Ziel verloren? Das nächste in Flugrichtung nehmen
            if (target != null && (targetRobot == null || !targetRobot.IsAlive)) { target = null; targetRobot = null; }
            if (target == null && age > 0.3f && Time.frameCount % 6 == 0)
            {
                float best = 140f;
                foreach (var r in Robot.All)
                {
                    if (r == null || !r.IsAlive || r.isAnimal) continue;
                    Vector3 to = r.transform.position - pos;
                    float d = to.magnitude;
                    if (d < best && Vector3.Angle(velocity, to) < 70f) { best = d; target = r.transform; targetRobot = r; }
                }
                if (target != null) lastTargetPos = target.position;
            }

            Vector3 goal = fallback;
            if (target != null)
            {
                Vector3 tp = target.position + Vector3.up * (targetRobot != null ? targetRobot.eyeHeight * 0.55f : 1f);
                targetVel = Vector3.Lerp(targetVel, (target.position - lastTargetPos) / dt, dt * 6f);
                lastTargetPos = target.position;
                float tti = Vector3.Distance(tp, pos) / Mathf.Max(velocity.magnitude, 20f);
                goal = tp + targetVel * Mathf.Min(tti, 2.5f);
            }
            Vector3 toGoal = goal - pos;
            float dist = toGoal.magnitude;
            float sp = Mathf.MoveTowards(velocity.magnitude, speed, acceleration * dt);
            Vector3 dir = velocity.sqrMagnitude > 0.01f ? velocity.normalized : transform.forward;
            if (age > 0.16f && dist > 0.01f)
            {
                Vector3 want = toGoal / dist;
                // Hindernis voraus: darüber hinwegziehen – aber nur unterwegs. Im Endanflug (und für den Boden rund ums Ziel)
                // gilt das nicht mehr: dann stürzt die Wespe geradewegs hinein
                if (dist > 48f && Physics.Raycast(pos, dir, out var block, 30f, Layers.Sight, QueryTriggerInteraction.Ignore) && (block.point - goal).sqrMagnitude > 20f * 20f)
                    want = (want + Vector3.up * 1.2f + block.normal * 0.5f).normalized;
                // leichte Schraubenbahn: die Wespe „sucht“
                Vector3 side = Vector3.Cross(want, Vector3.up).normalized;
                float wig = Mathf.Clamp01(dist / 40f) * 0.07f;
                want = (want + (side * Mathf.Sin(age * 9f + swirl) + Vector3.Cross(side, want) * Mathf.Cos(age * 9f + swirl)) * wig).normalized;
                dir = Vector3.RotateTowards(dir, want, turnRate * Mathf.Deg2Rad * dt, 0f);
            }
            velocity = dir * sp;
            Vector3 step = velocity * dt;
            float stepLen = step.magnitude;
            if (Physics.SphereCast(pos, 0.1f, dir, out var hit, stepLen + 0.25f, Layers.Shootable, QueryTriggerInteraction.Ignore) && age > 0.08f)
            {
                // Baumstämme (Teil des Geländes, aber deutlich über dem Boden) hält sie nicht auf: die Wespe schlüpft daran vorbei
                bool trunk = hit.collider is TerrainCollider && hit.point.y > World.WorldMap.Height(hit.point.x, hit.point.z) + 1.2f;
                if (!trunk) { Detonate(hit.point - dir * 0.2f); return; }
            }
            if (target != null && dist < 1.4f + stepLen) { Detonate(pos + dir * Mathf.Min(dist, stepLen)); return; }
            if (target == null && dist < 2f + stepLen) { Detonate(goal); return; }
            pos += step;
            transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir));
            if (whine != null) whine.pitch = 0.8f + sp / speed * 0.6f;
            if (age > fuel) Detonate(pos);
        }

        void Detonate(Vector3 at)
        {
            live = false;
            LastBlast = at;
            transform.position = at;
            Explosion.Detonate(at, blastRadius, damage, source, true, 1.7f);
            Fx.Spawn("Funkenregen", at, Vector3.up, 3f, 1.2f);
            if (body != null) body.SetActive(false);
            if (glow != null) glow.enabled = false;
            if (trail != null) trail.emitting = false;
            if (whine != null) whine.volume = 0f;
        }

        void OnDisable() { live = false; if (whine != null) whine.volume = 0f; }
    }
}
