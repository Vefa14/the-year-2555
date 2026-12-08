using UnityEngine;

namespace Y2555.Home
{
    /// <summary>Der Chip im Unterarm: glimmt schwach und leuchtet auf, wenn der Spiegelring ihn erkennt.</summary>
    public class ChipGlow : MonoBehaviour
    {
        public Renderer glow;
        public float idle = 0.25f;
        public float lit = 4f;

        Material mat;
        static readonly int IntensityId = Shader.PropertyToID("_Intensity");

        void Start()
        {
            if (glow != null) mat = glow.material;
        }

        void Update()
        {
            if (mat == null) return;
            float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 9f);
            mat.SetFloat(IntensityId, Mathf.Lerp(idle, lit * pulse, MirrorRing.ChipSignal));
        }

        void OnDestroy() { if (mat != null) Destroy(mat); }
    }
}
