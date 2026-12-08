using System.Collections;
using UnityEngine;
using Y2555.Audio;
using Y2555.Core;
using Y2555.Robots;

namespace Y2555.Friends
{
    /// <summary>
    /// UNIT-7: der erste Freund. Hundegroß, zusammengeschraubt, auf Rollerblade-Beinen.
    /// Rollt nach der Landung vorbei, bleibt stehen, das kaputte Auge stellt scharf: „Hi. Wie geht's?“
    /// </summary>
    public class Unit7 : Companion
    {
        public Transform[] ears;
        public float passSpeed = 0.75f;

        bool introRunning;
        float earTime;

        protected override void Awake()
        {
            base.Awake();
            beepSound = "Unit7 Piep";
            curiosity = 1f;
            followDistance = 3f;
        }

        /// <summary>Der Auftritt: quer am Spieler vorbeirollen, stutzen, grüßen.</summary>
        public void BeginEncounter()
        {
            if (introRunning || Joined) return;
            StartCoroutine(Encounter());
        }

        IEnumerator Encounter()
        {
            introRunning = true;
            busy = true;
            Transform player = Game.Player.transform;
            Transform eye = Game.View != null ? Game.View.Eye : player;

            // Bahn: einige Meter vor dem Spieler quer durchs Bild
            Vector3 fwd = Game.View != null ? Quaternion.Euler(0, Game.View.Yaw, 0) * Vector3.forward : player.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 pass = player.position + fwd * 6.5f;
            Vector3 exit = pass + right * 9f + fwd * 1.5f;
            float side = Vector3.Dot(transform.position - pass, right) > 0f ? 1f : -1f;
            exit = pass - right * side * 9f + fwd * 1.5f;

            Motor.MoveTo(pass + right * side * 1.2f, passSpeed, 0.5f);
            float t = 0f;
            bool noticed = false;
            while (t < 30f)
            {
                t += Time.deltaTime;
                float d = Vector3.Distance(transform.position, pass);
                // der Spieler ist ihm zuvor aufgefallen?
                if (d < 2.4f || Vector3.Distance(transform.position, player.position) < 4.5f) { noticed = true; break; }
                if (Motor.Arrived) break;
                yield return null;
            }

            // rollt noch ein Stück weiter – dann der Blick zurück
            if (noticed)
            {
                Motor.MoveTo(Vector3.Lerp(pass, exit, 0.28f), passSpeed, 0.4f);
                yield return new WaitForSeconds(0.55f);
            }
            Motor.Stop();
            Sfx.Play("Servo", transform.position, 0.8f, 1.3f);
            yield return new WaitForSeconds(0.25f);
            if (Head != null) { Head.LookAt(eye); Head.Refocus(); }
            yield return new WaitForSeconds(0.35f);
            Motor.Face(player.position);
            Sfx.Play("Unit7 Piep", Robot.EyePosition, 0.9f, 1.25f);
            // das Auge sucht den Fokus
            float wait = 0f;
            while (wait < 1.5f && (Head == null || Head.Focus < 0.98f)) { wait += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(0.2f);
            // näher heran, neugierig
            Vector3 near = player.position + (transform.position - player.position).normalized * 2.1f;
            Motor.MoveTo(near, 0.45f, 0.3f);
            wait = 0f;
            while (wait < 2.2f && !Motor.Arrived) { wait += Time.deltaTime; yield return null; }
            Motor.Face(player.position);
            yield return new WaitForSeconds(0.3f);

            Robot.Say("Hi. Wie geht's?", "Unit7 Gruss");
            earTime = 1.4f;
            yield return new WaitForSeconds(1.9f);

            Join();
            busy = false;
            introRunning = false;
        }

        float scanTimer = 4f;

        /// <summary>Infrarot-Sensor: macht Gegner durch Wände sichtbar und markiert sie auf der Minimap.</summary>
        void Scan()
        {
            int found = 0;
            for (int i = 0; i < Robot.All.Count; i++)
            {
                var r = Robot.All[i];
                if (r == null || !r.IsAlive || r.isFriend || r.isAnimal) continue;
                var brain = r.GetComponent<RobotBrain>();
                bool threat = r.disposition == Disposition.Hostile || (brain != null && (brain.temper == Temper.Feral || brain.temper == Temper.Guard));
                if (!threat || Vector3.Distance(r.transform.position, transform.position) > 80f) continue;
                RobotXRay.Show(r, 7f);
                var marker = r.GetComponent<Minimap.MapMarker>();
                if (marker != null) { marker.kind = Minimap.MarkerKind.Enemy; marker.Reveal(9f); }
                found++;
            }
            if (found > 0)
            {
                Fx.Spawn("Signalring", Robot.EyePosition, Quaternion.LookRotation(Vector3.up), 1f, null, 0.6f);
                Robot.Beep("Unit7 Piep", 1.5f);
                if (Head != null) Head.Refocus();
            }
        }

        protected override bool Fight()
        {
            // UNIT-7 kämpft nicht – er hält sich hinter dem Spieler und späht
            var e = FindEnemy(engageRange);
            if (e == null) return false;
            if (Head != null) Head.LookAt(e.Center);
            Vector3 behind = Game.PlayerPosition - (e.transform.position - Game.PlayerPosition).normalized * 4f;
            if (Vector3.Distance(transform.position, behind) > 3f) Motor.MoveTo(behind, 1.2f, 1f);
            return true;
        }

        protected override void Update()
        {
            base.Update();
            if (Joined && !Robot.Down)
            {
                scanTimer -= Time.deltaTime;
                if (scanTimer <= 0f) { scanTimer = 5.5f; Scan(); }
            }
            // Ohren wackeln beim Grüßen und wenn er schnell rollt
            if (ears != null)
            {
                earTime -= Time.deltaTime;
                float wag = earTime > 0f ? Mathf.Sin(Time.time * 26f) * 22f : Mathf.Sin(Time.time * 2.3f) * 3f;
                float speed = Motor != null ? Motor.Speed : 0f;
                for (int i = 0; i < ears.Length; i++)
                    if (ears[i] != null) ears[i].localRotation = Quaternion.Euler(-speed * 4f, 0f, (i == 0 ? 1f : -1f) * (14f + wag));
            }
        }
    }
}
