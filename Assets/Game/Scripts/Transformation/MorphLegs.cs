using System.Collections;
using UnityEngine;
using Y2555.Robots;

namespace Y2555.Transformation
{
    /// <summary>
    /// Koppelt die Beine eines Roboters an seine Verwandlung: In Form B falten sie sich in feste Posen
    /// (Bike, Panzerdeckung) oder stellen sich breiter auf (Spinnenform), dazu ändert sich die Fahrhöhe.
    /// </summary>
    [RequireComponent(typeof(Transformer), typeof(RobotMotor))]
    public class MorphLegs : MonoBehaviour
    {
        [System.Serializable]
        public class LegPose
        {
            public Vector3 upperPos, lowerPos, footPos;
            public Quaternion upperRot = Quaternion.identity, lowerRot = Quaternion.identity, footRot = Quaternion.identity;
        }

        /// <summary>Faltposen je Bein in Roboter-Koordinaten. Leer = Beine bleiben aktiv.</summary>
        public LegPose[] folded;
        public float rideHeightB = 0.4f;
        public Vector3 restScaleB = Vector3.one;
        public Locomotion modeB = Locomotion.Legs;
        public float hoverHeightB = 0.6f;
        public float speedB = -1f;

        Transformer morph;
        RobotMotor motor;
        float rideA, speedA;
        Vector3[] restA;
        Locomotion modeA;

        void Awake()
        {
            morph = GetComponent<Transformer>();
            motor = GetComponent<RobotMotor>();
            rideA = motor.rideHeight;
            speedA = motor.maxSpeed;
            modeA = motor.mode;
            restA = new Vector3[motor.legs != null ? motor.legs.Length : 0];
            for (int i = 0; i < restA.Length; i++) restA[i] = motor.legs[i].restOffset;
            morph.Started += OnStarted;
            morph.Finished += OnFinished;
        }

        bool Folds => folded != null && folded.Length > 0;

        void OnStarted(bool toB)
        {
            StopAllCoroutines();
            StartCoroutine(Blend(toB));
        }

        void OnFinished(bool inB)
        {
            motor.rideHeight = inB ? rideHeightB : rideA;
            motor.mode = inB ? modeB : modeA;
            if (inB && modeB == Locomotion.Hover) motor.hoverHeight = hoverHeightB;
            if (speedB > 0f) motor.maxSpeed = inB ? speedB : speedA;
            if (!inB) motor.legsActive = true;
            else if (!Folds) motor.legsActive = true;
        }

        IEnumerator Blend(bool toB)
        {
            int n = motor.legs != null ? motor.legs.Length : 0;
            var fromU = new Vector3[n]; var fromL = new Vector3[n]; var fromF = new Vector3[n];
            var rotU = new Quaternion[n]; var rotL = new Quaternion[n]; var rotF = new Quaternion[n];
            if (Folds)
            {
                motor.legsActive = false;
                for (int i = 0; i < n; i++)
                {
                    var l = motor.legs[i];
                    fromU[i] = transform.InverseTransformPoint(l.upper.position); rotU[i] = Quaternion.Inverse(transform.rotation) * l.upper.rotation;
                    fromL[i] = transform.InverseTransformPoint(l.lower.position); rotL[i] = Quaternion.Inverse(transform.rotation) * l.lower.rotation;
                    if (l.foot != null) { fromF[i] = transform.InverseTransformPoint(l.foot.position); rotF[i] = Quaternion.Inverse(transform.rotation) * l.foot.rotation; }
                }
            }
            float rideFrom = motor.rideHeight, rideTo = toB ? rideHeightB : rideA;
            float time = 0f, dur = Mathf.Max(morph.Duration, 0.2f);
            while (time < dur)
            {
                time += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, time / dur);
                motor.rideHeight = Mathf.Lerp(rideFrom, rideTo, k);
                for (int i = 0; i < n; i++)
                {
                    var l = motor.legs[i];
                    if (Folds)
                    {
                        if (i >= folded.Length || !toB) continue;
                        var p = folded[i];
                        l.upper.position = transform.TransformPoint(Vector3.Lerp(fromU[i], p.upperPos, k));
                        l.upper.rotation = transform.rotation * Quaternion.Slerp(rotU[i], p.upperRot, k);
                        l.lower.position = transform.TransformPoint(Vector3.Lerp(fromL[i], p.lowerPos, k));
                        l.lower.rotation = transform.rotation * Quaternion.Slerp(rotL[i], p.lowerRot, k);
                        if (l.foot != null)
                        {
                            l.foot.position = transform.TransformPoint(Vector3.Lerp(fromF[i], p.footPos, k));
                            l.foot.rotation = transform.rotation * Quaternion.Slerp(rotF[i], p.footRot, k);
                        }
                    }
                    else
                    {
                        Vector3 b = Vector3.Scale(restA[i], restScaleB);
                        l.restOffset = Vector3.Lerp(toB ? restA[i] : b, toB ? b : restA[i], k);
                    }
                }
                yield return null;
            }
        }

        void LateUpdate()
        {
            // gefaltete Beine fahren starr mit
            if (!Folds || !morph.InB || morph.Busy) return;
            for (int i = 0; i < motor.legs.Length && i < folded.Length; i++)
            {
                var l = motor.legs[i]; var p = folded[i];
                l.upper.SetPositionAndRotation(transform.TransformPoint(p.upperPos), transform.rotation * p.upperRot);
                l.lower.SetPositionAndRotation(transform.TransformPoint(p.lowerPos), transform.rotation * p.lowerRot);
                if (l.foot != null) l.foot.SetPositionAndRotation(transform.TransformPoint(p.footPos), transform.rotation * p.footRot);
            }
        }
    }
}
