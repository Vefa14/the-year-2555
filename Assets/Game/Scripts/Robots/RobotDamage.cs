using System.Collections.Generic;
using UnityEngine;
using Y2555.Audio;
using Y2555.Core;

namespace Y2555.Robots
{
    /// <summary>
    /// Trefferbild: Panzerplatten nehmen Schaden und fliegen ab, darunter liegt der Kern frei.
    /// Leuchtende Schwachstellen zählen mehrfach. Zerstörte Roboter zerfallen in physikalische Trümmer.
    /// </summary>
    [RequireComponent(typeof(Robot))]
    public class RobotDamage : MonoBehaviour
    {
        [System.Serializable]
        public class Plate
        {
            public Transform transform;
            public Collider collider;
            public float health = 30f;
            [System.NonSerialized] public bool gone;
        }

        public List<Plate> plates = new List<Plate>();
        /// <summary>Schwachstellen: Treffer hier zählen mehrfach.</summary>
        public Collider[] weakPoints;
        public Renderer[] weakGlow;
        public float weakMultiplier = 2.6f;
        public float plateAbsorb = 0.65f;
        public float debrisLife = 24f;
        public float explosionScale = 1f;
        public bool explodeOnDeath = true;
        public GameObject dropPrefab;
        [Range(0f, 1f)] public float dropChance = 0.25f;

        Robot robot;
        GameObject sparks;

        void Awake()
        {
            robot = GetComponent<Robot>();
            robot.DamageFilter = Filter;
            robot.Destroyed += OnDestroyed;
            robot.Damaged += OnDamaged;
        }

        float Filter(DamageInfo info)
        {
            float amount = info.amount;
            if (info.collider != null)
            {
                if (weakPoints != null)
                    for (int i = 0; i < weakPoints.Length; i++)
                        if (weakPoints[i] == info.collider) { Fx.Spawn("Treffer Funken", info.point, -info.direction, 1.5f, 1.6f); return amount * weakMultiplier; }
                for (int i = 0; i < plates.Count; i++)
                {
                    var p = plates[i];
                    if (p.gone || p.collider != info.collider) continue;
                    p.health -= amount;
                    if (p.health <= 0f) Shed(p, info.direction);
                    return amount * (1f - plateAbsorb);
                }
            }
            if (info.explosive)
            {
                // Explosionen reißen Platten ab
                for (int i = 0; i < plates.Count; i++)
                    if (!plates[i].gone && Random.value < 0.35f) Shed(plates[i], (plates[i].transform.position - info.point).normalized);
            }
            return amount;
        }

        /// <summary>Wirft alle verbliebenen Panzerplatten ab (THE WARDEN vor seiner letzten Phase).</summary>
        public void ShedAll(Vector3 from)
        {
            for (int i = 0; i < plates.Count; i++)
                if (!plates[i].gone && plates[i].transform != null) Shed(plates[i], (plates[i].transform.position - from).normalized);
        }

        void Shed(Plate p, Vector3 dir)
        {
            p.gone = true;
            if (p.transform == null) return;
            Sfx.Play("Einrasten", p.transform.position, 0.7f, 1.4f);
            Fx.Spawn("Treffer Funken", p.transform.position, -dir, 1.5f, 1.4f);
            Debris(p.transform, dir * 4f + Vector3.up * 3f + Random.insideUnitSphere * 2f, debrisLife);
        }

        void OnDamaged(Robot r, DamageInfo info)
        {
            // Dauerfunken ab halber Gesundheit
            if (sparks == null && robot.Health < robot.maxHealth * 0.5f && robot.IsAlive)
            {
                var prefab = GameLibrary.Prefab("Funkenregen");
                if (prefab != null)
                {
                    sparks = Instantiate(prefab, robot.Center, Quaternion.LookRotation(Vector3.up), transform);
                }
            }
        }

        static void Debris(Transform part, Vector3 velocity, float life)
        {
            part.SetParent(null, true);
            part.gameObject.layer = Layers.Debris;
            foreach (Transform t in part.GetComponentsInChildren<Transform>()) t.gameObject.layer = Layers.Debris;
            var col = part.GetComponent<Collider>();
            if (col == null)
            {
                var mf = part.GetComponent<MeshFilter>();
                var box = part.gameObject.AddComponent<BoxCollider>();
                if (mf != null && mf.sharedMesh != null) { box.center = mf.sharedMesh.bounds.center; box.size = Vector3.Max(mf.sharedMesh.bounds.size, Vector3.one * 0.05f); }
            }
            else col.enabled = true;
            var rb = part.GetComponent<Rigidbody>();
            if (rb == null) rb = part.gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = false;
            rb.mass = 4f;
            rb.linearVelocity = velocity;
            rb.angularVelocity = Random.insideUnitSphere * 7f;
            var fade = part.gameObject.AddComponent<DebrisFade>();
            fade.life = life * Random.Range(0.8f, 1.2f);
        }

        void OnDestroyed(Robot r, DamageInfo info)
        {
            Vector3 center = robot.Center;
            if (explodeOnDeath) Explosion.Detonate(center, 3.5f * explosionScale, 14f * explosionScale, info.source, info.fromPlayer, explosionScale);
            else { Fx.Spawn("Treffer Funken", center, Vector3.up, 2f, 2.5f); Sfx.Play("Einrasten schwer", center); }
            if (sparks != null) Destroy(sparks);

            // alle sichtbaren Teile werden zu Trümmern
            var renderers = GetComponentsInChildren<MeshRenderer>();
            var done = new HashSet<Transform>();
            foreach (var mr in renderers)
            {
                Transform t = mr.transform;
                if (done.Contains(t)) continue;
                done.Add(t);
                Vector3 away = (t.position - center);
                if (away.sqrMagnitude < 0.01f) away = Random.onUnitSphere;
                Debris(t, away.normalized * Random.Range(2f, 6f) * explosionScale + Vector3.up * Random.Range(2f, 5f) + info.direction * 2f, debrisLife);
            }
            // das Wrack qualmt: Rauchfahne und Funkenflug am Rumpf, Brandfleck am Boden
            Transform hull = null; float biggest = 0f;
            foreach (var t in done)
            {
                if (t == null) continue;
                var mf = t.GetComponent<MeshFilter>();
                float size = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds.size.sqrMagnitude * t.lossyScale.x : 0f;
                if (size > biggest) { biggest = size; hull = t; }
            }
            if (hull != null)
            {
                var smoke = GameLibrary.Prefab("Rauchsaeule");
                if (smoke != null)
                {
                    var s = Instantiate(smoke, hull.position, Quaternion.Euler(-90f, 0, 0), hull);
                    s.transform.localScale = Vector3.one * Mathf.Clamp(0.35f * explosionScale, 0.25f, 0.9f);
                }
                var sparkPrefab = GameLibrary.Prefab("Funkenregen");
                if (sparkPrefab != null) Instantiate(sparkPrefab, hull.position, Quaternion.LookRotation(Vector3.up), hull);
            }
            if (explodeOnDeath) Fx.Scorch(center, 1.8f * explosionScale);
            foreach (var l in GetComponentsInChildren<Light>()) l.enabled = false;
            foreach (var a in GetComponents<AudioSource>()) a.Stop();
            foreach (var c in GetComponents<Collider>()) c.enabled = false;
            var motor = GetComponent<RobotMotor>();
            if (motor != null) motor.enabled = false;

            if (explodeOnDeath && Random.value < dropChance)
            {
                string[] kinds = { "Kapsel Hornet", "Kapsel Aegis", "Kapsel Thunderhead", "Kapsel Hornet", "Kapsel Aegis", "Kapsel Nano" };
                var drop = dropPrefab != null ? dropPrefab : GameLibrary.Prefab(kinds[Random.Range(0, kinds.Length)]);
                if (drop != null)
                {
                    Vector3 p = center;
                    if (Physics.Raycast(center + Vector3.up, Vector3.down, out var hit, 30f, Layers.Solid)) p = hit.point;
                    Instantiate(drop, p, Quaternion.Euler(0, Random.value * 360f, 0));
                }
            }
            Destroy(gameObject, 0.1f);
        }
    }
}
