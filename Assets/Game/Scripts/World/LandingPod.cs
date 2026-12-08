using System.Collections;
using UnityEngine;
using Y2555.Audio;
using Y2555.CameraRig;
using Y2555.Core;
using Y2555.Friends;
using Y2555.Player;

namespace Y2555.World
{
    /// <summary>
    /// Der Spielstart: Die Landekapsel schlägt im Morgengrauen ein, die Luke öffnet sich zischend,
    /// Staub legt sich – und der Blick fällt auf die überwucherte Megastadt. Kein Text, keine Erklärung.
    /// </summary>
    public class LandingPod : MonoBehaviour
    {
        public Transform hatch;
        public Transform seat;
        public Transform exitPoint;
        public Transform[] steamPoints;
        public Light cabinLight;
        public Renderer[] heatGlow;
        public Unit7 unit7;
        public float hatchAngle = 112f;
        public bool playIntro = true;

        public bool IntroDone { get; private set; }
        public bool HatchOpen { get; private set; }

        Quaternion hatchClosed;
        MaterialPropertyBlock block;

        void Awake()
        {
            if (hatch != null) hatchClosed = hatch.localRotation;
            block = new MaterialPropertyBlock();
        }

        IEnumerator Start()
        {
            // warten, bis der Spieler in der Szene steht
            while (Game.Player == null) yield return null;
            if (!playIntro)
            {
                OpenInstantly();
                IntroDone = true;
                yield break;
            }
            yield return Intro();
        }

        void OpenInstantly()
        {
            if (hatch != null) hatch.localRotation = hatchClosed * Quaternion.Euler(-hatchAngle, 0, 0);
            HatchOpen = true;
            SetHeat(0f);
            if (cabinLight != null) cabinLight.intensity = 0.4f;
        }

        void SetHeat(float k)
        {
            if (heatGlow == null) return;
            foreach (var r in heatGlow)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetFloat("_Intensity", 9f * k);
                r.SetPropertyBlock(block);
            }
        }

        IEnumerator Intro()
        {
            var player = Game.Player;
            var motor = player.GetComponent<PlayerMotor>();
            var health = player.GetComponent<PlayerHealth>();
            var rig = Game.View as FirstPersonRig;
            var hud = UI.Hud.Instance;
            float yaw = seat.eulerAngles.y;

            motor.Frozen = true;
            motor.Teleport(seat.position, yaw);
            health.Invulnerable = true;
            health.SetBlackout(1f);
            if (hud != null) hud.Hidden = true;
            if (rig != null) { rig.LookEnabled = false; rig.Yaw = yaw; rig.Pitch = -4f; }
            if (cabinLight != null) cabinLight.intensity = 0f;
            SetHeat(1f);

            // Abstieg: im Dunkeln, es dröhnt und rüttelt
            Sfx.Play2D("Kapsel Abstieg");
            float t = 0f;
            while (t < 4.6f)
            {
                t += Time.deltaTime;
                Game.View?.Shake(Mathf.Lerp(0.15f, 1.1f, t / 4.6f), 0.2f);
                yield return null;
            }

            // Einschlag
            Sfx.Play2D("Kapsel Einschlag");
            Game.View?.Shake(2.4f, 1.3f);
            Fx.Spawn("Staubstoss", transform.position + Vector3.up * 0.4f, Vector3.up, 9f, 2.2f);
            GameEvents.RaiseNoise(transform.position, 400f, gameObject);
            yield return new WaitForSeconds(1.5f);

            // Notlicht geht an, die Kabine wird sichtbar
            t = 0f;
            while (t < 1.6f)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / 1.6f);
                health.SetBlackout(1f - k);
                if (cabinLight != null) cabinLight.intensity = k * 1.1f * (0.8f + 0.2f * Mathf.Sin(Time.time * 31f));
                yield return null;
            }
            health.SetBlackout(0f);
            if (rig != null) rig.LookEnabled = true;
            yield return new WaitForSeconds(1.1f);

            // Luke: Druckausgleich, dann schwingt sie auf
            Sfx.Play("Zischen", hatch.position);
            if (steamPoints != null)
                foreach (var p in steamPoints) if (p != null) Fx.Spawn("Dampfstoss", p.position, p.rotation, 4f);
            yield return new WaitForSeconds(0.7f);
            Sfx.Play("Luke", hatch.position);
            t = 0f;
            const float openTime = 2.6f;
            while (t < openTime)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / openTime);
                // schwer anlaufend, federnd einrastend
                float e = 1f - Mathf.Pow(1f - k, 2.4f);
                e += Mathf.Sin(k * Mathf.PI * 3f) * 0.012f * (1f - k);
                hatch.localRotation = hatchClosed * Quaternion.Euler(-hatchAngle * e, 0, 0);
                SetHeat(1f - k * 0.7f);
                if (cabinLight != null) cabinLight.intensity = Mathf.Lerp(1.1f, 0.15f, k);
                yield return null;
            }
            Sfx.Play("Einrasten", hatch.position);
            Game.View?.Shake(0.25f, 0.2f);
            HatchOpen = true;
            motor.Frozen = false;
            health.Invulnerable = false;

            // Staub legt sich, dann darf die Anzeige erscheinen
            yield return new WaitForSeconds(2.2f);
            if (hud != null) hud.Hidden = false;
            IntroDone = true;

            // UNIT-7 kommt vorbei, sobald der Spieler draußen steht (oder nach einer Weile)
            float wait = 0f;
            while (wait < 14f && Vector3.Distance(player.transform.position, exitPoint.position) > 2.8f)
            {
                wait += Time.deltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(1.2f);
            if (unit7 != null) unit7.BeginEncounter();

            // die Hitze verfliegt
            t = 0f;
            while (t < 40f) { t += Time.deltaTime; SetHeat(0.3f * (1f - t / 40f)); yield return null; }
            SetHeat(0f);
        }
    }
}
