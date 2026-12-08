using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Y2555.Rendering
{
    /// <summary>
    /// Haushalt des Renderers.
    /// 1) Arbeit, die nicht mit der Bildauflösung wachsen muss, wird an die Auflösung gebunden: In 4K rechnen
    ///    Umgebungsverdeckung, Leuchten und Kantenglättung so fein wie in Full-HD abgestimmt – nicht viermal so teuer.
    /// 2) Abgeschaltet vorhanden: ein Regler, der bei Überlast die innere Auflösung senken und auf einen gleichmäßigen
    ///    Bildtakt einrasten könnte (siehe Governor). Er ist aus, solange es keine verlässliche Messgröße dafür gibt.
    /// </summary>
    public class RenderBudget : MonoBehaviour
    {
        public static RenderBudget Instance { get; private set; }

        /// <summary>Messläufe halten den Regler an, damit er die Messung nicht verändert.</summary>
        public static bool Frozen;

        /// <summary>
        /// Regler für Takt und innere Auflösung. Standard: aus – das Spiel läuft immer in voller Auflösung, so schnell es kann.
        /// Grund: Die Rechenzeit der Grafikkarte, die Unity bei eingeschalteter Bildsynchronisation meldet, enthält nahe der
        /// Taktgrenze das Warten auf den Bildschirm (im Probelauf 34 ms gemeldet bei 16 ms Arbeit). Auf dieser Zahl darf keine
        /// Entscheidung stehen, die das Bild verändert. Der Regler bleibt für Messungen und spätere Arbeit erhalten.
        /// </summary>
        public static bool Governor = false;

        /// <summary>
        /// Undurchsichtiges kameraweit von nah nach fern ordnen. Gemessen ohne Gewinn: Das Baumfeld ordnet sein Laub selbst
        /// (Warteschlange je Stufe, innerhalb der Stufe nach Entfernung), und alles Massive verwirft die Grafikkarte von selbst.
        /// Bleibt als Schalter für Messungen.
        /// </summary>
        public static bool FrontToBack = false;

        /// <summary>
        /// Gleichmäßiger Takt: auf den schnellsten Teiler der Bildwiederholrate einrasten, den die Maschine sicher hält
        /// (60 oder 30 Bilder je Sekunde bei 60 Hz). Aus: Das Spiel läuft so schnell, wie es kann – im Schnitt mehr Bilder,
        /// dafür nicht jedes gleich lang zu sehen. Standard ist aus (mehr Bilder sind dem Spieler lieber als ein fester 30er-Takt).
        /// </summary>
        public static bool EvenPacing = false;

        /// <summary>Nur für Bildvergleiche: alles so einstellen wie vor dem Umbau (vierfache Kantenglättung, volle Umgebungsverdeckung, Leuchten ab halber Auflösung).</summary>
        public static bool Classic;

        /// <summary>Ab dieser Bildhöhe genügt zweifache Kantenglättung (mehr Abtastpunkte als vierfach in Full-HD).</summary>
        public const int FineHeight = 1800;

        /// <summary>Langsamster Takt, der gehalten werden soll.</summary>
        public const float FloorRate = 30f;

        public float Scale { get; private set; } = 1f;
        public int SyncDivisor { get; private set; } = 1;
        public float Work { get; private set; }
        public float Peak { get; private set; }
        public int ScaleChanges { get; private set; }
        public int TaktChanges { get; private set; }

        static readonly float[] Steps = { 1f, 0.92f, 0.84f, 0.77f, 0.7f };
        int step;
        int lastWidth, lastHeight;
        readonly FrameTiming[] timing = new FrameTiming[1];
        readonly float[] recent = new float[90];
        readonly float[] sorted = new float[90];
        int recentAt, recentCount;
        float over, under, calm, settle = 3f;
        UniversalRenderPipelineAsset urp;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("Renderhaushalt");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<RenderBudget>();
        }

        void OnEnable() { SceneManager.sceneLoaded += OnScene; }
        void OnDisable() { SceneManager.sceneLoaded -= OnScene; }
        void OnScene(Scene s, LoadSceneMode m) { lastHeight = 0; }

        void Update()
        {
            urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) return;
            housekeeping -= Time.unscaledDeltaTime;
            if (Screen.width != lastWidth || Screen.height != lastHeight || housekeeping <= 0f || Classic != lastClassic)
            {
                // regelmäßig nachziehen: Zonen und Wetter tauschen Volumenprofile, Kameras wechseln
                housekeeping = 1f;
                lastWidth = Screen.width; lastHeight = Screen.height; lastClassic = Classic;
                ApplyResolution();
                var cam = Camera.main;
                if (cam != null)
                {
                    var mode = FrontToBack ? UnityEngine.Rendering.OpaqueSortMode.FrontToBack : UnityEngine.Rendering.OpaqueSortMode.Default;
                    if (cam.opaqueSortMode != mode) cam.opaqueSortMode = mode;
                }
            }
            if (Governor && !Frozen) Govern();
        }

        /// <summary>Stellt alles ein, was von der Bildauflösung abhängt.</summary>
        void ApplyResolution()
        {
            bool fine = Screen.height >= FineHeight && !Classic;
            bool high = Screen.height >= AtmosphereFeature.HighResolution && !Classic;
            int msaa = fine ? 2 : 4;
            if (urp.msaaSampleCount != msaa) urp.msaaSampleCount = msaa;
            SetOcclusionDownsample(urp, high);
            // Leuchten: in hoher Auflösung eine Stufe tiefer beginnen – dieselbe Breite des Scheins wie in Full-HD abgestimmt
            foreach (var v in FindObjectsByType<Volume>(FindObjectsSortMode.None))
            {
                if (v == null || v.sharedProfile == null) continue;
                if (v.profile.TryGet<Bloom>(out var bloom))
                {
                    var want = high ? BloomDownscaleMode.Quarter : BloomDownscaleMode.Half;
                    if (!bloom.downscale.overrideState || bloom.downscale.value != want) bloom.downscale.Override(want);
                }
            }
            // innere Auflösung nie unter Full-HD
            floorStep = 0;
            for (int i = 0; i < Steps.Length; i++) if (Screen.height * Steps[i] >= 1079f) floorStep = i;
            if (step > floorStep) SetStep(floorStep);
        }

        int floorStep;
        bool lastClassic;
        float housekeeping;

        public static bool OcclusionDownsampled { get; private set; }

        /// <summary>Stellt ein Feld der Umgebungsverdeckung (die Einstellungen sind in der Pipeline nicht öffentlich). Liefert den alten Wert.</summary>
        public static object OcclusionSetting(string name, object value)
        {
            var asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (asset == null) return null;
            object old = null;
            foreach (var data in asset.rendererDataList)
            {
                if (data == null) continue;
                foreach (var f in data.rendererFeatures)
                {
                    if (f == null || f.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;
                    const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                    object settings = f.GetType().GetField("m_Settings", flags)?.GetValue(f);
                    var field = settings?.GetType().GetField(name, flags);
                    if (field == null) continue;
                    old = field.GetValue(settings);
                    if (value != null) field.SetValue(settings, field.FieldType.IsEnum ? System.Enum.ToObject(field.FieldType, System.Convert.ToInt32(value)) : value);
                }
            }
            return old;
        }

        static void SetOcclusionDownsample(UniversalRenderPipelineAsset asset, bool on)
        {
            foreach (var data in asset.rendererDataList)
            {
                if (data == null) continue;
                foreach (var f in data.rendererFeatures)
                {
                    if (f == null || f.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;
                    const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                    object settings = f.GetType().GetField("m_Settings", flags)?.GetValue(f);
                    var field = settings?.GetType().GetField("Downsample", flags);
                    if (field == null) continue;
                    if ((bool)field.GetValue(settings) != on) field.SetValue(settings, on);
                    OcclusionDownsampled = on;
                }
            }
        }

        void SetStep(int s)
        {
            step = Mathf.Clamp(s, 0, floorStep);
            Scale = Steps[step];
            if (!Mathf.Approximately(urp.renderScale, Scale)) { urp.renderScale = Scale; ScaleChanges++; }
            recentCount = 0; over = under = 0f; settle = 1.2f;
        }

        /// <summary>Reine Rechenzeit des letzten Bildes in Millisekunden (ohne Warten auf den Bildschirm).</summary>
        float Sample()
        {
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, timing) > 0)
            {
                // Hauptthread und Grafikkarte; der Renderthread zählt nicht, er wartet auf den Bildschirm
                double w = System.Math.Max(timing[0].gpuFrameTime, timing[0].cpuMainThreadFrameTime);
                if (w > 0.05) return (float)w;
            }
            return Time.unscaledDeltaTime * 1000f;
        }

        void Govern()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt > 0.25f || Time.timeScale == 0f) return;      // Ladepausen und Pause zählen nicht
            float ms = Sample();
            if (settle > 0f) { settle -= dt; return; }
            recent[recentAt] = ms; recentAt = (recentAt + 1) % recent.Length; recentCount = Mathf.Min(recentCount + 1, recent.Length);
            if (recentCount < 20) return;

            // Maßgeblich sind die langsamen Bilder, nicht der Durchschnitt: der Wert, den neun von zehn Bildern unterbieten
            for (int i = 0; i < recentCount; i++) sorted[i] = recent[i];
            System.Array.Sort(sorted, 0, recentCount);
            float p50 = sorted[recentCount / 2];
            float p90 = sorted[Mathf.Min(recentCount - 1, recentCount * 9 / 10)];
            Work = p50; Peak = p90;

            double refresh = Screen.currentResolution.refreshRateRatio.value;
            if (refresh < 20.0) refresh = 60.0;
            int maxDivisor = Mathf.Max(1, Mathf.RoundToInt((float)(refresh / FloorRate)));
            float slot = 1000f / (float)refresh;

            bool synced = QualitySettings.vSyncCount > 0;
            if (synced && !EvenPacing) SyncDivisor = QualitySettings.vSyncCount;
            if (synced && EvenPacing)
            {
                // jemand anderes hat den Takt gestellt (Spielstart, Probelauf): übernehmen
                if (QualitySettings.vSyncCount != SyncDivisor) SyncDivisor = Mathf.Clamp(QualitySettings.vSyncCount, 1, maxDivisor);
                float have = slot * SyncDivisor;
                // zu langsam für diesen Takt: die Hälfte der Bilder käme zu spät – oder jedes zehnte deutlich
                bool tooSlow = SyncDivisor < maxDivisor && (p50 > have * 0.97f || p90 > have * 1.15f);
                // schneller erst, wenn es dafür lange und deutlich reicht (kein Hin und Her beim Umsehen)
                bool roomy = SyncDivisor > 1 && p90 < slot * (SyncDivisor - 1) * 0.85f;
                under = tooSlow ? under + dt : 0f;
                calm = roomy ? calm + dt : 0f;
                if (under > 0.6f) { SetDivisor(SyncDivisor + 1); return; }
                if (calm > 20f) { SetDivisor(SyncDivisor - 1); return; }
            }

            // Auflösung: nur wenn selbst der langsamste Takt (30 Bilder je Sekunde) nicht sicher zu halten ist
            float budget = slot * maxDivisor;
            bool atFloorRate = !synced || !EvenPacing || SyncDivisor >= maxDivisor;
            if (atFloorRate && p90 > budget * 0.96f && step < floorStep)
            {
                back = 0f; over += dt;
                if (over > 0.8f) SetStep(step + 1);
            }
            else if (step > 0)
            {
                over = 0f;
                float up = Steps[step - 1] / Steps[step];
                back = p90 * up * up < budget * 0.8f ? back + dt : 0f;
                if (back > 4f) { back = 0f; SetStep(step - 1); }
            }
            else over = 0f;
        }

        float back;

        void SetDivisor(int d)
        {
            SyncDivisor = Mathf.Max(1, d);
            if (QualitySettings.vSyncCount != SyncDivisor) { QualitySettings.vSyncCount = SyncDivisor; TaktChanges++; }
            under = 0f; calm = 0f; recentCount = 0; settle = 0.6f;
        }

        public string Describe()
        {
            double refresh = Screen.currentResolution.refreshRateRatio.value;
            return $"Skala {Scale:F2} ({ScaleChanges} Wechsel), Takt 1/{SyncDivisor} von {refresh:F0} Hz ({TaktChanges} Wechsel), Rechenzeit mittel {Work:F1} ms, langsame Bilder {Peak:F1} ms, MSAA {(urp != null ? urp.msaaSampleCount : 0)}, Verdeckung halb {OcclusionDownsampled}";
        }
    }
}
