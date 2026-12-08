using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Y2555.Core;

namespace Y2555.World
{
    /// <summary>
    /// Engpass-Messung entlang des Wegs, den ein neuer Spieler nimmt: Landeplatz, Abbruchkante mit Stadtblick, Stadtrand, Straße.
    /// An jedem Ort wird ein System nach dem anderen abgeschaltet – in der Auflösung, in der das Spiel gerade läuft.
    /// </summary>
    public partial class AutoPilot
    {
        IEnumerator ScenarioBottleneck()
        {
            yield return SkipIntro();
            Rendering.RenderBudget.Frozen = true;
            if (WeatherSystem.Instance != null) { WeatherSystem.Instance.forceRain = 0f; WeatherSystem.Instance.forceSandstorm = 0f; }
            yield return Wait(0.5f);
            QualitySettings.vSyncCount = 0;
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            log.WriteLine($"Anzeige {Screen.width}x{Screen.height}, Bildschirm {Screen.currentResolution.width}x{Screen.currentResolution.height}, {SystemInfo.graphicsDeviceName}");
            log.WriteLine($"URP: Skala {urp.renderScale:F2}, MSAA {urp.msaaSampleCount}, Schatten {urp.shadowDistance} m in {urp.shadowCascadeCount} Kaskaden, Schattenkarte {urp.mainLightShadowmapResolution}, Verdeckung halb {Rendering.RenderBudget.OcclusionDownsampled}");
            (string name, Vector2 pos, Vector2 look)[] spots =
            {
                ("Landeplatz", WorldMap.PodSite + new Vector2(-9f, -4f), WorldMap.PodSite + new Vector2(80f, 10f)),
                ("Kante mit Stadtblick", WorldMap.PodSite + new Vector2(34f, 2f), WorldMap.CityCenter),
                ("Stadtrand", new Vector2(-520f, -210f), WorldMap.CityCenter),
                ("Stadtstrasse", new Vector2(60f, 120f), WorldMap.NeonCenter),
                ("Waldmitte", WorldMap.WoodCenter, WorldMap.WoodCenter + new Vector2(30f, 30f)),
                ("Waldlichtung", WorldMap.ClearingSite + new Vector2(10f, 70f), WorldMap.ClearingSite + new Vector2(46f, 34f)),
                ("Zuhause", WorldMap.HomeWorld(30f, 2f), WorldMap.HomeWorld(-19f, 0f)),
            };
            // nur einzelne Orte: -orte "Wald,Zuhause"
            string only = null;
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++) if (args[i] == "-orte") only = args[i + 1];
            ScriptableRendererFeature Feature(string type)
            {
                foreach (var data in urp.rendererDataList)
                    if (data != null) foreach (var f in data.rendererFeatures) if (f != null && f.GetType().Name == type) return f;
                return null;
            }
            foreach (var sp in spots)
            {
                if (only != null)
                {
                    bool take = false;
                    foreach (string part in only.Split(',')) if (part.Length > 0 && sp.name.Contains(part)) take = true;
                    if (!take) continue;
                }
                yield return TeleportTo(sp.pos, Mathf.Atan2(sp.look.x - sp.pos.x, sp.look.y - sp.pos.y) * Mathf.Rad2Deg);
                yield return Wait(2.5f);
                log.WriteLine(sp.name + ":");
                yield return FreeRate("alles an");
                {
                    var tf = FindFirstObjectByType<TreeField>();
                    if (tf != null)
                        log.WriteLine($"   Baumfeld: {tf.LastInstances} sichtbar (Stufen {tf.LastLevels[0]}/{tf.LastLevels[1]}/{tf.LastLevels[2]}/{tf.LastLevels[3]}/{tf.LastLevels[4]}), {tf.LastTriangles / 1000} Tsd. Dreiecke; {tf.LastCasters} Schattenwerfer, {tf.LastShadowTriangles / 1000} Tsd. Dreiecke; {tf.LastCalls} Aufrufe");
                    log.WriteLine($"   Nässe {Mathf.Max(Shader.GetGlobalVector("_Y2555_Weather").w, Shader.GetGlobalFloat("_Y2555_Damp")):F2}");
                }
                yield return Shot("E " + sp.name);
                float rs = urp.renderScale;
                urp.renderScale = 0.75f; yield return FreeRate("Renderskala 0,75");
                urp.renderScale = 0.5f; yield return FreeRate("Renderskala 0,5");
                urp.renderScale = rs;
                int ms = urp.msaaSampleCount;
                urp.msaaSampleCount = ms == 4 ? 2 : 4; yield return FreeRate(ms == 4 ? "MSAA 2x" : "MSAA 4x");
                urp.msaaSampleCount = 1; yield return FreeRate("ohne MSAA");
                urp.msaaSampleCount = ms;
                float sd = urp.shadowDistance;
                urp.shadowDistance = 0f; yield return FreeRate("ohne Schatten"); urp.shadowDistance = sd;
                var field = FindFirstObjectByType<TreeField>();
                if (field != null)
                {
                    float sr = field.shadowRange; field.shadowRange = 0f; yield return FreeRate("Bäume ohne Schatten"); field.shadowRange = sr;
                    field.enabled = false; yield return FreeRate("ohne Bäume"); field.enabled = true;
                    yield return null;
                }
                var grass = FindFirstObjectByType<GrassField>();
                if (grass != null) { grass.enabled = false; yield return FreeRate("ohne Gras"); grass.enabled = true; }
                foreach (string fname in new[] { "AtmosphereFeature", "ScreenSpaceAmbientOcclusion" })
                {
                    var f = Feature(fname);
                    if (f == null) { log.WriteLine("   (kein " + fname + ")"); continue; }
                    f.SetActive(false); yield return FreeRate("ohne " + fname); f.SetActive(true);
                }
                {
                    // Umgebungsverdeckung mit vier statt acht Abtastpunkten: Kosten und Bild zum Vergleich
                    object aoWas = Rendering.RenderBudget.OcclusionSetting("Samples", 2);
                    yield return FreeRate("Verdeckung mit 4 Abtastpunkten");
                    yield return Shot("E " + sp.name + " AO4");
                    if (aoWas != null) Rendering.RenderBudget.OcclusionSetting("Samples", System.Convert.ToInt32(aoWas));
                }
                var cam = Camera.main;
                var data2 = cam != null ? cam.GetComponent<UniversalAdditionalCameraData>() : null;
                if (data2 != null) { data2.renderPostProcessing = false; yield return FreeRate("ohne Nachbearbeitung"); data2.renderPostProcessing = true; }
                {
                    // Zusatzlichter (Laternen, Reklame): alle aus
                    // erst das Lichterfeld anhalten und alles einschalten (so lief das Spiel bisher), dann alle Lichter aus
                    if (LightField.Instance != null) log.WriteLine($"   Lichterfeld: {LightField.Instance.LastOn} von {LightField.Instance.Count} Lichtern an");
                    LightField.Paused = true;
                    if (LightField.Instance != null) LightField.Instance.RestoreAll();
                    yield return FreeRate("Lichterfeld aus (alle Lichter an)");
                    var lights = new System.Collections.Generic.List<Light>();
                    foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.enabled && l.type != LightType.Directional) { l.enabled = false; lights.Add(l); }
                    yield return FreeRate($"ohne {lights.Count} Zusatzlichter");
                    foreach (var l in lights) if (l != null) l.enabled = true;
                    LightField.Paused = false;
                }
                var terrains = Terrain.activeTerrains;
                foreach (var t in terrains) t.drawHeightmap = false;
                yield return FreeRate("ohne Geländefläche");
                foreach (var t in terrains) t.drawHeightmap = true;
                // alles, was nicht Gelände, Baumfeld oder Gras ist: Bauten, Abschnitte, Stellvertreter
                var all = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
                var was = new System.Collections.Generic.List<MeshRenderer>();
                foreach (var r in all) if (r.enabled) { r.enabled = false; was.Add(r); }
                yield return FreeRate("ohne alle Mesh-Renderer");
                foreach (var r in was) if (r != null) r.enabled = true;
                log.WriteLine($"   {was.Count} Mesh-Renderer aktiv, Baumfeld {(field != null ? field.LastInstances : 0)} Bäume in {(field != null ? field.LastCalls : 0)} Aufrufen");
                log.Flush();
            }
        }

        /// <summary>Zerlegt die Kosten des Waldes: welcher Pass, welche Stufe, welcher Anteil hängt an der Auflösung.</summary>
        IEnumerator ScenarioTreeCost()
        {
            yield return SkipIntro();
            Rendering.RenderBudget.Frozen = true;
            if (WeatherSystem.Instance != null) { WeatherSystem.Instance.forceRain = 0f; WeatherSystem.Instance.forceSandstorm = 0f; }
            yield return Wait(0.5f);
            QualitySettings.vSyncCount = 0;
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            log.WriteLine($"Anzeige {Screen.width}x{Screen.height}, MSAA {urp.msaaSampleCount}");
            Vector2 pos = WorldMap.WoodCenter, look = WorldMap.WoodCenter + new Vector2(30f, 30f);
            yield return TeleportTo(pos, Mathf.Atan2(look.x - pos.x, look.y - pos.y) * Mathf.Rad2Deg);
            yield return Wait(3f);
            var field = FindFirstObjectByType<TreeField>();
            var mats = new System.Collections.Generic.HashSet<Material>();
            foreach (var m in field.DrawnMaterials()) mats.Add(m);
            void Pass(string name, bool on) { foreach (var m in mats) m.SetShaderPassEnabled(name, on); }
            for (int round = 0; round < 2; round++)
            {
                urp.renderScale = round == 0 ? 1f : 0.5f;
                log.WriteLine(round == 0 ? "Volle Auflösung:" : "Halbe Auflösung (Skala 0,5):");
                yield return FreeRate("alles an");
                log.WriteLine($"   Baumfeld: {field.LastInstances} sichtbar (Stufen {field.LastLevels[0]}/{field.LastLevels[1]}/{field.LastLevels[2]}/{field.LastLevels[3]}/{field.LastLevels[4]}), {field.LastTriangles / 1000} Tsd. Dreiecke; {field.LastCasters} Schattenwerfer, {field.LastShadowTriangles / 1000} Tsd. Dreiecke; {field.LastCalls} Aufrufe");
                field.enabled = false; yield return FreeRate("ohne Bäume"); field.enabled = true; yield return null;
                float sr = field.shadowRange; field.shadowRange = 0f; yield return FreeRate("Bäume ohne Schattenwurf"); field.shadowRange = sr;
                Pass("DepthNormals", false); yield return FreeRate("Bäume ohne Vorpass"); Pass("DepthNormals", true);
                Pass("UniversalForward", false); yield return FreeRate("Bäume ohne Farbpass"); Pass("UniversalForward", true);
                Pass("DepthNormals", false); Pass("UniversalForward", false); yield return FreeRate("Bäume nur als Schattenwerfer"); Pass("DepthNormals", true); Pass("UniversalForward", true);
                field.skipLevels = 1 << 4; yield return FreeRate("ohne Fernbilder");
                field.skipLevels = 0b01111; yield return FreeRate("nur Fernbilder (mit allen Schatten)");
                field.skipLevels = 0b00011; yield return FreeRate("ohne Stufen 0 und 1");
                field.skipLevels = 0b01100; yield return FreeRate("ohne Stufen 2 und 3");
                field.skipLevels = 0;
                field.skipShadowLevels = 0b0001; yield return FreeRate("ohne nahe Schattenwerfer");
                field.skipShadowLevels = 0b0010; yield return FreeRate("ohne mittlere Schattenwerfer");
                field.skipShadowLevels = 0b0100; yield return FreeRate("ohne ferne Schattenwerfer");
                field.skipShadowLevels = 0;
                Rendering.RenderBudget.FrontToBack = false; yield return Wait(1.3f); yield return FreeRate("ohne Reihenfolge nah-fern (Kamera)");
                Rendering.RenderBudget.FrontToBack = true; yield return Wait(1.3f);
                float sd = urp.shadowDistance; urp.shadowDistance = 0f; yield return FreeRate("ganz ohne Schatten"); urp.shadowDistance = sd;
                var grass = FindFirstObjectByType<GrassField>();
                if (grass != null) { grass.enabled = false; yield return FreeRate("ohne Gras"); grass.enabled = true; }
            }
            urp.renderScale = 1f;
        }

        /// <summary>
        /// Ruckler-Suche: fliegt in Drohnenhöhe eine lange Strecke quer durch die Welt – mit Bildsynchronisation und Regler wie im Spiel –
        /// und schreibt jedes lange Bild auf, samt dem, was die Welt in dem Augenblick nachlädt.
        /// </summary>
        IEnumerator ScenarioHitches()
        {
            yield return SkipIntro();
            var motor = Game.Player.GetComponent<Player.PlayerMotor>();
            Vector2[] route = { WorldMap.PodSite, WorldMap.CityCenter, WorldMap.NeonCenter, WorldMap.DunesCenter, WorldMap.HighlandCenter, WorldMap.WoodCenter, WorldMap.HomeSite, WorldMap.PodSite };
            float speed = 60f, height = 40f;
            for (int i = 0; i + 1 < System.Environment.GetCommandLineArgs().Length; i++)
                if (System.Environment.GetCommandLineArgs()[i] == "-tempo") float.TryParse(System.Environment.GetCommandLineArgs()[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out speed);
            var streamer = WorldStreamer.Instance;
            var sb = new System.Text.StringBuilder();
            string State()
            {
                sb.Length = 0;
                if (streamer != null) foreach (var s in streamer.sections) if (s.loaded || s.op != null) sb.Append(s.tx).Append(s.tz).Append(s.op != null ? "* " : " ");
                return sb.ToString();
            }
            log.WriteLine($"Anzeige {Screen.width}x{Screen.height}, Tempo {speed:F0} m/s in {height:F0} m Höhe");
            motor.Frozen = true;
            int frames = 0, long50 = 0, long100 = 0; float total = 0f, worst = 0f;
            string last = State();
            // zwei Runden: Was nur in der ersten ruckelt, ist erstmaliges Laden (Shader, Texturen); was bleibt, ist das Nachladen der Abschnitte
            for (int lap = 0; lap < 2; lap++)
            {
            log.WriteLine($"Runde {lap + 1}:");
            int lapFrames = frames, lap50 = long50, lap100 = long100; float lapTotal = total;
            for (int leg = 0; leg + 1 < route.Length; leg++)
            {
                Vector2 a = route[leg], b = route[leg + 1];
                float len = Vector2.Distance(a, b);
                float yaw = Mathf.Atan2(b.x - a.x, b.y - a.y) * Mathf.Rad2Deg;
                int f0 = frames; float t0 = total; float legWorst = 0f;
                float d = 0f;
                while (d < len)
                {
                    Vector2 p = Vector2.Lerp(a, b, d / len);
                    motor.Teleport(WorldMap.OnGround(p, height), yaw);
                    yield return null;
                    float dt = Time.unscaledDeltaTime;
                    d += speed * Mathf.Min(dt, 0.1f);
                    frames++; total += dt; worst = Mathf.Max(worst, dt); legWorst = Mathf.Max(legWorst, dt);
                    string now = State();
                    if (dt > 0.05f)
                    {
                        long50++; if (dt > 0.1f) long100++;
                        log.WriteLine($"   {dt * 1000f,5:F0} ms bei ({p.x:F0}, {p.y:F0}) · Abschnitte {now}{(now != last ? " (vorher " + last + ")" : "")}");
                    }
                    last = now;
                }
                log.WriteLine($"Strecke {leg}: {(frames - f0) / Mathf.Max(total - t0, 0.001f):F1} FPS, längstes Bild {legWorst * 1000f:F0} ms" + (Rendering.RenderBudget.Instance != null ? " · " + Rendering.RenderBudget.Instance.Describe() : ""));
                log.Flush();
            }
            log.WriteLine($"Runde {lap + 1}: {(frames - lapFrames) / Mathf.Max(total - lapTotal, 0.001f):F1} FPS, {long50 - lap50} Bilder über 50 ms, davon {long100 - lap100} über 100 ms");
            }
            motor.Frozen = false;
            log.WriteLine($"ERGEBNIS Ruckler: {frames} Bilder in {total:F0} s ({frames / Mathf.Max(total, 0.001f):F1} FPS), {long50} über 50 ms, davon {long100} über 100 ms, längstes {worst * 1000f:F0} ms");
        }

        /// <summary>
        /// Bildvergleich in der Auflösung des Spielers: dieselbe Ansicht mit den heutigen Einstellungen und mit denen vor dem Umbau
        /// (Effekte in voller Auflösung, vierfache Kantenglättung, Nachschärfung). Die Uhr steht dabei still.
        /// </summary>
        IEnumerator ScenarioCompare()
        {
            yield return SkipIntro();
            Rendering.RenderBudget.Frozen = true;
            if (WeatherSystem.Instance != null) { WeatherSystem.Instance.forceRain = 0f; WeatherSystem.Instance.forceSandstorm = 0f; }
            QualitySettings.vSyncCount = 0;
            (string name, Vector2 pos, Vector2 look)[] spots =
            {
                ("Landeplatz", WorldMap.PodSite + new Vector2(-9f, -4f), WorldMap.PodSite + new Vector2(80f, 10f)),
                ("Stadtstrasse", new Vector2(60f, 120f), WorldMap.NeonCenter),
                ("Waldmitte", WorldMap.WoodCenter, WorldMap.WoodCenter + new Vector2(30f, 30f)),
                ("Zuhause", WorldMap.HomeWorld(30f, 2f), WorldMap.HomeWorld(-19f, 0f)),
            };
            foreach (var sp in spots)
            {
                yield return TeleportTo(sp.pos, Mathf.Atan2(sp.look.x - sp.pos.x, sp.look.y - sp.pos.y) * Mathf.Rad2Deg);
                yield return Wait(3f);
                bool ran = Atmosphere.Instance != null && Atmosphere.Instance.running;
                if (Atmosphere.Instance != null) Atmosphere.Instance.running = false;
                log.WriteLine(sp.name + ":");
                yield return FreeRate("heute");
                yield return Shot("V " + sp.name + " 1 heute");
                Rendering.AtmosphereFeature.SharpenOverride = 1;
                yield return FreeRate("heute mit Nachschärfung im Nahbereich");
                yield return Shot("V " + sp.name + " 2 mit Nachschaerfung");
                Rendering.AtmosphereFeature.SharpenOverride = -1;
                Rendering.RenderBudget.Classic = true; Rendering.AtmosphereFeature.FullResolutionEffects = true; Rendering.AtmosphereFeature.SharpenOverride = 1; Shader.SetGlobalFloat("_Y2555_SharpenEverywhere", 1f);
                yield return Wait(1.5f);
                yield return FreeRate("Einstellungen wie vor dem Umbau");
                yield return Shot("V " + sp.name + " 3 wie vorher");
                Rendering.RenderBudget.Classic = false; Rendering.AtmosphereFeature.FullResolutionEffects = false; Rendering.AtmosphereFeature.SharpenOverride = -1; Shader.SetGlobalFloat("_Y2555_SharpenEverywhere", 0f);
                yield return Wait(1.5f);
                if (Atmosphere.Instance != null) Atmosphere.Instance.running = ran;
                log.Flush();
            }
        }
    }
}
