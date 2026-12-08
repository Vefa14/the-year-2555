using UnityEngine;
using Y2555.Core;

namespace Y2555.Robots
{
    /// <summary>
    /// Kopf und Auge: verfolgt Ziele, schaut sich im Leerlauf um. Das Auge stellt hörbar nach –
    /// bei beschädigten Einheiten flackert es und sucht den Fokus.
    /// </summary>
    public class RobotHead : MonoBehaviour
    {
        public Transform head;
        public Transform iris;
        public Renderer eye;
        public float yawLimit = 80f;
        public float pitchLimit = 40f;
        public float speed = 6f;
        [Range(0f, 1f)] public float damage = 0f;   // 0 heil, 1 stark flackernd
        public float baseIntensity = 5f;

        public Transform target;
        public Vector3? point;
        /// <summary>1 = scharf gestellt. Fällt bei jedem neuen Ziel kurz ab.</summary>
        public float Focus { get; private set; } = 1f;

        Quaternion rest;
        float idleTimer, idleYaw, idlePitch;
        float irisScale = 1f, flicker = 1f, flickerTimer;
        MaterialPropertyBlock block;
        Transform lastTarget;
        static readonly int IntensityId = Shader.PropertyToID("_Intensity");

        void Awake()
        {
            if (head != null) rest = head.localRotation;
            block = new MaterialPropertyBlock();
        }

        public void LookAt(Transform t) { target = t; point = null; }
        public void LookAt(Vector3 p) { point = p; target = null; }
        public void Release() { target = null; point = null; }

        /// <summary>Löst das Nachstellen des Auges aus.</summary>
        public void Refocus() { Focus = 0f; }

        void LateUpdate()
        {
            if (head == null) return;
            float dt = Time.deltaTime;
            if (target != lastTarget) { lastTarget = target; if (target != null) Refocus(); }

            Quaternion want;
            Vector3? p = target != null ? target.position : point;
            if (p.HasValue)
            {
                Vector3 local = head.parent.InverseTransformPoint(p.Value) - head.localPosition;
                float yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -yawLimit, yawLimit);
                float pitch = Mathf.Clamp(-Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -pitchLimit, pitchLimit);
                want = rest * Quaternion.Euler(pitch, yaw, 0f);
            }
            else
            {
                idleTimer -= dt;
                if (idleTimer <= 0f)
                {
                    idleTimer = Random.Range(1.2f, 4.5f);
                    idleYaw = Random.Range(-yawLimit, yawLimit) * 0.6f;
                    idlePitch = Random.Range(-pitchLimit, pitchLimit) * 0.35f;
                }
                want = rest * Quaternion.Euler(idlePitch, idleYaw, 0f);
            }
            head.localRotation = Quaternion.Slerp(head.localRotation, want, 1f - Mathf.Exp(-speed * dt));

            // Fokus: Iris fährt zu, pendelt, rastet ein
            Focus = Mathf.MoveTowards(Focus, 1f, dt * Mathf.Lerp(1.6f, 0.75f, damage));
            float hunt = (1f - Focus) * Mathf.Sin(Time.time * 19f) * 0.35f;
            float wantIris = Mathf.Lerp(1.45f, 1f, Focus) + hunt;
            irisScale = Mathf.Lerp(irisScale, wantIris, 1f - Mathf.Exp(-14f * dt));
            if (iris != null) iris.localScale = new Vector3(irisScale, irisScale, 1f);

            // Flackern
            flickerTimer -= dt;
            if (flickerTimer <= 0f)
            {
                flickerTimer = Random.Range(0.03f, 0.22f);
                flicker = Random.value < damage * 0.42f ? Random.Range(0.08f, 0.6f) : 1f;
            }
            if (eye != null)
            {
                eye.GetPropertyBlock(block);
                block.SetFloat(IntensityId, baseIntensity * flicker * Mathf.Lerp(0.55f, 1f, Focus));
                eye.SetPropertyBlock(block);
            }
        }
    }
}
