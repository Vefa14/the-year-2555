using UnityEngine;
using Y2555.CameraRig;
using Y2555.Core;
using Y2555.World;

namespace Y2555.Player
{
    /// <summary>
    /// Bewegung mit Gewicht und Schwung: laufen, sprinten, rutschen, Düsensprung, an Kanten hochziehen.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMotor : MonoBehaviour
    {
        [Header("Tempo")]
        public float walkSpeed = 4.7f;
        public float sprintSpeed = 8.1f;
        public float crouchSpeed = 2.5f;
        public float groundAccel = 46f;
        public float groundFriction = 9f;
        public float airAccel = 13f;
        public float gravity = 23f;

        [Header("Sprung")]
        public float jumpSpeed = 6.4f;
        public float jetBoost = 15f;
        public float jetTime = 0.2f;
        public float coyoteTime = 0.12f;

        [Header("Rutschen")]
        public float slideBoost = 1.28f;
        public float slideFriction = 3.3f;
        public float slideMinSpeed = 3.4f;

        public Vector3 Velocity => velocity;
        public bool Grounded => grounded;
        public bool Sliding => sliding;
        public bool Crouching => crouching;
        public bool Sprinting => sprinting;
        public bool Mantling => mantleTime >= 0f;
        public bool Frozen { get; set; }
        /// <summary>Bremst die Bewegung (Besänftigen: Hände oben, langsame Schritte).</summary>
        public float SpeedScale { get; set; } = 1f;
        public float JetHeat { get; private set; }
        /// <summary>Wird ausgelöst, wenn die Anzugdüsen zünden (für Klang und Effekte).</summary>
        public event System.Action Jetted;
        public event System.Action<float> Landed;
        public event System.Action Stepped;

        CharacterController cc;
        IMotionFeedback feedback;
        Vector3 velocity;
        bool grounded, sliding, crouching, sprinting;
        float lastGrounded, jetLeft, stepAccum;
        float mantleTime = -1f;
        Vector3 mantleFrom, mantleTo;
        float standHeight;
        Vector3 groundNormal = Vector3.up;
        float fallSpeed;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            standHeight = cc.height;
        }

        void Start()
        {
            feedback = Game.View as IMotionFeedback;
        }

        public void Teleport(Vector3 position, float yaw)
        {
            cc.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            cc.enabled = true;
            velocity = Vector3.zero;
            if (Game.View != null) { Game.View.Yaw = yaw; Game.View.Pitch = 0f; }
        }

        public void AddImpulse(Vector3 impulse) => velocity += impulse;

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            var input = Game.Input;
            var view = Game.View;
            if (feedback == null) feedback = view as IMotionFeedback;
            if (Frozen || input == null || view == null)
            {
                velocity = Vector3.zero;
                feedback?.Motion(Vector3.zero, true, false, false, false);
                return;
            }

            transform.rotation = Quaternion.Euler(0f, view.Yaw, 0f);

            if (mantleTime >= 0f)
            {
                UpdateMantle(dt);
                return;
            }

            Vector2 mv = input.Move;
            Vector3 wish = transform.right * mv.x + transform.forward * mv.y;
            bool wasGrounded = grounded;
            GroundCheck();
            if (grounded) lastGrounded = Time.time;
            if (grounded && !wasGrounded)
            {
                float impact = -fallSpeed;
                feedback?.Landed(impact);
                Landed?.Invoke(impact);
                if (impact > 21f)
                {
                    var hp = GetComponent<IDamageable>();
                    hp?.Damage(new DamageInfo { amount = (impact - 21f) * 4.5f, point = transform.position, direction = Vector3.down, source = gameObject });
                }
            }

            // Zustand
            bool wantsSprint = input.Sprint && mv.y > 0.3f && !crouching;
            Vector3 flat = new Vector3(velocity.x, 0, velocity.z);
            if (input.CrouchPressed && grounded && flat.magnitude > walkSpeed + 0.8f && !sliding)
            {
                sliding = true;
                Vector3 dir = flat.normalized;
                float s = Mathf.Min(flat.magnitude * slideBoost, sprintSpeed * 1.45f);
                velocity = dir * s + Vector3.up * velocity.y;
                GameEvents.RaiseNoise(transform.position, 9f, gameObject);
            }
            if (sliding && (!input.Crouch || flat.magnitude < slideMinSpeed || !grounded && Time.time - lastGrounded > 0.3f)) sliding = false;
            bool wantCrouch = input.Crouch && !sliding;
            if (crouching && !wantCrouch && !CanStand()) wantCrouch = true;
            crouching = wantCrouch;
            sprinting = wantsSprint && grounded && !sliding;

            float targetH = sliding ? 0.95f : (crouching ? 1.15f : standHeight);
            if (!Mathf.Approximately(cc.height, targetH))
            {
                cc.height = Mathf.MoveTowards(cc.height, targetH, 5f * dt);
                cc.center = new Vector3(0, cc.height * 0.5f, 0);
            }

            // Beschleunigen
            float maxSpeed = (crouching ? crouchSpeed : (sprinting ? sprintSpeed : walkSpeed)) * SpeedScale;
            if (transform.position.y < WorldMap.SeaLevel - 0.9f) maxSpeed *= 0.55f;
            if (grounded)
            {
                if (sliding)
                {
                    // Hangabtrieb hält den Schwung
                    Vector3 down = Vector3.ProjectOnPlane(Vector3.down, groundNormal);
                    flat += down * 16f * dt;
                    flat = Vector3.MoveTowards(flat, Vector3.zero, slideFriction * dt);
                    flat += wish * 2.5f * dt;
                }
                else
                {
                    Vector3 target = wish * maxSpeed;
                    float accel = wish.sqrMagnitude > 0.01f ? groundAccel : groundFriction * 4.2f;
                    // Richtungswechsel fühlen sich schwerer an als Anlaufen
                    if (Vector3.Dot(flat, target) < 0f) accel *= 0.8f;
                    flat = Vector3.MoveTowards(flat, target, accel * dt);
                }
            }
            else
            {
                Vector3 target = wish * Mathf.Max(maxSpeed, flat.magnitude);
                flat = Vector3.MoveTowards(flat, target, airAccel * dt * (wish.sqrMagnitude > 0.01f ? 1f : 0.08f));
            }
            velocity.x = flat.x; velocity.z = flat.z;

            // Sprung mit Düsenschub
            if (input.JumpPressed)
            {
                if (TryMantle()) return;
                if (Time.time - lastGrounded <= coyoteTime && !crouching || sliding)
                {
                    velocity.y = jumpSpeed;
                    jetLeft = jetTime;
                    sliding = false;
                    lastGrounded = -10f;
                    grounded = false;
                    Jetted?.Invoke();
                    feedback?.Thrust(1f);
                    GameEvents.RaiseNoise(transform.position, 14f, gameObject);
                }
            }
            if (jetLeft > 0f)
            {
                float k = input.JumpHeld ? 1f : 0.45f;
                velocity.y += jetBoost * k * dt;
                jetLeft -= dt;
                JetHeat = 1f;
            }
            JetHeat = Mathf.MoveTowards(JetHeat, 0f, dt * 2.5f);

            // in der Luft an Kanten greifen
            if (!grounded && velocity.y < 2.5f && mv.y > 0.4f && TryMantle()) return;

            // Schwerkraft
            if (grounded && velocity.y < 0f) velocity.y = -2.5f;
            else velocity.y -= gravity * dt;
            fallSpeed = velocity.y;

            // Wasser trägt
            float waterDepth = WorldMap.SeaLevel - transform.position.y;
            if (waterDepth > 1.25f) velocity.y = Mathf.Lerp(velocity.y, 1.6f, 1f - Mathf.Exp(-5f * dt));

            var flags = cc.Move(velocity * dt);
            if ((flags & CollisionFlags.Above) != 0 && velocity.y > 0f) velocity.y = 0f;
            if ((flags & CollisionFlags.Sides) != 0)
            {
                // an Wänden nicht kleben: Tempo auf die tatsächliche Bewegung zurücknehmen
                Vector3 actual = cc.velocity;
                velocity.x = Mathf.Lerp(velocity.x, actual.x, 0.6f);
                velocity.z = Mathf.Lerp(velocity.z, actual.z, 0.6f);
            }

            ClampToWorld();

            // Schritte
            if (grounded && !sliding)
            {
                stepAccum += new Vector3(velocity.x, 0, velocity.z).magnitude * dt;
                float stride = sprinting ? 2.5f : 1.9f;
                if (stepAccum > stride)
                {
                    stepAccum = 0f;
                    Stepped?.Invoke();
                    if (!crouching) GameEvents.RaiseNoise(transform.position, sprinting ? 12f : 6f, gameObject);
                }
            }
            feedback?.Motion(velocity, grounded, sliding, crouching, sprinting);
        }

        void GroundCheck()
        {
            grounded = cc.isGrounded;
            groundNormal = Vector3.up;
            if (Physics.SphereCast(transform.position + Vector3.up * (cc.radius + 0.1f), cc.radius * 0.9f, Vector3.down, out var hit, 0.35f, Layers.Solid, QueryTriggerInteraction.Ignore))
            {
                groundNormal = hit.normal;
                if (velocity.y <= 0.5f) grounded = true;
            }
        }

        bool CanStand()
        {
            Vector3 origin = transform.position + Vector3.up * cc.radius;
            return !Physics.SphereCast(origin, cc.radius * 0.95f, Vector3.up, out _, standHeight - cc.radius * 2f + 0.1f, Layers.Solid, QueryTriggerInteraction.Ignore);
        }

        // ------------------------------------------------------------------ Kanten

        bool TryMantle()
        {
            if (crouching || sliding) return false;
            Vector3 fwd = transform.forward;
            Vector3 chest = transform.position + Vector3.up * 1.1f;
            if (!Physics.SphereCast(chest, 0.22f, fwd, out var wall, 0.85f, Layers.Solid, QueryTriggerInteraction.Ignore)) return false;
            if (wall.normal.y > 0.35f) return false;
            // von oben auf die Kante herabtasten
            Vector3 above = transform.position + Vector3.up * 3.0f + fwd * (wall.distance + 0.55f);
            if (!Physics.Raycast(above, Vector3.down, out var top, 2.5f, Layers.Solid, QueryTriggerInteraction.Ignore)) return false;
            if (top.normal.y < 0.7f) return false;
            float rise = top.point.y - transform.position.y;
            if (rise < 0.7f || rise > 2.55f) return false;
            // Platz zum Stehen?
            if (Physics.CheckCapsule(top.point + Vector3.up * (cc.radius + 0.08f), top.point + Vector3.up * (standHeight - cc.radius), cc.radius * 0.9f, Layers.Solid, QueryTriggerInteraction.Ignore)) return false;
            mantleFrom = transform.position;
            mantleTo = top.point + Vector3.up * 0.03f;
            mantleTime = 0f;
            velocity = Vector3.zero;
            sliding = false;
            return true;
        }

        void UpdateMantle(float dt)
        {
            float rise = mantleTo.y - mantleFrom.y;
            float duration = Mathf.Lerp(0.32f, 0.62f, Mathf.InverseLerp(0.7f, 2.5f, rise));
            mantleTime += dt;
            float t = Mathf.Clamp01(mantleTime / duration);
            // erst hoch, dann vor
            float up = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.68f));
            float forward = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.42f) / 0.58f));
            Vector3 pos = new Vector3(Mathf.Lerp(mantleFrom.x, mantleTo.x, forward), Mathf.Lerp(mantleFrom.y, mantleTo.y, up), Mathf.Lerp(mantleFrom.z, mantleTo.z, forward));
            cc.enabled = false;
            transform.position = pos;
            cc.enabled = true;
            if (Game.View is FirstPersonRig rig) rig.extraRoll = Mathf.Sin(t * Mathf.PI) * 4f;
            feedback?.Motion(Vector3.zero, false, false, false, false);
            if (t >= 1f)
            {
                mantleTime = -1f;
                grounded = true;
                lastGrounded = Time.time;
                velocity = transform.forward * 1.6f;
                if (Game.View is FirstPersonRig r2) r2.extraRoll = 0f;
                feedback?.Landed(3f);
            }
        }

        void ClampToWorld()
        {
            Vector3 p = transform.position;
            float limit = WorldMap.Half - 14f;
            if (Mathf.Abs(p.x) > limit || Mathf.Abs(p.z) > limit)
            {
                Vector3 back = new Vector3(Mathf.Clamp(p.x, -limit, limit) - p.x, 0, Mathf.Clamp(p.z, -limit, limit) - p.z);
                cc.Move(back);
                velocity.x *= 0.5f; velocity.z *= 0.5f;
            }
            if (p.y < WorldMap.TerrainBaseY - 20f)
            {
                // durch die Welt gefallen: zurück auf den Boden
                Teleport(WorldMap.OnGround(p.x, p.z, 2f), transform.eulerAngles.y);
            }
        }
    }
}
