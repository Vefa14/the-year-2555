using System.Collections.Generic;
using UnityEngine;
using Y2555.Audio;
using Y2555.Core;

namespace Y2555.Robots
{
    /// <summary>Trümmer bleiben eine Weile liegen und versinken dann.</summary>
    public class DebrisFade : MonoBehaviour
    {
        public float life = 20f;
        float age;

        void Update()
        {
            age += Time.deltaTime;
            if (age > life)
            {
                float k = (age - life) / 1.5f;
                transform.localScale = Vector3.one * Mathf.Max(0.01f, 1f - k);
                if (k >= 1f) Destroy(gameObject);
            }
        }
    }
}
