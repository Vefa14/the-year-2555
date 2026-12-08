using UnityEngine;

namespace Y2555.Player
{
    /// <summary>
    /// Die sichtbaren Hände im Anzug. Jede Hand folgt einem Ziel (Waffengriff, Geschützgriff, erhobene Geste);
    /// der Unterarm richtet sich vom Ellbogen zur Hand aus. Finger schließen sich über "grip".
    /// </summary>
    public class PlayerHands : MonoBehaviour
    {
        [System.Serializable]
        public class Arm
        {
            public Transform hand;
            public Transform forearm;
            public Transform[] fingerRoots;
            public Transform[] fingerTips;
            /// <summary>Drittes Fingerglied (Kuppe); darf fehlen.</summary>
            public Transform[] fingerEnds;
            public Transform thumb;
            public Vector3 elbowLocal;
            [System.NonSerialized] public Vector3 pos;
            [System.NonSerialized] public Quaternion rot = Quaternion.identity;
            [System.NonSerialized] public float grip;
            [System.NonSerialized] public Transform target;
            [System.NonSerialized] public Vector3 freePos;
            [System.NonSerialized] public Quaternion freeRot = Quaternion.identity;
            [System.NonSerialized] public float targetGrip;
            [System.NonSerialized] public bool initialized;
        }

        public Arm right = new Arm();
        public Arm left = new Arm();
        public float forearmLength = 0.36f;
        public float followSpeed = 16f;

        /// <summary>Hand an ein Ziel in der Welt binden (Griff). null = freie Pose in Sichtmodell-Koordinaten.</summary>
        public void Attach(bool isRight, Transform target, float grip = 1f)
        {
            var a = isRight ? right : left;
            a.target = target;
            a.targetGrip = grip;
        }

        public void Free(bool isRight, Vector3 localPos, Quaternion localRot, float grip)
        {
            var a = isRight ? right : left;
            a.target = null;
            a.freePos = localPos;
            a.freeRot = localRot;
            a.targetGrip = grip;
        }

        void LateUpdate()
        {
            Solve(right, 1f);
            Solve(left, -1f);
        }

        void Solve(Arm a, float side)
        {
            if (a.hand == null) return;
            Vector3 wantPos; Quaternion wantRot;
            if (a.target != null) { wantPos = a.target.position; wantRot = a.target.rotation; }
            else { wantPos = transform.TransformPoint(a.freePos); wantRot = transform.rotation * a.freeRot; }

            // im lokalen Raum glätten, damit die Hände bei schnellen Drehungen nicht nachziehen
            Vector3 localWant = transform.InverseTransformPoint(wantPos);
            Quaternion localWantRot = Quaternion.Inverse(transform.rotation) * wantRot;
            if (!a.initialized) { a.pos = localWant; a.rot = localWantRot; a.initialized = true; }
            float k = a.target != null ? 1f : 1f - Mathf.Exp(-followSpeed * Time.deltaTime);
            a.pos = Vector3.Lerp(a.pos, localWant, k);
            a.rot = Quaternion.Slerp(a.rot, localWantRot, k);
            a.grip = Mathf.Lerp(a.grip, a.targetGrip, 1f - Mathf.Exp(-14f * Time.deltaTime));

            a.hand.position = transform.TransformPoint(a.pos);
            a.hand.rotation = transform.rotation * a.rot;

            if (a.forearm != null)
            {
                Vector3 elbow = transform.TransformPoint(a.elbowLocal);
                Vector3 wrist = a.hand.position;
                Vector3 dir = wrist - elbow;
                if (dir.sqrMagnitude < 1e-5f) dir = transform.forward;
                dir.Normalize();
                // Unterarm endet am Handgelenk und zeigt vom Ellbogen her
                a.forearm.rotation = Quaternion.LookRotation(dir, a.hand.up);
                a.forearm.position = wrist - dir * forearmLength;
            }

            // Finger
            if (a.fingerRoots != null)
            {
                for (int i = 0; i < a.fingerRoots.Length; i++)
                {
                    float curl = a.grip * (72f + i * 4f);
                    bool three = a.fingerEnds != null && i < a.fingerEnds.Length && a.fingerEnds[i] != null;
                    // mit drei Gliedern verteilt sich die Beugung: Grundgelenk, Mittelgelenk, Kuppe
                    if (a.fingerRoots[i] != null) a.fingerRoots[i].localRotation = Quaternion.Euler(curl * (three ? 0.82f : 1f), 0f, 0f);
                    if (a.fingerTips != null && i < a.fingerTips.Length && a.fingerTips[i] != null) a.fingerTips[i].localRotation = Quaternion.Euler(curl * (three ? 0.9f : 1.1f), 0f, 0f);
                    if (three) a.fingerEnds[i].localRotation = Quaternion.Euler(curl * 0.55f, 0f, 0f);
                }
            }
            if (a.thumb != null) a.thumb.localRotation = Quaternion.Euler(a.grip * 30f, 0f, side * (40f - a.grip * 62f));
        }
    }
}
