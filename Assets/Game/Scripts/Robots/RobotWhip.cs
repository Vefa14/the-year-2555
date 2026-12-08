using UnityEngine;

namespace Y2555.Robots
{
    /// <summary>
    /// Nachschwingen biegsamer Teile (Antennen, Schweif): das Teil neigt sich gegen die Beschleunigung
    /// seines Trägers und pendelt gedämpft aus – beim Anfahren, Bremsen und bei jedem Schritt.
    /// </summary>
    public class RobotWhip : MonoBehaviour
    {
        public float gain = 2.4f;        // Grad je m/s²
        public float stiffness = 90f;
        public float damping = 7f;
        public float limit = 38f;

        Quaternion rest;
        Vector3 lastPos, lastVel;
        Vector2 tilt, tiltVel;
        bool init;

        void Awake() { rest = transform.localRotation; }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 1e-5f || transform.parent == null) return;
            Vector3 pos = transform.position;
            if (!init) { lastPos = pos; lastVel = Vector3.zero; init = true; return; }
            Vector3 vel = (pos - lastPos) / dt;
            Vector3 acc = Vector3.ClampMagnitude((vel - lastVel) / dt, 60f);
            lastPos = pos; lastVel = vel;
            Vector3 local = transform.parent.InverseTransformDirection(acc);
            Vector2 target = new Vector2(-local.z, local.x) * gain;
            tiltVel += ((target - tilt) * stiffness - tiltVel * damping) * dt;
            tilt += tiltVel * dt;
            tilt = Vector2.ClampMagnitude(tilt, limit);
            transform.localRotation = rest * Quaternion.Euler(tilt.x, 0f, tilt.y);
        }
    }
}
