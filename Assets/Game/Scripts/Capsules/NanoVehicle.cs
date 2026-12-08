using UnityEngine;
using Y2555.Core;
using Y2555.Interaction;
using Y2555.Vehicles;

namespace Y2555.Capsules
{
    /// <summary>Das Fahrzeug aus der Nano-Kapsel: E zum Einsteigen, solange es besteht.</summary>
    [RequireComponent(typeof(HoverVehicle))]
    public class NanoVehicle : MonoBehaviour, IInteractable
    {
        HoverVehicle vehicle;
        Deployable deployable;

        public string Icon => "Fahrzeug";
        public Vector3 IconPosition => transform.position + Vector3.up * 1.5f;
        public float Range => 4.5f;

        void Awake()
        {
            vehicle = GetComponent<HoverVehicle>();
            deployable = GetComponent<Deployable>();
            if (deployable != null) deployable.Dissolved += () => { if (vehicle.Ridden) vehicle.Dismount(); };
        }

        void OnEnable() { Interactables.Register(this); vehicle.SetThrust(0.02f); }
        void OnDisable() { Interactables.Unregister(this); }

        public bool CanInteract(GameObject actor) => !vehicle.Ridden && (deployable == null || deployable.Built && deployable.IsAlive);
        public void Interact(GameObject actor) => vehicle.Mount();

        void Update()
        {
            if (deployable != null) deployable.InUse = vehicle.Ridden;
        }
    }
}
