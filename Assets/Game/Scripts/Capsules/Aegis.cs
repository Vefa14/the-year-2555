using UnityEngine;
using Y2555.Audio;
using Y2555.Core;

namespace Y2555.Capsules
{
    /// <summary>AEGIS: Schildwand aus Hexagon-Energie. Blockt Schüsse und bekommt sichtbare Risse.</summary>
    [RequireComponent(typeof(Deployable))]
    public class Aegis : MonoBehaviour
    {
        public Renderer shield;
        Deployable deployable;
        Material instance;
        float flash;
        static readonly int CrackId = Shader.PropertyToID("_Crack"), AlphaId = Shader.PropertyToID("_Alpha");

        void Awake()
        {
            deployable = GetComponent<Deployable>();
            deployable.Damaged += OnDamaged;
        }

        void OnEnable()
        {
            // erst nach dem Aufbau aktiv: eigenes Material für die Risse
            if (shield != null) { instance = shield.material; instance.SetFloat(CrackId, 0f); }
        }

        void OnDamaged(DamageInfo info)
        {
            flash = 1f;
            Fx.Spawn("Lichtpixel", info.point, Quaternion.identity, 1f, null, 0.35f);
            Sfx.Play("Schild Treffer", info.point);
            if (instance != null) instance.SetFloat(CrackId, 1f - Mathf.Clamp01(deployable.Health / deployable.maxHealth));
        }

        void Update()
        {
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 4f);
            if (instance != null) instance.SetFloat(AlphaId, 1f + flash * 1.5f);
        }
    }
}
