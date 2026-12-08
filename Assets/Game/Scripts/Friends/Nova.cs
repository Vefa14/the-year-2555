using UnityEngine;
using Y2555.Audio;
using Y2555.CameraRig;
using Y2555.Core;
using Y2555.Interaction;
using Y2555.Minimap;
using Y2555.Player;
using Y2555.Reputation;
using Y2555.Robots;
using Y2555.Transformation;
using Y2555.Weapons;
using Y2555.World;

namespace Y2555.Friends
{
    /// <summary>
    /// NOVA: schnell, elegant, stolz. Ihr Störsignal hält Abschüsse aus dem Funknetz heraus.
    /// Verwandelt sich in ein Hover-Bike – das Hauptfahrzeug für die riesige Karte, mit Driften und Boost.
    /// </summary>
    public class Nova : Companion, IInteractable
    {
        public bool Ridden => vehicle != null && vehicle.Ridden;
        public bool BikeForm => morph != null && morph.InB;
        public float Speed => vehicle != null ? vehicle.Speed : 0f;

        Transformer morph;
        Vehicles.HoverVehicle vehicle;
        bool called;
        float jamCooldown;

        public string Icon => "Fahrzeug";
        public Vector3 IconPosition => (vehicle != null && vehicle.seat != null ? vehicle.seat.position : transform.position) + Vector3.up * 0.5f;
        public float Range => 4.5f;

        protected override void Awake()
        {
            base.Awake();
            morph = GetComponent<Transformer>();
            beepSound = "Nova Piep";
            greeting = "Steig auf, wenn du mithalten kannst.";
            followDistance = 5f;
            curiosity = 0.6f;
            vehicle = GetComponent<Vehicles.HoverVehicle>();
            if (vehicle != null) vehicle.Dismounted += OnDismounted;
        }

        void OnEnable() { Interactables.Register(this); }
        void OnDisable() { Interactables.Unregister(this); }

        public bool CanInteract(GameObject actor) => Joined && BikeForm && !Ridden && morph != null && !morph.Busy && !Robot.Down;

        public void Interact(GameObject actor) => Mount();

        /// <summary>V: NOVA kommt zum Spieler und wird zum Bike.</summary>
        public void Call()
        {
            if (!Joined || Ridden || Robot.Down) return;
            if (BikeForm) { called = false; morph.SetForm(false); return; }
            called = true;
            Robot.Beep(beepSound, 1.2f);
        }

        protected override bool Fight()
        {
            if (Ridden || BikeForm || called) return false;
            // Störsignal: solange es aktiv ist, verbreiten sich Abschüsse nicht im Netzwerk
            jamCooldown -= Time.deltaTime;
            var net = RobotNetwork.Instance;
            var e = FindEnemy(engageRange);
            if (e != null && net != null && jamCooldown <= 0f)
            {
                jamCooldown = 34f;
                net.jamUntil = Time.time + 22f;
                net.jamCenter = Game.PlayerPosition;
                Fx.Spawn("Signalring", Robot.Center, Quaternion.LookRotation(Vector3.up), 1f, null, 1.6f);
                Robot.Beep(beepSound, 0.8f);
            }
            if (net != null && Time.time < net.jamUntil) net.jamCenter = Game.PlayerPosition;
            return base.Fight();
        }

        protected override void Update()
        {
            if (Ridden) return;
            busy = BikeForm || (morph != null && morph.Busy) || called;
            base.Update();
            if (!Joined || Game.Player == null || Robot.Down) return;

            if (called && !BikeForm && morph != null && !morph.Busy)
            {
                float d = Vector3.Distance(transform.position, Game.PlayerPosition);
                if (d > 4.5f) Motor.MoveTo(Game.PlayerPosition + Game.Player.transform.right * 2.2f, 1.6f, 1.5f);
                else
                {
                    Motor.Stop();
                    morph.SetForm(true);
                    called = false;
                }
            }
            if (BikeForm)
            {
                // wartet schwebend auf den Fahrer
                Motor.Stop();
                // der Spieler ist weitergezogen: zurückverwandeln und folgen
                if (Vector3.Distance(transform.position, Game.PlayerPosition) > 45f && morph != null && !morph.Busy) morph.SetForm(false);
            }
            if (vehicle != null) vehicle.SetThrust(BikeForm ? 0.25f : 0f);
        }

        // ------------------------------------------------------------------ Fahren

        void Mount()
        {
            if (vehicle == null) return;
            Motor.enabled = false;
            vehicle.Mount();
        }

        void OnDismounted()
        {
            Motor.enabled = true;
            Motor.Warp(transform.position, transform.eulerAngles.y);
        }
    }
}
