using UnityEngine;

namespace Y2555.Rendering
{
    /// <summary>Lässt ein Licht beim Einschalten aufblitzen und abklingen.</summary>
    [RequireComponent(typeof(Light))]
    public class LightFlash : MonoBehaviour
    {
        public float duration = 0.45f;
        Light source;
        float peak, age;

        void Awake()
        {
            source = GetComponent<Light>();
            peak = source.intensity;
        }

        void OnEnable()
        {
            age = 0f;
            if (source != null) { source.intensity = peak; source.enabled = true; }
        }

        void Update()
        {
            age += Time.deltaTime;
            float k = 1f - Mathf.Clamp01(age / duration);
            source.intensity = peak * k * k;
            if (k <= 0f) source.enabled = false;
        }
    }
}
