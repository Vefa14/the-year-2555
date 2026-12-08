using UnityEngine;

namespace Y2555.Home
{
    /// <summary>Schwebende Dinge: Gartenlichter, Zeichen, kleine Geräte – sanftes Auf und Ab, auf Wunsch langsame Drehung.</summary>
    public class Hover : MonoBehaviour
    {
        public float amplitude = 0.08f;
        public float period = 3.5f;
        public float spin;
        public float sway;

        Vector3 rest;
        float phase;

        void Start()
        {
            rest = transform.localPosition;
            phase = (transform.position.x * 0.37f + transform.position.z * 0.61f) % 6.283f;
        }

        void Update()
        {
            float t = Time.time * 6.283f / Mathf.Max(period, 0.1f) + phase;
            transform.localPosition = rest + new Vector3(Mathf.Sin(t * 0.63f) * sway, Mathf.Sin(t) * amplitude, Mathf.Cos(t * 0.47f) * sway);
            if (spin != 0f) transform.Rotate(0f, spin * Time.deltaTime, 0f, Space.Self);
        }
    }
}
