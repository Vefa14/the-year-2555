using System.Collections;
using UnityEngine;
using Y2555.Core;
using Y2555.Home;
using Y2555.Player;
using Y2555.Vehicles;

namespace Y2555.World
{
    /// <summary>Probeläufe für das Zuhause (Spiegelring, Hütte, Schlafen) und die Drohne (Flug, Waffen, Radio).</summary>
    public partial class AutoPilot
    {
        static Vector3 HomePoint(float u, float v, float y) { Vector2 w = WorldMap.HomeWorld(u, v); return new Vector3(w.x, WorldMap.HomeGround + y, w.y); }
        /// <summary>Punkt in der Hütte (Hauskoordinaten: x entlang der Front, z aus der Front, y über dem Fußboden).</summary>
        static Vector3 HousePoint(float x, float y, float z) => HomePoint(-19f + z, -x, 0.55f + y);

        void Check(bool ok, string what)
        {
            log.WriteLine((ok ? "OK: " : "FEHLER: ") + what);
            log.Flush();
        }

        IEnumerator Place(Vector3 feet, Vector3 lookAt)
        {
            var motor = Game.Player.GetComponent<PlayerMotor>();
            Vector3 to = lookAt - feet;
            motor.Teleport(feet + Vector3.up * 0.15f, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            yield return Wait(0.4f);
        }

        IEnumerator ScenarioHome()
        {
            // das Spiel beginnt mit dem Aufwachen im Bett – erst danach gehört der Spieler dem Probelauf
            yield return SkipIntro();
            var atm = Atmosphere.Instance;
            if (atm != null) atm.hour = 15.5f;
            // 1) von außen: der Wald geht scheinbar weiter
            Vector2 outside = WorldMap.HomeWorld(80f, 6f);
            Vector3 centre = HomePoint(0, 0, 4f);
            yield return TeleportTo(outside, Mathf.Atan2(centre.x - outside.x, centre.z - outside.y) * Mathf.Rad2Deg);
            yield return Wait(4f);
            var ring = MirrorRing.Instance;
            Check(ring != null, "Spiegelring vorhanden");
            if (ring == null) yield break;
            yield return LookAt(HomePoint(41f, 3f, 5f), 0.8f);
            yield return Shot("H1 Wald vor dem Ring");
            float restLift = ring.panels[0].slab.position.y;
            // 2) hingehen: der Chip öffnet die Spiegel
            float maxMotion = 0f; bool shot2 = false, shot3 = false;
            input.move = new Vector2(0, 1);
            for (float t = 0f; t < 13f; t += Time.deltaTime)
            {
                maxMotion = Mathf.Max(maxMotion, ring.Motion);
                Vector3 to = HomePoint(20f, 0f, 1.6f) - Game.View.Eye.position;
                input.look = new Vector2(Mathf.DeltaAngle(Game.View.Yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg), -Game.View.Pitch) * Mathf.Min(1f, Time.deltaTime * 6f);
                float d = WorldMap.HomeRingOval(Game.PlayerPosition.x, Game.PlayerPosition.z);
                if (!shot2 && ring.Motion > 3f) { shot2 = true; yield return Shot("H2 Spiegel fahren"); }
                if (!shot3 && d < 1.2f) { shot3 = true; yield return Shot("H3 Durchgang"); }
                if (d < 0.86f) break;
                yield return null;
            }
            input.move = Vector2.zero; input.look = Vector2.zero;
            log.WriteLine($"Spiegel: größte Fahrt {maxMotion:F1} m/s, Chip {MirrorRing.ChipSignal:F2}");
            Check(maxMotion > 2f, "Spiegel fahren beim Nähern ein");
            Check(WorldMap.HomeRingOval(Game.PlayerPosition.x, Game.PlayerPosition.z) < 1f, "Spieler steht auf dem Grundstück");
            yield return Wait(3.5f);
            // 3) im Garten: hinter dem Spieler stehen die Spiegel wieder
            yield return Place(HomePoint(6f, 5f, 0f), HomePoint(-17f, 0f, 2f));
            yield return Wait(2.5f);
            yield return Shot("H4 Garten");
            bool allUp = true;
            foreach (var p in ring.panels) if (Mathf.Abs(p.slab.position.y - restLift) > 0.3f) allUp = false;
            Check(allUp, "Spiegel stehen wieder, sobald man im Garten ist");
            // 4) in die Hütte: die Tür öffnet von selbst
            yield return Place(HomePoint(-12.5f, 0f, 0.5f), HousePoint(0, 1.4f, -2f));
            input.move = new Vector2(0, 1);
            yield return Wait(1.9f);
            input.move = Vector2.zero;
            yield return Wait(0.6f);
            yield return Shot("H5 Tuer");
            yield return Place(HousePoint(1.8f, 0f, 1.3f), HousePoint(-1f, 1.0f, -2.4f));
            yield return Wait(1.2f);
            yield return Shot("H6 Stube");
            Check(HomeZone.Inside > 0.8f, "Hütte erkennt den Bewohner");
            yield return Place(HousePoint(4.9f, 0f, -0.6f), HousePoint(5.4f, 1.0f, -3.4f));
            yield return Shot("H7 Kueche");
            // 5) schlafen: erst acht, dann fünfzehn Stunden
            var bed = Object.FindAnyObjectByType<Bed>();
            Check(bed != null, "Bett vorhanden");
            if (bed != null)
            {
                foreach (var opt in Object.FindObjectsByType<SleepOption>(FindObjectsSortMode.None))
                {
                    if (opt.hours > 10f) continue;
                    yield return Place(HousePoint(-3.98f, 0f, -2.3f), opt.transform.position);
                    yield return LookAt(opt.transform.position, 0.8f);
                    yield return Shot("H8 Schlafzeichen");
                    float before = atm.hour;
                    input.interactPressed = true;
                    yield return null;
                    yield return Wait(2.6f);
                    yield return Shot("H9 Hinlegen");
                    yield return Wait(6f);
                    yield return Shot("H10 Schlaf");
                    float guard = 0f;
                    while (bed.Busy && guard < 30f) { guard += Time.deltaTime; yield return null; }
                    yield return Shot("H11 Morgen");
                    float slept = Mathf.Repeat(atm.hour - before, 24f);
                    log.WriteLine($"Schlaf: von {before:F1} Uhr bis {atm.hour:F1} Uhr = {slept:F1} Stunden (gewählt {opt.hours:F0})");
                    Check(Mathf.Abs(slept - opt.hours) < 0.4f && !bed.Busy, "Schlaf über 8 Stunden");
                }
                foreach (var opt in Object.FindObjectsByType<SleepOption>(FindObjectsSortMode.None))
                {
                    if (opt.hours < 10f) continue;
                    yield return Place(HousePoint(-3.98f, 0f, -2.3f), opt.transform.position);
                    yield return LookAt(opt.transform.position, 0.8f);
                    float before = atm.hour;
                    input.interactPressed = true;
                    yield return null;
                    float guard = 0f;
                    yield return Wait(1f);
                    while (bed.Busy && guard < 30f) { guard += Time.deltaTime; yield return null; }
                    float slept = Mathf.Repeat(atm.hour - before, 24f);
                    log.WriteLine($"Schlaf: von {before:F1} Uhr bis {atm.hour:F1} Uhr = {slept:F1} Stunden (gewählt {opt.hours:F0})");
                    Check(Mathf.Abs(slept - opt.hours) < 0.4f, "Schlaf über 15 Stunden");
                    yield return Shot("H12 Mittag");
                }
            }
            // 6) hinaus: von innen öffnen die Spiegel ebenso
            yield return Place(HomePoint(26f, 12f, 0f), HomePoint(60f, 22f, 2f));
            float m2 = 0f;
            input.move = new Vector2(0, 1);
            for (float t = 0f; t < 6f; t += Time.deltaTime) { m2 = Mathf.Max(m2, ring.Motion); yield return null; }
            input.move = Vector2.zero;
            yield return Shot("H13 Hinaus");
            Check(m2 > 2f && WorldMap.HomeRingOval(Game.PlayerPosition.x, Game.PlayerPosition.z) > 1f, "Spiegel öffnen auch von innen, Spieler ist draußen");
        }

        IEnumerator ScenarioDrone()
        {
            yield return SkipIntro();
            var atm = Atmosphere.Instance;
            if (atm != null) atm.hour = 16.5f;
            Vector2 start = WorldMap.HomeWorld(16.5f, -3.4f);
            yield return TeleportTo(start, 0f);
            yield return Place(HomePoint(16.5f, -3.4f, 0.4f), HomePoint(20f, 0f, 1.6f));
            yield return Wait(3f);
            var drone = Drone.Instance;
            Check(drone != null, "Drohne steht auf dem Landeplatz");
            if (drone == null) yield break;
            yield return Shot("D1 Drohne am Platz");
            yield return LookAt(drone.transform.position + Vector3.up * 0.6f, 0.7f);
            input.interactPressed = true;
            yield return null;
            yield return Wait(2.2f);
            Check(drone.Ridden, "Drohne bestiegen");
            yield return Shot("D2 Kanzel");
            // Radio: läuft beim Einsteigen, Sender wechseln, Titel weiter
            var radio = drone.radio;
            yield return Wait(1.5f);
            log.WriteLine("Radio: " + (radio != null ? radio.stations[radio.StationIndex].name + " – " + radio.NowPlaying : "fehlt"));
            for (int i = 0; i < 3; i++)
            {
                input.reloadPressed = true;
                yield return null;
                yield return Wait(1.6f);
                if (radio != null) log.WriteLine("Radio: " + radio.stations[radio.StationIndex].name + " – " + radio.NowPlaying);
            }
            input.sendFriendsPressed = true;
            yield return null;
            yield return Wait(1f);
            Check(radio != null && radio.On && radio.Switches >= 4 && DroneRadio.Level > 0.5f, "Radio spielt und schaltet um");
            yield return Shot("D3 Radio");
            // Start: steigen, die Spiegel weichen, dann Fahrt aufnehmen
            measuring = true; frames = 0; frameTime = 0f; worstFrame = 0f;
            input.jumpHeld = true;
            yield return Wait(2.6f);
            yield return Shot("D4 Abheben");
            input.move = new Vector2(0, 1);
            yield return Wait(2.5f);
            input.jumpHeld = false;
            yield return Shot("D5 Ueber dem Ring");
            float maxSpeed = 0f, maxBank = 0f;
            // Kurs nach Süden, dann eine weite Linkskurve mit Nachbrenner
            input.sprint = true;
            Vector3[] course = { HomePoint(260f, -120f, 70f), HomePoint(420f, 160f, 80f), HomePoint(150f, 360f, 70f), HomePoint(-80f, 150f, 60f) };
            for (int c = 0; c < course.Length; c++)
            {
                for (float t = 0f; t < 7f; t += Time.deltaTime)
                {
                    Vector3 to = course[c] - drone.transform.position;
                    float wantYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                    float wantPitch = Mathf.Clamp(Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -25f, 25f);
                    input.look = new Vector2(Mathf.DeltaAngle(Game.View.Yaw, wantYaw), wantPitch - Game.View.Pitch) * Mathf.Min(1f, Time.deltaTime * 3f);
                    maxSpeed = Mathf.Max(maxSpeed, drone.Velocity.magnitude);
                    maxBank = Mathf.Max(maxBank, Mathf.Abs(Mathf.DeltaAngle(0f, drone.transform.eulerAngles.z)));
                    if (new Vector2(to.x, to.z).magnitude < 60f) break;
                    yield return null;
                }
                yield return Shot("D6 Flug " + (c + 1));
            }
            input.sprint = false;
            log.WriteLine($"Drohne: Spitze {maxSpeed:F0} m/s, größte Schräglage {maxBank:F0} Grad, Höhe {drone.HeightAboveGround:F0} m");
            Check(maxSpeed > 45f && maxBank > 12f, "Drohne fliegt schnell und legt sich in die Kurve");
            // Waffen: jede einmal auf den Waldboden voraus
            input.move = new Vector2(0, 0.25f);
            string[] names = { "Zwilling", "Rotor", "Kanone", "Laser" };
            for (int w = 0; w < 4; w++)
            {
                input.slot = w + 1;
                yield return null;
                Vector3 aimAt = drone.transform.position + drone.transform.forward * 90f;
                aimAt.y = WorldMap.Height(aimAt.x, aimAt.z);
                yield return LookAt(aimAt, 0.7f);
                int before = drone.ShotsFired;
                input.fire = true;
                for (float t = 0f; t < 1.6f; t += Time.deltaTime) { input.firePressed = Mathf.Repeat(t, 0.24f) < 0.03f; yield return null; if (t > 0.9f && t < 0.93f) yield return Shot("D7 " + names[w]); }
                input.fire = false; input.firePressed = false;
                log.WriteLine($"Drohne {names[w]}: {drone.ShotsFired - before} Schuss");
                Check(drone.Weapon == w && drone.ShotsFired - before > (w == 3 ? 2 : (w == 2 ? 2 : 8)), "Waffe " + names[w] + " feuert");
                yield return Wait(0.4f);
            }
            // Zielsuchrakete: den nächsten Roboter erfassen und treffen
            input.slot = 5;
            yield return null;
            var target = Nearest(r => !r.isAnimal && !r.isFriend && !r.invulnerable && r.designation != "UNIT-7" && r.designation != "SPECTER" && r.designation != "NOVA" && r.designation != "ATLAS" && r.designation != "ECHO");
            if (target != null)
            {
                log.WriteLine($"Rakete: Ziel {target.designation} in {Vector3.Distance(target.transform.position, drone.transform.position):F0} m");
                float guard = 0f;
                input.move = new Vector2(0, 0.8f);
                while (drone.Locked != target.transform && guard < 22f && target != null)
                {
                    guard += Time.deltaTime;
                    Vector3 to = target.transform.position + Vector3.up - Game.View.Eye.position;
                    float wantYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                    float wantPitch = Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
                    input.look = new Vector2(Mathf.DeltaAngle(Game.View.Yaw, wantYaw), wantPitch - Game.View.Pitch) * Mathf.Min(1f, Time.deltaTime * 4f);
                    if (to.magnitude < 120f) input.move = Vector2.zero;
                    yield return null;
                }
                input.move = Vector2.zero; input.look = Vector2.zero;
                Check(drone.Locked != null, "Rakete erfasst ein Ziel");
                // geprüft wird das Ziel, das die Drohne tatsächlich erfasst hat
                if (drone.Locked != null) { var lockedRobot = drone.Locked.GetComponent<Robots.Robot>(); if (lockedRobot != null) target = lockedRobot; }
                input.firePressed = true;
                yield return null;
                input.firePressed = false;
                yield return null;
                // geprüft wird der Roboter, auf den die Rakete wirklich angesetzt wurde
                if (drone.LastMissileTarget != null) { var shotAt = drone.LastMissileTarget.GetComponent<Robots.Robot>(); if (shotAt != null) target = shotAt; }
                log.WriteLine("Rakete: angesetzt auf " + (drone.LastMissileTarget != null ? target.designation : "kein Ziel"));
                yield return Wait(0.5f);
                yield return Shot("D8 Rakete unterwegs");
                guard = 0f;
                var missile = Object.FindAnyObjectByType<DroneMissile>();
                float nextLog = 0f;
                while (target != null && target.IsAlive && guard < 14f)
                {
                    guard += Time.deltaTime;
                    if (missile != null && guard >= nextLog)
                    {
                        nextLog += 1f;
                        log.WriteLine($"Rakete t={guard:F1}: {(missile.Live ? "fliegt" : "eingeschlagen")}, Abstand zum Ziel {Vector3.Distance(missile.Live ? missile.transform.position : missile.LastBlast, target.transform.position):F1} m, Höhe über Grund {missile.transform.position.y - WorldMap.Height(missile.transform.position.x, missile.transform.position.z):F1} m, Zustand Ziel {target.Health:F0}");
                        if (!missile.Live) nextLog = 99f;
                    }
                    yield return null;
                }
                yield return Shot("D9 Einschlag");
                log.WriteLine($"Rakete: {drone.MissilesFired} abgefeuert, Ziel {(target == null || !target.IsAlive ? "zerstört" : "steht noch")} nach {guard:F1} s");
                Check(drone.MissilesFired >= 1 && (target == null || !target.IsAlive), "Zielsuchrakete trifft und zerstört");
            }
            else log.WriteLine("Rakete: kein Roboter in der Nähe");
            if (frames > 0) log.WriteLine($"FPS Drohnenflug: {frames / Mathf.Max(frameTime, 0.001f):F1} (längstes Bild {worstFrame * 1000f:F0} ms)");
            measuring = false;
            // Landen und aussteigen
            input.move = Vector2.zero; input.look = Vector2.zero;
            input.crouch = true;
            float g2 = 0f;
            while (!drone.Landed && g2 < 30f) { g2 += Time.deltaTime; yield return null; }
            input.crouch = false;
            Check(drone.Landed, "Drohne gelandet");
            yield return Wait(1.5f);
            yield return Shot("D10 Gelandet");
            input.interactPressed = true;
            yield return null;
            yield return Wait(1.5f);
            Check(!drone.Ridden, "ausgestiegen");
            yield return LookAt(drone.transform.position + Vector3.up * 0.5f, 0.8f);
            yield return Shot("D11 Ausgestiegen");
        }
    }
}
