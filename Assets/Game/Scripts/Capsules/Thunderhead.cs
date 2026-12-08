using UnityEngine;
using Y2555.Audio;
using Y2555.CameraRig;
using Y2555.Core;
using Y2555.Interaction;
using Y2555.Player;
using Y2555.Weapons;

namespace Y2555.Capsules
{
    /// <summary>
    /// THUNDERHEAD: schweres stationäres Maschinengewehr auf Dreibein mit Sitz. E zum Aufsitzen – die Kamera fährt in den Sitz,
    /// beide Hände packen die Griffe. Die Läufe drehen hoch, glühen bei Hitze rot, bei Überhitzung zischt Dampf.
    /// </summary>
    public class Thunderhead : MonoBehaviour, IInteractable
    {
        public Transform yawPivot, pitchPivot, barrels, seatPoint, gripLeft, gripRight, muzzle, ejector;
        public Renderer barrelGlow;
        public Light muzzleLight;
        public float yawRange = 62f, pitchUp = 30f, pitchDown = 14f;
        public float fireRate = 22f;
        public float damage = 24f;
        public float range = 420f;

        public bool Occupied { get; private set; }
        public float Heat { get; private set; }
        public bool Overheated { get; private set; }
        public int ShotsFired { get; private set; }

        /// <summary>Der Sitzpunkt ist der Augpunkt des Schützen; der Körper hängt entsprechend tiefer.</summary>
        const float EyeDrop = 1.68f;
        float spin, cooldown, baseYaw;
        int mountFrame, soundToggle;
        Deployable deployable;
        PlayerMotor motor;
        PlayerArsenal arsenal;
        PlayerHands hands;
        PlayerLegs legs;
        CharacterController controller;
        MaterialPropertyBlock block;
        AudioSource spinLoop;

        public string Icon => "Sitz";
        public Vector3 IconPosition => seatPoint != null ? seatPoint.position - Vector3.up * 0.25f : transform.position + Vector3.up;
        public float Range => 4f;

        void Awake()
        {
            deployable = GetComponent<Deployable>();
            block = new MaterialPropertyBlock();
            if (deployable != null) deployable.Dissolved += () => { if (Occupied) Leave(); };
        }

        void OnEnable() { Interactables.Register(this); GameEvents.PlayerDied += OnPlayerDied; }
        void OnDisable() { Interactables.Unregister(this); GameEvents.PlayerDied -= OnPlayerDied; if (Occupied) Leave(); }

        void OnPlayerDied()
        {
            if (!Occupied) return;
            Leave();
            if (motor != null) motor.Frozen = true;
        }

        public bool CanInteract(GameObject actor) => !Occupied && (deployable == null || deployable.Built && deployable.IsAlive);

        public void Interact(GameObject actor)
        {
            motor = actor.GetComponent<PlayerMotor>();
            arsenal = actor.GetComponent<PlayerArsenal>();
            hands = actor.GetComponentInChildren<PlayerHands>();
            controller = actor.GetComponent<CharacterController>();
            Occupied = true;
            mountFrame = Time.frameCount;
            baseYaw = transform.eulerAngles.y;
            if (motor != null) motor.Frozen = true;
            if (controller != null) controller.enabled = false;
            actor.transform.SetPositionAndRotation(seatPoint.position - Vector3.up * EyeDrop, Quaternion.Euler(0, baseYaw, 0));
            if (arsenal != null) { arsenal.Suppressed = true; arsenal.HandsOverride = true; }
            if (hands != null) { hands.Attach(true, gripRight, 1f); hands.Attach(false, gripLeft, 1f); }
            if (Game.View != null)
            {
                Game.View.Yaw = baseYaw; Game.View.Pitch = 0f;
                Game.View.SetLimits(transform, yawRange, pitchUp, pitchDown);
            }
            legs = actor.GetComponentInChildren<PlayerLegs>();
            if (legs != null) legs.Seated = true;
            if (deployable != null) deployable.InUse = true;
            Sfx.Play2D("Einrasten", 0.8f, 0.9f);
        }

        void Leave()
        {
            Occupied = false;
            if (controller != null) controller.enabled = true;
            if (motor != null)
            {
                Vector3 back = transform.position - transform.forward * 2.2f;
                if (Physics.Raycast(back + Vector3.up * 2f, Vector3.down, out var hit, 6f, Layers.Solid)) back = hit.point;
                motor.Teleport(back + Vector3.up * 0.1f, Game.View != null ? Game.View.Yaw : baseYaw);
                motor.Frozen = false;
            }
            if (arsenal != null) { arsenal.Suppressed = false; arsenal.HandsOverride = false; }
            if (Game.View != null) Game.View.ClearLimits();
            if (legs != null) legs.Seated = false;
            if (deployable != null) deployable.InUse = false;
            if (spinLoop != null) spinLoop.volume = 0f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            bool firing = false;
            if (Occupied)
            {
                var input = Game.Input;
                var view = Game.View;
                if (input != null && view != null)
                {
                    // Waffe folgt dem Blick im begrenzten Schwenkbereich
                    float yaw = Mathf.DeltaAngle(baseYaw, view.Yaw);
                    if (yawPivot != null) yawPivot.localRotation = Quaternion.Euler(0, yaw, 0);
                    if (pitchPivot != null) pitchPivot.localRotation = Quaternion.Euler(-view.Pitch, 0, 0);
                    // der Sitz schwenkt mit dem Drehkranz
                    if (Game.Player != null) Game.Player.transform.SetPositionAndRotation(seatPoint.position - Vector3.up * EyeDrop, Quaternion.Euler(0f, baseYaw + yaw, 0f));

                    bool trigger = input.Fire && !Overheated;
                    spin = Mathf.MoveTowards(spin, trigger ? 1f : 0f, dt * (trigger ? 3.2f : 1.6f));
                    cooldown -= dt;
                    if (trigger && spin > 0.92f)
                    {
                        firing = true;
                        while (cooldown <= 0f) { cooldown += 1f / fireRate; Shoot(view); }
                    }
                    else if (cooldown < 0f) cooldown = 0f;

                    if (input.InteractPressed && Time.frameCount > mountFrame) Leave();
                }
            }
            else spin = Mathf.MoveTowards(spin, 0f, dt * 1.6f);

            if (barrels != null) barrels.Rotate(0, 0, spin * 1900f * dt, Space.Self);
            // Hitze: Läufe glühen, bei Überhitzung zischt Dampf und die Waffe sperrt
            if (!firing) Heat = Mathf.MoveTowards(Heat, 0f, dt * (Overheated ? 0.34f : 0.22f));
            if (Overheated && Heat < 0.3f) Overheated = false;
            if (barrelGlow != null)
            {
                barrelGlow.GetPropertyBlock(block);
                block.SetFloat("_Intensity", Heat * Heat * 10f);
                barrelGlow.SetPropertyBlock(block);
            }
            if (muzzleLight != null && muzzleLight.enabled)
            {
                muzzleLight.intensity = Mathf.MoveTowards(muzzleLight.intensity, 0f, dt * 260f);
                if (muzzleLight.intensity <= 0.01f) muzzleLight.enabled = false;
            }
            if (spin > 0.02f)
            {
                if (spinLoop == null) spinLoop = Sfx.Loop(gameObject, "Geschuetz Lauf", 1f, 1f);
                if (spinLoop != null) { spinLoop.volume = spin * 0.5f; spinLoop.pitch = 0.5f + spin * 0.9f; }
            }
            else if (spinLoop != null) spinLoop.volume = 0f;
        }

        void Shoot(IViewRig view)
        {
            ShotsFired++;
            Heat += 0.011f;
            if (Heat >= 1f)
            {
                Overheated = true;
                Sfx.Play("Zischen", barrels != null ? barrels.position : transform.position);
                Fx.Spawn("Dampfstoss", muzzle.position, muzzle.rotation, 3f, null, 0.8f);
            }
            Vector2 s = Random.insideUnitCircle * 0.75f;
            Vector3 dir = view.Eye.rotation * (Quaternion.Euler(-s.y, s.x, 0f) * Vector3.forward);
            Vector3 origin = view.Eye.position;
            Vector3 end = origin + dir * range;
            var hits = Physics.RaycastAll(origin, dir, range, Layers.Shootable, QueryTriggerInteraction.Ignore);
            float best = range; RaycastHit bestHit = default; bool any = false;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider.transform.IsChildOf(transform)) continue;
                if (hits[i].distance < best) { best = hits[i].distance; bestHit = hits[i]; any = true; }
            }
            if (any)
            {
                end = bestHit.point;
                var target = bestHit.collider.GetComponentInParent<IDamageable>();
                bool robot = bestHit.collider.gameObject.layer == Layers.Robot;
                if (target != null) target.Damage(new DamageInfo { amount = damage, point = end, direction = dir, source = Game.Player, fromPlayer = true, collider = bestHit.collider });
                Fx.Spawn(robot || target != null ? "Treffer Funken" : "Treffer Staub", end, bestHit.normal, 1.5f, 1.3f);
                if (ShotsFired % 3 == 0) Sfx.Play(robot ? "Einschlag Metall" : "Einschlag Stein", end);
            }
            var tracer = Fx.Spawn("Leuchtspur", muzzle.position, Quaternion.identity, 0.3f);
            if (tracer != null) { var t = tracer.GetComponent<Tracer>(); if (t != null) t.Launch(muzzle.position, end); }
            Fx.Spawn("Muendungsfeuer", muzzle.position, muzzle.rotation, 0.3f, muzzle, 1.8f);
            if (ejector != null) Fx.Spawn("Huelse", ejector.position, ejector.rotation, 2.5f, null, 1.5f);
            if (muzzleLight != null) { muzzleLight.enabled = true; muzzleLight.intensity = 22f; }
            if ((soundToggle++ & 1) == 0) Sfx.Play2D("Geschuetz Schuss", 0.75f);
            Robots.PlayerState.LastShot = Time.time;
            GameEvents.RaiseNoise(origin, 180f, Game.Player);
            // wuchtiger Rückstoß
            view.Kick(Random.Range(0.28f, 0.45f), Random.Range(-0.3f, 0.3f));
            view.Shake(0.2f, 0.1f);
        }
    }
}
