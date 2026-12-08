using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Y2555.Audio;
using Y2555.Core;
using Y2555.Robots;
using Y2555.Transformation;

namespace Y2555.Enemies
{
    /// <summary>
    /// THE WARDEN, Herr der größten Fabrik. Drei Phasen, dazwischen verwandelt er sich:
    /// 1. Läufer – schreitet auf den Menschen zu, zwei Armgeschütze, stampft, wenn man zu nah kommt.
    /// 2. Festung – sinkt zusammen, richtet die Mörser auf, schickt Wespen. Nach jeder Salve stehen die Kühlschächte offen.
    /// 3. Sturm – wirft die Panzerung ab, rennt, rammt und schneidet mit dem Strahl durch die Halle. Der Kern liegt frei.
    /// Wie es um ihn steht, zeigt nur er selbst: abfallende Platten, Funken, die Farbe seines Kerns.
    /// </summary>
    [RequireComponent(typeof(Robot))]
    public class Warden : MonoBehaviour
    {
        public enum Phase { Dormant, Waking, Walker, Fortress, Storm, Dying }

        public Transformer fortress, storm;
        public RobotWeapon armLeft, armRight;
        public Transform mortarMuzzle, lanceTip;
        public LineRenderer beam;
        public Renderer[] ventGlow;
        public Renderer coreGlow;
        public Light coreLight;
        public Transform[] hatches;
        public Transform[] ventPoints;

        public Phase State { get; private set; } = Phase.Dormant;
        public bool Vulnerable => ventOpen > 0f || stunned > 0f;
        public event System.Action Defeated;
        public event System.Action<Phase> PhaseChanged;

        Robot robot;
        RobotMotor motor;
        RobotDamage damage;
        RobotHead head;
        System.Func<DamageInfo, float> innerFilter;
        MaterialPropertyBlock block;
        readonly List<Robot> wasps = new List<Robot>();
        bool busy, attacking;
        float stompTimer = 3f, salvoTimer = 2.5f, waspTimer = 8f, ventOpen, stunned, beamTimer = 3f, chargeTimer = 6f, tick, baseSpeed, baseTurn;
        float coreLevel;
        int sweepSide = 1;
        AudioSource beamLoop;

        void Awake()
        {
            robot = GetComponent<Robot>();
            motor = GetComponent<RobotMotor>();
            damage = GetComponent<RobotDamage>();
            head = GetComponent<RobotHead>();
            block = new MaterialPropertyBlock();
        }

        IEnumerator Start()
        {
            baseSpeed = motor != null ? motor.maxSpeed : 3.5f;
            baseTurn = motor != null ? motor.turnSpeed : 100f;
            innerFilter = robot.DamageFilter;
            robot.DamageFilter = Filter;
            if (beam != null) beam.enabled = false;
            SetEyes(false);
            yield return null;
            // ruht zusammengefaltet in der Halle
            if (fortress != null) fortress.SetForm(true);
        }

        void SetEyes(bool on)
        {
            if (robot.eyeRenderers != null) foreach (var r in robot.eyeRenderers) if (r != null) r.enabled = on;
            if (robot.eyeLight != null) robot.eyeLight.gameObject.SetActive(on);
        }

        // ------------------------------------------------------------------ Schaden

        float Filter(DamageInfo info)
        {
            if (State == Phase.Dormant) { Wake(); return 0f; }
            if (State == Phase.Waking || State == Phase.Dying || busy) return 0f;
            float a = innerFilter != null ? innerFilter(info) : info.amount;
            if (State == Phase.Fortress) a *= ventOpen > 0f ? 1.7f : 0.3f;
            else if (State == Phase.Storm) a *= stunned > 0f ? 2.1f : 1.15f;
            // keine Phase wird übersprungen; der letzte Lebenspunkt gehört dem Untergang
            float floor = State == Phase.Walker ? robot.maxHealth * 0.66f : State == Phase.Fortress ? robot.maxHealth * 0.33f : 1f;
            if (robot.Health - a < floor) a = Mathf.Max(0f, robot.Health - floor);
            if (a > 0f) Combat.Report(0.05f);
            return a;
        }

        // ------------------------------------------------------------------ Erwachen und Ruhen

        public void Wake()
        {
            if (State != Phase.Dormant) return;
            StartCoroutine(WakeRoutine());
        }

        IEnumerator WakeRoutine()
        {
            Set(Phase.Waking);
            while (fortress != null && fortress.Busy) yield return null;
            SetEyes(true);
            robot.SetDisposition(Disposition.Hostile);
            robot.SetTension(1f);
            Sfx.Play("Warden Ruf", robot.Center);
            Game.View?.Shake(0.5f, 1.4f);
            yield return new WaitForSeconds(1.1f);
            if (fortress != null && fortress.InB)
            {
                fortress.SetForm(false);
                yield return null;
                while (fortress.Busy) yield return null;
            }
            stompTimer = 3f;
            Set(Phase.Walker);
        }

        /// <summary>Der Mensch ist geflohen oder gefallen: zurück zum Ruheplatz, Schäden bleiben.</summary>
        public void Sleep(Vector3 dock)
        {
            if (State == Phase.Dormant || State == Phase.Dying) return;
            StopAllCoroutines();
            StartCoroutine(SleepRoutine(dock));
        }

        IEnumerator SleepRoutine(Vector3 dock)
        {
            busy = true; attacking = false;
            EndBeam();
            if (armLeft != null) armLeft.Rest();
            if (armRight != null) armRight.Rest();
            if (motor != null) { motor.frozen = false; motor.maxSpeed = baseSpeed; motor.turnSpeed = baseTurn; motor.crouch = 0f; }
            while ((storm != null && storm.Busy) || (fortress != null && fortress.Busy)) yield return null;
            Prune();
            if (storm != null && storm.InB) { storm.SetForm(false); yield return null; while (storm.Busy) yield return null; }
            if (fortress != null && fortress.InB) { fortress.SetForm(false); yield return null; while (fortress.Busy) yield return null; }
            robot.SetDisposition(Disposition.Neutral);
            if (motor != null)
            {
                motor.MoveTo(dock, 1f, 2f);
                float t = 0f;
                while (t < 25f && !motor.Arrived) { t += Time.deltaTime; yield return null; }
                motor.Stop();
            }
            if (fortress != null) { fortress.SetForm(true); yield return null; while (fortress.Busy) yield return null; }
            SetEyes(false);
            ventOpen = 0f; stunned = 0f;
            busy = false;
            Set(Phase.Dormant);
        }

        /// <summary>Abgeschossene Teile gehören nicht mehr zur Verwandlung.</summary>
        void Prune()
        {
            if (fortress != null) fortress.parts.RemoveAll(p => p.transform == null || !p.transform.IsChildOf(transform));
            if (storm != null) storm.parts.RemoveAll(p => p.transform == null || !p.transform.IsChildOf(transform));
        }

        void Set(Phase p)
        {
            State = p;
            PhaseChanged?.Invoke(p);
        }

        // ------------------------------------------------------------------ Ablauf

        void Update()
        {
            float dt = Time.deltaTime;
            ventOpen = Mathf.Max(0f, ventOpen - dt);
            stunned = Mathf.Max(0f, stunned - dt);
            Glow(dt);
            if (!robot.IsAlive || busy || Game.Player == null) return;
            if (State == Phase.Dormant || State == Phase.Waking || State == Phase.Dying) return;

            // Phasenwechsel
            float frac = robot.Health / robot.maxHealth;
            if (State == Phase.Walker && frac <= 0.661f && !attacking) { StartCoroutine(ToFortress()); return; }
            if (State == Phase.Fortress && frac <= 0.331f && !attacking) { StartCoroutine(ToStorm()); return; }
            if (State == Phase.Storm && robot.Health <= 1.5f) { StopAllCoroutines(); StartCoroutine(Die()); return; }

            Vector3 target = TargetPoint(out GameObject victim);
            Vector3 flat = target - transform.position; flat.y = 0f;
            float dist = flat.magnitude;
            bool los = !Physics.Linecast(robot.EyePosition, target, Layers.Sight, QueryTriggerInteraction.Ignore);
            if (head != null) head.LookAt(target);
            tick -= dt;
            if (tick <= 0f) { tick = 0.5f; Combat.Report(0.06f); GameEvents.RaiseNoise(transform.position, 120f, gameObject); }

            switch (State)
            {
                case Phase.Walker: Walker(dt, target, victim, dist, los); break;
                case Phase.Fortress: Fortress(dt, target, dist); break;
                case Phase.Storm: Storm(dt, target, dist, los); break;
            }
        }

        Vector3 TargetPoint(out GameObject victim)
        {
            victim = Game.Player;
            var taunt = Friends.Companion.Taunter;
            if (taunt != null && Vector3.Distance(taunt.transform.position, transform.position) < 50f)
            {
                victim = taunt.gameObject;
                return taunt.Robot.Center;
            }
            return Game.View != null ? Game.View.Eye.position - Vector3.up * 0.4f : Game.PlayerPosition + Vector3.up * 1.2f;
        }

        // ------------------------------------------------------------------ Phase 1: Läufer

        void Walker(float dt, Vector3 target, GameObject victim, float dist, bool los)
        {
            if (attacking) return;
            if (motor != null)
            {
                if (dist > 30f) motor.MoveTo(target, 1f, 24f);
                else if (dist < 15f) { motor.Stop(); motor.Face(target); }
                else if (motor.Arrived) motor.Face(target);
            }
            if (armLeft != null) armLeft.Engage(target, victim, los);
            if (armRight != null) armRight.Engage(target + Vector3.up * 0.2f, victim, los && dist > 6f);
            stompTimer -= dt;
            if (dist < 11f && stompTimer <= 0f) StartCoroutine(Stomp());
        }

        IEnumerator Stomp()
        {
            attacking = true;
            stompTimer = 6.5f;
            if (motor != null) motor.Stop();
            Sfx.Play("Servo schwer", transform.position, 1f, 0.6f);
            float t = 0f;
            while (t < 0.7f) { t += Time.deltaTime; if (motor != null) motor.crouch = -Mathf.Sin(t / 0.7f * Mathf.PI * 0.5f) * 0.6f; yield return null; }
            t = 0f;
            while (t < 0.16f) { t += Time.deltaTime; if (motor != null) motor.crouch = Mathf.Lerp(-0.6f, 1f, t / 0.16f); yield return null; }
            Shockwave(transform.position, 12.5f, 30f, 11f);
            t = 0f;
            while (t < 0.9f) { t += Time.deltaTime; if (motor != null) motor.crouch = Mathf.Lerp(1f, 0f, t / 0.9f); yield return null; }
            if (motor != null) motor.crouch = 0f;
            attacking = false;
        }

        /// <summary>Druckwelle am Boden: Staub, Schaden und ein Stoß, der den Menschen wegschleudert.</summary>
        void Shockwave(Vector3 at, float radius, float amount, float push)
        {
            Fx.Spawn("Staubstoss", at + Vector3.up * 0.3f, Quaternion.LookRotation(Vector3.up), 4f, null, 2.6f);
            Sfx.Play("Kapsel Einschlag", at, 0.9f, 1.2f);
            if (Game.View != null) Game.View.Shake(Mathf.Clamp01(1.4f - Vector3.Distance(Game.View.Eye.position, at) / (radius * 2.5f)), 0.6f);
            if (Game.Player == null) return;
            Vector3 to = Game.PlayerPosition - at;
            float d = to.magnitude;
            if (d > radius || Mathf.Abs(to.y) > 4f) return;
            float k = 1f - d / radius;
            var hp = Game.Player.GetComponent<IDamageable>();
            if (hp != null) hp.Damage(new DamageInfo { amount = amount * (0.4f + 0.6f * k), point = at, direction = to.normalized, source = gameObject });
            var pm = Game.Player.GetComponent<Player.PlayerMotor>();
            if (pm != null && !pm.Frozen) pm.AddImpulse(new Vector3(to.x, 0, to.z).normalized * push * (0.5f + 0.5f * k) + Vector3.up * 5.5f);
        }

        // ------------------------------------------------------------------ Phase 2: Festung

        IEnumerator ToFortress()
        {
            busy = true;
            if (armLeft != null) armLeft.Rest();
            if (armRight != null) armRight.Rest();
            if (motor != null) { motor.Stop(); motor.crouch = 0f; }
            Sfx.Play("Warden Ruf", robot.Center, 0.8f, 1.15f);
            Fx.Spawn("Dampfstoss", robot.Center, Quaternion.LookRotation(Vector3.up), 3f, null, 3f);
            yield return new WaitForSeconds(0.5f);
            Prune();
            fortress.SetForm(true);
            yield return null;
            while (fortress.Busy) yield return null;
            salvoTimer = 1.6f; waspTimer = 5f;
            busy = false;
            Set(Phase.Fortress);
        }

        void Fortress(float dt, Vector3 target, float dist)
        {
            // dreht sich schwerfällig mit
            Vector3 d = target - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 1f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 26f * dt);

            salvoTimer -= dt;
            if (salvoTimer <= 0f && !attacking) StartCoroutine(Salvo(target, dist));

            waspTimer -= dt;
            if (waspTimer <= 0f)
            {
                waspTimer = 15f;
                wasps.RemoveAll(w => w == null || !w.IsAlive);
                var prefab = GameLibrary.Prefab("Wasp A");
                for (int i = 0; prefab != null && hatches != null && i < hatches.Length && wasps.Count < 3; i++)
                {
                    var go = Instantiate(prefab, hatches[i].position, hatches[i].rotation);
                    var r = go.GetComponent<Robot>();
                    r.groupId = robot.groupId;
                    r.SetDisposition(Disposition.Hostile);
                    var rd = go.GetComponent<RobotDamage>();
                    if (rd != null) rd.dropChance = 0.5f;
                    wasps.Add(r);
                    Fx.Spawn("Dampfstoss", hatches[i].position, hatches[i].rotation, 2f, null, 1.2f);
                    Sfx.Play("Einrasten schwer", hatches[i].position, 0.8f, 1.3f);
                }
            }
        }

        IEnumerator Salvo(Vector3 target, float dist)
        {
            attacking = true;
            int shells = robot.Health / robot.maxHealth < 0.5f ? 5 : 3;
            var pm = Game.Player != null ? Game.Player.GetComponent<Player.PlayerMotor>() : null;
            for (int i = 0; i < shells; i++)
            {
                Vector3 aim = Game.PlayerPosition;
                float flight = Mathf.Clamp(Vector3.Distance(aim, transform.position) / 22f, 1.5f, 2.6f);
                if (pm != null) aim += new Vector3(pm.Velocity.x, 0, pm.Velocity.z) * flight * (i == 0 ? 1f : Random.Range(0.2f, 1.1f));
                if (i > 0) aim += new Vector3(Random.Range(-7f, 7f), 0, Random.Range(-7f, 7f));
                // nie auf sich selbst
                Vector3 off = aim - transform.position; off.y = 0f;
                if (off.magnitude < 9f) aim = transform.position + off.normalized * 9f;
                MortarShell.Launch(mortarMuzzle != null ? mortarMuzzle.position : robot.Center + Vector3.up * 3f, aim, flight, 6.5f, 34f, gameObject);
                Game.View?.Shake(0.25f, 0.2f);
                yield return new WaitForSeconds(0.32f);
            }
            // Kühlschächte öffnen: jetzt ist er verwundbar
            ventOpen = 3.6f;
            if (ventPoints != null) foreach (var v in ventPoints) if (v != null) Fx.Spawn("Dampfstoss", v.position, v.rotation, 3f, null, 1.6f);
            Sfx.Play("Zischen", robot.Center);
            salvoTimer = 5.4f;
            attacking = false;
        }

        // ------------------------------------------------------------------ Phase 3: Sturm

        IEnumerator ToStorm()
        {
            busy = true;
            Sfx.Play("Warden Ruf", robot.Center, 1f, 0.85f);
            Game.View?.Shake(0.5f, 1f);
            yield return new WaitForSeconds(0.4f);
            fortress.SetForm(false);
            yield return null;
            while (fortress.Busy) yield return null;
            // wirft die Panzerung ab
            if (damage != null) damage.ShedAll(robot.Center);
            Fx.Spawn("Explosion", robot.Center, Quaternion.identity, 4f, null, 1.6f);
            Sfx.Play("Explosion", robot.Center);
            yield return new WaitForSeconds(0.35f);
            Prune();
            storm.SetForm(true);
            yield return null;
            while (storm.Busy) yield return null;
            if (motor != null) { motor.maxSpeed = baseSpeed * 2.1f; motor.acceleration = 22f; }
            beamTimer = 2.2f; chargeTimer = 7f;
            busy = false;
            Set(Phase.Storm);
        }

        void Storm(float dt, Vector3 target, float dist, bool los)
        {
            if (attacking) return;
            if (stunned > 0f) { if (motor != null) motor.Stop(); return; }
            if (motor != null)
            {
                if (dist > 16f) motor.MoveTo(target, 1f, 12f);
                else { motor.Stop(); motor.Face(target); }
            }
            beamTimer -= dt; chargeTimer -= dt;
            if (beamTimer <= 0f && dist > 7f && dist < 75f) { StartCoroutine(BeamSweep()); return; }
            if (chargeTimer <= 0f && dist > 13f && dist < 60f && los) StartCoroutine(Charge());
        }

        IEnumerator BeamSweep()
        {
            attacking = true;
            beamTimer = 9.5f;
            if (motor != null) { motor.Stop(); motor.turnSpeed = 150f; }
            Vector3 to = Game.PlayerPosition - transform.position; to.y = 0f;
            float centre = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            float range = Mathf.Clamp(to.magnitude + 12f, 24f, 80f);
            sweepSide = -sweepSide;
            float from = centre - 48f * sweepSide, until = centre + 48f * sweepSide;
            // ausholen: dünner Zielstrahl, steigender Ton
            Sfx.Play("Strahl Aufladen", robot.Center);
            float t = 0f;
            while (t < 1.15f)
            {
                t += Time.deltaTime;
                AimAt(from, range);
                DrawBeam(0.05f + 0.03f * Mathf.Sin(t * 40f), 0f, range);
                yield return null;
            }
            if (motor != null) motor.turnSpeed = 60f;
            if (beamLoop == null) beamLoop = Sfx.Loop(gameObject, "Strahl", 1f, 1f);
            if (beamLoop != null) beamLoop.volume = 0.9f;
            t = 0f;
            float burn = 0f, sparks = 0f;
            const float sweep = 2.9f;
            while (t < sweep)
            {
                float dt = Time.deltaTime;
                t += dt;
                AimAt(Mathf.Lerp(from, until, t / sweep), range);
                burn += dt; sparks -= dt;
                bool tickNow = burn >= 0.12f;
                DrawBeam(0.5f + 0.08f * Mathf.Sin(t * 60f), tickNow ? 38f * burn : 0f, range, sparks <= 0f);
                if (tickNow) burn = 0f;
                if (sparks <= 0f) sparks = 0.07f;
                Game.View?.Shake(0.08f, 0.1f);
                yield return null;
            }
            EndBeam();
            if (motor != null) motor.turnSpeed = baseTurn;
            // überhitzt: Dampf, der Kern liegt offen
            stunned = 2.6f;
            if (ventPoints != null) foreach (var v in ventPoints) if (v != null) Fx.Spawn("Dampfstoss", v.position, v.rotation, 3f, null, 1.6f);
            Sfx.Play("Zischen", robot.Center);
            attacking = false;
        }

        void AimAt(float yaw, float range)
        {
            if (motor == null) return;
            Vector3 dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            motor.Face(transform.position + dir * range);
        }

        void DrawBeam(float width, float damageNow, float range, bool sparks = false)
        {
            if (beam == null || lanceTip == null) return;
            Vector3 origin = lanceTip.position;
            Vector3 fwd = transform.forward; fwd.y = 0f; fwd.Normalize();
            // auf Brusthöhe des Menschen zielen
            float aimY = Game.PlayerPosition.y + 1.1f;
            Vector3 dir = (fwd * range + Vector3.up * (aimY - origin.y)).normalized;
            Vector3 end = origin + dir * range * 1.1f;
            int mask = Layers.Mask(Layers.World, 0, Layers.Shield, Layers.Player);
            var hits = Physics.RaycastAll(origin, dir, range * 1.1f, mask, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue; RaycastHit hit = default; bool any = false;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider.transform.IsChildOf(transform)) continue;
                if (hits[i].distance < best) { best = hits[i].distance; hit = hits[i]; any = true; }
            }
            if (any)
            {
                end = hit.point;
                if (damageNow > 0f)
                {
                    var target = hit.collider.GetComponentInParent<IDamageable>();
                    if (target != null) target.Damage(new DamageInfo { amount = damageNow, point = end, direction = dir, source = gameObject });
                }
                if (sparks) Fx.Spawn("Treffer Funken", end, hit.normal, 1.2f, damageNow > 0f || width > 0.2f ? 2.2f : 0.6f);
            }
            beam.enabled = true;
            beam.positionCount = 2;
            beam.SetPosition(0, origin);
            beam.SetPosition(1, end);
            beam.startWidth = width; beam.endWidth = width * 0.7f;
        }

        void EndBeam()
        {
            if (beam != null) beam.enabled = false;
            if (beamLoop != null) beamLoop.volume = 0f;
        }

        IEnumerator Charge()
        {
            attacking = true;
            chargeTimer = 8.5f;
            if (motor == null) { attacking = false; yield break; }
            motor.Stop();
            Vector3 aim = Game.PlayerPosition;
            motor.Face(aim);
            Sfx.Play("Alarm", robot.Center, 1f, 0.6f);
            Sfx.Play("Servo schwer", transform.position, 1f, 0.8f);
            float t = 0f;
            while (t < 0.85f) { t += Time.deltaTime; motor.crouch = Mathf.Lerp(0f, 0.8f, t / 0.85f); aim = Game.PlayerPosition; motor.Face(aim); yield return null; }
            motor.crouch = 0.3f;
            Vector3 dir = aim - transform.position; dir.y = 0f; dir.Normalize();
            Vector3 goal = aim + dir * 16f;
            float speed = motor.maxSpeed, accel = motor.acceleration;
            motor.maxSpeed = 21f; motor.acceleration = 70f;
            motor.MoveTo(goal, 1f, 2f);
            t = 0f;
            bool hitPlayer = false, crashed = false;
            float stuck = 0f;
            while (t < 2.4f && !motor.Arrived)
            {
                t += Time.deltaTime;
                Vector3 p = Game.PlayerPosition - transform.position;
                if (!hitPlayer && new Vector2(p.x, p.z).magnitude < 4.4f && Mathf.Abs(p.y) < 5f)
                {
                    hitPlayer = true;
                    var hp = Game.Player.GetComponent<IDamageable>();
                    if (hp != null) hp.Damage(new DamageInfo { amount = 42f, point = transform.position, direction = dir, source = gameObject });
                    var pm = Game.Player.GetComponent<Player.PlayerMotor>();
                    if (pm != null && !pm.Frozen) pm.AddImpulse((dir + Vector3.Cross(Vector3.up, dir) * (Random.value < 0.5f ? -0.6f : 0.6f)).normalized * 13f + Vector3.up * 6f);
                    Game.View?.Shake(1f, 0.5f);
                }
                // gegen eine Säule gerannt?
                stuck = t > 0.4f && (motor.Blocked || motor.Speed < 3f) ? stuck + Time.deltaTime : 0f;
                if (stuck > 0.18f) { crashed = true; break; }
                if (Random.value < Time.deltaTime * 14f) Fx.Spawn("Treffer Staub", transform.position + Vector3.up * 0.2f, Vector3.up, 1.5f, 3f);
                yield return null;
            }
            motor.Stop();
            motor.maxSpeed = speed; motor.acceleration = accel; motor.crouch = 0f;
            if (crashed)
            {
                // benommen: der Kern liegt offen
                stunned = 3.4f;
                Fx.Spawn("Treffer Funken", robot.Center + transform.forward * 1.5f, -transform.forward, 2f, 4f);
                Sfx.Play("Einrasten schwer", robot.Center, 1f, 0.6f);
                Sfx.Play("Zischen", robot.Center);
                Game.View?.Shake(Mathf.Clamp01(1.2f - Vector3.Distance(Game.PlayerPosition, transform.position) / 50f), 0.5f);
            }
            else yield return new WaitForSeconds(0.8f);
            attacking = false;
        }

        // ------------------------------------------------------------------ Untergang

        IEnumerator Die()
        {
            Set(Phase.Dying);
            busy = true;
            EndBeam();
            if (motor != null) { motor.Stop(); motor.frozen = true; }
            if (armLeft != null) armLeft.Rest();
            if (armRight != null) armRight.Rest();
            Sfx.Play("Warden Ruf", robot.Center, 1f, 0.55f);
            float t = 0f, next = 0f;
            while (t < 3.6f)
            {
                t += Time.deltaTime;
                if (t >= next)
                {
                    next = t + Mathf.Lerp(0.5f, 0.14f, t / 3.6f);
                    Vector3 p = robot.Center + new Vector3(Random.Range(-1.3f, 1.3f), Random.Range(-2f, 2.4f), Random.Range(-1.3f, 1.3f));
                    Fx.Spawn("Explosion", p, Quaternion.identity, 3f, null, Random.Range(0.4f, 0.9f));
                    Sfx.Play("Explosion", p, 0.6f, Random.Range(1.1f, 1.5f));
                    Game.View?.Shake(0.3f, 0.2f);
                    if (motor != null) motor.crouch = Random.Range(0.1f, 0.7f);
                }
                SetEyes(Random.value < 0.6f);
                yield return null;
            }
            // Beute: je eine Kapsel
            string[] loot = { "Kapsel Thunderhead", "Kapsel Aegis", "Kapsel Hornet", "Kapsel Nano" };
            for (int i = 0; i < loot.Length; i++)
            {
                var prefab = GameLibrary.Prefab(loot[i]);
                if (prefab == null) continue;
                Vector3 p = transform.position + Quaternion.Euler(0, i * 90f + 30f, 0) * Vector3.forward * 5.5f;
                RobotMotor.SampleGround(p, out float gy, out _);
                Instantiate(prefab, new Vector3(p.x, gy, p.z), Quaternion.Euler(0, Random.value * 360f, 0));
            }
            foreach (var w in wasps) if (w != null && w.IsAlive) w.Damage(new DamageInfo { amount = 9999f, point = w.transform.position, direction = Vector3.up, source = gameObject });
            Defeated?.Invoke();
            robot.DamageFilter = null;
            robot.Damage(new DamageInfo { amount = 99999f, point = robot.Center, direction = Vector3.up, source = Game.Player, fromPlayer = true, explosive = true });
        }

        // ------------------------------------------------------------------ Anzeige am Körper

        void Glow(float dt)
        {
            // Kern: glimmt in Phase 1 kaum, pulsiert offen in Phase 3; Schächte leuchten, wenn er verwundbar ist
            float want = State == Phase.Dormant ? 0f : State == Phase.Storm ? (stunned > 0f ? 1.6f : 1f) : State == Phase.Fortress ? (ventOpen > 0f ? 1.2f : 0.3f) : 0.25f;
            if (State == Phase.Dying) want = Random.Range(0.2f, 2f);
            coreLevel = Mathf.MoveTowards(coreLevel, want, dt * 2.5f);
            float pulse = 0.8f + 0.2f * Mathf.Sin(Time.time * (State == Phase.Storm ? 9f : 3f));
            if (coreGlow != null)
            {
                coreGlow.GetPropertyBlock(block);
                block.SetFloat("_Intensity", coreLevel * 9f * pulse);
                coreGlow.SetPropertyBlock(block);
            }
            if (coreLight != null) { coreLight.intensity = coreLevel * 26f * pulse; coreLight.enabled = coreLevel > 0.02f; }
            if (ventGlow != null)
            {
                float v = Vulnerable ? 9f * pulse : (State == Phase.Dormant ? 0f : 0.4f);
                foreach (var r in ventGlow)
                {
                    if (r == null) continue;
                    r.GetPropertyBlock(block);
                    block.SetFloat("_Intensity", v);
                    r.SetPropertyBlock(block);
                }
            }
        }
    }
}
