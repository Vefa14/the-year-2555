using UnityEngine;
using Y2555.Core;

namespace Y2555.CameraRig
{
    public interface IMotionFeedback
    {
        void Motion(Vector3 velocity, bool grounded, bool sliding, bool crouching, bool sprinting);
        void Landed(float impactSpeed);
        void Thrust(float amount);
    }

    /// <summary>
    /// Ego-Sicht: Blickwinkel, Rückstoß, Wackeln, Kopfnicken. Kennt weder Eingabegerät noch Körperphysik –
    /// die Kamera hängt nur an "Auge" und lässt sich für VR durch ein Headset-Rig ersetzen.
    /// </summary>
    public class FirstPersonRig : MonoBehaviour, IViewRig, IMotionFeedback
    {
        public Transform body;
        public Transform eye;
        public Camera cam;
        public float standHeight = 1.68f;
        public float crouchHeight = 1.0f;
        public float slideHeight = 0.72f;
        public float baseFov = 78f;

        public Transform Eye => eye;
        public Camera Camera => cam;
        public float Yaw { get; set; }
        public float Pitch { get; set; }
        public bool LookEnabled { get; set; } = true;
        /// <summary>Zusätzlicher Versatz des Auges in Körperkoordinaten (Sequenzen, Sitze).</summary>
        public Vector3 extraOffset;
        public float extraRoll;

        float height;
        float kickPitch, kickYaw, kickPitchVel, kickYawVel;
        float shakeAmp, shakeTime, shakeDuration;
        float zoom = 1f, zoomTarget = 1f;
        float bobPhase, bobAmount;
        float dip, dipVel;
        float roll, rollTarget;
        float fovBoost;
        Vector3 velocity;
        bool grounded = true, sliding, crouching, sprinting;

        Transform limitRef;
        float limitYaw, limitUp, limitDown;

        void Awake()
        {
            height = standHeight;
            Game.View = this;
            if (body != null) Yaw = body.eulerAngles.y;
        }

        void OnDestroy()
        {
            if (ReferenceEquals(Game.View, this)) Game.View = null;
        }

        public void Kick(float pitch, float yaw)
        {
            kickPitchVel += pitch * 26f;
            kickYawVel += yaw * 26f;
        }

        public void Shake(float amplitude, float duration)
        {
            if (amplitude < shakeAmp * (1f - shakeTime / Mathf.Max(shakeDuration, 0.01f))) return;
            shakeAmp = amplitude; shakeDuration = duration; shakeTime = 0f;
        }

        public void SetZoom(float factor) => zoomTarget = Mathf.Max(factor, 0.2f);

        public void SetLimits(Transform reference, float yawRange, float pitchUp, float pitchDown)
        {
            limitRef = reference; limitYaw = yawRange; limitUp = pitchUp; limitDown = pitchDown;
        }

        public void ClearLimits() => limitRef = null;

        public void Motion(Vector3 v, bool isGrounded, bool isSliding, bool isCrouching, bool isSprinting)
        {
            velocity = v; grounded = isGrounded; sliding = isSliding; crouching = isCrouching; sprinting = isSprinting;
        }

        public void Landed(float impactSpeed)
        {
            dipVel -= Mathf.Clamp(impactSpeed * 0.22f, 0.4f, 4.5f);
            if (impactSpeed > 9f) Shake(Mathf.Clamp01((impactSpeed - 9f) / 14f) * 0.7f, 0.3f);
        }

        public void Thrust(float amount)
        {
            Shake(0.12f * amount, 0.2f);
            fovBoost = Mathf.Max(fovBoost, 4f * amount);
        }

        void LateUpdate()
        {
            if (body == null || eye == null) return;
            float dt = Time.deltaTime;
            var input = Game.Input;
            if (input != null && LookEnabled && !Game.Paused)
            {
                Vector2 look = input.Look * Mathf.Lerp(0.55f, 1f, Mathf.InverseLerp(0.4f, 1f, zoom));
                Yaw += look.x;
                Pitch = Mathf.Clamp(Pitch + look.y, -86f, 86f);
            }
            if (limitRef != null)
            {
                float refYaw = limitRef.eulerAngles.y;
                float d = Mathf.DeltaAngle(refYaw, Yaw);
                Yaw = refYaw + Mathf.Clamp(d, -limitYaw, limitYaw);
                Pitch = Mathf.Clamp(Pitch, -limitDown, limitUp);
            }

            // Rückstoß als gedämpfte Feder
            kickPitchVel += (-kickPitch * 190f - kickPitchVel * 20f) * dt;
            kickYawVel += (-kickYaw * 190f - kickYawVel * 20f) * dt;
            kickPitch += kickPitchVel * dt;
            kickYaw += kickYawVel * dt;

            // Landefederung
            dipVel += (-dip * 130f - dipVel * 15f) * dt;
            dip += dipVel * dt;

            // Augenhöhe
            float targetHeight = sliding ? slideHeight : (crouching ? crouchHeight : standHeight);
            height = Mathf.Lerp(height, targetHeight, 1f - Mathf.Exp(-13f * dt));

            // Kopfnicken im Takt der Schritte
            Vector3 flat = new Vector3(velocity.x, 0, velocity.z);
            float speed = flat.magnitude;
            float bobTarget = grounded && !sliding ? Mathf.Clamp01(speed / 7.5f) : 0f;
            bobAmount = Mathf.Lerp(bobAmount, bobTarget, 1f - Mathf.Exp(-9f * dt));
            if (grounded) bobPhase += speed * dt * (sprinting ? 1.75f : 2.05f);
            Vector3 bob = new Vector3(Mathf.Cos(bobPhase) * 0.022f, Mathf.Abs(Mathf.Sin(bobPhase)) * -0.045f + 0.02f, 0f) * bobAmount;

            // Neigung beim seitlichen Laufen und Rutschen
            Vector3 local = Quaternion.Euler(0, -Yaw, 0) * flat;
            rollTarget = Mathf.Clamp(-local.x * 0.45f, -3.2f, 3.2f) + (sliding ? -5.5f : 0f) + extraRoll;
            roll = Mathf.Lerp(roll, rollTarget, 1f - Mathf.Exp(-8f * dt));

            // Wackeln
            Vector3 shakeEuler = Vector3.zero;
            if (shakeTime < shakeDuration)
            {
                shakeTime += dt;
                float k = shakeAmp * (1f - shakeTime / shakeDuration);
                float t = Time.time * 34f;
                shakeEuler = new Vector3(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f, Mathf.PerlinNoise(t, t * 0.5f) - 0.5f) * (k * 9f);
            }

            Quaternion yawRot = Quaternion.Euler(0f, Yaw, 0f);
            eye.position = body.position + Vector3.up * (height + dip) + yawRot * (bob + extraOffset);
            eye.rotation = Quaternion.Euler(-(Pitch + kickPitch) + shakeEuler.x, Yaw + kickYaw + shakeEuler.y, roll + shakeEuler.z);

            // Sichtfeld
            zoom = Mathf.Lerp(zoom, zoomTarget, 1f - Mathf.Exp(-14f * dt));
            float sprintFov = sprinting && speed > 6f ? 6f : 0f;
            if (sliding) sprintFov = 9f;
            fovBoost = Mathf.Lerp(fovBoost, sprintFov, 1f - Mathf.Exp(-6f * dt));
            if (cam != null) cam.fieldOfView = baseFov * zoom + fovBoost * zoom;
        }
    }
}
