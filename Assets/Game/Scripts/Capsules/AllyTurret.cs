using UnityEngine;
using Y2555.Core;
using Y2555.Robots;

namespace Y2555.Capsules
{
    /// <summary>HORNET: kleines automatisches Geschütz, das für den Spieler kämpft.</summary>
    public class AllyTurret : MonoBehaviour
    {
        Robot robot;
        Deployable deployable;
        bool linked;

        void OnEnable()
        {
            robot = GetComponent<Robot>();
            deployable = GetComponent<Deployable>();
            var brain = GetComponent<RobotBrain>();
            if (robot != null)
            {
                robot.isFriend = false;
                robot.SetDisposition(Disposition.Friendly);
                if (!linked) { robot.Damaged += Relay; linked = true; }
            }
            if (brain != null) { brain.enabled = true; brain.HackedUntil = Time.time + 100000f; }
            if (robot != null) robot.Beep("Roboter Piep", 1.5f);
        }

        void OnDestroy() { if (robot != null && linked) robot.Damaged -= Relay; }

        /// <summary>Treffer gehen an den Aufbau – ist er verbraucht, zerfällt das Geschütz.</summary>
        void Relay(Robot r, DamageInfo info)
        {
            if (deployable != null && !info.fromPlayer) deployable.Damage(info);
        }
    }
}
