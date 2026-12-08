using UnityEngine;
using Y2555.Core;
using Y2555.Interaction;

namespace Y2555.Home
{
    /// <summary>Eines der beiden Zeichen am Bett: so viele Stunden wird geschlafen.</summary>
    public class SleepOption : MonoBehaviour, IInteractable
    {
        public Bed bed;
        public float hours = 8f;
        public string icon = "Morgen";

        public string Icon => icon;
        public Vector3 IconPosition => transform.position;
        public float Range => 3.2f;
        public bool CanInteract(GameObject actor) => bed != null && bed.CanSleep(actor);
        public void Interact(GameObject actor) { if (bed != null) bed.Sleep(actor, hours); }

        void OnEnable() => Interactables.Register(this);
        void OnDisable() => Interactables.Unregister(this);
    }
}
