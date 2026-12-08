using UnityEngine;

namespace Y2555.Core
{
    /// <summary>Bleibende Spur eines Einschlags oder Brandes: verblasst gegen Ende ihrer Lebenszeit.</summary>
    public class FxDecal : MonoBehaviour
    {
        Renderer rend;
        MaterialPropertyBlock block;
        Color baseColor;
        float life = 20f, age;
        static readonly int ColorId = Shader.PropertyToID("_Color");

        void Awake()
        {
            rend = GetComponentInChildren<Renderer>();
            block = new MaterialPropertyBlock();
            if (rend != null && rend.sharedMaterial != null) baseColor = rend.sharedMaterial.GetColor(ColorId);
        }

        public void Begin(float lifetime)
        {
            life = Mathf.Max(lifetime, 0.5f);
            age = 0f;
            Apply(1f);
        }

        void Update()
        {
            age += Time.deltaTime;
            Apply(Mathf.Clamp01((life - age) / (life * 0.3f)));
        }

        void Apply(float k)
        {
            if (rend == null) return;
            var c = baseColor; c.a *= k;
            block.SetColor(ColorId, c);
            rend.SetPropertyBlock(block);
        }
    }
}
