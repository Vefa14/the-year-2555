using UnityEngine;
using Y2555.Audio;
using Y2555.CameraRig;
using Y2555.Core;
using Y2555.Interaction;
using Y2555.Minimap;
using Y2555.Player;
using Y2555.Robots;
using Y2555.Weapons;
using Y2555.World;

namespace Y2555.Vehicles
{
    /// <summary>
    /// Die Drohne des Spielers: einsitziger Schwebeflieger mit vier Hubringen. Geflogen wird aus der Kanzel in Ego-Sicht:
    /// die Nase folgt dem Blick, Schub über Vor/Zurück/Seite, Steigen und Sinken, Nachbrenner. Das Flugbild lebt von Masse:
    /// Schub baut sich auf, die Maschine legt sich in die Kurve, driftet nach, federt über dem Boden und setzt weich auf.
    /// Bewaffnung: Zwillings-MG, Rotorkanone, schwere Kanone, Impulslaser (Einzelschüsse) und zielsuchende Kleinraketen.
    /// </summary>
    public class Drone : MonoBehaviour, IInteractable, IDamageable
    {
        public static Drone Instance { get; private set; }

        [Header("Kanzel")]
        public Transform seat;
        public Transform gripLeft, gripRight;
        public Transform stick, throttle;
        public Transform canopy;
        public float eyeHeight = 0.78f;
        [Header("Antrieb")]
        public Transform[] nacelles;
        public Transform[] rotors;
        public Renderer[] rings;
        public Transform[] gear;
        public float cruiseSpeed = 42f;
        public float boostSpeed = 78f;
        public float climbSpeed = 17f;
        public float thrust = 26f;
        public float turnRate = 115f;
        public float hoverHeight = 1.18f;
        [Header("Waffen")]
        public Transform[] twinMuzzles;
        public Transform rotaryBarrels, rotaryMuzzle, heavyMuzzle, laserMuzzle;
        public Transform[] missileCells;
        public Renderer[] weaponLamps;
        public Light muzzleLight;
        public DroneRadio radio;

        public bool Ridden { get; private set; }
        public bool Landed { get; private set; } = true;
        public Vector3 Velocity => velocity;
        public int Weapon { get; private set; }
        public int MissilesLeft => Mathf.FloorToInt(missiles);
        public Transform Locked { get; private set; }
        public float HeightAboveGround { get; private set; }
        public int ShotsFired { get; private set; }
        public int MissilesFired { get; private set; }

        // IInteractable
        public string Icon => "Drohne";
        public Vector3 IconPosition => transform.position + transform.up * 1.5f;
        public float Range => 5.5f;
        public bool CanInteract(GameObject actor) => !Ridden;
        public void Interact(GameObject actor) => Mount();
        // IDamageable: Treffer auf die Hülle erreichen den Piloten nur gedämpft
        public bool IsAlive => true;

        /// <summary>Auf wen die letzte Rakete angesetzt wurde (für Probeläufe).</summary>
        public Transform LastMissileTarget { get; private set; }
        Robot lockedRobot;
        Vector3 velocity;
        float heading, pitch, roll, yawRate, spool, lift, boostHeat, canopyOpen = 1f, gearDown = 1f, wobble;
        float[] cool = new float[5];
        float rotarySpin, rotaryRate, missiles = 6f, lockTime, shake;
        int twinSide, cell, mountFrame;
        AudioSource engine, wind, rotaryLoop;
        PlayerMotor playerMotor; PlayerArsenal arsenal; PlayerHands hands; PlayerLegs legs; CharacterController playerController; PlayerHealth health;
        Vector3 nacelleRest0;
        Quaternion[] nacelleRest, gearRest;
        Vector3 canopyRest;
        MaterialPropertyBlock block;
        static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        readonly RaycastHit[] hits = new RaycastHit[8];

        void Awake()
        {
            Instance = this;
            heading = transform.eulerAngles.y;
            nacelleRest = Rest(nacelles); gearRest = Rest(gear);
            if (canopy != null) canopyRest = canopy.localPosition;
            block = new MaterialPropertyBlock();
        }

        void OnEnable() => Interactables.Register(this);
        void OnDisable() { Interactables.Unregister(this); if (Instance == this) Instance = null; }

        static Quaternion[] Rest(Transform[] list)
        {
            if (list == null) return null;
            var r = new Quaternion[list.Length];
            for (int i = 0; i < list.Length; i++) r[i] = list[i] != null ? list[i].localRotation : Quaternion.identity;
            return r;
        }

        public void Damage(DamageInfo info)
        {
            if (!Ridden || info.fromPlayer || health == null) return;
            info.amount *= 0.3f;
            health.Damage(info);
            shake = Mathf.Min(1f, shake + 0.3f);
        }

        // ------------------------------------------------------------------ Ein- und Aussteigen

        public void Mount()
        {
            var player = Game.Player;
            if (player == null || Ridden) return;
            playerMotor = player.GetComponent<PlayerMotor>();
            arsenal = player.GetComponent<PlayerArsenal>();
            hands = player.GetComponentInChildren<PlayerHands>();
            legs = player.GetComponentInChildren<PlayerLegs>();
            playerController = player.GetComponent<CharacterController>();
            health = player.GetComponent<PlayerHealth>();
            Ridden = true;
            mountFrame = Time.frameCount;
            if (playerMotor != null) playerMotor.Frozen = true;
            if (playerController != null) playerController.enabled = false;
            // die Arme bleiben unten: in der Kanzel soll nichts den Blick verstellen
            if (arsenal != null) arsenal.Suppressed = true;
            heading = transform.eulerAngles.y;
            if (Game.View != null) { Game.View.Yaw = heading; Game.View.Pitch = 0f; Game.View.SetLimits(transform, 150f, 72f, 62f); }
            if (legs != null) legs.Seated = true;
            SeatPlayer();
            if (MinimapUI.Instance != null) MinimapUI.Instance.Riding = true;
            if (engine == null) engine = Sfx.Loop(gameObject, "Drohne Triebwerk", 0f, 0f);
            if (wind == null) wind = Sfx.Loop(gameObject, "Drohne Fahrtwind", 0f, 0f);
            Sfx.Play2D("Drohne Start", 0.8f);
            if (radio != null) radio.PowerOn();
        }

        public void Dismount()
        {
            if (!Ridden) return;
            Ridden = false;
            Vector3 side = transform.position - transform.right * 2.6f;
            RobotMotor.SampleGround(side, out float gy, out _);
            if (playerController != null) playerController.enabled = true;
            if (playerMotor != null) { playerMotor.Teleport(new Vector3(side.x, gy + 0.1f, side.z), Game.View != null ? Game.View.Yaw : heading); playerMotor.Frozen = false; }
            if (arsenal != null) arsenal.Suppressed = false;
            if (Game.View != null) { Game.View.ClearLimits(); Game.View.SetZoom(1f); }
            if (Game.View is FirstPersonRig rig) { rig.extraOffset = Vector3.zero; rig.extraRoll = 0f; }
            if (legs != null) legs.Seated = false;
            if (MinimapUI.Instance != null) MinimapUI.Instance.Riding = false;
            Sfx.Play2D("Drohne Aus", 0.7f);
            if (radio != null) radio.PowerOff();
            if (rotaryLoop != null) rotaryLoop.volume = 0f;
        }

        void SeatPlayer()
        {
            if (seat == null || Game.Player == null) return;
            float stand = Game.View is FirstPersonRig rig ? rig.standHeight : 1.68f;
            Game.Player.transform.SetPositionAndRotation(seat.position + transform.up * eyeHeight - Vector3.up * stand, Quaternion.Euler(0f, heading, 0f));
        }

        // ------------------------------------------------------------------ Flug

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            var input = Ridden ? Game.Input : null;
            bool active = input != null && input.Enabled;
            Vector2 move = active ? input.Move : Vector2.zero;
            bool up = active && input.JumpHeld, down = active && input.Crouch, boost = active && input.Sprint && move.y > 0.1f;

            Vector3 pos = transform.position;
            float ground = GroundBelow(pos, out Vector3 groundNormal);
            HeightAboveGround = pos.y - ground;

            // Starten und Landen: am Boden ruht die Maschine auf den Kufen, Steigen hebt ab, Sinken bei wenig Fahrt setzt auf
            if (Landed)
            {
                if (Ridden && up) { Landed = false; Sfx.Play("Drohne Abheben", pos, 0.9f); }
            }
            else if (HeightAboveGround < hoverHeight + 0.5f && velocity.magnitude < 5f && (down || !Ridden))
            {
                Landed = true;
                Sfx.Play("Drohne Aufsetzen", pos, 0.8f);
                Fx.Spawn("Staubstoss", new Vector3(pos.x, ground + 0.1f, pos.z), Vector3.up, 3f, 1.6f);
                if (Ridden && Game.View != null) Game.View.Shake(0.12f, 0.25f);
            }

            // Triebwerke laufen an und aus; der Schub folgt träge
            float wantSpool = Ridden ? (Landed ? 0.28f : 1f) : (Landed ? 0f : 0.7f);
            spool = Mathf.MoveTowards(spool, wantSpool, dt * (wantSpool > spool ? 0.9f : 0.5f));
            canopyOpen = Mathf.MoveTowards(canopyOpen, Ridden ? 0f : (Landed ? 1f : 0f), dt * 1.6f);
            gearDown = Mathf.MoveTowards(gearDown, Landed || HeightAboveGround < 4f ? 1f : 0f, dt * 1.4f);

            float wantYawRate = 0f, wantPitch = 0f, wantRoll = 0f;
            if (Landed)
            {
                velocity = Vector3.MoveTowards(velocity, Vector3.zero, dt * 30f);
                pos.y = Mathf.MoveTowards(pos.y, ground + hoverHeight - 0.32f * Mathf.SmoothStep(0f, 1f, 1f - spool * 0.5f), dt * 2.2f);
                Vector3 flatN = Vector3.Slerp(Vector3.up, groundNormal, 0.9f);
                wantPitch = Mathf.Asin(Mathf.Clamp(Vector3.Dot(Quaternion.Euler(0, heading, 0) * Vector3.forward, flatN), -0.4f, 0.4f)) * -Mathf.Rad2Deg;
                wantRoll = Mathf.Asin(Mathf.Clamp(Vector3.Dot(Quaternion.Euler(0, heading, 0) * Vector3.right, flatN), -0.4f, 0.4f)) * Mathf.Rad2Deg;
            }
            else
            {
                // die Nase folgt dem Blick: Gieren begrenzt, Nicken nur ein Stück weit
                float viewYaw = active && Game.View != null ? Game.View.Yaw : heading;
                float viewPitch = active && Game.View != null ? Game.View.Pitch : 0f;
                float yawErr = Mathf.DeltaAngle(heading, viewYaw);
                wantYawRate = Mathf.Clamp(yawErr * 3.2f, -turnRate, turnRate);
                Quaternion flat = Quaternion.Euler(0, heading, 0);
                Vector3 fwd = flat * Vector3.forward, right = flat * Vector3.right;
                float maxSpeed = boost ? boostSpeed : cruiseSpeed;
                // Steigen und Sinken: Tasten, dazu der Blick – wer mit Fahrt nach oben schaut, steigt
                float speedFwd = Vector3.Dot(velocity, fwd);
                float aimClimb = Mathf.Sin(viewPitch * Mathf.Deg2Rad) * Mathf.Clamp(speedFwd, 0f, maxSpeed) * 0.85f;
                float wantClimb = (up ? climbSpeed : 0f) - (down ? climbSpeed * 1.15f : 0f) + aimClimb;
                Vector3 want = fwd * (move.y * maxSpeed * (move.y < 0f ? 0.45f : 1f)) + right * (move.x * cruiseSpeed * 0.55f) + Vector3.up * wantClimb;

                // Schub mit begrenzter Kraft; Luftwiderstand quer stärker als längs – die Maschine schneidet durch die Kurve und driftet nach
                Vector3 local = Quaternion.Inverse(flat) * velocity;
                Vector3 wantLocal = Quaternion.Inverse(flat) * want;
                float power = thrust * spool * (boost ? 1.7f : 1f);
                Vector3 accel = new Vector3(
                    Mathf.Clamp((wantLocal.x - local.x) * 2.2f, -power * 0.8f, power * 0.8f),
                    Mathf.Clamp((wantLocal.y - local.y) * 3.0f, -power * 0.9f, power * 1.1f),
                    Mathf.Clamp((wantLocal.z - local.z) * 1.5f, -power * 0.75f, power));
                local += accel * dt;
                // Wind schüttelt leicht, im Tiefflug trägt das Luftpolster
                float gust = Atmosphere.Instance != null ? Atmosphere.Instance.windStrength : 0.3f;
                wobble += dt;
                local += new Vector3(Mathf.PerlinNoise(wobble * 0.7f, 3f) - 0.5f, Mathf.PerlinNoise(wobble * 0.9f, 9f) - 0.5f, 0f) * (gust * 1.6f + local.magnitude * 0.012f) * dt * 6f;
                velocity = flat * local;
                float cushion = Mathf.Clamp01(1f - (HeightAboveGround - hoverHeight) / 2.6f);
                if (cushion > 0f && velocity.y < 0f) velocity.y *= 1f - cushion * Mathf.Min(1f, dt * 9f);
                if (HeightAboveGround < hoverHeight + 0.25f && !down) velocity.y = Mathf.Max(velocity.y, (hoverHeight + 0.25f - HeightAboveGround) * 5f);

                // Lage: in die Kurve legen, beim Beschleunigen die Nase senken, dem Blick nachnicken
                wantRoll = Mathf.Clamp(-yawRate * 0.42f * Mathf.Clamp01(velocity.magnitude / 14f) - accel.x * 1.3f - local.x * 0.35f, -62f, 62f);
                wantPitch = Mathf.Clamp(accel.z * 0.75f + local.z * 0.12f - velocity.y * 0.5f, -34f, 30f);

                pos = Collide(pos, velocity * dt, ground);
                boostHeat = Mathf.MoveTowards(boostHeat, boost ? 1f : 0f, dt * (boost ? 1.4f : 0.8f));
                // Weltgrenze
                float lim = WorldMap.Half - 30f;
                pos.x = Mathf.Clamp(pos.x, -lim, lim); pos.z = Mathf.Clamp(pos.z, -lim, lim);
                pos.y = Mathf.Min(pos.y, 620f);
            }

            // Drehung: träge Gierrate, gefederte Lage
            yawRate = Mathf.Lerp(yawRate, wantYawRate, 1f - Mathf.Exp(-5.5f * dt));
            heading += yawRate * dt;
            pitch = Mathf.Lerp(pitch, wantPitch, 1f - Mathf.Exp(-4.2f * dt));
            roll = Mathf.Lerp(roll, wantRoll, 1f - Mathf.Exp(-3.6f * dt));
            float bob = Landed ? 0f : Mathf.Sin(Time.time * 1.7f) * 0.05f + Mathf.Sin(Time.time * 2.9f + 1f) * 0.02f;
            shake = Mathf.MoveTowards(shake, 0f, dt * 2.5f);
            transform.SetPositionAndRotation(pos + Vector3.up * bob * dt * 6f, Quaternion.Euler(0, heading, 0) * Quaternion.Euler(pitch, 0, -roll));

            Animate(dt, move, up, down, boost);
            if (Ridden)
            {
                Weapons(dt, input, active);
                // Aussteigen: nur am Boden – sonst erst weich aufsetzen
                if (active && input.InteractPressed && Time.frameCount > mountFrame + 2)
                {
                    if (Landed) Dismount();
                    else if (HeightAboveGround < 6f && velocity.magnitude < 8f) { Landed = true; Sfx.Play("Drohne Aufsetzen", pos, 0.8f); }
                }
                GameEvents.RaiseNoise(pos, Landed ? 12f : 60f + velocity.magnitude, Game.Player);
            }
        }

        void LateUpdate()
        {
            if (!Ridden) return;
            if (playerMotor != null) playerMotor.Frozen = true;
            SeatPlayer();
            if (Game.View is FirstPersonRig rig)
            {
                rig.extraRoll = -roll * 0.55f;
                float speedFrac = Mathf.Clamp01(velocity.magnitude / boostSpeed);
                Game.View.SetZoom(1f + speedFrac * 0.1f + boostHeat * 0.06f);
                float rattle = (boostHeat * 0.012f + shake * 0.03f + speedFrac * 0.004f);
                rig.extraOffset = new Vector3(Mathf.PerlinNoise(Time.time * 31f, 1f) - 0.5f, Mathf.PerlinNoise(Time.time * 27f, 5f) - 0.5f, 0f) * rattle;
            }
        }

        float GroundBelow(Vector3 pos, out Vector3 normal)
        {
            float gy = Mathf.Max(WorldMap.Height(pos.x, pos.z), WorldMap.SeaLevel);
            normal = WorldMap.Normal(pos.x, pos.z);
            if (Physics.SphereCast(pos + Vector3.up * 1.5f, 0.9f, Vector3.down, out var hit, 80f, Layers.Sight, QueryTriggerInteraction.Ignore) && hit.point.y > gy)
            { gy = hit.point.y; normal = hit.normal; }
            return gy;
        }

        /// <summary>Bewegt die Maschine und lässt sie an Hindernissen entlanggleiten statt hindurchzufliegen.</summary>
        Vector3 Collide(Vector3 pos, Vector3 step, float ground)
        {
            const float radius = 1.7f;
            float dist = step.magnitude;
            if (dist > 1e-4f)
            {
                Vector3 dir = step / dist;
                if (Physics.SphereCast(pos + Vector3.up * 0.5f, radius, dir, out var hit, dist + 0.2f, Layers.Sight, QueryTriggerInteraction.Ignore))
                {
                    float speed = velocity.magnitude;
                    float into = Vector3.Dot(velocity, -hit.normal);
                    // abgleiten: der Anteil in die Wand geht verloren, ein wenig federt zurück
                    velocity += hit.normal * into * 1.25f;
                    velocity *= 0.92f;
                    step = dir * Mathf.Max(hit.distance - 0.2f, 0f) + Vector3.ProjectOnPlane(step, hit.normal) * 0.6f;
                    if (into > 6f)
                    {
                        Fx.Spawn("Treffer Funken", hit.point, hit.normal, 1.5f);
                        Sfx.Play("Einschlag Metall", hit.point, Mathf.Clamp01(into / 25f));
                        if (Ridden && Game.View != null) Game.View.Shake(Mathf.Clamp01(into / 40f) * 0.8f, 0.3f);
                        shake = 1f;
                        if (Ridden && health != null && into > 18f) health.Damage(new DamageInfo { amount = (into - 18f) * 0.8f, point = hit.point, direction = -hit.normal, source = gameObject });
                    }
                    _ = speed;
                }
            }
            pos += step;
            float min = ground + hoverHeight - 0.2f;
            if (pos.y < min) { pos.y = min; if (velocity.y < 0f) velocity.y = 0f; }
            return pos;
        }

        void Animate(float dt, Vector2 move, bool up, bool down, bool boost)
        {
            float t = Time.time;
            lift = Mathf.Lerp(lift, spool * (0.55f + (up ? 0.45f : 0f) + Mathf.Abs(move.y) * 0.25f + (boost ? 0.3f : 0f)), 1f - Mathf.Exp(-4f * dt));
            // Hubringe schwenken mit dem Schub, die Läufer drehen, die Ringe glühen
            if (nacelles != null)
                for (int i = 0; i < nacelles.Length; i++)
                {
                    if (nacelles[i] == null) continue;
                    bool front = nacelles[i].localPosition.z > 0f;
                    float tilt = Mathf.Clamp(move.y * 26f + (boost ? 18f : 0f) - pitch * 0.5f, -30f, 48f) * (Landed ? 0f : 1f);
                    float twist = Mathf.Clamp(yawRate * 0.12f, -14f, 14f) * (front ? 1f : -1f);
                    nacelles[i].localRotation = Quaternion.Slerp(nacelles[i].localRotation, nacelleRest[i] * Quaternion.Euler(tilt, 0f, twist), 1f - Mathf.Exp(-6f * dt));
                }
            if (rotors != null)
                for (int i = 0; i < rotors.Length; i++)
                    if (rotors[i] != null) rotors[i].Rotate(0f, (i % 2 == 0 ? 1f : -1f) * (220f + lift * 2600f) * spool * dt, 0f, Space.Self);
            if (rings != null)
            {
                block.SetFloat(IntensityId, 0.15f + lift * 2.4f + boostHeat * 2.2f);
                foreach (var r in rings) if (r != null) r.SetPropertyBlock(block);
            }
            if (gear != null)
                for (int i = 0; i < gear.Length; i++)
                    if (gear[i] != null) gear[i].localRotation = gearRest[i] * Quaternion.Euler((1f - gearDown) * (gear[i].localPosition.z > 0f ? -72f : 72f), 0f, 0f);
            if (canopy != null) canopy.localPosition = canopyRest + new Vector3(0f, canopyOpen * 0.5f, -canopyOpen * 1.15f);
            if (stick != null) stick.localRotation = Quaternion.Slerp(stick.localRotation, Quaternion.Euler(move.y * 14f - pitch * 0.2f, 0f, -move.x * 14f - yawRate * 0.08f), 1f - Mathf.Exp(-10f * dt));
            if (throttle != null) throttle.localRotation = Quaternion.Slerp(throttle.localRotation, Quaternion.Euler(-28f + spool * 30f + (boost ? 22f : 0f) + (up ? 8f : 0f), 0f, 0f), 1f - Mathf.Exp(-8f * dt));

            float speed = velocity.magnitude;
            if (engine != null)
            {
                engine.volume = Mathf.Lerp(engine.volume, spool * (Ridden ? 0.55f : 0.3f) + lift * 0.25f, dt * 4f);
                engine.pitch = 0.62f + spool * 0.36f + lift * 0.28f + speed / boostSpeed * 0.22f + boostHeat * 0.18f + Mathf.Sin(t * 5f) * 0.008f;
            }
            if (wind != null)
            {
                wind.volume = Mathf.Lerp(wind.volume, Ridden ? Mathf.Clamp01(speed / cruiseSpeed) * 0.6f : 0f, dt * 3f);
                wind.pitch = 0.7f + speed / boostSpeed * 0.8f;
            }
            // Staubfahne im Tiefflug
            if (!Landed && HeightAboveGround < 5f && spool > 0.5f && Time.frameCount % 9 == 0)
                Fx.Spawn("Staubstoss", new Vector3(transform.position.x, transform.position.y - HeightAboveGround + 0.1f, transform.position.z), Vector3.up, 2.5f, 0.9f + lift * 0.6f);
            if (muzzleLight != null && muzzleLight.enabled) { muzzleLight.intensity -= dt * 320f; if (muzzleLight.intensity <= 0f) muzzleLight.enabled = false; }
        }

        // ------------------------------------------------------------------ Waffen

        /// <summary>Wohin die Mitte des Blicks zeigt (dorthin laufen alle Schüsse zusammen).</summary>
        Vector3 AimPoint(out Vector3 origin, out Vector3 dir)
        {
            origin = Game.View != null ? Game.View.Eye.position : transform.position;
            dir = Game.View != null ? Game.View.Eye.forward : transform.forward;
            if (Physics.Raycast(origin + dir * 4.5f, dir, out var hit, 900f, Layers.Shootable, QueryTriggerInteraction.Ignore)) return hit.point;
            return origin + dir * 900f;
        }

        void Weapons(float dt, IPlayerInput input, bool active)
        {
            for (int i = 0; i < cool.Length; i++) cool[i] -= dt;
            missiles = Mathf.Min(6f, missiles + dt / 4.5f);
            if (active)
            {
                if (input.SlotPressed >= 1 && input.SlotPressed <= 5) Select(input.SlotPressed - 1);
                else if (input.Scroll > 0.01f) Select((Weapon + 4) % 5);
                else if (input.Scroll < -0.01f) Select((Weapon + 1) % 5);
            }
            bool fire = active && input.Fire, press = active && input.FirePressed;
            Vector3 aim = AimPoint(out Vector3 eye, out Vector3 look);

            // Rotorkanone: läuft an und aus
            rotaryRate = Mathf.MoveTowards(rotaryRate, Weapon == 1 && fire ? 1f : 0f, dt * (Weapon == 1 && fire ? 2.2f : 1.3f));
            rotarySpin += rotaryRate * 2400f * dt;
            if (rotaryBarrels != null) rotaryBarrels.localRotation = Quaternion.Euler(0, 0, rotarySpin);
            if (rotaryRate > 0.02f && rotaryLoop == null) rotaryLoop = Sfx.Loop(gameObject, "Drohne Rotorlauf", 0f, 0f);
            if (rotaryLoop != null) { rotaryLoop.volume = rotaryRate * 0.35f; rotaryLoop.pitch = 0.5f + rotaryRate * 0.9f; }

            // Zielerfassung der Raketen: der Roboter, der der Blickmitte am nächsten steht
            Transform best = null; float bestAngle = 13f;
            if (Weapon == 4)
            {
                foreach (var robot in Robot.All)
                {
                    if (robot == null || !robot.IsAlive || robot.isAnimal) continue;
                    Vector3 to = robot.transform.position + Vector3.up * robot.eyeHeight * 0.6f - eye;
                    float d = to.magnitude;
                    if (d > 650f || d < 6f) continue;
                    float ang = Vector3.Angle(look, to);
                    // die Sucher sehen durch Laub und Geäst: erfasst wird, was nahe der Blickmitte steht
                    if (ang < bestAngle) { bestAngle = ang; best = robot.transform; }
                }
            }
            // einmal erfasst, bleibt ein Ziel erfasst, solange es im weiten Sucherkegel steht – erst ein deutlich mittigeres löst es ab
            if (Weapon == 4 && Locked != null && lockedRobot != null && lockedRobot.IsAlive)
            {
                Vector3 toLocked = Locked.position + Vector3.up * lockedRobot.eyeHeight * 0.6f - eye;
                float lockedAngle = Vector3.Angle(look, toLocked);
                if (lockedAngle < 22f && toLocked.magnitude < 700f && (best == null || best == Locked || bestAngle > lockedAngle - 6f)) best = Locked;
            }
            if (best != Locked)
            {
                Locked = best; lockTime = 0f;
                lockedRobot = best != null ? best.GetComponent<Robot>() : null;
                if (best != null) Sfx.Play2D("Zielton", 0.5f);
            }
            if (Locked != null) lockTime += dt;

            switch (Weapon)
            {
                case 0:
                    if (fire && cool[0] <= 0f && twinMuzzles != null && twinMuzzles.Length > 0)
                    {
                        cool[0] = 1f / 15f;
                        var m = twinMuzzles[twinSide++ % twinMuzzles.Length];
                        Shot(m, aim, 11f, 0.3f, false);
                        Sfx.Play2D("Drohne MG", 0.5f, Random.Range(0.96f, 1.04f));
                        Kick(0.08f);
                    }
                    break;
                case 1:
                    if (fire && rotaryRate > 0.6f && cool[1] <= 0f)
                    {
                        cool[1] = 1f / Mathf.Lerp(14f, 34f, rotaryRate);
                        Shot(rotaryMuzzle, aim, 8f, 0.85f, false);
                        Sfx.Play2D("Drohne Rotor", 0.42f, Random.Range(0.95f, 1.05f));
                        Kick(0.05f);
                    }
                    break;
                case 2:
                    if (fire && cool[2] <= 0f)
                    {
                        cool[2] = 0.3f;
                        Shot(heavyMuzzle, aim, 70f, 0.2f, true);
                        Sfx.Play2D("Drohne Kanone", 0.85f, Random.Range(0.95f, 1.03f));
                        Kick(0.5f);
                        velocity -= transform.forward * 0.6f;
                    }
                    break;
                case 3:
                    // Impulslaser: jeder Druck ein einzelner Schuss
                    if (press && cool[3] <= 0f)
                    {
                        cool[3] = 0.16f;
                        Bolt(laserMuzzle, aim);
                        Sfx.Play2D("Drohne Laser", 0.7f, Random.Range(0.97f, 1.05f));
                        Kick(0.16f);
                    }
                    break;
                case 4:
                    if (press && cool[4] <= 0f && missiles >= 1f)
                    {
                        cool[4] = 0.28f;
                        missiles -= 1f;
                        Launch(aim);
                    }
                    else if (press && missiles < 1f) Sfx.Play2D("Waffe leer", 0.6f);
                    break;
            }
            Lamps();
        }

        void Select(int index)
        {
            if (index == Weapon) return;
            Weapon = index;
            Sfx.Play2D("Drohne Waffenwahl", 0.6f, 0.9f + index * 0.06f);
        }

        void Kick(float amount)
        {
            if (Game.View != null) { Game.View.Kick(amount * 0.9f, Random.Range(-amount, amount) * 0.5f); Game.View.Shake(amount * 0.12f, 0.1f); }
        }

        void Flash(Transform muzzle, float intensity)
        {
            if (muzzle == null) return;
            Fx.Spawn("Muendungsfeuer", muzzle.position, muzzle.rotation, 0.3f, muzzle);
            if (muzzleLight != null) { muzzleLight.transform.position = muzzle.position; muzzleLight.enabled = true; muzzleLight.intensity = intensity; }
        }

        void Shot(Transform muzzle, Vector3 aim, float damage, float spreadDeg, bool explosive)
        {
            if (muzzle == null) return;
            ShotsFired++;
            Vector3 from = muzzle.position;
            Vector2 s = Random.insideUnitCircle * spreadDeg;
            Vector3 dir = Quaternion.LookRotation((aim - from).normalized) * Quaternion.Euler(-s.y, s.x, 0f) * Vector3.forward;
            Vector3 end = from + dir * 900f;
            if (Physics.Raycast(from, dir, out var hit, 900f, Layers.Shootable, QueryTriggerInteraction.Ignore))
            {
                end = hit.point;
                var target = hit.collider.GetComponentInParent<IDamageable>();
                bool robot = hit.collider.gameObject.layer == Layers.Robot;
                if (target != null && !ReferenceEquals(target, this))
                {
                    target.Damage(new DamageInfo { amount = damage, point = hit.point, direction = dir, source = Game.Player, fromPlayer = true, collider = hit.collider, explosive = explosive });
                    Fx.Spawn("Treffer Funken", hit.point, hit.normal, 1.5f);
                    if (ShotsFired % 3 == 0) Sfx.Play("Einschlag Metall", hit.point);
                }
                else
                {
                    Fx.Spawn(robot ? "Treffer Funken" : "Treffer Staub", hit.point, hit.normal, 2f);
                    if (!robot && hit.collider.gameObject.layer == Layers.World && ShotsFired % 2 == 0) Fx.Mark(hit.point, hit.normal, Random.Range(0.16f, 0.3f), 30f);
                    if (ShotsFired % 3 == 0) Sfx.Play("Einschlag Stein", hit.point);
                }
                if (explosive) Explosion.Detonate(hit.point + hit.normal * 0.2f, 3.6f, 55f, Game.Player, true, 0.55f);
            }
            var tracer = Fx.Spawn("Leuchtspur", from, Quaternion.identity, 0.3f);
            if (tracer != null) { var t = tracer.GetComponent<Tracer>(); if (t != null) t.Launch(from, end); }
            Flash(muzzle, explosive ? 60f : 26f);
            PlayerState.LastShot = Time.time;
            GameEvents.RaiseNoise(from, explosive ? 200f : 130f, Game.Player);
        }

        void Bolt(Transform muzzle, Vector3 aim)
        {
            if (muzzle == null) return;
            ShotsFired++;
            Vector3 from = muzzle.position;
            Vector3 dir = (aim - from).normalized;
            Vector3 end = from + dir * 900f;
            if (Physics.Raycast(from, dir, out var hit, 900f, Layers.Shootable, QueryTriggerInteraction.Ignore))
            {
                end = hit.point;
                var target = hit.collider.GetComponentInParent<IDamageable>();
                if (target != null && !ReferenceEquals(target, this))
                    target.Damage(new DamageInfo { amount = 95f, point = hit.point, direction = dir, source = Game.Player, fromPlayer = true, collider = hit.collider });
                Fx.Spawn("Laser Einschlag", hit.point, hit.normal, 1.6f);
                Fx.Scorch(hit.point, 0.5f, 20f);
                Sfx.Play("Laser Einschlag", hit.point, 0.8f);
            }
            var bolt = Fx.Spawn("Laserbolzen", from, Quaternion.identity, 0.5f);
            if (bolt != null) { var t = bolt.GetComponent<Tracer>(); if (t != null) t.Launch(from, end); }
            Fx.Spawn("Laser Blitz", muzzle.position, muzzle.rotation, 0.25f, muzzle);
            if (muzzleLight != null) { muzzleLight.transform.position = muzzle.position; muzzleLight.enabled = true; muzzleLight.intensity = 50f; }
            PlayerState.LastShot = Time.time;
            GameEvents.RaiseNoise(from, 110f, Game.Player);
        }

        void Launch(Vector3 aim)
        {
            if (missileCells == null || missileCells.Length == 0) return;
            MissilesFired++;
            var c = missileCells[cell++ % missileCells.Length];
            var go = Fx.Spawn("Wespe", c.position, c.rotation, 16f);
            if (go == null) return;
            var m = go.GetComponent<DroneMissile>();
            LastMissileTarget = Locked;
            if (m != null) m.Launch(velocity + c.forward * 26f + c.up * 3f, Locked, aim, Game.Player);
            Fx.Spawn("Muendungsfeuer", c.position, c.rotation, 0.3f, c);
            Sfx.Play2D("Drohne Rakete", 0.8f, Random.Range(0.95f, 1.05f));
            Kick(0.22f);
            PlayerState.LastShot = Time.time;
            GameEvents.RaiseNoise(c.position, 160f, Game.Player);
        }

        /// <summary>Fünf Lampen am Waffenpult: die gewählte leuchtet, bei den Raketen blinkt sie mit der Erfassung.</summary>
        void Lamps()
        {
            if (weaponLamps == null) return;
            for (int i = 0; i < weaponLamps.Length; i++)
            {
                if (weaponLamps[i] == null) continue;
                float v = i == Weapon ? 3.2f : 0.12f;
                if (i == 4)
                {
                    if (missiles < 1f) v = i == Weapon ? 0.4f + Mathf.PingPong(Time.time * 3f, 0.6f) : 0.05f;
                    else if (Weapon == 4 && Locked != null) v = 2.2f + Mathf.Sin(Time.time * 22f) * 2.2f;
                }
                block.SetFloat(IntensityId, v);
                weaponLamps[i].SetPropertyBlock(block);
            }
        }
    }
}
