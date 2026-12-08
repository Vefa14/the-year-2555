using UnityEngine;

namespace Y2555.Home
{
    /// <summary>Lebendiges Licht: Feuer und Glut atmen und flackern, statt starr zu leuchten.</summary>
    public class LightFlicker : MonoBehaviour
    {
        public float amount = 0.25f;
        public float speed = 7f;
        public float drift = 0.04f;

        Light lamp;
        float baseIntensity, seed;
        Vector3 rest;

        void Start()
        {
            lamp = GetComponent<Light>();
            if (lamp != null) baseIntensity = lamp.intensity;
            rest = transform.localPosition;
            seed = transform.position.x * 1.31f + transform.position.z * 0.73f;
        }

        void Update()
        {
            if (lamp == null) return;
            float t = Time.time * speed + seed;
            float n = Mathf.PerlinNoise(t, seed) * 0.65f + Mathf.PerlinNoise(t * 2.7f, seed + 9f) * 0.35f;
            lamp.intensity = baseIntensity * (1f - amount + n * amount * 2f);
            transform.localPosition = rest + new Vector3(Mathf.PerlinNoise(t * 0.6f, 3f) - 0.5f, Mathf.PerlinNoise(t * 0.5f, 7f) - 0.5f, Mathf.PerlinNoise(t * 0.7f, 11f) - 0.5f) * drift;
        }
    }
}
