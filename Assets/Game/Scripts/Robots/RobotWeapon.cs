using UnityEngine;
using Y2555.Audio;
using Y2555.Core;

namespace Y2555.Robots
{
    /// <summary>Bewaffnung eines Roboters: Salven aus einer oder mehreren Mündungen, mit Streuung und Leuchtspur.</summary>
    public class RobotWeapon : MonoBehaviour
    {
        public Transform[] muzzles;
        /// <summary>Waffenarm oder Turm, der auf das Ziel schwenkt (optional).</summary>
        public Transform aimPivot;
        public float damage = 6f;
        public float range = 90f;
        public float spread = 2.2f;
        public int burst = 3;
        public float shotInterval = 0.13f;
        public float burstPause = 1.5f;
        public float aimSpeed = 7f;
        public string shotSound = "Feind Schuss";
        public string tracer = "Leuchtspur Rot";
        public bool explosive;
        public float explosionRadius = 4f;

        public bool Firing { get; private set; }
        public bool Raised { get; set; }

        int shotsLeft, muzzleIndex;
        float timer;
        Quaternion restRotation;
        Robot owner;

        void Awake()
        {
            owner = GetComponentInParent<Robot>();
            if (aimPivot != null) restRotation = aimPivot.localRotation;
            timer = Random.Range(0.3f, 1f);
        }

        /// <summary>Jedes Bild aufrufen, solange das Ziel bekämpft werden soll.</summary>
        public void Engage(Vector3 targetPoint, GameObject target, bool hasLineOfSight)
        {
            Raised = true;
            if (aimPivot != null)
            {
                Vector3 dir = targetPoint - aimPivot.position;
                if (dir.sqrMagnitude > 0.01f)
                    aimPivot.rotation = Quaternion.Slerp(aimPivot.rotation, Quaternion.LookRotation(dir, transform.up), 1f - Mathf.Exp(-aimSpeed * Time.deltaTime));
            }
            timer -= Time.deltaTime;
            if (timer > 0f || !hasLineOfSight) { Firing = shotsLeft > 0; return; }
            if (shotsLeft <= 0) shotsLeft = burst;
            Shoot(targetPoint);
            shotsLeft--;
            timer = shotsLeft > 0 ? shotInterval : burstPause * Random.Range(0.75f, 1.35f);
            Firing = true;
        }

        public void Rest()
        {
            Raised = false;
            Firing = false;
            if (aimPivot != null) aimPivot.localRotation = Quaternion.Slerp(aimPivot.localRotation, restRotation, 1f - Mathf.Exp(-3f * Time.deltaTime));
        }

        void Shoot(Vector3 targetPoint)
        {
            Transform m = muzzles != null && muzzles.Length > 0 ? muzzles[muzzleIndex++ % muzzles.Length] : transform;
            Vector3 origin = m.position;
            Vector3 dir = (targetPoint - origin).normalized;
            Vector2 s = Random.insideUnitCircle * spread;
            dir = Quaternion.LookRotation(dir) * Quaternion.Euler(s.y, s.x, 0f) * Vector3.forward;
            Vector3 end = origin + dir * range;
            // Verbündete schießen durch die eigenen Schilde und nie auf den Spieler
            bool ally = owner != null && (owner.isFriend || owner.disposition == Disposition.Friendly);
            int mask = ally ? Layers.Mask(Layers.World, 0, Layers.Robot, Layers.Interaction)
                            : Layers.Mask(Layers.World, 0, Layers.Player, Layers.Robot, Layers.Interaction, Layers.Shield);
            var hits = Physics.RaycastAll(origin, dir, range, mask, QueryTriggerInteraction.Ignore);
            float best = range;
            RaycastHit bestHit = default;
            bool any = false;
            for (int i = 0; i < hits.Length; i++)
            {
                if (owner != null && hits[i].collider.transform.IsChildOf(owner.transform)) continue;
                if (hits[i].distance < best) { best = hits[i].distance; bestHit = hits[i]; any = true; }
            }
            if (any)
            {
                end = bestHit.point;
                if (explosive) Explode(end);
                else
                {
                    var target = bestHit.collider.GetComponentInParent<IDamageable>();
                    if (target != null) target.Damage(new DamageInfo { amount = damage, point = end, direction = dir, source = owner != null ? owner.gameObject : gameObject });
                    Fx.Spawn(bestHit.collider.gameObject.layer == Layers.World ? "Treffer Staub" : "Treffer Funken", end, bestHit.normal, 1.5f);
                }
            }
            var t = Fx.Spawn(tracer, origin, Quaternion.identity, 0.6f);
            if (t != null) { var tr = t.GetComponent<Y2555.Weapons.Tracer>(); if (tr != null) tr.Launch(origin, end); }
            Fx.Spawn("Muendungsfeuer", origin, Quaternion.LookRotation(dir), 0.3f);
            Sfx.Play(shotSound, origin);
            GameEvents.RaiseNoise(origin, 120f, owner != null ? owner.gameObject : gameObject);
            Combat.Report(0.12f);
        }

        void Explode(Vector3 at)
        {
            Explosion.Detonate(at, explosionRadius, damage, owner != null ? owner.gameObject : gameObject, false);
        }
    }

    /// <summary>Druckwelle mit Flächenschaden.</summary>
    public static class Explosion
    {
        static readonly Collider[] buffer = new Collider[48];

        public static void Detonate(Vector3 at, float radius, float damage, GameObject source, bool fromPlayer, float scale = 1f)
        {
            Fx.Spawn("Explosion", at, Quaternion.identity, 4f, null, scale);
            Fx.Scorch(at, 2.4f * scale);
            Sfx.Play("Explosion", at);
            GameEvents.RaiseNoise(at, 220f, source);
            if (Game.View != null)
            {
                float d = Vector3.Distance(Game.View.Eye.position, at);
                Game.View.Shake(Mathf.Clamp01(1.2f - d / (radius * 5f)) * 1.4f, 0.5f);
            }
            int n = Physics.OverlapSphereNonAlloc(at, radius, buffer, Layers.Mask(Layers.Player, Layers.Robot, Layers.Interaction, Layers.Debris, Layers.Shield), QueryTriggerInteraction.Ignore);
            var done = new System.Collections.Generic.HashSet<IDamageable>();
            for (int i = 0; i < n; i++)
            {
                var c = buffer[i];
                var rb = c.attachedRigidbody;
                if (rb != null && !rb.isKinematic) rb.AddExplosionForce(damage * 14f, at, radius, 0.6f, ForceMode.Impulse);
                var target = c.GetComponentInParent<IDamageable>();
                if (target == null || done.Contains(target)) continue;
                done.Add(target);
                float d = Vector3.Distance(c.ClosestPoint(at), at);
                float k = Mathf.Clamp01(1f - d / radius);
                if (k <= 0f) continue;
                target.Damage(new DamageInfo { amount = damage * (0.35f + 0.65f * k), point = at, direction = (c.transform.position - at).normalized, source = source, fromPlayer = fromPlayer, explosive = true });
            }
        }
    }
}
