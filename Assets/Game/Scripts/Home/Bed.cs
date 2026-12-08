using System.Collections;
using UnityEngine;
using Y2555.Audio;
using Y2555.CameraRig;
using Y2555.Core;
using Y2555.Player;
using Y2555.Weapons;
using Y2555.World;

namespace Y2555.Home
{
    /// <summary>
    /// Das Bett im Zuhause. Wer eines der beiden Zeichen wählt (Sonnenaufgang: 8 Stunden, Mittagssonne: 15 Stunden), legt sich hin:
    /// hinsetzen, zurücksinken, die Lider werden schwer, über dem Bett zieht im Dachauge die Nacht vorbei, dann wacht man auf.
    /// </summary>
    public class Bed : MonoBehaviour
    {
        /// <summary>Augpunkt im Liegen: Kopf auf dem Kissen, +z zeigt zum Fußende.</summary>
        public Transform pillow;
        /// <summary>Hier sitzt man auf der Bettkante und steht nach dem Aufwachen auf (+z = Blickrichtung beim Aufstehen).</summary>
        public Transform edge;
        public Light nightLight;
        /// <summary>Blick im Liegen: halb aufgerichtet auf den Kissen, über das Fußende hinaus durch die Glasfront.</summary>
        public float liePitch = 12f;

        public bool Busy { get; private set; }
        /// <summary>Zuletzt verschlafene Stunden (für Probeläufe).</summary>
        public float LastSlept { get; private set; }

        public bool CanSleep(GameObject actor)
        {
            if (Busy || actor == null || Atmosphere.Instance == null) return false;
            var health = actor.GetComponent<PlayerHealth>();
            if (health == null || !health.IsAlive) return false;
            return !Combat.Active;
        }

        public void Sleep(GameObject actor, float hours)
        {
            if (!CanSleep(actor)) return;
            StartCoroutine(Run(actor, hours));
        }

        static float Ease(float t) => t * t * (3f - 2f * t);

        IEnumerator Run(GameObject actor, float hours)
        {
            Busy = true;
            var motor = actor.GetComponent<PlayerMotor>();
            var cc = actor.GetComponent<CharacterController>();
            var health = actor.GetComponent<PlayerHealth>();
            var arsenal = actor.GetComponent<PlayerArsenal>();
            var rig = Game.View as FirstPersonRig;
            var atmo = Atmosphere.Instance;
            bool hadInput = Game.Input != null && Game.Input.Enabled;
            if (Game.Input != null) Game.Input.Enabled = false;
            if (motor != null) motor.Frozen = true;
            if (cc != null) cc.enabled = false;
            if (arsenal != null) arsenal.Suppressed = true;
            if (health != null) health.Invulnerable = true;

            float eye = rig != null ? rig.standHeight : 1.68f;
            Vector3 startPos = actor.transform.position;
            float startYaw = Game.View != null ? Game.View.Yaw : actor.transform.eulerAngles.y;
            float startPitch = Game.View != null ? Game.View.Pitch : 0f;
            // Körperlage, bei der das Auge an der gewünschten Stelle sitzt
            Vector3 sitPos = edge.position - Vector3.up * (eye - 0.62f);
            float sitYaw = edge.eulerAngles.y;
            Vector3 liePos = pillow.position - Vector3.up * eye;
            float lieYaw = pillow.eulerAngles.y;

            // 1) an die Bettkante treten und sich setzen
            Sfx.Play("Bett Setzen", edge.position, 0.7f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.15f)
            {
                float k = Ease(t);
                Pose(actor, Vector3.Lerp(startPos, sitPos, k), Mathf.LerpAngle(startYaw, sitYaw, k), Mathf.Lerp(startPitch, -10f, k), 0f);
                yield return null;
            }
            yield return new WaitForSeconds(0.35f);

            // 2) zurücksinken: der Blick wandert über die Decke zum Dachauge
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.7f)
            {
                float k = Ease(t);
                Vector3 p = Vector3.Lerp(sitPos, liePos, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.08f;
                Pose(actor, p, Mathf.LerpAngle(sitYaw, lieYaw, k), Mathf.Lerp(-10f, liePitch, k), Mathf.Sin(k * Mathf.PI) * 5f);
                yield return null;
            }
            Pose(actor, liePos, lieYaw, liePitch, 0f);
            Sfx.Play2D("Schlaf", 0.8f);

            // 3) die Lider werden schwer: zweimal fallen sie zu
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.8f)
            {
                float lids = Mathf.Max(Mathf.Sin(Mathf.Clamp01(t * 2.2f) * Mathf.PI) * 0.75f, Mathf.Clamp01((t - 0.5f) * 2f) * 0.62f);
                if (health != null) health.SetBlackout(lids);
                yield return null;
            }

            // 4) Schlaf: die Zeit läuft, im Dachauge wandern Sterne und Dämmerung; in der Mitte ist es ganz dunkel
            float from = atmo.hour;
            bool wasRunning = atmo.running;
            atmo.running = false;
            float span = Mathf.Lerp(5.2f, 7f, Mathf.InverseLerp(8f, 15f, hours));
            for (float t = 0f; t < 1f; t += Time.deltaTime / span)
            {
                float k = Ease(t);
                atmo.hour = Mathf.Repeat(from + hours * k, 24f);
                float deep = Mathf.Sin(t * Mathf.PI);
                if (health != null) { health.SetBlackout(Mathf.Lerp(0.62f, 1f, Mathf.Clamp01(deep * 1.7f))); health.Heal(health.maxHealth * Time.deltaTime / span * 1.5f); }
                if (nightLight != null) nightLight.intensity = Mathf.MoveTowards(nightLight.intensity, 0f, Time.deltaTime * 2f);
                Pose(actor, liePos + Vector3.up * Mathf.Sin(Time.time * 0.9f) * 0.006f, lieYaw, liePitch + Mathf.Sin(Time.time * 0.7f) * 0.6f, 0f);
                yield return null;
            }
            atmo.hour = Mathf.Repeat(from + hours, 24f);
            atmo.running = wasRunning;
            LastSlept = hours;
            if (health != null) health.Heal(health.maxHealth);

            // 5) aufwachen: blinzeln, aufsetzen, aufstehen
            yield return Rise(actor, liePos, lieYaw, sitPos, sitYaw, 0.62f);
            if (Game.Input != null) Game.Input.Enabled = hadInput;
            Busy = false;
        }

        /// <summary>
        /// Spielbeginn: Der Spieler liegt im Bett und wacht auf – ein paar Atemzüge im Dunkeln, die Lider öffnen sich,
        /// Morgenlicht in der Glasfront, aufsetzen, aufstehen.
        /// </summary>
        public IEnumerator WakeFirst(GameObject actor)
        {
            Busy = true;
            var motor = actor.GetComponent<PlayerMotor>();
            var cc = actor.GetComponent<CharacterController>();
            var health = actor.GetComponent<PlayerHealth>();
            var arsenal = actor.GetComponent<PlayerArsenal>();
            var rig = Game.View as FirstPersonRig;
            bool hadInput = Game.Input != null && Game.Input.Enabled;
            if (Game.Input != null) Game.Input.Enabled = false;
            if (motor != null) motor.Frozen = true;
            if (cc != null) cc.enabled = false;
            if (arsenal != null) arsenal.Suppressed = true;
            if (health != null) { health.Invulnerable = true; health.SetBlackout(1f); }
            float eye = rig != null ? rig.standHeight : 1.68f;
            Vector3 sitPos = edge.position - Vector3.up * (eye - 0.62f);
            float sitYaw = edge.eulerAngles.y;
            Vector3 liePos = pillow.position - Vector3.up * eye;
            float lieYaw = pillow.eulerAngles.y;
            for (float t = 0f; t < 2.4f; t += Time.deltaTime)
            {
                Pose(actor, liePos + Vector3.up * Mathf.Sin(Time.time * 0.9f) * 0.006f, lieYaw, liePitch, 0f);
                if (health != null) health.SetBlackout(1f);
                yield return null;
            }
            yield return Rise(actor, liePos, lieYaw, sitPos, sitYaw, 1f);
            if (Game.Input != null) Game.Input.Enabled = hadInput;
            Busy = false;
        }

        /// <summary>Lider auf (von fromLids bis offen), aufsetzen, aufstehen, Steuerung zurückgeben.</summary>
        IEnumerator Rise(GameObject actor, Vector3 liePos, float lieYaw, Vector3 sitPos, float sitYaw, float fromLids)
        {
            var motor = actor.GetComponent<PlayerMotor>();
            var cc = actor.GetComponent<CharacterController>();
            var health = actor.GetComponent<PlayerHealth>();
            var arsenal = actor.GetComponent<PlayerArsenal>();
            var rig = Game.View as FirstPersonRig;
            Sfx.Play2D("Aufwachen", 0.7f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 2.2f)
            {
                float lids = Mathf.Lerp(fromLids, 0f, Ease(Mathf.Clamp01(t * 1.25f))) + Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * Mathf.PI * 3f)), 6f) * 0.5f * (1f - t);
                if (health != null) health.SetBlackout(lids);
                Pose(actor, liePos, lieYaw, liePitch, 0f);
                yield return null;
            }
            if (health != null) health.SetBlackout(0f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.6f)
            {
                float k = Ease(t);
                Vector3 p = Vector3.Lerp(liePos, sitPos, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.08f;
                Pose(actor, p, Mathf.LerpAngle(lieYaw, sitYaw, k), Mathf.Lerp(liePitch, -6f, k), -Mathf.Sin(k * Mathf.PI) * 4f);
                yield return null;
            }
            Vector3 standPos = edge.position + edge.forward * 0.4f;
            standPos.y = edge.position.y - 0.62f;
            if (Physics.Raycast(standPos + Vector3.up * 1.2f, Vector3.down, out var hit, 3f, Layers.Solid)) standPos.y = hit.point.y;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f)
            {
                float k = Ease(t);
                Pose(actor, Vector3.Lerp(sitPos, standPos, k), sitYaw, Mathf.Lerp(-6f, 0f, k), 0f);
                yield return null;
            }
            Pose(actor, standPos, sitYaw, 0f, 0f);

            if (rig != null) { rig.extraRoll = 0f; rig.extraOffset = Vector3.zero; }
            if (cc != null) cc.enabled = true;
            if (motor != null) { motor.Teleport(standPos + Vector3.up * 0.05f, sitYaw); motor.Frozen = false; }
            if (arsenal != null) arsenal.Suppressed = false;
            if (health != null) health.Invulnerable = false;
        }

        static void Pose(GameObject actor, Vector3 position, float yaw, float pitch, float roll)
        {
            actor.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            if (Game.View != null) { Game.View.Yaw = yaw; Game.View.Pitch = pitch; }
            if (Game.View is FirstPersonRig rig) rig.extraRoll = roll;
        }
    }
}
