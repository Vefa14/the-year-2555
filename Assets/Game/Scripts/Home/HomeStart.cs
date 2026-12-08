using System.Collections;
using UnityEngine;
using Y2555.Core;
using Y2555.Friends;

namespace Y2555.Home
{
    /// <summary>
    /// Der Spielbeginn: Man wacht im eigenen Bett auf. Morgenlicht in der Glasfront, der Wald dahinter –
    /// und sobald man vor die Tür tritt, rollt UNIT-7 durchs Gras. Kein Text, keine Erklärung.
    /// </summary>
    public class HomeStart : MonoBehaviour
    {
        public Bed bed;
        public Unit7 unit7;
        /// <summary>Vor der Haustür: Tritt der Spieler hier heraus, beginnt UNIT-7s Auftritt.</summary>
        public Transform doorstep;
        public bool playIntro = true;

        /// <summary>Der Spieler steht und kann sich bewegen.</summary>
        public bool Done { get; private set; }

        IEnumerator Start()
        {
            while (Game.Player == null) yield return null;
            var hud = UI.Hud.Instance;
            if (playIntro && bed != null)
            {
                if (hud != null) hud.Hidden = true;
                yield return bed.WakeFirst(Game.Player);
                yield return new WaitForSeconds(0.6f);
                if (hud != null) hud.Hidden = false;
            }
            Done = true;

            // UNIT-7 kommt, sobald der Spieler vor die Tür tritt. Wer lange im Haus bleibt, wird nicht gestört –
            // erst wenn er das Haus auf anderem Weg verlassen hat, sucht UNIT-7 ihn von selbst.
            Transform player = Game.Player.transform;
            float wait = 0f;
            while (doorstep != null && Vector3.Distance(player.position, doorstep.position) > 4f)
            {
                wait += Time.deltaTime;
                if (wait > 45f && (bed == null || Vector3.Distance(player.position, bed.transform.position) > 16f)) break;
                yield return null;
            }
            yield return new WaitForSeconds(0.9f);
            if (unit7 != null) unit7.BeginEncounter();
        }
    }
}
