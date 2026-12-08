using System.Collections;
using System.IO;
using UnityEngine;
using Y2555.Core;
using Y2555.Friends;
using Y2555.Player;
using Y2555.Weapons;

namespace Y2555.World
{
    /// <summary>Gesteuerte Eingabe für automatische Probeläufe.</summary>
    public class ScriptedInput : IPlayerInput
    {
        public Vector2 move, look;
        public bool sprint, crouch, crouchPressed, jumpPressed, jumpHeld, fire, firePressed, aim, reloadPressed, interactPressed;
        public bool appeaseHeld, appeasePressed, throwPressed, sendFriendsPressed, callMountPressed, mapPressed, pausePressed, holsterPressed;
        public int slot = -1;

        public Vector2 Move => Enabled ? move : Vector2.zero;
        public Vector2 Look => Enabled ? look : Vector2.zero;
        public bool Sprint => Enabled && sprint;
        public bool Crouch => Enabled && crouch;
        public bool CrouchPressed => Enabled && crouchPressed;
        public bool JumpPressed => Enabled && jumpPressed;
        public bool JumpHeld => Enabled && jumpHeld;
        public bool Fire => Enabled && fire;
        public bool FirePressed => Enabled && firePressed;
        public bool Aim => Enabled && aim;
        public bool ReloadPressed => Enabled && reloadPressed;
        public bool InteractPressed => Enabled && interactPressed;
        public bool AppeaseHeld => Enabled && appeaseHeld;
        public bool AppeasePressed => Enabled && appeasePressed;
        public bool ThrowPressed => Enabled && throwPressed;
        public bool SendFriendsPressed => Enabled && sendFriendsPressed;
        public bool CallMountPressed => Enabled && callMountPressed;
        public bool MapPressed => mapPressed;
        public bool PausePressed => pausePressed;
        public bool HolsterPressed => Enabled && holsterPressed;
        public float Scroll => 0f;
        public int SlotPressed => slot;
        public bool Enabled { get; set; } = true;

        public void ClearPressed()
        {
            crouchPressed = jumpPressed = firePressed = reloadPressed = interactPressed = appeasePressed = throwPressed = false;
            sendFriendsPressed = callMountPressed = mapPressed = pausePressed = holsterPressed = false;
            slot = -1;
        }
    }

    /// <summary>
    /// Probelauf ohne Mensch: spielt den Anfang durch, nimmt Bilder auf, misst die Bildrate und beendet das Spiel.
    /// Start mit: -autopilot &lt;Ordner&gt; [-szenario name]
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public partial class AutoPilot : MonoBehaviour
    {
        public string folder = "Screenshots/Spiel";
        public string scenario = "start";
        ScriptedInput input;
        int frames; float frameTime; float worstFrame;
        bool measuring;
        StreamWriter log;

        public static bool Requested(out string folder, out string scenario)
        {
            folder = null; scenario = "start";
            var args = System.Environment.GetCommandLineArgs();
            bool found = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-autopilot") { found = true; if (i + 1 < args.Length && !args[i + 1].StartsWith("-")) folder = args[i + 1]; }
                if (args[i] == "-szenario" && i + 1 < args.Length) scenario = args[i + 1];
            }
            return found;
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(folder);
            log = new StreamWriter(Path.Combine(folder, "protokoll.txt"), false);
            Application.logMessageReceived += OnLog;
            input = new ScriptedInput();
            while (Game.Player == null) yield return null;
            foreach (var di in Game.Player.GetComponents<MonoBehaviour>())
                if (di is IPlayerInput && !(di is null) && di.GetType().Name == "DesktopInput") di.enabled = false;
            Game.Input = input;
            yield return null;
            Game.Input = input;

            if (scenario == "galerie") yield return ScenarioGallery();
            else if (scenario == "effekte") yield return ScenarioEffects();
            else if (scenario == "kampf") yield return ScenarioCombat();
            else if (scenario == "rundflug") yield return ScenarioTour();
            else if (scenario == "freunde") yield return ScenarioFriends();
            else if (scenario == "kapseln") yield return ScenarioCapsules();
            else if (scenario == "warden") yield return ScenarioWarden();
            else if (scenario == "artillerie") yield return ScenarioArtillery();
            else if (scenario == "leistung") yield return ScenarioPerformance();
            else if (scenario == "regeln") yield return ScenarioRules();
            else if (scenario == "nacht") yield return ScenarioNight();
            else if (scenario == "begegnungen") yield return ScenarioEncounters();
            else if (scenario == "engpass") yield return ScenarioBottleneck();
            else if (scenario == "baumkosten") yield return ScenarioTreeCost();
            else if (scenario == "stocken") yield return ScenarioHitches();
            else if (scenario == "vergleich") yield return ScenarioCompare();
            else if (scenario == "leben") yield return ScenarioLife();
            else if (scenario == "zuhause") yield return ScenarioHome();
            else if (scenario == "drohne") yield return ScenarioDrone();
            else yield return ScenarioStart();

            log.WriteLine("ENDE");
            log.Flush(); log.Close();
            Application.logMessageReceived -= OnLog;
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        void OnLog(string condition, string stack, LogType type)
        {
            if (log == null) return;
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                log.WriteLine("FEHLER: " + condition);
                log.WriteLine(stack);
                log.Flush();
            }
        }

        void Update()
        {
            // läuft nach allen anderen Updates: was die Abläufe im letzten Bild gedrückt haben, wurde jetzt gelesen
            input?.ClearPressed();
        }

        void LateUpdate()
        {
            if (measuring)
            {
                frames++;
                frameTime += Time.unscaledDeltaTime;
                worstFrame = Mathf.Max(worstFrame, Time.unscaledDeltaTime);
            }
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
            yield return null;
            yield return null;
        }

        /// <summary>Aufnahme von außen: zeigt den Spieler samt Händen, Beinen und Fahrzeug, wie ihn sonst niemand sieht.</summary>
        IEnumerator OutsideShot(string name, Vector3 pos, Vector3 lookAt)
        {
            yield return new WaitForEndOfFrame();
            var main = Camera.main;
            if (main == null) yield break;
            var go = new GameObject("Aussenkamera");
            var cam = go.AddComponent<Camera>();
            cam.CopyFrom(main);
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(lookAt - pos, Vector3.up));
            cam.fieldOfView = 55f;
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), tex.EncodeToPNG());
            cam.targetTexture = null;
            Destroy(rt); Destroy(tex); Destroy(go);
            yield return null;
        }

        IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds) { t += Time.deltaTime; yield return null; }
        }

        IEnumerator Turn(float yawDelta, float pitchDelta, float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                float dt = Time.deltaTime;
                t += dt;
                input.look = new Vector2(yawDelta / seconds * dt, pitchDelta / seconds * dt);
                yield return null;
            }
            input.look = Vector2.zero;
        }

        readonly FrameTiming[] timings = new FrameTiming[30];
        Unity.Profiling.ProfilerRecorder recBatches, recSetPass, recTris, recShadow;

        void OnEnable()
        {
            recBatches = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Batches Count");
            recSetPass = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "SetPass Calls Count");
            recTris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            recShadow = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Shadow Casters Count");
        }

        void OnDisable() { recBatches.Dispose(); recSetPass.Dispose(); recTris.Dispose(); recShadow.Dispose(); }

        /// <summary>Misst die Bildrate – und ohne Bildsynchronisation die reine Rechenzeit von CPU und GPU.</summary>
        IEnumerator Measure(string label, float seconds)
        {
            frames = 0; frameTime = 0f; worstFrame = 0f; measuring = true;
            yield return Wait(seconds);
            measuring = false;
            float fps = frames / Mathf.Max(frameTime, 0.001f);
            // kurz ohne Bildsynchronisation: was könnte die Maschine wirklich?
            int vs = QualitySettings.vSyncCount;
            QualitySettings.vSyncCount = 0;
            yield return Wait(0.3f);
            int f0 = Time.frameCount; float t0 = Time.realtimeSinceStartup;
            double cpu = 0, gpu = 0; int n = 0;
            while (Time.realtimeSinceStartup - t0 < 0.8f)
            {
                FrameTimingManager.CaptureFrameTimings();
                yield return null;
            }
            uint got = FrameTimingManager.GetLatestTimings((uint)timings.Length, timings);
            for (int i = 0; i < got; i++) { cpu += timings[i].cpuMainThreadFrameTime; gpu += timings[i].gpuFrameTime; n++; }
            float free = (Time.frameCount - f0) / Mathf.Max(Time.realtimeSinceStartup - t0, 0.001f);
            QualitySettings.vSyncCount = vs;
            string detail = n > 0 ? $", Hauptthread {cpu / n:F1} ms, GPU {gpu / n:F1} ms" : "";
            if (recBatches.Valid) detail += $" · Batches {recBatches.LastValue}, SetPass {recSetPass.LastValue}, Dreiecke {recTris.LastValue / 1000}k, Schattenwerfer {recShadow.LastValue}";
            int lights = 0; foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.enabled && l.isActiveAndEnabled) lights++;
            detail += $", Lichter {lights}";
            if (Rendering.RenderBudget.Instance != null) detail += " · " + Rendering.RenderBudget.Instance.Describe();
            log.WriteLine($"FPS {label}: {fps:F1} (schlechtestes Bild {worstFrame * 1000f:F1} ms) · frei {free:F0} FPS{detail}");
            log.Flush();
        }

        IEnumerator SkipIntro()
        {
            var begin = FindFirstObjectByType<Home.HomeStart>();
            float t = 0f;
            Time.timeScale = 4f;
            while (begin != null && !begin.Done && t < 60f) { t += Time.unscaledDeltaTime; yield return null; }
            Time.timeScale = 1f;
            var hud = UI.Hud.Instance;
            if (hud != null) hud.Hidden = false;
        }

        IEnumerator TeleportTo(Vector2 xz, float yaw)
        {
            var motor = Game.Player.GetComponent<PlayerMotor>();
            motor.Teleport(WorldMap.OnGround(xz, 3f), yaw);
            motor.Frozen = true;
            // dem Streaming Zeit geben
            float t = 0f;
            while (t < 3.5f) { t += Time.unscaledDeltaTime; yield return null; }
            if (Physics.Raycast(new Vector3(xz.x, 900f, xz.y), Vector3.down, out var hit, 2000f, Layers.Solid))
                motor.Teleport(hit.point + Vector3.up * 0.3f, yaw);
            motor.Frozen = false;
            yield return Wait(0.5f);
        }

        IEnumerator LookAt(Vector3 point, float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                if (Game.View != null)
                {
                    Vector3 to = point - Game.View.Eye.position;
                    float wantYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                    float wantPitch = Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
                    input.look = new Vector2(Mathf.DeltaAngle(Game.View.Yaw, wantYaw), wantPitch - Game.View.Pitch) * Mathf.Min(1f, Time.deltaTime * 8f);
                }
                yield return null;
            }
            input.look = Vector2.zero;
        }

        static Robots.Robot Nearest(System.Func<Robots.Robot, bool> filter)
        {
            Robots.Robot best = null; float bd = float.MaxValue;
            foreach (var r in Robots.Robot.All)
            {
                if (r == null || !r.IsAlive || !filter(r)) continue;
                float d = Vector3.Distance(r.transform.position, Game.PlayerPosition);
                if (d < bd) { bd = d; best = r; }
            }
            return best;
        }

        /// <summary>Löst die Gefechtseffekte vor der Kamera aus und hält ihre Phasen fest.</summary>
        IEnumerator ScenarioEffects()
        {
            yield return SkipIntro();
            yield return TeleportTo(WorldMap.TitanSite + new Vector2(-300f, -120f), 200f);
            if (Atmosphere.Instance != null) { Atmosphere.Instance.hour = 16f; Atmosphere.Instance.running = false; }
            yield return Wait(0.5f);
            Vector3 fwd = Quaternion.Euler(0, Game.View.Yaw, 0) * Vector3.forward;
            Vector3 p = Game.PlayerPosition + fwd * 9f;
            Robots.RobotMotor.SampleGround(p, out float gy, out _);
            p.y = gy;
            yield return LookAt(p + Vector3.up * 1.2f, 0.6f);
            Fx.Spawn("Explosion", p + Vector3.up * 0.7f, Quaternion.identity, 6f);
            Fx.Scorch(p + Vector3.up * 0.7f, 2.4f);
            yield return Wait(0.05f);
            yield return Shot("E1 Explosion Blitz");
            yield return Wait(0.22f);
            yield return Shot("E2 Explosion Feuer");
            yield return Wait(0.9f);
            yield return Shot("E3 Explosion Rauch");
            yield return Wait(4.5f);
            yield return Shot("E4 Brandfleck");
            Vector3 q = Game.PlayerPosition + fwd * 3.2f;
            Robots.RobotMotor.SampleGround(q, out gy, out _);
            q.y = gy;
            yield return LookAt(q + Vector3.up * 0.2f, 0.5f);
            Fx.Spawn("Treffer Funken", q + Vector3.up * 0.05f, Vector3.up, 2f, 1.4f);
            yield return Wait(0.04f);
            yield return Shot("E5 Treffer Funken");
            yield return Wait(0.8f);
            Fx.Spawn("Treffer Staub", q + Vector3.up * 0.05f, Vector3.up, 2f, 1.4f);
            Fx.Mark(q, Vector3.up, 0.3f, 20f);
            yield return Wait(0.12f);
            yield return Shot("E6 Treffer Staub");
            yield return LookAt(Game.PlayerPosition + fwd * 30f + Vector3.up * 1.6f, 0.6f);
            float t = 0f;
            int shots = 0;
            while (t < 1.2f)
            {
                t += Time.deltaTime;
                input.fire = true; input.firePressed = t < 0.1f;
                if (shots < 3 && t > 0.25f + shots * 0.3f) { shots++; yield return Shot("E7 Muendungsfeuer " + shots); }
                yield return null;
            }
            input.fire = false;
            log.WriteLine("Effekte: 9 Aufnahmen");
        }

        /// <summary>Stellt jedes Robotermodell einzeln vor die Kamera.</summary>
        IEnumerator ScenarioGallery()
        {
            yield return SkipIntro();
            yield return TeleportTo(WorldMap.PodSite + new Vector2(-34f, 22f), 250f);
            if (Atmosphere.Instance != null) { Atmosphere.Instance.hour = 9.5f; Atmosphere.Instance.running = false; }
            var lib = GameLibrary.Instance;
            var motor = Game.Player.GetComponent<PlayerMotor>();
            int n = 0;
            foreach (var entry in lib.prefabs)
            {
                if (entry.prefab == null || entry.prefab.GetComponent<Robots.Robot>() == null) continue;
                Vector3 fwd = Quaternion.Euler(0, Game.View.Yaw, 0) * Vector3.forward;
                var robot = entry.prefab.GetComponent<Robots.Robot>();
                float dist = Mathf.Clamp(robot.eyeHeight * 1.15f + 0.9f, 1.4f, 14f);
                Vector3 pos = Game.PlayerPosition + fwd * dist;
                Robots.RobotMotor.SampleGround(pos, out float gy, out _);
                pos.y = gy;
                var go = Instantiate(entry.prefab, pos, Quaternion.LookRotation(-fwd + Vector3.Cross(Vector3.up, fwd) * 0.55f));
                var brain = go.GetComponent<Robots.RobotBrain>();
                if (brain != null) brain.enabled = false;
                var comp = go.GetComponent<Friends.Companion>();
                if (comp != null) comp.enabled = false;
                yield return Wait(0.6f);
                // auf die Mitte des sichtbaren Modells schauen (Schwebende hängen weit über ihrem Standpunkt)
                var gb = new Bounds(go.transform.position + Vector3.up * robot.eyeHeight * 0.6f, Vector3.one * 0.1f);
                foreach (var gr in go.GetComponentsInChildren<MeshRenderer>()) if (gr.bounds.size.sqrMagnitude < 400f) gb.Encapsulate(gr.bounds);
                yield return LookAt(gb.center, 0.5f);
                yield return Shot($"G{n:00} {entry.name}");
                Destroy(go);
                n++;
                yield return null;
            }
            log.WriteLine($"Galerie: {n} Modelle");
        }

        /// <summary>Grenzgebiet einer Fabrik: Besänftigen versuchen, dann Kampf.</summary>
        IEnumerator ScenarioCombat()
        {
            yield return SkipIntro();
            var f = WorldMap.Factories[2];
            yield return TeleportTo(f.pos + new Vector2(60f, f.hostileRadius * 0.92f), 180f);
            var health = Game.Player.GetComponent<PlayerHealth>();
            var arsenal = Game.Player.GetComponent<PlayerArsenal>();
            var appease = Game.Player.GetComponent<Appease.AppeaseController>();
            yield return Shot("K1 Grenze");
            log.WriteLine($"Roboter geladen: {Robots.Robot.All.Count}, Zone {WorldMap.Zone(Game.PlayerPosition.x, Game.PlayerPosition.z)}");

            // auf die nächste Gruppe zugehen, bis sie den Spieler bemerkt
            var target = Nearest(r => !r.isFriend && r.GetComponent<Robots.RobotBrain>() != null && r.GetComponent<Robots.RobotBrain>().temper == Robots.Temper.Feral);
            if (target == null) { log.WriteLine("Keine Gegner gefunden"); yield break; }
            log.WriteLine($"Ziel: {target.designation} in {Vector3.Distance(target.transform.position, Game.PlayerPosition):F0} m");
            float t = 0f;
            var senses = target.GetComponent<Robots.RobotSenses>();
            while (t < 30f && target != null && target.IsAlive)
            {
                float dist = Vector3.Distance(target.transform.position, Game.PlayerPosition);
                if (dist < 46f && senses != null && senses.Noticed) break;
                t += 0.1f;
                yield return LookAt(target.Center, 0.1f);
                if (target == null) break;
                input.move = dist > 30f ? new Vector2(0, 1) : Vector2.zero;
                input.sprint = true;
            }
            input.move = Vector2.zero; input.sprint = false;
            yield return LookAt(target != null ? target.Center : Game.PlayerPosition, 0.4f);
            yield return Shot("K2 Bemerkt");

            // Besänftigen
            input.appeasePressed = true;
            yield return Wait(1.6f);
            yield return Shot("K3 Besaenftigen");
            yield return Wait(2.2f);
            yield return Shot("K4 Ergebnis");
            log.WriteLine($"Besänftigen: {appease.Successes} Erfolg, {appease.Failures} Fehlschlag, Chance {appease.CurrentChance:P0}, Leben {health.Health:F0}");

            // Kampf: die nächste feindliche Einheit bekämpfen
            int before = Robots.Robot.All.Count;
            t = 0f;
            int shots = 0;
            health.Invulnerable = false;
            while (t < 22f && health.IsAlive)
            {
                var enemy = Nearest(r => !r.isFriend && !r.isAnimal && r.GetComponent<Robots.RobotBrain>() != null && r.GetComponent<Robots.RobotBrain>().temper == Robots.Temper.Feral);
                if (enemy == null) break;
                Vector3 aimAt = enemy.Center;
                yield return LookAt(aimAt, 0.12f);
                input.fire = true; input.firePressed = t < 0.2f;
                if (arsenal.Ammo == 0) input.reloadPressed = true;
                float d = Vector3.Distance(aimAt, Game.PlayerPosition);
                input.move = d > 30f ? new Vector2(0, 1) : new Vector2(Mathf.Sin(t * 1.3f), 0f);
                t += 0.12f;
                if (shots == 0 && t > 3f) { shots = 1; yield return Shot("K5 Gefecht"); }
                if (shots == 1 && t > 9f) { shots = 2; yield return Shot("K6 Gefecht"); }
                if (shots == 2 && t > 16f) { shots = 3; yield return Shot("K7 Gefecht"); }
            }
            input.fire = false; input.move = Vector2.zero;
            yield return Wait(1f);
            yield return Shot("K8 Danach");
            var net = Reputation.RobotNetwork.Instance;
            log.WriteLine($"Kampf: Roboter vorher {before}, nachher {Robots.Robot.All.Count}, Leben {health.Health:F0}, lebt {health.IsAlive}, Ruf {(net != null ? net.ReputationAt(Game.PlayerPosition) : 0f):F0}, Kampfhitze {Combat.Heat:F2}");
            yield return Measure("Kampfgebiet", 3f);
        }

        /// <summary>Holt alle Freunde zum Spieler, zeigt ihre Verwandlungen und fährt NOVA.</summary>
        IEnumerator ScenarioFriends()
        {
            yield return SkipIntro();
            yield return TeleportTo(WorldMap.PodSite + new Vector2(-34f, 22f), 250f);
            if (Atmosphere.Instance != null) { Atmosphere.Instance.hour = 9.5f; Atmosphere.Instance.running = false; }
            Vector3 fwd = Quaternion.Euler(0, Game.View.Yaw, 0) * Vector3.forward, right = Vector3.Cross(Vector3.up, fwd);
            string[] names = { "SPECTER", "NOVA", "ATLAS", "ECHO" };
            var spawned = new System.Collections.Generic.List<Friends.Companion>();
            for (int i = 0; i < names.Length; i++)
            {
                Vector3 pos = Game.PlayerPosition + fwd * (5.5f + (i == 2 ? 2f : 0f)) + right * ((i - 1.5f) * 3.6f);
                Robots.RobotMotor.SampleGround(pos, out float gy, out _);
                pos.y = gy;
                var go = Instantiate(GameLibrary.Prefab(names[i]), pos, Quaternion.LookRotation(-fwd));
                var c = go.GetComponent<Friends.Companion>();
                if (c is Friends.Atlas atlas) atlas.trapped = false;
                c.enabled = false;         // für die Aufnahme stillstehen
                spawned.Add(c);
            }
            yield return Wait(1.2f);
            yield return Shot("F1 Freunde");
            foreach (var c in spawned)
            {
                var morph = c.GetComponent<Transformation.Transformer>();
                if (morph != null) morph.SetForm(true);
            }
            yield return Wait(0.55f);
            yield return Shot("F2 Verwandlung");
            yield return Wait(1.4f);
            yield return Shot("F3 Zweite Form");
            for (int i = 0; i < spawned.Count; i++)
            {
                yield return LookAt(spawned[i].Robot.Center, 0.5f);
                input.move = new Vector2(0, 1);
                float t = 0f;
                while (t < 2f && Vector3.Distance(Game.PlayerPosition, spawned[i].transform.position) > 3.4f + i % 3) { t += Time.deltaTime; yield return LookAt(spawned[i].Robot.Center, 0.05f); }
                input.move = Vector2.zero;
                yield return Shot($"F4 {names[i]} Form B");
                input.move = new Vector2(0, -1);
                yield return Wait(0.8f);
                input.move = Vector2.zero;
            }
            foreach (var c in spawned)
            {
                var morph = c.GetComponent<Transformation.Transformer>();
                if (morph != null) morph.SetForm(false);
            }
            yield return Wait(2f);
            // alle schließen sich an; NOVA rufen und fahren
            foreach (var c in spawned) { c.enabled = true; c.Join(); }
            yield return Wait(1.5f);
            // F: Freunde auf ein Ziel schicken
            Vector3 f2 = Quaternion.Euler(0, Game.View.Yaw, 0) * Vector3.forward;
            Vector3 ep = Game.PlayerPosition + f2 * 30f;
            Robots.RobotMotor.SampleGround(ep, out float egy, out _);
            var foePrefab = GameLibrary.Prefab("Sentinel A");
            if (foePrefab != null)
            {
                var foe = Instantiate(foePrefab, new Vector3(ep.x, egy, ep.z), Quaternion.LookRotation(-f2)).GetComponent<Robots.Robot>();
                foe.groupId = 93001;
                foe.SetDisposition(Disposition.Hostile);
                Game.Player.GetComponent<PlayerHealth>().Invulnerable = true;
                yield return LookAt(foe.Center, 0.6f);
                input.sendFriendsPressed = true;
                yield return null;
                yield return LookAt(foe.Center, 0.3f);
                int ordered = 0;
                foreach (var c in Friends.Companion.Party) if (c != null && c.OrderedTarget == foe) ordered++;
                log.WriteLine($"F: {ordered} von {Friends.Companion.Party.Count} Freunden haben das Ziel");
                float fw = 0f, startHealth = foe.Health;
                while (fw < 9f && foe != null && foe.IsAlive) { fw += Time.deltaTime; yield return LookAt(foe.Center, 0.05f); }
                log.WriteLine($"Ziel nach {fw:F1} s: {(foe == null || !foe.IsAlive ? "zerstört" : $"Leben {foe.Health:F0} von {startHealth:F0}")}");
                yield return Shot("F10 Befehl");
            }


            input.callMountPressed = true;
            float wait = 0f;
            Friends.Nova nova = null;
            foreach (var c in spawned) if (c is Friends.Nova n) nova = n;
            while (wait < 9f && nova != null && !nova.BikeForm) { wait += Time.deltaTime; yield return null; }
            yield return Wait(0.6f);
            if (nova != null) yield return LookAt(nova.transform.position + Vector3.up * 0.8f, 0.5f);
            yield return Shot("F5 Nova Bike");
            if (nova != null && nova.BikeForm)
            {
                wait = 0f;
                input.move = new Vector2(0, 1);
                while (wait < 3f && Vector3.Distance(Game.PlayerPosition, nova.transform.position) > 3.2f) { wait += Time.deltaTime; yield return LookAt(nova.transform.position + Vector3.up * 0.8f, 0.05f); }
                input.move = Vector2.zero;
                yield return LookAt(nova.IconPosition, 0.3f);
                input.interactPressed = true;
                yield return Wait(0.6f);
                log.WriteLine($"NOVA aufgesessen: {nova.Ridden}");
                yield return Shot("F6 Aufgesessen");
                yield return OutsideShot("F6b Von aussen", nova.transform.position + nova.transform.forward * 2.4f - nova.transform.right * 2.2f + Vector3.up * 1.5f, nova.transform.position + Vector3.up * 0.5f);
                input.move = new Vector2(0, 1);
                yield return Wait(2.5f);
                yield return Shot("F7 Fahrt");
                input.sprint = true; input.move = new Vector2(0.6f, 1f);
                yield return Wait(1.6f);
                input.crouch = true;
                yield return Wait(0.7f);
                yield return Shot("F8 Drift");
                input.crouch = false; input.sprint = false; input.move = new Vector2(0, 1);
                yield return Wait(1.5f);
                log.WriteLine($"NOVA Tempo: {nova.Speed:F1} m/s");
                yield return Measure("Fahrt", 3f);
                input.move = Vector2.zero;
                yield return Wait(3f);
                input.interactPressed = true;
                yield return Wait(1f);
                log.WriteLine($"Abgesessen: {!nova.Ridden}, Freunde {Friends.Companion.Party.Count}");
                yield return Shot("F9 Abgesessen");
            }

            // M: große Karte
            input.mapPressed = true;
            yield return null;
            float mw = 0f;
            while (mw < 0.9f) { mw += Time.unscaledDeltaTime; yield return null; }
            var mini = Minimap.MinimapUI.Instance;
            log.WriteLine($"Große Karte offen: {mini != null && mini.BigMapOpen}");
            yield return Shot("F11 Grosse Karte");
            input.mapPressed = true;
            yield return null;
            mw = 0f;
            while (mw < 0.5f) { mw += Time.unscaledDeltaTime; yield return null; }
            log.WriteLine($"Große Karte zu: {mini != null && !mini.BigMapOpen}");
        }

        IEnumerator Approach(Vector3 spot, float yaw, Vector3 lookAt)
        {
            var motor = Game.Player.GetComponent<PlayerMotor>();
            Robots.RobotMotor.SampleGround(spot, out float gy, out _);
            motor.Teleport(new Vector3(spot.x, gy + 0.1f, spot.z), yaw);
            yield return Wait(0.3f);
            yield return LookAt(lookAt, 0.5f);
        }

        IEnumerator ThrowCapsule(float settle)
        {
            input.throwPressed = true;
            yield return null;
            yield return Wait(settle);
        }

        /// <summary>Wirft alle vier Kapseln, benutzt Geschütz und Fahrzeug.</summary>
        IEnumerator ScenarioCapsules()
        {
            yield return SkipIntro();
            yield return TeleportTo(WorldMap.PodSite + new Vector2(-34f, 22f), 250f);
            if (Atmosphere.Instance != null) { Atmosphere.Instance.hour = 9.5f; Atmosphere.Instance.running = false; }
            var motor = Game.Player.GetComponent<PlayerMotor>();
            var bag = Game.Player.GetComponent<Capsules.PlayerCapsules>();
            Vector3 home = Game.PlayerPosition;
            Vector3 fwd = Quaternion.Euler(0, Game.View.Yaw, 0) * Vector3.forward, right = Vector3.Cross(Vector3.up, fwd);

            // die vier Kapseln am Boden
            string[] kinds = { "Kapsel Thunderhead", "Kapsel Aegis", "Kapsel Hornet", "Kapsel Nano" };
            var lying = new System.Collections.Generic.List<GameObject>();
            for (int i = 0; i < kinds.Length; i++)
            {
                Vector3 p = home + fwd * 2.4f + right * ((i - 1.5f) * 0.7f);
                Robots.RobotMotor.SampleGround(p, out float gy, out _);
                p.y = gy;
                var prefab = GameLibrary.Prefab(kinds[i]);
                if (prefab == null) { log.WriteLine("FEHLT: " + kinds[i]); continue; }
                lying.Add(Instantiate(prefab, p, Quaternion.Euler(0, 30f * i, 0)));
            }
            yield return LookAt(home + fwd * 2.4f + Vector3.up * 0.2f, 0.6f);
            yield return Shot("K01 Kapseln");
            // eine aufheben, die übrigen in den Vorrat legen
            if (lying.Count > 0)
            {
                yield return LookAt(lying[0].transform.position + Vector3.up * 0.3f, 0.4f);
                input.interactPressed = true;
                yield return Wait(0.4f);
                log.WriteLine($"Kapsel aufgehoben: {bag.Count}");
            }
            foreach (var g in lying) if (g != null) Destroy(g);
            yield return Wait(0.2f);
            bag.Add(Capsules.CapsuleKind.Nano); bag.Add(Capsules.CapsuleKind.Hornet); bag.Add(Capsules.CapsuleKind.Aegis);
            input.holsterPressed = true;
            yield return Wait(1.2f);
            yield return LookAt(home + fwd * 6f + Vector3.up * 1.4f, 0.4f);
            yield return Shot("K02 Vorrat am Arm");

            // THUNDERHEAD
            yield return LookAt(home + fwd * 7f + Vector3.up * 1.2f, 0.4f);
            bag.Throw(Capsules.CapsuleKind.Thunderhead, Game.View.Eye.position + fwd * 0.6f, fwd);
            yield return Wait(1.1f);
            var gun = FindFirstObjectByType<Capsules.Thunderhead>();
            float w = 0f;
            while (gun == null && w < 4f) { w += Time.deltaTime; gun = FindFirstObjectByType<Capsules.Thunderhead>(); yield return null; }
            if (gun != null)
            {
                yield return Approach(gun.transform.position - gun.transform.forward * 3.2f + gun.transform.right * 1.6f, Game.View.Yaw, gun.transform.position + Vector3.up * 0.9f);
                yield return Wait(0.35f);
                yield return Shot("K03 Aufbau");
                yield return Wait(2.8f);
                yield return Approach(gun.transform.position - gun.transform.forward * 2.2f + gun.transform.right * 2.4f, Game.View.Yaw + 50f, gun.transform.position + Vector3.up * 1.1f);
                yield return Shot("K04 Thunderhead");
                yield return Approach(gun.transform.position - gun.transform.forward * 2.3f, gun.transform.eulerAngles.y, gun.IconPosition);
                input.interactPressed = true;
                yield return Wait(0.8f);
                log.WriteLine($"THUNDERHEAD besetzt: {gun.Occupied}");
                yield return Shot("K05 Im Sitz");
                yield return OutsideShot("K05b Von aussen", gun.transform.position - gun.transform.forward * 2.4f - gun.transform.right * 2.8f + Vector3.up * 1.9f, gun.transform.position + Vector3.up * 1.2f - gun.transform.forward * 0.5f);
                input.fire = true;
                yield return Wait(1.6f);
                yield return Shot("K06 Feuer");
                yield return Turn(40f, 8f, 1.2f);
                yield return Shot("K07 Schwenk");
                w = 0f;
                while (w < 6f && !gun.Overheated) { w += Time.deltaTime; yield return null; }
                yield return Wait(0.25f);
                yield return Shot("K08 Ueberhitzt");
                input.fire = false;
                log.WriteLine($"THUNDERHEAD Schüsse: {gun.ShotsFired}, überhitzt: {gun.Overheated}");
                yield return Wait(0.6f);
                input.interactPressed = true;
                yield return Wait(0.6f);
                log.WriteLine($"THUNDERHEAD verlassen: {!gun.Occupied}");
            }
            else log.WriteLine("THUNDERHEAD nicht entstanden");

            // AEGIS
            motor.Teleport(home - right * 14f, Game.View.Yaw);
            yield return Wait(0.3f);
            fwd = Quaternion.Euler(0, 250f, 0) * Vector3.forward; right = Vector3.Cross(Vector3.up, fwd);
            yield return LookAt(Game.PlayerPosition + fwd * 8f + Vector3.up * 1.2f, 0.5f);
            yield return ThrowCapsule(1.2f);
            var aegis = FindFirstObjectByType<Capsules.Aegis>();
            w = 0f;
            while (aegis == null && w < 4f) { w += Time.deltaTime; aegis = FindFirstObjectByType<Capsules.Aegis>(); yield return null; }
            if (aegis != null)
            {
                yield return LookAt(aegis.transform.position + Vector3.up * 1.3f, 0.3f);
                yield return Wait(0.4f);
                yield return Shot("K09 Aegis Aufbau");
                yield return Wait(2.2f);
                yield return Shot("K10 Aegis");
                var dep = aegis.GetComponent<Capsules.Deployable>();
                for (int i = 0; i < 6; i++)
                {
                    dep.Damage(new DamageInfo { amount = 60f, point = aegis.transform.position + Vector3.up * (0.8f + i * 0.25f) + aegis.transform.right * (i - 2.5f) * 0.5f, direction = -aegis.transform.forward });
                    yield return Wait(0.12f);
                }
                yield return Shot("K11 Aegis Risse");
                yield return Approach(aegis.transform.position + aegis.transform.forward * 5f + aegis.transform.right * 2f, 0f, aegis.transform.position + Vector3.up * 1.3f);
                yield return Shot("K12 Aegis von vorn");
                log.WriteLine($"AEGIS Leben: {dep.Health:F0}/{dep.maxHealth:F0}");
            }
            else log.WriteLine("AEGIS nicht entstanden");

            // HORNET gegen eine Wespe
            motor.Teleport(home + right * 16f, 250f);
            yield return Wait(0.3f);
            yield return LookAt(Game.PlayerPosition + fwd * 6f + Vector3.up * 1.0f, 0.5f);
            yield return ThrowCapsule(1.2f);
            var hornet = FindFirstObjectByType<Capsules.AllyTurret>(FindObjectsInactive.Include);
            w = 0f;
            while (hornet == null && w < 4f) { w += Time.deltaTime; hornet = FindFirstObjectByType<Capsules.AllyTurret>(FindObjectsInactive.Include); yield return null; }
            if (hornet != null)
            {
                yield return LookAt(hornet.transform.position + Vector3.up * 0.7f, 0.3f);
                yield return Shot("K13 Hornet Aufbau");
                yield return Wait(1.8f);
                var wasp = GameLibrary.Prefab("Wasp A");
                var foes = new System.Collections.Generic.List<GameObject>();
                if (wasp != null)
                    for (int i = 0; i < 2; i++)
                    {
                        Vector3 p = hornet.transform.position + fwd * 24f + right * (i * 8f - 4f);
                        Robots.RobotMotor.SampleGround(p, out float gy, out _);
                        p.y = gy;
                        var foe = Instantiate(wasp, p, Quaternion.LookRotation(-fwd));
                        foe.GetComponent<Robots.Robot>().SetDisposition(Disposition.Hostile);
                        foes.Add(foe);
                    }
                yield return Wait(1.6f);
                yield return Shot("K14 Hornet feuert");
                yield return Wait(4f);
                int alive = 0;
                foreach (var f in foes) if (f != null && f.GetComponent<Robots.Robot>().IsAlive) alive++;
                log.WriteLine($"HORNET: {foes.Count - alive} von {foes.Count} Wespen abgeschossen");
                foreach (var f in foes) if (f != null) Destroy(f);
            }
            else log.WriteLine("HORNET nicht entstanden");

            // Nano-Fahrzeug
            motor.Teleport(home + fwd * 22f, 250f);
            yield return Wait(0.3f);
            yield return LookAt(Game.PlayerPosition + fwd * 8f + Vector3.up * 1.0f, 0.5f);
            yield return ThrowCapsule(1.2f);
            var nano = FindFirstObjectByType<Capsules.NanoVehicle>(FindObjectsInactive.Include);
            w = 0f;
            while (nano == null && w < 4f) { w += Time.deltaTime; nano = FindFirstObjectByType<Capsules.NanoVehicle>(FindObjectsInactive.Include); yield return null; }
            if (nano != null)
            {
                yield return LookAt(nano.transform.position + Vector3.up * 0.7f, 0.3f);
                yield return Shot("K15 Nano Aufbau");
                yield return Wait(1.0f);
                yield return Shot("K16 Nano Aufbau 2");
                yield return Wait(2.4f);
                yield return Approach(nano.transform.position - nano.transform.forward * 3.4f + nano.transform.right * 3f, 0f, nano.transform.position + Vector3.up * 0.7f);
                yield return Shot("K17 Nanofahrzeug");
                yield return Approach(nano.transform.position - nano.transform.right * 2.2f, 0f, nano.IconPosition);
                input.interactPressed = true;
                yield return Wait(0.7f);
                var hv = nano.GetComponent<Vehicles.HoverVehicle>();
                log.WriteLine($"Nano-Fahrzeug bestiegen: {hv.Ridden}");
                yield return Shot("K18 Am Lenker");
                yield return OutsideShot("K18b Von aussen", nano.transform.position + nano.transform.forward * 2.6f - nano.transform.right * 2.4f + Vector3.up * 1.9f, nano.transform.position + Vector3.up * 1.1f);
                yield return OutsideShot("K18c Von hinten", nano.transform.position - nano.transform.forward * 3.2f + nano.transform.right * 1.2f + Vector3.up * 2.2f, nano.transform.position + Vector3.up * 1.1f);
                input.move = new Vector2(0, 1);
                yield return Wait(2.6f);
                yield return Shot("K19 Fahrt");
                input.sprint = true; input.move = new Vector2(0.5f, 1f);
                yield return Wait(1.5f);
                log.WriteLine($"Nano-Fahrzeug Tempo: {hv.Speed:F1} m/s");
                input.sprint = false; input.move = Vector2.zero;
                yield return Wait(3.5f);
                input.interactPressed = true;
                yield return Wait(0.8f);
                log.WriteLine($"Nano-Fahrzeug verlassen: {!hv.Ridden}");
                // Tod am Lenker: nach dem Wiedereinstieg muss der Spieler frei sein
                yield return Approach(nano.transform.position - nano.transform.right * 2.2f, 0f, nano.IconPosition);
                input.interactPressed = true;
                yield return Wait(0.6f);
                if (hv.Ridden)
                {
                    var ph = Game.Player.GetComponent<PlayerHealth>();
                    ph.Damage(new DamageInfo { amount = 9999f, point = Game.PlayerPosition, direction = Vector3.up, source = gameObject });
                    float dw = 0f;
                    while (dw < 9f && !ph.IsAlive) { dw += Time.deltaTime; yield return null; }
                    yield return Wait(1.5f);
                    Vector3 p0 = Game.PlayerPosition;
                    input.move = new Vector2(0, 1);
                    yield return Wait(1.2f);
                    input.move = Vector2.zero;
                    log.WriteLine($"Nach Tod am Lenker: lebt {ph.IsAlive}, frei {!hv.Ridden && !motor.Frozen}, bewegt sich {Vector3.Distance(p0, Game.PlayerPosition) > 1.5f}, am Zufluchtsort {Vector3.Distance(Game.PlayerPosition, nano.transform.position) > 30f}");
                }
            }
            else log.WriteLine("Nano-Fahrzeug nicht entstanden");
            log.WriteLine($"Kapseln im Vorrat: {bag.Count}, geworfen: {bag.Deployed}");
            yield return Measure("Kapseln", 2f);
            // Pause
            input.pausePressed = true;
            yield return null;
            float pw = 0f;
            while (pw < 0.6f) { pw += Time.unscaledDeltaTime; yield return null; }
            log.WriteLine($"Pause: {Game.Paused}, Zeit steht: {Time.timeScale == 0f}");
            yield return Shot("K20 Pause");
            input.pausePressed = true;
            yield return null;
            pw = 0f;
            while (pw < 0.4f) { pw += Time.unscaledDeltaTime; yield return null; }
            log.WriteLine($"Weiter: {!Game.Paused}");
        }

        /// <summary>Der Kampf gegen THE WARDEN: alle drei Phasen bis zum Untergang.</summary>
        IEnumerator ScenarioWarden()
        {
            yield return SkipIntro();
            var arena = FindFirstObjectByType<Enemies.WardenArena>();
            if (arena == null || arena.warden == null) { log.WriteLine("Keine Arena gefunden"); yield break; }
            var boss = arena.warden;
            var bossRobot = boss.GetComponent<Robots.Robot>();
            var motor = Game.Player.GetComponent<PlayerMotor>();
            var health = Game.Player.GetComponent<PlayerHealth>();
            health.Invulnerable = true;
            if (Atmosphere.Instance != null) { Atmosphere.Instance.hour = 15f; Atmosphere.Instance.running = false; }
            Vector3 c = arena.transform.position;
            // vom Hallentor her
            Vector3 gate = c + arena.transform.forward * 30f - arena.transform.right * 34f;
            float yaw = Mathf.Atan2(c.x - gate.x, c.z - gate.z) * Mathf.Rad2Deg;
            motor.Teleport(gate + Vector3.up * 1.2f, yaw);
            motor.Frozen = true;
            float w = 0f;
            while (w < 4f) { w += Time.unscaledDeltaTime; yield return null; }
            if (Physics.Raycast(gate + Vector3.up * 6f, Vector3.down, out var hit, 30f, Layers.Solid)) motor.Teleport(hit.point + Vector3.up * 0.2f, yaw);
            motor.Frozen = false;
            yield return Wait(1.6f);
            yield return LookAt(boss.transform.position + Vector3.up * 3f, 0.6f);
            log.WriteLine($"Abstand zur Arena: {Vector3.Distance(Game.PlayerPosition, c):F0} m, Zustand {boss.State}");
            yield return Shot("W1 Halle");
            yield return OutsideShot("W1b Ruhend", boss.transform.position + arena.transform.forward * 11f + arena.transform.right * 9f + Vector3.up * 4f, boss.transform.position + Vector3.up * 2.4f);

            // hineingehen: er erwacht
            input.move = new Vector2(0, 1); input.sprint = true;
            w = 0f;
            while (w < 9f && boss.State == Enemies.Warden.Phase.Dormant) { w += Time.deltaTime; yield return LookAt(boss.transform.position + Vector3.up * 3f, 0.05f); }
            input.move = Vector2.zero; input.sprint = false;
            log.WriteLine($"Erwacht: {boss.State != Enemies.Warden.Phase.Dormant}");
            yield return LookAt(boss.transform.position + Vector3.up * 4f, 1.2f);
            yield return Shot("W2 Erwacht");
            w = 0f;
            while (w < 6f && boss.State != Enemies.Warden.Phase.Walker) { w += Time.deltaTime; yield return LookAt(boss.transform.position + Vector3.up * 4f, 0.05f); }
            yield return LookAt(boss.transform.position + Vector3.up * 4.5f, 1.6f);
            yield return Shot("W3 Laeufer");
            input.fire = true;
            yield return LookAt(boss.transform.position + Vector3.up * 4.5f, 2.2f);
            input.fire = false;
            yield return Shot("W4 Beschuss");
            yield return OutsideShot("W4b Laeufer", boss.transform.position + boss.transform.forward * 13f + boss.transform.right * 8f + Vector3.up * 5f, boss.transform.position + Vector3.up * 4.5f);
            yield return Measure("Warden Laeufer", 2f);

            // Phase 2 erzwingen
            yield return Wound(bossRobot, boss, Enemies.Warden.Phase.Fortress);
            log.WriteLine($"Phase: {boss.State}, Leben {bossRobot.Health:F0}/{bossRobot.maxHealth:F0}");
            yield return LookAt(boss.transform.position + Vector3.up * 3f, 0.8f);
            yield return Shot("W5 Festung");
            yield return OutsideShot("W5b Festung", boss.transform.position + boss.transform.forward * 12f + boss.transform.right * 9f + Vector3.up * 5f, boss.transform.position + Vector3.up * 3f);
            yield return Wait(2.6f);
            yield return LookAt(Game.PlayerPosition + Game.Player.transform.forward * 6f, 0.4f);
            yield return Shot("W6 Moerser");
            yield return LookAt(boss.transform.position + Vector3.up * 3f, 1.2f);
            yield return Shot("W7 Schaechte offen");
            yield return Measure("Warden Festung", 2f);

            // Phase 3 erzwingen
            yield return Wound(bossRobot, boss, Enemies.Warden.Phase.Storm);
            log.WriteLine($"Phase: {boss.State}, Leben {bossRobot.Health:F0}/{bossRobot.maxHealth:F0}");
            yield return LookAt(boss.transform.position + Vector3.up * 4f, 0.6f);
            yield return Shot("W8 Sturm");
            yield return OutsideShot("W8b Sturm", boss.transform.position + boss.transform.forward * 12f + boss.transform.right * 8f + Vector3.up * 5f, boss.transform.position + Vector3.up * 4.2f);
            w = 0f;
            while (w < 8f && !(boss.beam != null && boss.beam.enabled && boss.beam.startWidth > 0.3f)) { w += Time.deltaTime; yield return LookAt(boss.transform.position + Vector3.up * 4f, 0.05f); }
            yield return LookAt(boss.transform.position + Vector3.up * 3.5f, 0.5f);
            yield return Shot("W9 Strahl");
            yield return Measure("Warden Sturm", 2f);

            // Untergang
            w = 0f;
            while (w < 20f && boss != null && boss.State != Enemies.Warden.Phase.Dying)
            {
                w += 0.25f;
                if (bossRobot != null) bossRobot.Damage(new DamageInfo { amount = 260f, point = bossRobot.Center, direction = Vector3.forward, source = Game.Player, fromPlayer = true });
                yield return Wait(0.25f);
            }
            yield return Wait(1.6f);
            if (boss != null) yield return LookAt(boss.transform.position + Vector3.up * 4f, 0.4f);
            yield return Shot("W10 Untergang");
            yield return Wait(3.2f);
            yield return Shot("W11 Explosion");
            yield return Wait(5f);
            yield return LookAt(c + Vector3.up * 1f, 0.6f);
            yield return Shot("W12 Stille");
            log.WriteLine($"Besiegt: {arena.Cleared}, Band steht: {(arena.line != null ? arena.line.Halted.ToString() : "-")}, Kapseln am Boden: {FindObjectsByType<Capsules.CapsulePickup>(FindObjectsSortMode.None).Length}");
            health.Invulnerable = false;
        }

        IEnumerator Wound(Robots.Robot robot, Enemies.Warden boss, Enemies.Warden.Phase until)
        {
            float w = 0f;
            while (w < 30f && boss != null && boss.State != until)
            {
                w += 0.2f;
                if (robot != null) robot.Damage(new DamageInfo { amount = 220f, point = robot.Center, direction = Vector3.forward, source = Game.Player, fromPlayer = true });
                yield return Wait(0.2f);
            }
            yield return Wait(0.4f);
        }

        /// <summary>CRUSHER auf Distanz: baut sich zur Artillerie um und schießt im Bogen.</summary>
        IEnumerator ScenarioArtillery()
        {
            yield return SkipIntro();
            yield return TeleportTo(WorldMap.PodSite + new Vector2(-34f, 22f), 250f);
            if (Atmosphere.Instance != null) { Atmosphere.Instance.hour = 10f; Atmosphere.Instance.running = false; }
            Game.Player.GetComponent<PlayerHealth>().Invulnerable = true;
            Vector3 fwd = Quaternion.Euler(0, Game.View.Yaw, 0) * Vector3.forward;
            Vector3 p = Game.PlayerPosition + fwd * 62f;
            Robots.RobotMotor.SampleGround(p, out float gy, out _);
            p.y = gy;
            var go = Instantiate(GameLibrary.Prefab("Crusher"), p, Quaternion.LookRotation(-fwd));
            var robot = go.GetComponent<Robots.Robot>();
            var art = go.GetComponent<Enemies.CrusherArtillery>();
            robot.Damage(new DamageInfo { amount = 1f, point = robot.Center, direction = fwd, source = Game.Player, fromPlayer = true });
            float w = 0f;
            while (w < 14f && !art.Deployed) { w += Time.deltaTime; yield return LookAt(robot.Center + Vector3.up * 2f, 0.05f); }
            log.WriteLine($"CRUSHER aufgebaut: {art.Deployed} nach {w:F1} s, Abstand {Vector3.Distance(go.transform.position, Game.PlayerPosition):F0} m");
            yield return OutsideShot("A1 Artillerie", go.transform.position + go.transform.forward * 9f + go.transform.right * 7f + Vector3.up * 3.5f, robot.Center + Vector3.up * 1.5f);
            w = 0f;
            while (w < 9f && FindFirstObjectByType<Enemies.MortarShell>() == null) { w += Time.deltaTime; yield return null; }
            log.WriteLine($"Granate unterwegs: {FindFirstObjectByType<Enemies.MortarShell>() != null}");
            yield return Wait(1.0f);
            yield return LookAt(Game.PlayerPosition + fwd * 8f + Vector3.up * 3f, 0.3f);
            yield return Shot("A2 Zielring");
            yield return Wait(2.2f);
            yield return Shot("A3 Einschlag");
            // heranrücken: er klappt zurück
            Game.Player.GetComponent<PlayerMotor>().Teleport(go.transform.position + fwd * -16f, Game.View.Yaw);
            w = 0f;
            while (w < 12f && art.Deployed) { w += Time.deltaTime; yield return LookAt(robot.Center + Vector3.up * 2f, 0.05f); }
            log.WriteLine($"CRUSHER wieder mobil: {!art.Deployed}");
            yield return Shot("A4 Nahkampf");
        }

        IEnumerator FreeRate(string label)
        {
            yield return Wait(0.4f);
            int f0 = Time.frameCount; float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 1.2f) { FrameTimingManager.CaptureFrameTimings(); yield return null; }
            float ms = (Time.realtimeSinceStartup - t0) * 1000f / Mathf.Max(1, Time.frameCount - f0);
            uint got = FrameTimingManager.GetLatestTimings((uint)timings.Length, timings);
            double cpu = 0, gpu = 0, rt = 0; for (int i = 0; i < got; i++) { cpu += timings[i].cpuMainThreadFrameTime; gpu += timings[i].gpuFrameTime; rt += timings[i].cpuRenderThreadFrameTime; }
            log.WriteLine($"   {label,-34} {ms,6:F1} ms  (Hauptthread {(got > 0 ? cpu / got : 0):F1}, Renderthread {(got > 0 ? rt / got : 0):F1}, GPU {(got > 0 ? gpu / got : 0):F1})");
            log.Flush();
        }

        /// <summary>Schaltet an den teuersten Orten einzelne Systeme ab, um ihre Kosten zu messen.</summary>
        IEnumerator ScenarioPerformance()
        {
            yield return SkipIntro();
            (string name, Vector2 pos, Vector2 look)[] spots =
            {
                ("Waldlichtung", WorldMap.ClearingSite + new Vector2(10f, 70f), WorldMap.ClearingSite + new Vector2(46f, 34f)),
                ("Waldmitte", WorldMap.WoodCenter, WorldMap.WoodCenter + new Vector2(30f, 30f)),
            };
            Rendering.RenderBudget.Frozen = true;
            QualitySettings.vSyncCount = 0;
            var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
            log.WriteLine($"URP: Schattenweite {(urp != null ? urp.shadowDistance : -1f)} m, Kaskaden {(urp != null ? urp.shadowCascadeCount : -1)}, MSAA {(urp != null ? urp.msaaSampleCount : -1)}, Auflösung {Screen.width}x{Screen.height}, Skalierung {(urp != null ? urp.renderScale : -1f)}");
            foreach (var sp in spots)
            {
                yield return TeleportTo(sp.pos, Mathf.Atan2(sp.look.x - sp.pos.x, sp.look.y - sp.pos.y) * Mathf.Rad2Deg);
                yield return Wait(1.5f);
                var terrains = Terrain.activeTerrains;
                log.WriteLine($"{sp.name}: {Robots.Robot.All.Count} Roboter, {FindObjectsByType<Critter>(FindObjectsSortMode.None).Length} Tiere");
                yield return FreeRate("alles an");
                float sd = urp != null ? urp.shadowDistance : 0f;
                if (urp != null) { urp.shadowDistance = 0f; yield return FreeRate("ohne Schatten"); urp.shadowDistance = sd; }
                if (urp != null) { int ms = urp.msaaSampleCount; urp.msaaSampleCount = 1; yield return FreeRate("ohne MSAA"); urp.msaaSampleCount = ms; }
                var td = new float[terrains.Length]; var dd = new float[terrains.Length];
                var field = FindFirstObjectByType<TreeField>();
                if (field != null)
                {
                    log.WriteLine($"   Baumfeld: {field.TreeCount} Bäume, {field.LastInstances} gezeichnet in {field.LastCalls} Aufrufen");
                    field.enabled = false; yield return FreeRate("ohne Bäume"); field.enabled = true;
                    yield return null;
                    float sr = field.shadowRange; field.shadowRange = 0f; yield return FreeRate("Bäume ohne Schatten"); field.shadowRange = sr;
                    field.shadowRange = 60f; yield return FreeRate("Baumschatten bis 60 m"); field.shadowRange = sr;
                    if (urp != null) { int cc = urp.shadowCascadeCount; urp.shadowCascadeCount = 2; yield return FreeRate("zwei Schattenkaskaden"); urp.shadowCascadeCount = cc; }
                    float lb = field.lodBias; field.lodBias = 0.5f; yield return FreeRate("Bäume halbe Detailweite"); field.lodBias = lb;
                    float md = field.maxDistance; field.maxDistance = 400f; yield return FreeRate("Bäume nur bis 400 m"); field.maxDistance = md;
                    log.WriteLine($"   Baumfeld danach: {field.LastInstances} gezeichnet in {field.LastCalls} Aufrufen");
                }
                var grass = FindFirstObjectByType<GrassField>();
                if (grass != null)
                {
                    grass.enabled = false; yield return FreeRate("ohne Gras"); grass.enabled = true;
                    float nr = grass.nearRange; grass.nearRange = 0.01f; yield return FreeRate("Gras nur fern"); grass.nearRange = nr;
                    float fr = grass.farRange; grass.farRange = grass.nearRange; yield return FreeRate("Gras nur nah"); grass.farRange = fr;
                }
                var critters = FindObjectsByType<Critter>(FindObjectsSortMode.None);
                foreach (var c in critters) c.gameObject.SetActive(false);
                yield return FreeRate("ohne Tiere");
                var robots = Robots.Robot.All.ToArray();
                foreach (var r in robots) if (r != null && !r.isFriend) r.gameObject.SetActive(false);
                yield return FreeRate("ohne Tiere und Roboter");
                foreach (var r in robots) if (r != null) r.gameObject.SetActive(true);
                foreach (var c in critters) if (c != null) c.gameObject.SetActive(true);
                var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
                var on = new System.Collections.Generic.List<Light>();
                foreach (var l in lights) if (l.enabled && l.type != LightType.Directional) { l.enabled = false; on.Add(l); }
                yield return FreeRate("ohne Punktlichter");
                foreach (var l in on) if (l != null) l.enabled = true;
                var cam = Camera.main;
                var data = cam != null ? cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() : null;
                if (data != null) { data.renderPostProcessing = false; yield return FreeRate("ohne Nachbearbeitung"); data.renderPostProcessing = true; }
                for (int i = 0; i < terrains.Length; i++) terrains[i].drawHeightmap = false;
                yield return FreeRate("ohne Geländefläche");
                for (int i = 0; i < terrains.Length; i++) terrains[i].drawHeightmap = true;
            }
        }

        int passed, failed;
        void Check(string what, float got, float want, float tolerance = 0.011f)
        {
            bool ok = Mathf.Abs(got - want) <= tolerance;
            if (ok) passed++; else failed++;
            log.WriteLine($"{(ok ? "OK    " : "FEHLT ")} {what}: {got:F2} (erwartet {want:F2})");
        }
        void Check(string what, bool ok)
        {
            if (ok) passed++; else failed++;
            log.WriteLine($"{(ok ? "OK    " : "FEHLT ")} {what}");
        }

        Robots.Robot SpawnRobot(string prefab, Vector3 pos, int groupId)
        {
            Robots.RobotMotor.SampleGround(pos, out float gy, out _);
            var go = Instantiate(GameLibrary.Prefab(prefab), new Vector3(pos.x, gy, pos.z), Quaternion.identity);
            var r = go.GetComponent<Robots.Robot>();
            r.groupId = groupId;
            // nur die Regeln zählen: die Einheit soll stillhalten
            foreach (var b in go.GetComponents<Behaviour>()) if (b is Robots.RobotBrain || b is Robots.RobotMotor) b.enabled = false;
            return r;
        }

        /// <summary>Prüft die Regeln aus dem Auftrag: Besänftigungs-Chance, Funknetz, Ruf.</summary>
        IEnumerator ScenarioRules()
        {
            yield return SkipIntro();
            yield return TeleportTo(WorldMap.PodSite + new Vector2(-34f, 22f), 250f);
            var appease = Game.Player.GetComponent<Appease.AppeaseController>();
            var net = Reputation.RobotNetwork.Instance;
            var health = Game.Player.GetComponent<PlayerHealth>();
            health.Invulnerable = true;
            Vector3 here = Game.PlayerPosition;
            var region = WorldMap.Regions(here.x, here.z).dominant;
            // Freunde fortschicken, damit ihr Bonus die Grundwerte nicht verfälscht
            foreach (var c in Friends.Companion.Party.ToArray()) if (c != null) { c.enabled = false; c.transform.position = here + new Vector3(400f, 0, 0); }
            yield return null;
            net.AddReputation(region, -net.Reputation(region));

            log.WriteLine("— Besänftigen —");
            var sentinel = SpawnRobot("Sentinel A", here + new Vector3(30f, 0, 10f), 91001);
            var gSent = Robots.RobotGroup.Of(sentinel);
            Check("Grundchance", appease.Chance(gSent, false), 0.60f);
            Check("Waffe gezogen (−20)", appease.Chance(gSent, true), 0.40f);
            var collector = SpawnRobot("Sammler A", here + new Vector3(30f, 0, -14f), 91002);
            Check("Sammler (+15)", appease.Chance(Robots.RobotGroup.Of(collector), false), 0.75f);
            var guard = SpawnRobot("Fabrikwaechter", here + new Vector3(36f, 0, 30f), 91003);
            Check("Fabrikwächter (−15)", appease.Chance(Robots.RobotGroup.Of(guard), false), 0.45f);
            net.AddReputation(region, -8f - net.Reputation(region));
            Check("Ruf leicht schlecht (bis −10)", appease.Chance(gSent, false), 0.60f, 0.105f);
            net.AddReputation(region, -80f - net.Reputation(region));
            Check("Ruf sehr schlecht (−40)", appease.Chance(gSent, false), 0.20f);
            net.AddReputation(region, 40f - net.Reputation(region));
            Check("Guter Ruf (+20)", appease.Chance(gSent, false), 0.80f);
            net.AddReputation(region, -net.Reputation(region));
            // ein Freund in der Nähe
            Friends.Companion friend = null;
            foreach (var c in Friends.Companion.Party) if (c != null) friend = c;
            if (friend != null)
            {
                friend.transform.position = here + new Vector3(4f, 0, 0);
                Check("Freund in der Nähe (+20)", appease.Chance(gSent, false), 0.80f);
                friend.transform.position = here + new Vector3(400f, 0, 0);
            }
            gSent.appeaseFailures = 2;
            Check("Zwei Fehlversuche (je −7)", appease.Chance(gSent, false), 0.46f);
            gSent.appeaseFailures = 0;
            sentinel.Damage(new DamageInfo { amount = 1f, point = sentinel.Center, direction = Vector3.forward, source = Game.Player, fromPlayer = true });
            yield return null;
            Check("Auf die Gruppe geschossen (fast 0)", appease.Chance(gSent, false) <= 0.05f);

            log.WriteLine("— Funknetz und Ruf —");
            // die Prüflinge von eben sollen keine Zeugen sein
            foreach (var r in new[] { sentinel, collector, guard }) if (r != null) Destroy(r.gameObject);
            yield return Wait(4f);
            net.AddReputation(region, -net.Reputation(region));
            // Zeuge sieht einen Abschuss: nach der Verzögerung sinkt der Ruf
            var victim = SpawnRobot("Sentinel B", here + new Vector3(-26f, 0, 12f), 92001);
            var witness = SpawnRobot("Sentinel B", here + new Vector3(-30f, 0, 16f), 92001);
            victim.SetDisposition(Disposition.Hostile); witness.SetDisposition(Disposition.Hostile);
            yield return null;
            float before = net.Reputation(region);
            victim.Damage(new DamageInfo { amount = 9999f, point = victim.Center, direction = Vector3.forward, source = Game.Player, fromPlayer = true });
            yield return Wait(0.3f);
            Check("Ruf sinkt nicht sofort (Meldung braucht Zeit)", Mathf.Approximately(net.Reputation(region), before));
            yield return Wait(4.2f);
            Check("Ruf sinkt, wenn die Meldung durch ist", net.Reputation(region) < before - 5f);
            Check("Ein Abschuss kostet einmal Ruf (−11)", net.Reputation(region), before - 11f, 0.2f);

            // Zeuge wird ausgeschaltet, bevor er funken kann: nichts passiert
            net.AddReputation(region, -net.Reputation(region));
            var v2 = SpawnRobot("Sentinel B", here + new Vector3(-26f, 0, -22f), 92002);
            var w2 = SpawnRobot("Sentinel B", here + new Vector3(-30f, 0, -26f), 92002);
            v2.SetDisposition(Disposition.Hostile); w2.SetDisposition(Disposition.Hostile);
            if (witness != null) Destroy(witness.gameObject);
            yield return Wait(5f);
            net.AddReputation(region, -net.Reputation(region));
            before = net.Reputation(region);
            v2.Damage(new DamageInfo { amount = 9999f, point = v2.Center, direction = Vector3.forward, source = Game.Player, fromPlayer = true });
            yield return Wait(0.4f);
            w2.Damage(new DamageInfo { amount = 9999f, point = w2.Center, direction = Vector3.forward, source = Game.Player, fromPlayer = true });
            yield return Wait(5f);
            Check("Alle Zeugen rechtzeitig ausgeschaltet: Ruf bleibt", Mathf.Approximately(net.Reputation(region), before));

            // Störsignal (NOVA): Meldungen verpuffen
            var v3 = SpawnRobot("Sentinel B", here + new Vector3(22f, 0, -30f), 92003);
            var w3 = SpawnRobot("Sentinel B", here + new Vector3(26f, 0, -34f), 92003);
            v3.SetDisposition(Disposition.Hostile); w3.SetDisposition(Disposition.Hostile);
            net.jamCenter = here; net.jamUntil = Time.time + 12f;
            before = net.Reputation(region);
            v3.Damage(new DamageInfo { amount = 9999f, point = v3.Center, direction = Vector3.forward, source = Game.Player, fromPlayer = true });
            yield return Wait(5f);
            Check("Störsignal: Meldung kommt nicht durch", Mathf.Approximately(net.Reputation(region), before));
            net.jamUntil = 0f;

            // Unschuldige wiegen schwerer
            net.AddReputation(region, -net.Reputation(region));
            if (w3 != null) Destroy(w3.gameObject);
            yield return Wait(4f);
            net.AddReputation(region, -net.Reputation(region));
            var v4 = SpawnRobot("Gaertner A", here + new Vector3(18f, 0, 34f), 92004);
            var w4 = SpawnRobot("Gaertner A", here + new Vector3(22f, 0, 38f), 92004);
            var w5 = SpawnRobot("Gaertner A", here + new Vector3(14f, 0, 40f), 92004);
            int innocents = net.InnocentKills;
            v4.Damage(new DamageInfo { amount = 9999f, point = v4.Center, direction = Vector3.forward, source = Game.Player, fromPlayer = true });
            yield return Wait(5f);
            Check("Unschuldiger zählt als Untat", net.InnocentKills == innocents + 1);
            Check("Unschuldiger kostet mehr Ruf (−17,6 statt −11), auch bei zwei Zeugen nur einmal", net.Reputation(region), -17.6f, 0.2f);

            log.WriteLine($"ERGEBNIS: {passed} bestanden, {failed} fehlgeschlagen");
        }

        /// <summary>Dieselbe Welt bei Nacht und Regen: Neon District, Pilzwald, Leuchtturm, Fabrik.</summary>
        IEnumerator ScenarioNight()
        {
            yield return SkipIntro();
            Game.Player.GetComponent<PlayerHealth>().Invulnerable = true;
            var weather = FindFirstObjectByType<WeatherSystem>();
            (string name, Vector2 pos, Vector2 look, float lift, float rain)[] stops =
            {
                ("Neon Regen", WorldMap.NeonCenter + new Vector2(-46f, 4f), WorldMap.NeonCenter + new Vector2(60f, 8f), 9f, 0.85f),
                ("Neon Gasse", WorldMap.NeonCenter + new Vector2(40f, -90f), WorldMap.NeonCenter + new Vector2(44f, 40f), 10f, 0.85f),
                ("Pilzwald", WorldMap.WoodCenter + new Vector2(60f, 40f), WorldMap.WoodCenter + new Vector2(110f, 80f), 3f, 0f),
                ("Lichtung", WorldMap.ClearingSite + new Vector2(10f, 70f), WorldMap.ClearingSite + new Vector2(46f, 34f), 5f, 0f),
                ("Leuchtturm", WorldMap.LighthouseSite + new Vector2(60f, -70f), WorldMap.LighthouseSite, 44f, 0f),
                ("Fabrik", WorldMap.Factories[0].pos + new Vector2(-260f, 150f), WorldMap.Factories[0].pos, 60f, 0f),
                ("Stadt", new Vector2(-250f, -40f), new Vector2(120f, 20f), 40f, 0f),
            };
            for (int i = 0; i < stops.Length; i++)
            {
                if (Atmosphere.Instance != null) { Atmosphere.Instance.hour = 22.6f; Atmosphere.Instance.running = false; }
                if (weather != null) weather.forceRain = stops[i].rain;
                yield return TeleportTo(stops[i].pos, Mathf.Atan2(stops[i].look.x - stops[i].pos.x, stops[i].look.y - stops[i].pos.y) * Mathf.Rad2Deg);
                yield return Wait(stops[i].rain > 0f ? 9f : 3f);
                yield return LookAt(WorldMap.OnGround(stops[i].look, stops[i].lift), 0.8f);
                yield return Shot($"N{i} {stops[i].name}");
                yield return Measure($"Nacht {stops[i].name}", 2f);
            }
        }

        /// <summary>Sucht die vier Freunde an ihren Orten in der Welt auf und gewinnt sie, wie ein Spieler es täte.</summary>
        IEnumerator ScenarioEncounters()
        {
            yield return SkipIntro();
            Game.Player.GetComponent<PlayerHealth>().Invulnerable = true;
            if (Atmosphere.Instance != null) { Atmosphere.Instance.hour = 10f; Atmosphere.Instance.running = false; }
            var motor = Game.Player.GetComponent<PlayerMotor>();
            var arsenal = Game.Player.GetComponent<PlayerArsenal>();
            var spots = FindObjectsByType<Friends.FriendSpot>(FindObjectsSortMode.None);
            log.WriteLine($"{spots.Length} Freunde warten in der Welt, Gefolge zu Beginn: {Friends.Companion.Party.Count}");
            int n = 0;
            foreach (var spot in spots)
            {
                var c = spot.companion;
                if (c == null) continue;
                Vector3 at = c.transform.position;
                // von vorn herantreten
                Vector3 front = at + c.transform.forward * 6f;
                yield return TeleportTo(new Vector2(front.x, front.z), Mathf.Atan2(at.x - front.x, at.z - front.z) * Mathf.Rad2Deg);
                if (arsenal != null && arsenal.Drawn) { input.holsterPressed = true; yield return Wait(0.8f); }
                yield return LookAt(c.Robot.Center, 0.8f);
                yield return Shot($"B{n} {c.Robot.designation} wartet");
                // näher heran, bis das Symbol erscheint
                float w = 0f;
                input.move = new Vector2(0, 1);
                while (w < 4f && Vector3.Distance(Game.PlayerPosition, at) > 3.6f) { w += Time.deltaTime; yield return LookAt(spot.IconPosition, 0.05f); }
                input.move = Vector2.zero;
                yield return LookAt(spot.IconPosition, 0.5f);
                bool trapped = c is Friends.Atlas a && a.trapped;
                input.interactPressed = true;
                yield return Wait(1.6f);
                if (trapped && !c.Joined)
                {
                    yield return LookAt(spot.IconPosition, 0.4f);
                    input.interactPressed = true;
                    yield return Wait(1.2f);
                }
                yield return LookAt(c.Robot.Center, 0.4f);
                log.WriteLine($"{c.Robot.designation}: Abstand {Vector3.Distance(Game.PlayerPosition, c.transform.position):F1} m, {(trapped ? "war eingeklemmt, " : "")}angeschlossen {c.Joined}");
                yield return Shot($"B{n} {c.Robot.designation} schliesst sich an");
                n++;
            }
            yield return Wait(1f);
            log.WriteLine($"Gefolge am Ende: {Friends.Companion.Party.Count}");
        }

        /// <summary>Besucht Orte der Karte für Übersichtsbilder.</summary>
        IEnumerator ScenarioTour()
        {
            yield return SkipIntro();
            Vector2[] stops =
            {
                new Vector2(-250f, -40f), new Vector2(60f, 120f), WorldMap.NeonCenter, WorldMap.ClearingSite + new Vector2(10f, 70f), WorldMap.RadioSite + new Vector2(-40f, -30f), WorldMap.TitanSite,
                WorldMap.LighthouseSite + new Vector2(60f, -70f), WorldMap.FreighterSite + new Vector2(-150f, -40f), WorldMap.SolarFieldSite + new Vector2(-120f, -60f), WorldMap.WoodCenter, WorldMap.HighlandCenter, WorldMap.DunesCenter,
            };
            Vector2[] look =
            {
                new Vector2(120f, 20f), new Vector2(200f, 60f), WorldMap.NeonCenter + new Vector2(60f, 20f), WorldMap.ClearingSite + new Vector2(46f, 34f), WorldMap.RadioSite, WorldMap.TitanSite + new Vector2(0f, 40f),
                WorldMap.LighthouseSite, WorldMap.FreighterSite, WorldMap.SolarFieldSite, WorldMap.WoodCenter + new Vector2(30f, 30f), WorldMap.DamSite, WorldMap.Factories[0].pos,
            };
            for (int i = 0; i < stops.Length; i++)
            {
                yield return TeleportTo(stops[i], Mathf.Atan2(look[i].x - stops[i].x, look[i].y - stops[i].y) * Mathf.Rad2Deg);
                yield return Wait(1.5f);
                yield return LookAt(WorldMap.OnGround(look[i], i == 4 || i == 6 ? 40f : 6f), 0.8f);
                log.WriteLine($"Ort {i}: {Robots.Robot.All.Count} Roboter geladen, {FindObjectsByType<Critter>(FindObjectsSortMode.None).Length} Tiere");
                yield return Shot($"T{i} {WorldMap.RegionName(WorldMap.Regions(stops[i].x, stops[i].y).dominant)}");
                yield return Measure($"Ort {i}", 2f);
            }
        }

        IEnumerator ScenarioStart()
        {
            var begin = FindFirstObjectByType<Home.HomeStart>();
            var unit7 = FindFirstObjectByType<Unit7>();
            var arsenal = Game.Player.GetComponent<PlayerArsenal>();
            float t = 0f;
            // Aufwachen im eigenen Bett
            Check("Spielbeginn im Zuhause eingerichtet", begin != null && begin.bed != null);
            yield return Wait(3.6f);
            yield return Shot("A1 Aufwachen");
            while (begin != null && !begin.Done && t < 30f) { t += Time.deltaTime; yield return null; }
            Vector3 startPos = Game.PlayerPosition;
            Check("Spieler wacht im Haus auf", WorldMap.HomeOval(startPos.x, startPos.z) < 1f && Vector2.Distance(new Vector2(startPos.x, startPos.z), WorldMap.HomeWorld(-19f, 0f)) < 9f);
            log.WriteLine($"Start: {startPos}, Abstand zur Hausmitte {Vector2.Distance(new Vector2(startPos.x, startPos.z), WorldMap.HomeWorld(-19f, 0f)):F1} m");
            yield return Shot("A2 Aufgestanden");
            yield return Measure("Im Haus", 3f);

            // am Fußende vorbei zur Schiebetür in der Mitte der Glasfront und hinaus in den Garten
            // (Hauskoordinaten: x entlang der Front, z aus der Front heraus; Tür bei x = 0, z = 2,4)
            Vector2 House(float x, float z) => WorldMap.HomeWorld(-19f + z, -x);
            Vector2 garden = WorldMap.HomeWorld(-6f, 1f);
            foreach (var goal in new[] { House(-3.6f, 0.3f), House(0f, 1.0f), House(0f, 4.8f), garden })
            {
                t = 0f;
                while (t < 9f && Vector2.Distance(new Vector2(Game.PlayerPosition.x, Game.PlayerPosition.z), goal) > 1.2f)
                {
                    t += Time.deltaTime;
                    Vector3 to = new Vector3(goal.x, Game.View.Eye.position.y, goal.y) - Game.View.Eye.position;
                    float wantYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                    input.look = new Vector2(Mathf.DeltaAngle(Game.View.Yaw, wantYaw), -Game.View.Pitch) * Mathf.Min(1f, Time.deltaTime * 6f);
                    input.move = new Vector2(0, 1);
                    yield return null;
                }
            }
            input.move = Vector2.zero; input.look = Vector2.zero;
            Check("Spieler steht im Garten", WorldMap.HomeOval(Game.PlayerPosition.x, Game.PlayerPosition.z) < 1f && Vector2.Distance(new Vector2(Game.PlayerPosition.x, Game.PlayerPosition.z), garden) < 4f);
            yield return Shot("A3 Vor der Tuer");
            yield return Measure("Garten", 3f);

            // auf UNIT-7 warten
            t = 0f;
            bool shotDone = false;
            while (unit7 != null && !unit7.Joined && t < 30f)
            {
                t += Time.deltaTime;
                if (!shotDone && t > 6.5f) { shotDone = true; yield return Shot("A5 Unit7 kommt"); }
                // UNIT-7 ansehen
                if (Game.View != null)
                {
                    Vector3 to = unit7.transform.position + Vector3.up * 0.5f - Game.View.Eye.position;
                    float wantYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                    float wantPitch = Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
                    input.look = new Vector2(Mathf.DeltaAngle(Game.View.Yaw, wantYaw), wantPitch - Game.View.Pitch) * Mathf.Min(1f, Time.deltaTime * 5f);
                }
                yield return null;
            }
            input.look = Vector2.zero;
            Check("UNIT-7 schließt sich im Garten an", unit7 != null && unit7.Joined);
            yield return Shot("A6 Unit7 gruesst");
            yield return Wait(1f);

            // Blick zurück zur Stadt, Waffe ziehen, feuern
            if (Game.View != null)
            {
                float d = Mathf.DeltaAngle(Game.View.Yaw, 76f);
                yield return Turn(d, -Game.View.Pitch - 3f, 1f);
            }
            input.holsterPressed = true;
            yield return Wait(0.8f);
            yield return Shot("A7 Waffe");
            input.fire = true; input.firePressed = true;
            yield return Wait(0.35f);
            yield return Shot("A8 Feuer");
            yield return Wait(0.6f);
            input.fire = false;
            input.aim = true;
            yield return Wait(0.5f);
            yield return Shot("A9 Zielen");
            input.aim = false;
            input.reloadPressed = true;
            yield return Wait(0.8f);
            yield return Shot("A10 Nachladen");
            yield return Wait(1.3f);

            // hinunterschauen: Hände und Füße
            yield return Turn(0f, -62f, 0.5f);
            input.move = new Vector2(0, 1);
            yield return Wait(0.4f);
            yield return Shot("A11 Fuesse");
            input.move = Vector2.zero;
            yield return Turn(0f, 62f, 0.4f);

            // sprinten, springen, rutschen
            input.holsterPressed = true;
            yield return null;
            yield return Turn(-150f, 0f, 0.6f);
            input.move = new Vector2(0, 1); input.sprint = true;
            yield return Wait(1.2f);
            input.jumpPressed = true; input.jumpHeld = true;
            yield return Wait(0.35f);
            yield return Shot("A12 Sprung");
            input.jumpHeld = false;
            yield return Wait(1.0f);
            input.crouch = true; input.crouchPressed = true;
            yield return Wait(0.4f);
            yield return Shot("A13 Rutschen");
            yield return Wait(0.7f);
            input.crouch = false; input.sprint = false; input.move = Vector2.zero;
            yield return Wait(0.6f);
            yield return Measure("Hochfläche", 3f);
            log.WriteLine($"Position {Game.Player.transform.position}, Munition {(arsenal != null ? arsenal.Ammo : -1)}, Freunde {Companion.Party.Count}");
        }
    }
}
