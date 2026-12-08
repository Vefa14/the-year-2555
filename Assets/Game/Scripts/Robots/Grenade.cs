using UnityEngine;
using Y2555.Audio;
using Y2555.Core;

namespace Y2555.Robots
{
    /// <summary>Granate der Sentinels: fliegt im Bogen, blinkt, detoniert.</summary>
    public class Grenade : MonoBehaviour
    {
        public float fuse = 2.2f;
        public float radius = 6.5f;
        public float damage = 42f;
        public GameObject source;

        Rigidbody body;
        float age, blink;
        Renderer glow;
        MaterialPropertyBlock block;

        public static void Throw(Vector3 from, Vector3 target, GameObject source)
        {
            var prefab = GameLibrary.Prefab("Granate");
            if (prefab == null) return;
            var go = Instantiate(prefab, from, Random.rotation);
            var g = go.GetComponent<Grenade>();
            g.source = source;
            // Wurfbogen: Geschwindigkeit so wählen, dass die Granate in ~1.2 s ankommt
            float t = Mathf.Clamp(Vector3.Distance(from, target) / 22f, 0.7f, 1.6f);
            Vector3 v = (target - from) / t - 0.5f * Physics.gravity * t;
            var rb = go.GetComponent<Rigidbody>();
            rb.linearVelocity = v;
            rb.angularVelocity = Random.insideUnitSphere * 9f;
            Sfx.Play("Servo", from, 0.6f, 1.5f);
        }

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            glow = GetComponentInChildren<Renderer>();
            block = new MaterialPropertyBlock();
        }

        void Update()
        {
            age += Time.deltaTime;
            blink -= Time.deltaTime;
            if (blink <= 0f)
            {
                blink = Mathf.Lerp(0.35f, 0.06f, age / fuse);
                Sfx.Play("Alarm", transform.position, 0.25f, 1.8f);
            }
            if (age >= fuse)
            {
                Explosion.Detonate(transform.position + Vector3.up * 0.2f, radius, damage, source, false);
                Destroy(gameObject);
            }
        }
    }
}
