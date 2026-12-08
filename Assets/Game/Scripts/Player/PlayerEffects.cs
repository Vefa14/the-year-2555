using UnityEngine;
using Y2555.Audio;
using Y2555.Core;

namespace Y2555.Player
{
    /// <summary>Klang und Effekte der Bewegung: Schritte, Düsen, Landungen, Rutschen.</summary>
    public class PlayerEffects : MonoBehaviour
    {
        PlayerMotor motor;
        AudioSource slideLoop;
        float slideVolume;

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            motor.Jetted += OnJet;
            motor.Landed += OnLand;
            motor.Stepped += OnStep;
        }

        void OnJet()
        {
            Sfx.Play2D("Duese");
            Fx.Spawn("Duesenstoss", transform.position + Vector3.up * 0.1f, Quaternion.LookRotation(Vector3.down), 1.5f);
        }

        void OnLand(float impact)
        {
            if (impact < 3f) return;
            Sfx.Play2D("Landung", Mathf.Clamp01(impact / 14f));
            if (impact > 9f) Fx.Spawn("Treffer Staub", transform.position + Vector3.up * 0.05f, Vector3.up, 2f, Mathf.Clamp(impact / 8f, 1f, 3f));
            GameEvents.RaiseNoise(transform.position, Mathf.Clamp(impact * 2f, 6f, 40f), gameObject);
        }

        void OnStep()
        {
            bool metal = false;
            if (Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out var hit, 0.8f, Layers.Solid, QueryTriggerInteraction.Ignore))
                metal = !(hit.collider is TerrainCollider);
            Sfx.Play2D(metal ? "Schritt Metall" : "Schritt", motor.Sprinting ? 1f : 0.75f);
        }

        void Update()
        {
            float target = motor.Sliding ? 1f : 0f;
            slideVolume = Mathf.MoveTowards(slideVolume, target, Time.deltaTime * 6f);
            if (target > 0f && slideLoop == null)
            {
                slideLoop = Sfx.Loop(gameObject, "Rutschen", 1f, 0f);
                if (slideLoop != null) slideLoop.loop = false;
            }
            if (slideLoop != null)
            {
                if (motor.Sliding && !slideLoop.isPlaying) slideLoop.Play();
                slideLoop.volume = slideVolume * 0.5f;
            }
        }
    }
}
