using UnityEngine;
using Y2555.Audio;
using Y2555.CameraRig;
using Y2555.Core;
using Y2555.Minimap;
using Y2555.Player;
using Y2555.Robots;
using Y2555.Weapons;
using Y2555.World;

namespace Y2555.Vehicles
{
    /// <summary>
    /// Schwebefahrzeug mit Fahrer: NOVA als Hover-Bike und das Nano-Fahrzeug nutzen dieselbe Fahrphysik –
    /// Beschleunigen, in Kurven legen, Driften, Boost, Abheben über Kuppen.
    /// </summary>
    public class HoverVehicle : MonoBehaviour
    {
        public Transform seat;
        public Transform gripLeft, gripRight;
        public Renderer[] thrusters;
        public float cruiseSpeed = 34f;
        public float boostSpeed = 54f;
        public float acceleration = 20f;
        public float hoverHeight = 0.85f;
        public float turnRate = 105f;
        /// <summary>Augenhöhe über dem Sitz. Der Sitzpunkt ist dort, wo die Hüfte aufliegt.</summary>
        public float eyeHeight = 0.74f;
        public float maxBank = 38f;
        public float bodyRadius = 0.7f;
        public string engineSound = "Schweben";

        public bool Ridden { get; private set; }
        public float Speed => Mathf.Abs(speed);
        public event System.Action Mounted;
        public event System.Action Dismounted;

        Vector3 velocity;
        float heading, speed, bank, verticalVel, lastYawForView, dustTimer, boostFuel = 1f;
        int mountFrame;
        AudioSource engine;
        PlayerMotor playerMotor;
        PlayerArsenal arsenal;
        PlayerHands hands;
        PlayerLegs legs;
        CharacterController playerController;
        MaterialPropertyBlock block;

        void Awake() { block = new MaterialPropertyBlock(); }

        public void SetThrust(float k)
        {
            if (thrusters == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            foreach (var r in thrusters)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetFloat("_Intensity", 1.5f + k * 12f);
                r.SetPropertyBlock(block);
            }
        }

        public void Mount()
        {
            var player = Game.Player;
            if (player == null || Ridden) return;
            playerMotor = player.GetComponent<PlayerMotor>();
            arsenal = player.GetComponent<PlayerArsenal>();
            hands = player.GetComponentInChildren<PlayerHands>();
            legs = player.GetComponentInChildren<PlayerLegs>();
            playerController = player.GetComponent<CharacterController>();
            Ridden = true;
            mountFrame = Time.frameCount;
            if (playerMotor != null) playerMotor.Frozen = true;
            if (playerController != null) playerController.enabled = false;
            if (arsenal != null) { arsenal.Suppressed = true; arsenal.HandsOverride = true; }
            if (hands != null && gripRight != null && gripLeft != null) { hands.Attach(true, gripRight, 1f); hands.Attach(false, gripLeft, 1f); }
            heading = transform.eulerAngles.y;
            lastYawForView = heading;
            velocity = Vector3.zero; speed = 0f; verticalVel = 0f;
            if (Game.View != null) { Game.View.Yaw = heading; Game.View.Pitch = 0f; Game.View.SetLimits(transform, 125f, 55f, 50f); }
            if (legs != null) legs.Seated = true;
            SeatPlayer();
            if (MinimapUI.Instance != null) MinimapUI.Instance.Riding = true;
            if (engine == null) engine = Sfx.Loop(gameObject, engineSound, 1f, 0f);
            Sfx.Play2D("Einrasten", 0.7f, 1.2f);
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            Mounted?.Invoke();
        }

        public void Dismount()
        {
            if (!Ridden) return;
            Ridden = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = true;
            Vector3 side = transform.position - transform.right * (bodyRadius + 1f);
            RobotMotor.SampleGround(side, out float gy, out _);
            if (playerController != null) playerController.enabled = true;
            if (playerMotor != null) { playerMotor.Teleport(new Vector3(side.x, gy + 0.1f, side.z), Game.View != null ? Game.View.Yaw : heading); playerMotor.Frozen = false; }
            if (arsenal != null) { arsenal.Suppressed = false; arsenal.HandsOverride = false; }
            if (Game.View != null) Game.View.ClearLimits();
            if (Game.View is FirstPersonRig rig) { rig.extraOffset = Vector3.zero; rig.extraRoll = 0f; }
            if (legs != null) legs.Seated = false;
            if (MinimapUI.Instance != null) MinimapUI.Instance.Riding = false;
            if (engine != null) engine.volume = 0.15f;
            SetThrust(0.2f);
            Dismounted?.Invoke();
        }

        void OnEnable() { GameEvents.PlayerDied += OnPlayerDied; }
        void OnDisable() { GameEvents.PlayerDied -= OnPlayerDied; if (Ridden) Dismount(); }

        /// <summary>Stirbt der Fahrer, gibt ihn das Fahrzeug frei – sonst hielte es ihn nach dem Wiedereinstieg am Sitz fest.</summary>
        void OnPlayerDied()
        {
            if (!Ridden) return;
            Dismount();
            if (playerMotor != null) playerMotor.Frozen = true;
        }

        /// <summary>Setzt den Fahrer auf den Sitz: Hüfte am Sitzpunkt, Körper in Fahrtrichtung.</summary>
        void SeatPlayer()
        {
            if (seat == null || Game.Player == null) return;
            float stand = Game.View is FirstPersonRig rig ? rig.standHeight : 1.68f;
            Game.Player.transform.SetPositionAndRotation(seat.position + Vector3.up * (eyeHeight - stand), Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
        }

        void Update()
        {
            if (!Ridden) return;
            float dt = Time.deltaTime;
            var input = Game.Input;
            if (input == null || Game.Player == null) return;
            Vector2 mv = input.Move;
            bool boost = input.Sprint && boostFuel > 0.05f && mv.y > 0.1f;
            bool drift = input.Crouch;
            boostFuel = Mathf.Clamp01(boostFuel + (boost ? -dt / 5f : dt / 9f));

            float top = boost ? boostSpeed : cruiseSpeed;
            float target = mv.y >= 0f ? mv.y * top : mv.y * 9f;
            float rate = target > speed ? acceleration * (boost ? 1.7f : 1f) : (Mathf.Abs(mv.y) < 0.05f ? 7f : 26f);
            speed = Mathf.MoveTowards(speed, target, rate * dt);

            float turn = Mathf.Lerp(turnRate, turnRate * 0.46f, Mathf.Clamp01(Mathf.Abs(speed) / boostSpeed)) * mv.x * (drift ? 1.6f : 1f);
            if (speed < -0.5f) turn = -turn;
            heading += turn * dt * Mathf.Clamp01(Mathf.Abs(speed) / 4f + 0.25f);
            Vector3 fwd = Quaternion.Euler(0, heading, 0) * Vector3.forward;

            // Haftung: beim Driften rutscht das Fahrzeug seitlich weiter
            float grip = drift ? 1.5f : 6.5f;
            Vector3 flat = new Vector3(velocity.x, 0, velocity.z);
            flat = Vector3.Lerp(flat, fwd * speed, 1f - Mathf.Exp(-grip * dt));

            // Hindernisse: abgleiten statt stehen bleiben
            Vector3 pos = transform.position;
            float move = flat.magnitude * dt;
            // nur was höher als ein guter Meter ist, hält auf – über Stämme, Kisten und Geröll schwebt das Fahrzeug hinweg
            if (move > 0.001f && Physics.SphereCast(pos + Vector3.up * 1.75f, Mathf.Min(bodyRadius, 0.62f), flat.normalized, out var hit, move + 0.9f, Layers.Solid, QueryTriggerInteraction.Ignore) && hit.normal.y < 0.55f)
            {
                float impact = Vector3.Dot(flat, -hit.normal);
                flat = Vector3.ProjectOnPlane(flat, hit.normal) * 0.82f;
                speed = Mathf.Min(speed, flat.magnitude + 4f);
                if (impact > 9f)
                {
                    Game.View?.Shake(Mathf.Clamp01(impact / 30f), 0.25f);
                    Sfx.Play2D("Einrasten schwer", Mathf.Clamp01(impact / 30f));
                    Fx.Spawn("Treffer Funken", hit.point, hit.normal, 1.5f, 1.5f);
                }
            }
            pos += flat * dt;

            // Schweben über dem Gelände; über Kuppen hebt das Fahrzeug ab
            RobotMotor.SampleGround(pos, out float gy, out Vector3 gn);
            float surface = Mathf.Max(gy, WorldMap.SeaLevel);
            float wantY = surface + hoverHeight + Mathf.Sin(Time.time * 2.4f) * 0.04f;
            if (pos.y > wantY + 0.5f)
            {
                verticalVel -= 20f * dt;
                pos.y += verticalVel * dt;
                if (pos.y <= wantY)
                {
                    if (verticalVel < -9f) { Game.View?.Shake(Mathf.Clamp01(-verticalVel / 30f), 0.2f); Sfx.Play2D("Landung", 0.8f); }
                    pos.y = wantY; verticalVel = 0f;
                }
            }
            else
            {
                float before = pos.y;
                pos.y = Mathf.Lerp(pos.y, wantY, 1f - Mathf.Exp(-14f * dt));
                verticalVel = Mathf.Lerp(verticalVel, (pos.y - before) / Mathf.Max(dt, 1e-4f), 0.5f);
            }
            velocity = new Vector3(flat.x, verticalVel, flat.z);

            // Lage: in die Kurve legen, Nase folgt dem Gelände
            float slip = Vector3.SignedAngle(fwd, flat.sqrMagnitude > 1f ? flat.normalized : fwd, Vector3.up);
            bank = Mathf.Lerp(bank, Mathf.Clamp(-mv.x * Mathf.Abs(speed) * 0.85f - slip * 0.5f, -maxBank, maxBank), 1f - Mathf.Exp(-6f * dt));
            Quaternion ground = Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, gn, pos.y < wantY + 0.6f ? 0.8f : 0f));
            float pitch = Mathf.Clamp(-verticalVel * 1.4f, -24f, 24f);
            transform.SetPositionAndRotation(pos, ground * Quaternion.Euler(pitch, heading + slip * 0.35f, bank));

            // Fahrer sitzt mit
            SeatPlayer();
            if (Game.View != null)
            {
                Game.View.Yaw += Mathf.DeltaAngle(lastYawForView, heading);
                lastYawForView = heading;
                if (Game.View is FirstPersonRig rig) rig.extraRoll = bank * 0.45f;
                (Game.View as IMotionFeedback)?.Motion(velocity, false, false, false, boost);
            }

            // Staub und Klang
            float k = Mathf.Clamp01(Mathf.Abs(speed) / boostSpeed);
            SetThrust(0.3f + k + (boost ? 0.6f : 0f));
            if (engine != null) { engine.volume = 0.35f + k * 0.5f; engine.pitch = 0.8f + k * 1.2f + (boost ? 0.25f : 0f); }
            dustTimer -= dt;
            if (dustTimer <= 0f && Mathf.Abs(speed) > 8f && pos.y < wantY + 0.6f && gy > WorldMap.SeaLevel)
            {
                dustTimer = drift ? 0.05f : 0.12f;
                Fx.Spawn("Treffer Staub", new Vector3(pos.x, gy + 0.1f, pos.z) - fwd * 1.4f, Vector3.up, 1.6f, drift ? 2.6f : 1.6f);
            }
            GameEvents.RaiseNoise(pos, 30f + k * 40f, Game.Player);

            // Weltgrenze
            float limit = WorldMap.Half - 20f;
            if (Mathf.Abs(pos.x) > limit || Mathf.Abs(pos.z) > limit)
            {
                transform.position = new Vector3(Mathf.Clamp(pos.x, -limit, limit), pos.y, Mathf.Clamp(pos.z, -limit, limit));
                speed *= 0.5f;
            }

            if (input.InteractPressed && Mathf.Abs(speed) < 9f && Time.frameCount > mountFrame) Dismount();
        }
    }
}
