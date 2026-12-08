using UnityEngine;
using Y2555.Audio;
using Y2555.Core;
using Y2555.Player;
using Y2555.Reputation;
using Y2555.Robots;
using Y2555.Transformation;

namespace Y2555.Friends
{
    /// <summary>Befehle des Spielers an seine Freunde: F schickt sie auf ein Ziel, V ruft NOVA.</summary>
    public class PlayerFriends : MonoBehaviour
    {
        void Update()
        {
            var input = Game.Input;
            var view = Game.View;
            if (input == null || view == null) return;
            if (input.SendFriendsPressed && Companion.Party.Count > 0)
            {
                // Ziel ist der Roboter, der dem Blick am nächsten liegt – auch einer, den UNIT-7 durch eine Wand sichtbar gemacht hat
                Robot target = null;
                float best = 7f;
                Vector3 eye = view.Eye.position, fwd = view.Eye.forward;
                for (int i = 0; i < Robot.All.Count; i++)
                {
                    var r = Robot.All[i];
                    if (r == null || r.isFriend || r.isAnimal || !r.IsAlive || r.disposition == Disposition.Friendly) continue;
                    Vector3 to = r.Center - eye;
                    float dist = to.magnitude;
                    if (dist > 140f || dist < 0.5f) continue;
                    float angle = Vector3.Angle(fwd, to);
                    // nahe Ziele dürfen weiter neben der Bildmitte stehen
                    float allowed = Mathf.Lerp(12f, 5f, Mathf.Clamp01(dist / 60f));
                    if (angle > allowed) continue;
                    float score = angle + (r.disposition == Disposition.Hostile ? 0f : 3f);
                    if (score < best) { best = score; target = r; }
                }
                if (target != null)
                {
                    foreach (var c in Companion.Party) if (c != null) c.OrderedTarget = target;
                    Fx.Spawn("Signalring", target.Center, Quaternion.LookRotation(Vector3.up), 1f, null, 0.5f);
                    Sfx.Play2D("Anzug Signal", 0.6f, 1.5f);
                    RobotXRay.Show(target, 3f);
                }
            }
            if (input.CallMountPressed)
            {
                foreach (var c in Companion.Party) if (c is Nova nova) { nova.Call(); break; }
            }
        }
    }
}
