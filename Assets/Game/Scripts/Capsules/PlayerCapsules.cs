using System.Collections.Generic;
using UnityEngine;
using Y2555.Audio;
using Y2555.Core;
using Y2555.Player;

namespace Y2555.Capsules
{
    /// <summary>
    /// Der Kapselvorrat des Spielers. Q wirft die zuletzt aufgehobene Kapsel auf den Boden.
    /// Die Leuchtpunkte am linken Unterarm zeigen, wie viele er trägt – keine Anzeige im Bild.
    /// </summary>
    public class PlayerCapsules : MonoBehaviour
    {
        public int capacity = 4;
        public Renderer[] pips;
        public float throwSpeed = 11f;

        readonly List<CapsuleKind> carried = new List<CapsuleKind>();
        public int Count => carried.Count;
        public bool CanCarry => carried.Count < capacity;
        public int Deployed { get; private set; }
        float cooldown;
        PlayerMotor motor;

        void Awake() { motor = GetComponent<PlayerMotor>(); }

        public bool Add(CapsuleKind kind)
        {
            if (!CanCarry) return false;
            carried.Add(kind);
            Refresh();
            return true;
        }

        void Refresh()
        {
            if (pips == null) return;
            for (int i = 0; i < pips.Length; i++) if (pips[i] != null) pips[i].enabled = i < carried.Count;
        }

        void Start() => Refresh();

        void Update()
        {
            cooldown -= Time.deltaTime;
            var input = Game.Input;
            var view = Game.View;
            if (input == null || view == null || carried.Count == 0) return;
            // Zifferntasten holen eine bestimmte Kapsel nach vorn
            int slot = input.SlotPressed;
            if (slot >= 0 && slot < carried.Count)
            {
                var k = carried[slot];
                carried.RemoveAt(slot);
                carried.Add(k);
                Sfx.Play2D("Waffe leer", 0.5f, 1.6f);
            }
            if (!input.ThrowPressed || cooldown > 0f || (motor != null && motor.Frozen)) return;
            cooldown = 0.6f;
            CapsuleKind kind = carried[carried.Count - 1];
            carried.RemoveAt(carried.Count - 1);
            Refresh();
            Throw(kind, view.Eye.position + view.Eye.forward * 0.5f - view.Eye.right * 0.25f - view.Eye.up * 0.2f, view.Eye.forward);
        }

        public void Throw(CapsuleKind kind, Vector3 from, Vector3 direction)
        {
            var prefab = GameLibrary.Prefab("Kapselwurf");
            if (prefab == null) return;
            var go = Instantiate(prefab, from, Random.rotation);
            var thrown = go.GetComponent<ThrownCapsule>();
            thrown.kind = kind;
            thrown.facing = Quaternion.LookRotation(new Vector3(direction.x, 0, direction.z).normalized, Vector3.up);
            var own = GetComponent<CharacterController>();
            if (own != null) foreach (var c in go.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c, own);
            var rb = go.GetComponent<Rigidbody>();
            Vector3 v = (direction + Vector3.up * 0.28f).normalized * throwSpeed;
            if (motor != null) v += motor.Velocity * 0.6f;
            rb.linearVelocity = v;
            rb.angularVelocity = Random.insideUnitSphere * 12f;
            Sfx.Play2D("Kapsel werfen");
            Deployed++;
        }
    }
}
