using UnityEngine;
using Y2555.Audio;
using Y2555.Core;
using Y2555.Interaction;
using Y2555.Minimap;

namespace Y2555.Capsules
{
    /// <summary>Eine Kapsel in der Welt: cyan glimmend (die Nano-Kapsel sieht aus wie ein Stein). E hebt sie auf.</summary>
    public class CapsulePickup : MonoBehaviour, IInteractable
    {
        public CapsuleKind kind;
        public Transform visual;

        public string Icon => "Kapsel";
        public Vector3 IconPosition => transform.position + Vector3.up * 0.35f;
        public float Range => 3.2f;

        float phase;

        void OnEnable()
        {
            Interactables.Register(this);
            phase = Random.value * 10f;
            var m = GetComponent<MapMarker>();
            if (m == null) MapMarker.Add(gameObject, MarkerKind.Capsule, kind != CapsuleKind.Nano);
        }

        void OnDisable() { Interactables.Unregister(this); }

        void Update()
        {
            if (visual == null || kind == CapsuleKind.Nano) return;
            phase += Time.deltaTime;
            visual.localPosition = new Vector3(0, 0.12f + Mathf.Sin(phase * 1.6f) * 0.03f, 0);
            visual.Rotate(0, 40f * Time.deltaTime, 0, Space.World);
        }

        public bool CanInteract(GameObject actor)
        {
            var bag = actor.GetComponent<PlayerCapsules>();
            return bag != null && bag.CanCarry;
        }

        public void Interact(GameObject actor)
        {
            var bag = actor.GetComponent<PlayerCapsules>();
            if (bag == null || !bag.Add(kind)) return;
            Sfx.Play2D("Kapsel nehmen");
            Fx.Spawn("Lichtpixel", transform.position + Vector3.up * 0.2f, Quaternion.identity, 1.5f, null, 0.4f);
            Destroy(gameObject);
        }
    }
}
