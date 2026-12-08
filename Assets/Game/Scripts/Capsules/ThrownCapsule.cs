using UnityEngine;
using Y2555.Audio;
using Y2555.Core;

namespace Y2555.Capsules
{
    /// <summary>Geworfene Kapsel: springt einmal auf, bleibt liegen und klappt ihren Projektor aus.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class ThrownCapsule : MonoBehaviour
    {
        public CapsuleKind kind;
        public Quaternion facing = Quaternion.identity;
        float age, restTime;
        bool landed;
        Rigidbody body;

        void Awake() { body = GetComponent<Rigidbody>(); }

        void OnCollisionEnter(Collision c)
        {
            if (!landed)
            {
                Sfx.Play("Einschlag Metall", transform.position, 0.5f, 1.5f);
                // nach dem ersten Aufsetzen schnell zur Ruhe kommen
                body.linearDamping = 2.6f; body.angularDamping = 8f;
            }
            landed = true;
        }

        void Update()
        {
            age += Time.deltaTime;
            if (landed && body.linearVelocity.magnitude < 1.2f) restTime += Time.deltaTime; else restTime = 0f;
            if (restTime > 0.25f || age > 4f) Deploy();
        }

        void Deploy()
        {
            Vector3 pos = transform.position;
            if (Physics.Raycast(pos + Vector3.up * 1.5f, Vector3.down, out var hit, 6f, Layers.Solid, QueryTriggerInteraction.Ignore)) pos = hit.point;
            string name = kind == CapsuleKind.Thunderhead ? "THUNDERHEAD" : kind == CapsuleKind.Aegis ? "AEGIS" : kind == CapsuleKind.Hornet ? "HORNET" : "Nanofahrzeug";
            var prefab = GameLibrary.Prefab(name);
            if (prefab != null)
            {
                var go = Instantiate(prefab, pos, facing);
                var dep = go.GetComponent<Deployable>();
                if (dep != null) dep.Begin(kind == CapsuleKind.Nano);
            }
            Destroy(gameObject);
        }
    }
}
