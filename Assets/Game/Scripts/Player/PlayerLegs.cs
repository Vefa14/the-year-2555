using UnityEngine;
using Y2555.Audio;
using Y2555.Core;

namespace Y2555.Player
{
    /// <summary>Die Beine des Spielers: sichtbar beim Hinunterschauen, schwingen im Takt der Bewegung.</summary>
    public class PlayerLegs : MonoBehaviour
    {
        public Transform hipLeft, hipRight, kneeLeft, kneeRight;
        public Transform root;
        /// <summary>Sitzhaltung (Geschützsitz, Fahrzeug): Oberschenkel nach vorn, Knie gebeugt.</summary>
        public bool Seated { get; set; }
        float seat;
        PlayerMotor motor;
        float phase, amount, crouch;

        void Awake() { motor = GetComponentInParent<PlayerMotor>(); }

        void LateUpdate()
        {
            if (motor == null || hipLeft == null) return;
            Vector3 v = motor.Velocity;
            Vector3 local = Quaternion.Inverse(motor.transform.rotation) * v;
            float speed = new Vector2(local.x, local.z).magnitude;
            float dir = local.z < -0.3f ? -1f : 1f;
            bool grounded = motor.Grounded && !motor.Sliding;
            if (grounded) phase += speed * Time.deltaTime * 1.65f * dir;
            amount = Mathf.Lerp(amount, grounded ? Mathf.Clamp01(speed / 6f) : 0.15f, 1f - Mathf.Exp(-9f * Time.deltaTime));
            crouch = Mathf.Lerp(crouch, motor.Sliding ? 1.2f : (motor.Crouching ? 1f : 0f), 1f - Mathf.Exp(-10f * Time.deltaTime));
            seat = Mathf.MoveTowards(seat, Seated ? 1f : 0f, Time.deltaTime * 4f);
            if (seat > 0.001f) { amount *= 1f - seat; crouch *= 1f - seat; }
            float swing = 34f * amount;
            float air = motor.Grounded || seat > 0.5f ? 0f : 1f;
            Leg(hipLeft, kneeLeft, Mathf.Sin(phase), swing, air, 1f);
            Leg(hipRight, kneeRight, Mathf.Sin(phase + Mathf.PI), swing, air, -1f);
            if (root != null) root.localPosition = new Vector3(0f, -0.42f * Mathf.Min(crouch, 1f), -0.1f - 0.15f * crouch);
        }

        void Leg(Transform hip, Transform knee, float s, float swing, float air, float side)
        {
            float hipAngle = -s * swing - crouch * 55f - air * 18f;
            float kneeAngle = Mathf.Max(0f, -s) * swing * 1.5f + crouch * 95f + air * 34f + 6f;
            if (motor.Sliding) { hipAngle = -78f + side * 8f; kneeAngle = 30f + side * 14f; }
            // im Sitz: Beine rittlings nach vorn
            hipAngle = Mathf.Lerp(hipAngle, -80f, seat);
            kneeAngle = Mathf.Lerp(kneeAngle, 74f, seat);
            hip.localRotation = Quaternion.Euler(hipAngle, -side * 15f * seat, 0f);
            knee.localRotation = Quaternion.Euler(kneeAngle, 0f, 0f);
        }
    }
}
