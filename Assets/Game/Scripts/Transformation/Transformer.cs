using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Y2555.Audio;
using Y2555.Core;

namespace Y2555.Transformation
{
    /// <summary>
    /// Verwandlung in zwei Formen: Jedes Teil hat zwei Posen. Die Sequenz ist choreografiert –
    /// Teile klappen, drehen und schieben nacheinander, rasten mit Funken und sattem Klang ein.
    /// Gilt für Freunde wie Gegner.
    /// </summary>
    public class Transformer : MonoBehaviour
    {
        [System.Serializable]
        public class Part
        {
            public Transform transform;
            public Vector3 posA, posB;
            public Quaternion rotA = Quaternion.identity, rotB = Quaternion.identity;
            public Vector3 scaleA = Vector3.one, scaleB = Vector3.one;
            public float delay;
            public float duration = 0.32f;
            public bool sparks;
            [System.NonSerialized] public bool started, landed;
        }

        public List<Part> parts = new List<Part>();
        public bool heavy;
        public float pitch = 1f;
        /// <summary>Objekte, die nur in Form B sichtbar sind (Sitz, Schildfeld, Geschützrohr).</summary>
        public GameObject[] onlyInB;
        public GameObject[] onlyInA;

        public bool InB { get; private set; }
        public bool Busy { get; private set; }
        public float Duration { get; private set; }
        public event System.Action<bool> Finished;
        public event System.Action<bool> Started;

        void Awake()
        {
            Duration = 0f;
            foreach (var p in parts) Duration = Mathf.Max(Duration, p.delay + p.duration);
            Apply(0f);
            SetExtras(false);
        }

        void SetExtras(bool b)
        {
            if (onlyInB != null) foreach (var g in onlyInB) if (g != null) g.SetActive(b);
            if (onlyInA != null) foreach (var g in onlyInA) if (g != null) g.SetActive(!b);
        }

        /// <summary>Setzt die Form ohne Sequenz.</summary>
        public void Snap(bool toB)
        {
            InB = toB;
            Apply(toB ? 1f : 0f);
            SetExtras(toB);
        }

        void Apply(float blend)
        {
            for (int i = 0; i < parts.Count; i++)
            {
                var p = parts[i];
                if (p.transform == null) continue;
                p.transform.localPosition = Vector3.LerpUnclamped(p.posA, p.posB, blend);
                p.transform.localRotation = Quaternion.SlerpUnclamped(p.rotA, p.rotB, blend);
                p.transform.localScale = Vector3.LerpUnclamped(p.scaleA, p.scaleB, blend);
            }
        }

        public void Toggle() => SetForm(!InB);

        public void SetForm(bool toB)
        {
            if (Busy || InB == toB) return;
            StartCoroutine(Run(toB));
        }

        // Überschwingen und Einrasten
        static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }

        IEnumerator Run(bool toB)
        {
            Busy = true;
            Started?.Invoke(toB);
            foreach (var p in parts) { p.started = false; p.landed = false; }
            if (toB) SetExtras(false);
            Sfx.Play(heavy ? "Servo schwer" : "Servo", transform.position, 1f, pitch);
            float time = 0f;
            while (time < Duration)
            {
                time += Time.deltaTime;
                for (int i = 0; i < parts.Count; i++)
                {
                    var p = parts[i];
                    if (p.transform == null) continue;
                    float local = (time - p.delay) / Mathf.Max(p.duration, 0.01f);
                    if (local <= 0f) continue;
                    if (!p.started)
                    {
                        p.started = true;
                        if (i % 2 == 0) Sfx.Play(heavy ? "Servo schwer" : "Servo", p.transform.position, 0.6f, pitch * Random.Range(0.85f, 1.3f));
                    }
                    float e = Ease(local);
                    float blend = toB ? e : 1f - e;
                    p.transform.localPosition = Vector3.LerpUnclamped(p.posA, p.posB, blend);
                    p.transform.localRotation = Quaternion.SlerpUnclamped(p.rotA, p.rotB, blend);
                    p.transform.localScale = Vector3.LerpUnclamped(p.scaleA, p.scaleB, Mathf.Clamp01(blend));
                    if (local >= 1f && !p.landed)
                    {
                        p.landed = true;
                        Sfx.Play("Einrasten", p.transform.position, 0.5f, pitch * Random.Range(0.9f, 1.4f));
                        if (p.sparks) Fx.Spawn("Treffer Funken", p.transform.position, Vector3.up, 1.2f, heavy ? 1.6f : 0.7f);
                    }
                }
                yield return null;
            }
            InB = toB;
            Apply(toB ? 1f : 0f);
            SetExtras(toB);
            // der satte Schlusspunkt
            Sfx.Play(heavy ? "Einrasten schwer" : "Einrasten", transform.position, 1f, pitch * 0.85f);
            Fx.Spawn("Treffer Funken", transform.position + Vector3.up * 0.5f, Vector3.up, 1.5f, heavy ? 2.4f : 1.1f);
            if (Game.View != null)
            {
                float d = Vector3.Distance(Game.View.Eye.position, transform.position);
                Game.View.Shake(Mathf.Clamp01(1f - d / (heavy ? 40f : 14f)) * (heavy ? 0.7f : 0.25f), 0.25f);
            }
            Busy = false;
            Finished?.Invoke(toB);
        }
    }
}
