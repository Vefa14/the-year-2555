using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Y2555.Core;
using Y2555.Player;
using Y2555.Robots;

namespace Y2555.World
{
    /// <summary>
    /// Probelauf „leben“: Wie bevölkert ist die Welt rund ums Zuhause, wie groß sind die Maschinen, besprechen sie sich,
    /// halten Streifen ihre Formation – und greifen die Außer-Kontrolle-Geratenen am nächsten Vorposten wirklich an,
    /// rufen Verstärkung und suchen nach dem Menschen, wenn er entwischt?
    /// </summary>
    public partial class AutoPilot
    {
        /// <summary>Höhe über dem Boden, an den sichtbaren Bauteilen gemessen.</summary>
        static float BodyHeight(Robot r)
        {
            float top = r.transform.position.y;
            foreach (var mr in r.GetComponentsInChildren<MeshRenderer>()) top = Mathf.Max(top, mr.bounds.max.y);
            return top - r.transform.position.y;
        }

        /// <summary>
        /// Versetzt den Spieler auf den Waldboden – nicht in eine Baumkrone (der allgemeine Sprung sucht von oben und landet im Wald auf Ästen).
        /// Steht dort ein Stamm oder Fels, weicht er ein paar Schritte aus.
        /// </summary>
        IEnumerator GroundTeleport(Vector2 xz, float yaw)
        {
            var motor = Game.Player.GetComponent<PlayerMotor>();
            motor.Teleport(WorldMap.OnGround(xz, 1.5f), yaw);
            motor.Frozen = true;
            float t = 0f;
            while (t < 3.5f) { t += Time.unscaledDeltaTime; yield return null; }
            Vector2 best = xz;
            for (int i = 0; i < 17; i++)
            {
                Vector2 p = i == 0 ? xz : xz + new Vector2(Mathf.Cos(i * 2.4f), Mathf.Sin(i * 2.4f)) * (1.5f + i * 0.5f);
                Vector3 g = WorldMap.OnGround(p, 0f);
                if (!Physics.CheckCapsule(g + Vector3.up * 0.6f, g + Vector3.up * 1.7f, 0.45f, Layers.Solid, QueryTriggerInteraction.Ignore)) { best = p; break; }
            }
            Vector3 ground = WorldMap.OnGround(best, 0f);
            if (Physics.Raycast(ground + Vector3.up * 2.2f, Vector3.down, out var hit, 4f, Layers.Solid, QueryTriggerInteraction.Ignore)) ground = hit.point;
            motor.Teleport(ground + Vector3.up * 0.25f, yaw);
            motor.Frozen = false;
            yield return Wait(0.5f);
        }

        IEnumerator ScenarioLife()
        {
            yield return SkipIntro();
            var health = Game.Player.GetComponent<PlayerHealth>();
            var motor = Game.Player.GetComponent<PlayerMotor>();
            health.Invulnerable = true;
            if (WeatherSystem.Instance != null) { WeatherSystem.Instance.forceRain = 0f; WeatherSystem.Instance.forceSandstorm = 0f; }
            yield return Wait(2f);

            // ------------------------------------------------------------ Bestand rund ums Zuhause
            Vector3 home = Game.PlayerPosition;
            int near = 0, mid = 0, armedNear = 0, total = 0, feral = 0, squads = 0;
            float smallest = 99f, tallest = 0f, sum = 0f, nearestFeral = 9999f;
            string smallName = "", tallName = "";
            var byClass = new Dictionary<RobotClass, int>();
            foreach (var r in Robot.All)
            {
                if (r == null || r.isAnimal || r.isFriend) continue;
                var b = r.GetComponent<RobotBrain>();
                if (b == null) continue;
                total++;
                byClass.TryGetValue(r.robotClass, out int n); byClass[r.robotClass] = n + 1;
                float d = Vector3.Distance(r.transform.position, home);
                if (d < 350f) near++;
                if (d < 700f) mid++;
                bool isFeral = b.temper == Temper.Feral;
                if (isFeral) { feral++; nearestFeral = Mathf.Min(nearestFeral, d); if (d < 210f) armedNear++; }
                if (b.squad) squads++;
                var rm = r.GetComponent<RobotMotor>();
                if (rm != null && rm.mode != Locomotion.Hover)
                {
                    float h = BodyHeight(r);
                    sum += h;
                    if (h < smallest) { smallest = h; smallName = r.name; }
                    if (h > tallest) { tallest = h; tallName = r.name; }
                }
            }
            float nearestPost = 9999f;
            foreach (var o in WorldMap.Outposts) nearestPost = Mathf.Min(nearestPost, Vector2.Distance(o.pos, new Vector2(home.x, home.z)));
            log.WriteLine($"Bestand in den geladenen Abschnitten: {total} Maschinen (ohne Tiere und Freunde), davon {feral} außer Kontrolle, {squads} in Streifen");
            foreach (var kv in byClass) log.WriteLine($"   {kv.Key}: {kv.Value}");
            log.WriteLine($"Ums Zuhause: {near} im Umkreis von 350 m, {mid} im Umkreis von 700 m; nächster Feind {nearestFeral:F0} m, nächster Vorposten {nearestPost:F0} m");
            log.WriteLine($"Körperhöhe (ohne Schwebende): kleinste {smallest:F2} m ({smallName}), größte {tallest:F2} m ({tallName})");
            Check("Mindestens 40 Maschinen im Umkreis von 350 m ums Zuhause", near >= 40);
            Check("Kein Feind im Schutzkreis des Zuhauses (210 m)", armedNear == 0);
            Check("Nächster Vorposten höchstens 800 m entfernt", nearestPost <= 800f);
            Check("Keine Maschine am Boden kleiner als 1,80 m", smallest >= 1.8f);
            log.Flush();

            // ------------------------------------------------------------ Arbeitstrupp: Neugier und Besprechung
            RobotGroup crew = null; float crewDist = float.MaxValue;
            foreach (var g in RobotGroup.All)
            {
                if (g.AliveCount < 2) continue;
                var lead = g.Leader;
                var lb = lead != null ? lead.GetComponent<RobotBrain>() : null;
                if (lb == null || lb.temper != Temper.Peaceful || lead.isAnimal || lead.isFriend) continue;
                float d = Vector3.Distance(g.Center, home);
                if (d < 80f || d > crewDist) continue;
                crewDist = d; crew = g;
            }
            if (crew == null) { Check("Arbeitstrupp gefunden", false); }
            else
            {
                Vector3 c = crew.Center;
                Vector3 from = (home - c); from.y = 0f; from = from.normalized;
                Vector2 stand = new Vector2(c.x, c.z) + new Vector2(from.x, from.z) * 13f;
                // Zähler vor dem Ortswechsel lesen: Wer den Menschen kommen sieht, mustert ihn sofort
                int greet0 = RobotBrain.Greetings, chat0 = RobotBrain.Chats;
                yield return GroundTeleport(stand, Mathf.Atan2(-from.x, -from.z) * Mathf.Rad2Deg);
                log.WriteLine($"Arbeitstrupp mit {crew.AliveCount} Maschinen in {crewDist:F0} m Entfernung vom Zuhause");
                bool shotGreet = false, shotChat = false;
                float t = 0f;
                yield return LookAt(crew.Center + Vector3.up * 1.2f, 0.6f);
                yield return Shot("L1 Arbeitstrupp");
                while (t < 75f && (RobotBrain.Greetings == greet0 || RobotBrain.Chats == chat0 || t < 12f))
                {
                    Robot look = crew.Leader;
                    float nearest = float.MaxValue;
                    foreach (var m in crew.members)
                    {
                        if (m == null || !m.IsAlive) continue;
                        var mb = m.GetComponent<RobotBrain>();
                        float d = Vector3.Distance(m.transform.position, Game.PlayerPosition);
                        if (mb != null && mb.Chatting) { look = m; break; }
                        if (d < nearest) { nearest = d; look = m; }
                    }
                    if (look != null) yield return LookAt(look.Center, 0.25f); else yield return Wait(0.25f);
                    t += 0.25f;
                    if (!shotGreet && RobotBrain.Greetings > greet0 && t > 1.5f) { shotGreet = true; yield return Shot("L2 Neugier"); }
                    if (!shotChat && RobotBrain.Chats > chat0 && t > 4f) { shotChat = true; yield return Wait(1.5f); yield return Shot("L3 Besprechung"); }
                }
                log.WriteLine($"Nach {t:F0} s: {RobotBrain.Greetings - greet0}-mal gemustert, {RobotBrain.Chats - chat0} Besprechungen");
                Check("Arbeiter mustern den Menschen (Neugier)", RobotBrain.Greetings > greet0);
                Check("Maschinen besprechen sich", RobotBrain.Chats > chat0);
            }
            log.Flush();

            // ------------------------------------------------------------ Streife in Formation
            RobotGroup patrol = null; float patrolDist = float.MaxValue;
            foreach (var g in RobotGroup.All)
            {
                if (g.AliveCount < 2) continue;
                var lead = g.Leader;
                var lb = lead != null ? lead.GetComponent<RobotBrain>() : null;
                if (lb == null || !lb.squad || lb.route == null || lb.route.Length < 3 || lb.temper != Temper.Watchful) continue;
                float d = Vector3.Distance(g.Center, home);
                if (d > patrolDist) continue;
                patrolDist = d; patrol = g;
            }
            if (patrol == null) log.WriteLine("Keine Wachstreife in den geladenen Abschnitten – Formation wird am Vorposten geprüft");
            else yield return WatchSquad(patrol, "L4 Streife", "Wachstreife");

            // ------------------------------------------------------------ Vorposten: Angriff, Funkruf, Verstärkung, Suche
            int post = 0; float pd = float.MaxValue;
            for (int i = 0; i < WorldMap.Outposts.Length; i++)
            {
                float d = Vector2.Distance(WorldMap.Outposts[i].pos, new Vector2(home.x, home.z));
                if (d < pd) { pd = d; post = i; }
            }
            var op = WorldMap.Outposts[post];
            Vector2 toHome = (new Vector2(home.x, home.z) - op.pos).normalized;
            Vector2 start = op.pos + toHome * (op.borderRadius * 1.25f + 40f);
            int help0 = RobotGroup.HelpCalls, answers0 = RobotGroup.HelpAnswers;
            log.Flush();
            yield return GroundTeleport(start, Mathf.Atan2(-toHome.x, -toHome.y) * Mathf.Rad2Deg);
            log.WriteLine($"Vorposten {post} bei ({op.pos.x:F0}, {op.pos.y:F0}), {pd:F0} m vom Zuhause; Start {Vector2.Distance(start, op.pos):F0} m davor, Zone {WorldMap.Zone(start.x, start.y)}");
            int campRobots = 0, campSquads = 0;
            RobotGroup ring = null;
            foreach (var r in Robot.All)
            {
                if (r == null || r.isAnimal || r.isFriend) continue;
                var b = r.GetComponent<RobotBrain>();
                if (b == null || b.temper != Temper.Feral) continue;
                if (Vector2.Distance(new Vector2(r.transform.position.x, r.transform.position.z), op.pos) > op.hostileRadius + 30f) continue;
                campRobots++;
                if (b.squad) { campSquads++; if (ring == null && r.robotClass == RobotClass.Sentinel) ring = RobotGroup.Of(r); }
            }
            log.WriteLine($"Am Vorposten: {campRobots} Maschinen außer Kontrolle, davon {campSquads} in Streifen");
            Check("Vorposten ist besetzt (mindestens 12 Maschinen)", campRobots >= 12);
            yield return Shot("L5 Vor dem Vorposten");

            // darauf zugehen, bis geschossen wird
            float walked = 0f, contactDist = -1f;
            Vector3 campPos = WorldMap.OnGround(op.pos, 1.5f);
            int hostileNow = 0;
            while (walked < 95f)
            {
                yield return LookAt(campPos, 0.2f);
                walked += 0.2f;
                input.move = new Vector2(0, 1); input.sprint = true;
                hostileNow = 0;
                foreach (var r in Robot.All) if (r != null && r.IsAlive && r.disposition == Disposition.Hostile) hostileNow++;
                if (hostileNow > 0) { contactDist = Vector2.Distance(new Vector2(Game.PlayerPosition.x, Game.PlayerPosition.z), op.pos); break; }
                if (Vector2.Distance(new Vector2(Game.PlayerPosition.x, Game.PlayerPosition.z), op.pos) < 18f) break;
            }
            input.move = Vector2.zero; input.sprint = false;
            log.WriteLine(contactDist >= 0f ? $"Erster Feindkontakt nach {walked:F0} s Fußweg, {contactDist:F0} m vor dem Lager" : "Kein Feindkontakt auf dem Weg zum Lager");
            Check("Feinde greifen an, wenn man sich dem Vorposten nähert", hostileNow > 0);

            // unter Feuer: wird der Mensch getroffen?
            health.Invulnerable = false;
            float before = health.Health, lowest = before, fight = 0f;
            int maxHostile = 0;
            var groupsSeen = new HashSet<int>();
            bool shotA = false, shotB = false;
            while (fight < 34f)
            {
                var foe = Nearest(r => r.disposition == Disposition.Hostile);
                if (foe != null) yield return LookAt(foe.Center, 0.2f); else yield return Wait(0.2f);
                fight += 0.2f;
                lowest = Mathf.Min(lowest, health.Health);
                if (health.Health < 55f && !health.Invulnerable) { health.Invulnerable = true; log.WriteLine($"   Leben nach {fight:F0} s Stillstehen im Feuer auf {health.Health:F0} gefallen"); }
                int n = 0;
                foreach (var r in Robot.All) if (r != null && r.IsAlive && r.disposition == Disposition.Hostile) { n++; groupsSeen.Add(r.groupId); }
                maxHostile = Mathf.Max(maxHostile, n);
                if (!shotA && fight > 4f) { shotA = true; yield return Shot("L6 Angriff"); }
                if (!shotB && fight > 16f) { shotB = true; yield return Shot("L7 Verstaerkung"); }
            }
            health.Invulnerable = true;
            log.WriteLine($"Gefecht: bis zu {maxHostile} Angreifer aus {groupsSeen.Count} Gruppen; Leben {before:F0} → tiefster Stand {lowest:F0}; Funkrufe {RobotGroup.HelpCalls - help0}, gefolgt sind {RobotGroup.HelpAnswers - answers0} Gruppen");
            Check("Der Mensch wird getroffen", lowest < before - 1f);
            Check("Funkruf um Verstärkung abgesetzt", RobotGroup.HelpCalls > help0);
            Check("Verstärkung rückt an (mindestens zwei Gruppen im Gefecht)", groupsSeen.Count >= 2);

            // entwischen: 85 m weiter, außer Sicht – die Angreifer suchen
            log.Flush();
            int search0 = RobotBrain.Searches;
            Vector2 hide = new Vector2(Game.PlayerPosition.x, Game.PlayerPosition.z) + toHome * 85f;
            yield return GroundTeleport(hide, Mathf.Atan2(-toHome.x, -toHome.y) * Mathf.Rad2Deg);
            float wait = 0f;
            while (wait < 26f && RobotBrain.Searches == search0) { yield return Wait(0.5f); wait += 0.5f; }
            yield return Shot("L8 Entwischt");
            log.WriteLine($"Suche: {RobotBrain.Searches - search0} Maschinen durchkämmen die Gegend ({wait:F0} s nach dem Verschwinden)");
            Check("Angreifer suchen den entwischten Menschen", RobotBrain.Searches > search0);

            // ------------------------------------------------------------ Lagerstreife in Formation (falls keine Wachstreife geladen war)
            if (patrol == null && ring != null && ring.AliveCount >= 2)
            {
                yield return Wait(30f);     // das Lager beruhigt sich
                yield return WatchSquad(ring, "L4 Streife", "Lagerstreife");
            }

            // ------------------------------------------------------------ Flucht nach Hause: Verfolger kehren an der Grenze um
            {
                // einen Verfolger an die Grenze des Zuhauses holen: Der Mensch steht innen, die Maschine wird 30 m vor ihm alarmiert
                Vector2 homeXZ = new Vector2(home.x, home.z);
                Vector2 dirOut = (op.pos - WorldMap.HomeSite).normalized;
                Vector2 inside = WorldMap.HomeSite + dirOut * (RobotBrain.SanctuaryRadius - 45f);
                yield return GroundTeleport(inside, Mathf.Atan2(dirOut.x, dirOut.y) * Mathf.Rad2Deg);
                var hunter = Instantiate(GameLibrary.Prefab("Jaeger A"), WorldMap.OnGround(WorldMap.HomeSite + dirOut * (RobotBrain.SanctuaryRadius + 28f)), Quaternion.LookRotation(new Vector3(-dirOut.x, 0, -dirOut.y)));
                var hr = hunter.GetComponent<Robot>();
                hr.groupId = 77001;
                yield return Wait(0.5f);
                // alarmiert wie durch einen Funkruf: die Gruppe weiß, wo der Mensch steht
                RobotGroup.Of(hr).Alarm(Game.PlayerPosition);
                int retreats0 = RobotBrain.Retreats;
                float t2 = 0f, deepest = 9999f;
                bool wasHostile = false;
                while (t2 < 22f && hr != null && hr.IsAlive)
                {
                    yield return LookAt(hr.Center, 0.25f);
                    t2 += 0.25f;
                    if (hr.disposition == Disposition.Hostile) wasHostile = true;
                    deepest = Mathf.Min(deepest, Vector2.Distance(new Vector2(hr.transform.position.x, hr.transform.position.z), WorldMap.HomeSite));
                    if (t2 > 4f && t2 < 4.3f) yield return Shot("L9 Verfolger an der Grenze");
                }
                float endDist = hr != null ? Vector2.Distance(new Vector2(hr.transform.position.x, hr.transform.position.z), WorldMap.HomeSite) : 0f;
                log.WriteLine($"Verfolger am Zuhause: feindlich {wasHostile}, tiefster Stand {deepest:F0} m vor der Hausmitte (Grenze {RobotBrain.SanctuaryRadius:F0} m), am Ende {endDist:F0} m entfernt, Umkehrer {RobotBrain.Retreats - retreats0}");
                Check("Verfolger greift außerhalb des Zuhauses an", wasHostile);
                Check("Verfolger kehrt an der Grenze des Zuhauses um", RobotBrain.Retreats > retreats0 && deepest > RobotBrain.SanctuaryRadius - 25f && endDist > RobotBrain.SanctuaryRadius - 5f);
                if (hunter != null) Destroy(hunter);
                log.Flush();
            }

            // ------------------------------------------------------------ Ausfall: zu Hause wacht man im eigenen Bett auf
            {
                health.Invulnerable = false;
                health.Damage(new DamageInfo { amount = 999f, point = Game.PlayerPosition, direction = Vector3.forward });
                float t3 = 0f;
                while (t3 < 20f && (!health.IsAlive || t3 < 12f)) { t3 += Time.deltaTime; yield return null; }
                var bed = FindFirstObjectByType<Home.Bed>();
                float toBed = bed != null && bed.edge != null ? Vector3.Distance(Game.PlayerPosition, bed.edge.position) : 999f;
                yield return Shot("L10 Wieder zu Hause");
                log.WriteLine($"Nach dem Ausfall: lebt {health.IsAlive}, Leben {health.Health:F0}, {toBed:F1} m vom Bett, Eingabe {(Game.Input != null && Game.Input.Enabled)}, Bett belegt {(bed != null && bed.Busy)}");
                Check("Nach einem Ausfall wacht man im eigenen Bett auf", health.IsAlive && toBed < 4f && Game.Input != null && Game.Input.Enabled && motor != null && !motor.Frozen);
                health.Invulnerable = true;
            }

            log.WriteLine($"ERGEBNIS Leben: {passed} bestanden, {failed} offen");
        }

        /// <summary>
        /// Beobachtet einen Trupp eine halbe Minute aus der Nähe: Der Anführer muss Strecke machen, die anderen bei ihm bleiben.
        /// Damit die Streife ihre Runde zeigt statt den Menschen anzustarren, sehen ihre Mitglieder ihn für die Dauer der Aufnahme nicht.
        /// </summary>
        IEnumerator WatchSquad(RobotGroup squad, string shot, string label)
        {
            var lead = squad.Leader;
            if (lead == null) yield break;
            foreach (var m in squad.members) if (m != null) m.BlindUntil = Time.time + 60f;
            Vector3 lp = lead.transform.position;
            Vector3 side = Vector3.Cross(Vector3.up, lead.transform.forward).normalized;
            yield return GroundTeleport(new Vector2(lp.x, lp.z) + new Vector2(side.x, side.z) * 13f, Mathf.Atan2(-side.x, -side.z) * Mathf.Rad2Deg);
            foreach (var m in squad.members) if (m != null) { m.BlindUntil = Time.time + 60f; var s = m.GetComponent<RobotSenses>(); if (s != null) s.Calm(); }
            float t = 0f, travelled = 0f, worst = 0f, sumGap = 0f; int samples = 0;
            Vector3 last = lead.transform.position;
            bool shotA = false, shotB = false;
            var leadBrain = lead.GetComponent<RobotBrain>();
            var leadMotor = lead.GetComponent<RobotMotor>();
            float note = 0f;
            while (t < 30f && lead != null && lead.IsAlive)
            {
                yield return LookAt(squad.Center + Vector3.up * 1.2f, 0.25f);
                t += 0.25f;
                Vector3 now = lead.transform.position;
                travelled += Vector3.Distance(now, last); last = now;
                note -= 0.25f;
                if (note <= 0f && leadBrain != null && leadMotor != null)
                {
                    note = 5f;
                    log.WriteLine($"   {t,4:F0} s: {lead.name} {leadBrain.Mode}{(leadBrain.Chatting ? ", bespricht sich" : "")}{(leadBrain.Working ? ", hält an einem Wegpunkt" : "")}, Ziel {(leadMotor.HasTarget ? Vector3.Distance(leadMotor.Target, now).ToString("F0") + " m" : "keins")}, Tempo {leadMotor.Speed:F1} m/s{(leadMotor.Blocked ? ", blockiert" : "")}");
                }
                if (t > 6f)
                {
                    foreach (var m in squad.members)
                    {
                        if (m == null || !m.IsAlive || m == lead) continue;
                        float gap = Vector3.Distance(m.transform.position, now);
                        worst = Mathf.Max(worst, gap); sumGap += gap; samples++;
                    }
                }
                // mitgehen, damit die Streife im Bild bleibt
                Vector3 to = squad.Center - Game.PlayerPosition; to.y = 0f;
                input.move = to.magnitude > 16f ? new Vector2(0, 1) : Vector2.zero;
                if (!shotA && t > 9f) { shotA = true; yield return Shot(shot + " 1"); }
                if (!shotB && t > 22f) { shotB = true; yield return Shot(shot + " 2"); }
            }
            input.move = Vector2.zero;
            float mean = samples > 0 ? sumGap / samples : 0f;
            log.WriteLine($"{label} mit {squad.AliveCount} Maschinen: Anführer {travelled:F0} m in {t:F0} s, Abstand der Folgenden im Mittel {mean:F1} m, größter {worst:F1} m");
            Check($"{label} zieht ihre Runde (Anführer legt mindestens 15 m zurück)", travelled >= 15f);
            Check($"{label} hält Formation (niemand weiter als 16 m vom Anführer)", samples > 0 && worst <= 16f);
            log.Flush();
        }
    }
}
