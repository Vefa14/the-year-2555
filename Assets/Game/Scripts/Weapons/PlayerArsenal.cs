using UnityEngine;
using Y2555.Audio;
using Y2555.Core;
using Y2555.Player;

namespace Y2555.Weapons
{
    /// <summary>
    /// Die Startwaffe VESPER: Sturmkarabiner mit Rückstoß, Mündungsfeuer, Leuchtspur und Treffereffekten.
    /// Führt auch das Sichtmodell (Schwanken, Zielen, Nachladen, Holstern).
    /// </summary>
    public class PlayerArsenal : MonoBehaviour
    {
        [Header("Sichtmodell")]
        public Transform viewModel;
        public Transform gun;
        public Transform muzzle;
        public Transform magazine;
        public Transform ejector;
        public Transform gripRight;
        public Transform gripLeft;
        public Renderer ammoGlow;
        public PlayerHands hands;
        public Light muzzleLight;

        [Header("Werte")]
        public float damage = 15f;
        public float fireRate = 9.5f;
        public int magazineSize = 30;
        public int reserveMax = 180;
        public float range = 320f;
        public float reloadTime = 1.75f;
        public float sightHeight = 0.092f;

        public int Ammo { get; private set; }
        public int Reserve { get; private set; }
        public bool Drawn { get; private set; }
        public bool Reloading => reloadLeft > 0f;
        public bool Aiming { get; private set; }
        /// <summary>Von außen gesetzt: Waffe wegnehmen (Besänftigen, Sitzen, Fahren).</summary>
        public bool Suppressed { get; set; }
        public float LastShotTime { get; private set; } = -100f;

        float cooldown, reloadLeft, drawBlend, aimBlend, sprintBlend, heat;
        float kickBack, kickBackVel, kickUp, kickUpVel, kickRoll;
        Vector3 swayPos; Vector2 swayRot;
        Vector3 magHome;
        float bobPhase;
        PlayerMotor motor;
        PlayerHealth health;
        MaterialPropertyBlock block;
        int spreadSeed;

        static readonly Vector3 HipPos = new Vector3(0.175f, -0.185f, 0.4f);
        static readonly Vector3 SprintPos = new Vector3(0.12f, -0.27f, 0.34f);
        static readonly Vector3 HolsterPos = new Vector3(0.26f, -0.78f, 0.12f);
        static readonly Vector3 LowHandRight = new Vector3(0.3f, -0.62f, 0.22f);
        static readonly Vector3 LowHandLeft = new Vector3(-0.3f, -0.62f, 0.22f);

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            health = GetComponent<PlayerHealth>();
            Ammo = magazineSize;
            Reserve = reserveMax;
            if (magazine != null) magHome = magazine.localPosition;
            block = new MaterialPropertyBlock();
        }

        public void Refill() { Reserve = reserveMax; }
        public void AddAmmo(int amount) { Reserve = Mathf.Min(reserveMax, Reserve + amount); }

        public void Holster() { Drawn = false; }
        public void Draw() { if (!Drawn) { Drawn = true; Sfx.Play2D("Waffe ziehen"); } }

        void Update()
        {
            var input = Game.Input;
            var view = Game.View;
            float dt = Time.deltaTime;
            if (input == null || view == null || viewModel == null) return;
            bool alive = health == null || health.IsAlive;
            bool usable = alive && !Suppressed && (motor == null || !motor.Mantling);

            if (usable)
            {
                if (input.HolsterPressed) { if (Drawn) Holster(); else Draw(); }
                if (input.FirePressed || input.Aim) Draw();
                if (input.ReloadPressed && Drawn && !Reloading && Ammo < magazineSize && Reserve > 0) StartReload();
            }

            Robots.PlayerState.WeaponDrawn = Drawn && usable;
            float drawTarget = Drawn && usable ? 1f : 0f;
            drawBlend = Mathf.MoveTowards(drawBlend, drawTarget, dt * 4.2f);
            bool ready = drawBlend > 0.92f && usable;
            bool sprinting = motor != null && motor.Sprinting;
            Aiming = ready && input.Aim && !Reloading && !sprinting;
            aimBlend = Mathf.Lerp(aimBlend, Aiming ? 1f : 0f, 1f - Mathf.Exp(-16f * dt));
            sprintBlend = Mathf.Lerp(sprintBlend, sprinting && !Aiming ? 1f : 0f, 1f - Mathf.Exp(-10f * dt));
            view.SetZoom(Mathf.Lerp(1f, 0.66f, aimBlend));

            // Nachladen
            if (reloadLeft > 0f)
            {
                reloadLeft -= dt;
                if (reloadLeft <= 0f)
                {
                    int take = Mathf.Min(magazineSize - Ammo, Reserve);
                    Ammo += take; Reserve -= take;
                }
            }

            // Feuern
            cooldown -= dt;
            heat = Mathf.MoveTowards(heat, 0f, dt * 1.6f);
            if (ready && input.Fire && !Reloading && sprintBlend < 0.5f && cooldown <= 0f)
            {
                if (Ammo > 0) Fire(view);
                else if (input.FirePressed)
                {
                    Sfx.Play2D("Waffe leer");
                    if (Reserve > 0) StartReload();
                }
            }

            AnimateViewModel(dt, input, view);
        }

        void StartReload()
        {
            reloadLeft = reloadTime;
            Sfx.Play2D("Nachladen");
        }

        void Fire(IViewRig view)
        {
            Ammo--;
            cooldown = 1f / fireRate;
            LastShotTime = Time.time;
            Robots.PlayerState.LastShot = Time.time;
            heat = Mathf.Min(1f, heat + 0.11f);

            float spread = Mathf.Lerp(0.22f, 1.5f, heat) * Mathf.Lerp(1f, 0.3f, aimBlend);
            if (motor != null && !motor.Grounded) spread *= 2.2f;
            spreadSeed++;
            Vector2 s = Random.insideUnitCircle * spread;
            Vector3 dir = Quaternion.Euler(-s.y, s.x, 0f) * Vector3.forward;
            dir = view.Eye.rotation * dir;
            Vector3 origin = view.Eye.position;
            Vector3 end = origin + dir * range;

            if (Physics.Raycast(origin, dir, out var hit, range, Layers.Shootable, QueryTriggerInteraction.Ignore))
            {
                end = hit.point;
                var target = hit.collider.GetComponentInParent<IDamageable>();
                bool robot = hit.collider.gameObject.layer == Layers.Robot;
                if (target != null)
                {
                    target.Damage(new DamageInfo { amount = damage, point = hit.point, direction = dir, source = gameObject, fromPlayer = true, collider = hit.collider });
                    Fx.Spawn("Treffer Funken", hit.point, hit.normal, 1.5f);
                    Sfx.Play("Einschlag Metall", hit.point);
                }
                else
                {
                    Fx.Spawn(robot ? "Treffer Funken" : "Treffer Staub", hit.point, hit.normal, 2f);
                    if (!robot && hit.collider.gameObject.layer == Layers.World) Fx.Mark(hit.point, hit.normal, Random.Range(0.14f, 0.26f), 30f);
                    Sfx.Play(robot ? "Einschlag Metall" : "Einschlag Stein", hit.point);
                }
            }

            Vector3 from = muzzle != null ? muzzle.position : origin;
            var tracer = Fx.Spawn("Leuchtspur", from, Quaternion.identity, 0.25f);
            if (tracer != null)
            {
                var t = tracer.GetComponent<Tracer>();
                if (t != null) t.Launch(from, end);
            }
            if (muzzle != null) Fx.Spawn("Muendungsfeuer", muzzle.position, muzzle.rotation, 0.3f, muzzle);
            if (ejector != null) Fx.Spawn("Huelse", ejector.position, ejector.rotation, 2.5f);
            if (muzzleLight != null) { muzzleLight.enabled = true; muzzleLight.intensity = 26f; }

            Sfx.Play2D("Karabiner Schuss");
            GameEvents.RaiseNoise(origin, 110f, gameObject);

            // Rückstoß
            view.Kick(Random.Range(0.75f, 1.15f) * Mathf.Lerp(1f, 0.7f, aimBlend), Random.Range(-0.42f, 0.42f));
            view.Shake(0.08f, 0.09f);
            kickBackVel -= 2.9f;
            kickUpVel += Random.Range(26f, 38f);
            kickRoll = Random.Range(-1f, 1f);
        }

        void AnimateViewModel(float dt, IPlayerInput input, IViewRig view)
        {
            // Federn des Rückstoßes
            kickBackVel += (-kickBack * 260f - kickBackVel * 24f) * dt;
            kickBack += kickBackVel * dt;
            kickUpVel += (-kickUp * 240f - kickUpVel * 22f) * dt;
            kickUp += kickUpVel * dt;
            if (muzzleLight != null && muzzleLight.enabled)
            {
                muzzleLight.intensity = Mathf.MoveTowards(muzzleLight.intensity, 0f, dt * 420f);
                if (muzzleLight.intensity <= 0.01f) muzzleLight.enabled = false;
            }

            // Schwanken gegen die Blickbewegung
            Vector2 look = input.Look;
            swayRot = Vector2.Lerp(swayRot, new Vector2(Mathf.Clamp(-look.x * 0.5f, -5f, 5f), Mathf.Clamp(look.y * 0.5f, -5f, 5f)), 1f - Mathf.Exp(-9f * dt));
            Vector3 vel = motor != null ? motor.Velocity : Vector3.zero;
            Vector3 localVel = Quaternion.Inverse(view.Eye.rotation) * vel;
            Vector3 swayTarget = new Vector3(-localVel.x * 0.004f, -localVel.y * 0.006f, -localVel.z * 0.002f);
            swayPos = Vector3.Lerp(swayPos, Vector3.ClampMagnitude(swayTarget, 0.05f), 1f - Mathf.Exp(-8f * dt));

            float speed = new Vector3(vel.x, 0, vel.z).magnitude;
            bool grounded = motor == null || motor.Grounded;
            if (grounded) bobPhase += speed * dt * 1.9f;
            float bobAmt = grounded ? Mathf.Clamp01(speed / 8f) * Mathf.Lerp(1f, 0.15f, aimBlend) : 0f;
            Vector3 bob = new Vector3(Mathf.Cos(bobPhase) * 0.011f, -Mathf.Abs(Mathf.Sin(bobPhase)) * 0.014f, 0f) * bobAmt;

            Vector3 aimPos = new Vector3(0f, -sightHeight, 0.3f);
            Vector3 pos = Vector3.Lerp(HipPos, aimPos, aimBlend);
            pos = Vector3.Lerp(pos, SprintPos, sprintBlend * (1f - aimBlend));
            Vector3 euler = Vector3.Lerp(new Vector3(0f, -1.5f, 0f), Vector3.zero, aimBlend);
            euler = Vector3.Lerp(euler, new Vector3(16f, -36f, 12f), sprintBlend * (1f - aimBlend));

            // Nachladen: Waffe kippt, Magazin fällt und kommt zurück
            float reloadT = Reloading ? 1f - reloadLeft / reloadTime : 0f;
            if (Reloading)
            {
                float tilt = Mathf.Sin(Mathf.Clamp01(reloadT * 1.15f) * Mathf.PI);
                pos += new Vector3(-0.02f, -0.07f, -0.03f) * tilt;
                euler += new Vector3(-14f, 10f, 26f) * tilt;
                if (magazine != null)
                {
                    float outT = Mathf.Clamp01((reloadT - 0.12f) / 0.2f);
                    float inT = Mathf.Clamp01((reloadT - 0.55f) / 0.22f);
                    float drop = outT * (1f - inT);
                    magazine.localPosition = magHome + new Vector3(0f, -0.28f, -0.03f) * drop;
                    magazine.gameObject.SetActive(!(reloadT > 0.34f && reloadT < 0.5f));
                }
            }
            else if (magazine != null)
            {
                magazine.localPosition = magHome;
                if (!magazine.gameObject.activeSelf) magazine.gameObject.SetActive(true);
            }

            // Ziehen und Wegstecken
            float d = Mathf.SmoothStep(0f, 1f, drawBlend);
            pos = Vector3.Lerp(HolsterPos, pos, d);
            euler = Vector3.Lerp(new Vector3(58f, 12f, -8f), euler, d);

            pos += swayPos + bob + new Vector3(0f, kickUp * 0.004f, kickBack * 0.075f);
            euler += new Vector3(-kickUp * 0.85f + swayRot.y, swayRot.x, kickRoll * kickUp * 0.4f + swayRot.x * 0.6f);

            if (gun != null)
            {
                gun.localPosition = pos;
                gun.localRotation = Quaternion.Euler(euler);
                // weggesteckt ist die Waffe unsichtbar (im Sitz liegt die Kamera tiefer und sähe sie sonst)
                bool show = drawBlend > 0.02f;
                if (gun.gameObject.activeSelf != show) gun.gameObject.SetActive(show);
            }

            // Hände
            if (hands != null)
            {
                bool hold = drawBlend > 0.3f;
                if (!HandsOverride)
                {
                    if (hold)
                    {
                        hands.Attach(true, gripRight, 1f);
                        // die linke Hand wechselt beim Nachladen zum Magazin
                        if (Reloading && reloadT > 0.08f && reloadT < 0.82f && magazine != null) hands.Attach(false, magazine, 0.8f);
                        else hands.Attach(false, gripLeft, 1f);
                    }
                    else
                    {
                        float swing = Mathf.Sin(bobPhase) * 0.05f * Mathf.Clamp01(speed / 6f);
                        hands.Free(true, LowHandRight + new Vector3(0, 0, swing), Quaternion.Euler(-70f, 10f, -80f), 0.35f);
                        hands.Free(false, LowHandLeft + new Vector3(0, 0, -swing), Quaternion.Euler(-70f, -10f, 80f), 0.35f);
                    }
                }
            }

            // Munitionsanzeige an der Waffe
            if (ammoGlow != null)
            {
                float fill = (float)Ammo / magazineSize;
                ammoGlow.GetPropertyBlock(block);
                block.SetFloat("_Intensity", Mathf.Lerp(0.6f, 3.2f, fill) * (Reloading ? 0.2f : 1f));
                ammoGlow.SetPropertyBlock(block);
            }
        }

        /// <summary>Andere Systeme (Besänftigen, Geschützsitz) übernehmen die Hände.</summary>
        public bool HandsOverride { get; set; }
    }
}
