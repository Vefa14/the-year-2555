using UnityEngine;
using Y2555.Core;
using Y2555.Minimap;

namespace Y2555.Robots
{
    /// <summary>
    /// Haushalt eines Roboters: Kartenmarke (Freunde blau, entdeckte Gegner rot) und Ruhezustand in der Ferne,
    /// damit hunderte Einheiten in der Welt stehen können.
    /// </summary>
    public class RobotMapLink : MonoBehaviour
    {
        public float sleepDistance = 190f;

        Robot robot;
        RobotSenses senses;
        MapMarker marker;
        Behaviour[] sleepers;
        float timer;
        bool asleep;

        void Start()
        {
            robot = GetComponent<Robot>();
            senses = GetComponent<RobotSenses>();
            marker = GetComponent<MapMarker>();
            var list = new System.Collections.Generic.List<Behaviour>();
            foreach (var b in GetComponents<Behaviour>())
            {
                if (b == this || b is Robot || b is MapMarker) continue;
                if (b is RobotBrain || b is RobotMotor || b is RobotHead || b is RobotSenses || b is AudioSource) list.Add(b);
            }
            sleepers = list.ToArray();
            timer = Random.value * 0.5f;
        }

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = 0.4f;
            if (robot == null || Game.Player == null) return;
            float dist = Vector3.Distance(transform.position, Game.PlayerPosition);

            // Wer per Funk alarmiert wurde (Verstärkung), wacht auch in der Ferne auf und rückt an.
            bool alerted = senses != null && senses.Awareness >= 0.99f;
            bool sleep = dist > sleepDistance && !robot.isFriend && robot.disposition != Disposition.Hostile && !alerted;
            if (sleep != asleep)
            {
                asleep = sleep;
                for (int i = 0; i < sleepers.Length; i++) if (sleepers[i] != null) sleepers[i].enabled = !sleep;
            }

            if (marker == null) return;
            if (robot.isFriend) { marker.kind = MarkerKind.Friend; marker.visible = true; return; }
            marker.visible = false;
            if (robot.disposition == Disposition.Hostile)
            {
                marker.kind = MarkerKind.Enemy;
                // entdeckt, sobald der Spieler ihn sehen kann
                if (dist < 85f && Game.View != null && !Physics.Linecast(Game.View.Eye.position, robot.Center, Layers.Sight, QueryTriggerInteraction.Ignore))
                    marker.Reveal(7f);
            }
            else if (robot.disposition == Disposition.Friendly)
            {
                marker.kind = MarkerKind.Friend;
                marker.visible = dist < 120f;
            }
        }
    }
}
