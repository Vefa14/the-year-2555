using System.Collections;
using UnityEngine;
using Y2555.Audio;
using Y2555.Core;
using Y2555.World;

namespace Y2555.Player
{
    /// <summary>Leben des Spielers, Erholung, Tod und Rückkehr am letzten friedlichen Ort.</summary>
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        public float maxHealth = 100f;
        public float regenDelay = 5.5f;
        public float regenRate = 8f;

        public float Health { get; private set; }
        public bool IsAlive { get; private set; } = true;
        public int LastHaven { get; private set; }
        public float LastDamageTime { get; private set; } = -100f;
        /// <summary>0..1 – wie stark gerade Schaden zu sehen sein soll.</summary>
        public float HurtFlash { get; private set; }
        /// <summary>0..1 – Schwarzblende beim Sterben und Zurückkehren.</summary>
        public float Blackout { get; private set; }
        public bool Invulnerable { get; set; }
        /// <summary>Schadensminderung durch Schilde von Begleitern (0 = keine, 1 = voll).</summary>
        public float Shielding { get; set; }

        PlayerMotor motor;

        void Awake()
        {
            Health = maxHealth;
            motor = GetComponent<PlayerMotor>();
        }

        void Update()
        {
            HurtFlash = Mathf.MoveTowards(HurtFlash, 0f, Time.deltaTime * 1.4f);
            if (!IsAlive) return;
            if (Health < maxHealth && Time.time - LastDamageTime > regenDelay)
                Health = Mathf.Min(maxHealth, Health + regenRate * Time.deltaTime);

            // Rückkehrpunkt merken, sobald eine friedliche Zone betreten wird
            Vector3 p = transform.position;
            for (int i = 0; i < WorldMap.Havens.Length; i++)
            {
                var h = WorldMap.Havens[i];
                if (Vector2.Distance(new Vector2(p.x, p.z), h.pos) < h.radius * 0.7f) { LastHaven = i; break; }
            }
        }

        public void Heal(float amount)
        {
            if (!IsAlive) return;
            Health = Mathf.Min(maxHealth, Health + amount);
        }

        public void Damage(DamageInfo info)
        {
            if (!IsAlive || Invulnerable) return;
            float amount = info.amount * (1f - Mathf.Clamp01(Shielding));
            if (amount <= 0f) return;
            Health -= amount;
            LastDamageTime = Time.time;
            HurtFlash = Mathf.Clamp01(HurtFlash + amount / 28f);
            Game.View?.Shake(Mathf.Clamp01(amount / 30f) * 0.55f, 0.22f);
            GameEvents.RaisePlayerDamaged(amount);
            Sfx.Play2D("Treffer Spieler", Mathf.Clamp01(0.5f + amount / 40f));
            if (Health <= 0f) StartCoroutine(DieAndReturn());
        }

        public static Vector3 HavenSpawn(int index)
        {
            var h = WorldMap.Havens[Mathf.Clamp(index, 0, WorldMap.Havens.Length - 1)];
            Vector2 p = index == 0 ? WorldMap.PodSite + new Vector2(-9f, -4f) : h.pos;
            // zu Hause wacht man vor der eigenen Tür auf
            if (h.pos == WorldMap.HomeSite) p = WorldMap.HomeWorld(-8f, 2f);
            return WorldMap.OnGround(p, 1.2f);
        }

        IEnumerator DieAndReturn()
        {
            IsAlive = false;
            Health = 0f;
            if (motor != null) motor.Frozen = true;
            if (Game.Input != null) Game.Input.Enabled = false;
            GameEvents.RaisePlayerDied();
            Sfx.Play2D("Anzug Ausfall");
            float t = 0f;
            while (t < 1.6f)
            {
                t += Time.deltaTime;
                Blackout = Mathf.Clamp01(t / 1.4f);
                if (Game.View is CameraRig.FirstPersonRig rig) rig.extraRoll = Mathf.Lerp(0f, 28f, Blackout);
                yield return null;
            }
            yield return new WaitForSeconds(0.9f);

            // Zu Hause wacht man im eigenen Bett auf – wie am ersten Morgen.
            var bed = WorldMap.Havens[Mathf.Clamp(LastHaven, 0, WorldMap.Havens.Length - 1)].pos == WorldMap.HomeSite ? FindFirstObjectByType<Home.Bed>() : null;
            if (bed != null && bed.edge != null)
            {
                if (motor != null) motor.Teleport(bed.edge.position, bed.edge.eulerAngles.y);
                if (Game.View is CameraRig.FirstPersonRig rigHome) rigHome.extraRoll = 0f;
                float settle = 0f;
                while (settle < 0.8f) { settle += Time.unscaledDeltaTime; yield return null; }
                Health = maxHealth;
                IsAlive = true;
                GameEvents.RaisePlayerRespawned();
                yield return bed.WakeFirst(gameObject);
                if (Game.Input != null) Game.Input.Enabled = true;
                Blackout = 0f;
                yield break;
            }

            Vector3 spawn = HavenSpawn(LastHaven);
            if (motor != null) motor.Teleport(spawn, 80f);
            if (Game.View is CameraRig.FirstPersonRig rig2) rig2.extraRoll = 0f;
            // dem Streaming Zeit geben, den Ort zu laden
            float wait = 0f;
            while (wait < 0.8f) { wait += Time.unscaledDeltaTime; yield return null; }
            if (Physics.Raycast(spawn + Vector3.up * 60f, Vector3.down, out var hit, 200f, Layers.Solid) && motor != null)
                motor.Teleport(hit.point + Vector3.up * 0.2f, 80f);

            Health = maxHealth;
            IsAlive = true;
            if (motor != null) motor.Frozen = false;
            if (Game.Input != null) Game.Input.Enabled = true;
            GameEvents.RaisePlayerRespawned();
            t = 0f;
            while (t < 1.2f)
            {
                t += Time.deltaTime;
                Blackout = 1f - Mathf.Clamp01(t / 1.2f);
                yield return null;
            }
            Blackout = 0f;
        }

        /// <summary>Für Sequenzen (Landung): Schwarzblende von außen setzen.</summary>
        public void SetBlackout(float value) => Blackout = Mathf.Clamp01(value);
    }
}
