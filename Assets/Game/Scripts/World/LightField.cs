using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Y2555.World
{
    /// <summary>
    /// Laternen, Reklame- und Pilzlichter leuchten nur dort, wo man ihr Licht sehen kann. Die geladenen Abschnitte enthalten
    /// mehrere tausend solcher Lichter; die Renderpipeline muss jedes prüfen und kann je Bild höchstens 256 berücksichtigen –
    /// welche das sind, entscheidet sie sonst selbst (und lässt den Rest wortlos fallen).
    /// Hier bleibt an, was im Blickfeld und nah genug ist, um auf Boden und Wänden noch etwas zu bewirken; zum Rand der
    /// Reichweite blendet das Licht weich aus. Die leuchtenden Flächen selbst (Lampenglas, Neonröhren, Schirme der Pilze)
    /// sind Geometrie und bleiben in jeder Entfernung sichtbar.
    /// </summary>
    public class LightField : MonoBehaviour
    {
        public static LightField Instance { get; private set; }

        /// <summary>Messläufe halten das Feld an, wenn sie Lichter selbst schalten.</summary>
        public static bool Paused;

        /// <summary>So viele Lichter bleiben höchstens gleichzeitig an (die Pipeline verarbeitet 256).</summary>
        public const int Budget = 200;

        public int Count => entries.Count;
        public int LastOn { get; private set; }

        struct Entry
        {
            public Light light;
            public Vector3 pos;
            public float range, intensity, reach, shown;
            public bool on;
        }

        readonly List<Entry> entries = new List<Entry>();
        readonly Plane[] planes = new Plane[6];
        float gate = 1f;
        bool dirty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("Lichterfeld");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<LightField>();
            for (int i = 0; i < SceneManager.sceneCount; i++) Instance.Collect(SceneManager.GetSceneAt(i));
        }

        void OnEnable()
        {
            SceneManager.sceneLoaded += OnLoaded;
            SceneManager.sceneUnloaded += OnUnloaded;
        }

        void OnDisable()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneUnloaded -= OnUnloaded;
        }

        void OnLoaded(Scene scene, LoadSceneMode mode) { Collect(scene); }
        void OnUnloaded(Scene scene) { dirty = true; }

        /// <summary>Nimmt die fest verbauten Lichter eines Abschnitts auf (Gruppen „Lichter“ der Straßen- und Landschaftsdetails).</summary>
        void Collect(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || !scene.name.StartsWith("Abschnitt_")) return;
            var found = new List<Light>();
            foreach (var root in scene.GetRootGameObjects())
            {
                found.Clear();
                root.GetComponentsInChildren(true, found);
                foreach (var l in found)
                {
                    if (l == null || l.type != LightType.Point || l.shadows != LightShadows.None) continue;
                    var parent = l.transform.parent;
                    if (parent == null || parent.name != "Lichter") continue;
                    entries.Add(new Entry
                    {
                        light = l, pos = l.transform.position, range = l.range, intensity = l.intensity,
                        // Reichweite der Wirkung: Den Lichtfleck einer Laterne mit 15 m Radius erkennt man auf einer Straße noch auf
                        // gut 200 m; erst dahinter blendet das Licht aus (die Lampe selbst leuchtet weiter).
                        reach = Mathf.Clamp(l.range * 14f, 140f, 320f),
                        shown = 1f, on = l.enabled,
                    });
                }
            }
        }

        void LateUpdate()
        {
            if (Paused) return;
            if (dirty) { entries.RemoveAll(e => e.light == null); dirty = false; }
            var cam = Camera.main;
            if (cam == null || entries.Count == 0) return;
            GeometryUtility.CalculateFrustumPlanes(cam, planes);
            Vector3 eye = cam.transform.position;
            // aus der Luft sieht man Lichtflecken viel weiter
            float lift = Mathf.Clamp01((eye.y - WorldMap.Height(eye.x, eye.z) - 12f) / 90f);
            float far = (1f + lift * 1.6f) * gate;
            int on = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (e.light == null) { dirty = true; continue; }
                float reach = e.reach * far;
                float d2 = (e.pos - eye).sqrMagnitude;
                float f = 0f;
                if (d2 < reach * reach)
                {
                    bool inside = true;
                    for (int k = 0; k < 6; k++) if (planes[k].GetDistanceToPoint(e.pos) < -e.range) { inside = false; break; }
                    if (inside) f = Mathf.Clamp01((reach - Mathf.Sqrt(d2)) / (reach * 0.25f));
                }
                if (f <= 0.004f)
                {
                    if (e.on) { e.light.enabled = false; e.on = false; entries[i] = e; }
                    continue;
                }
                on++;
                bool changed = false;
                if (!e.on) { e.light.enabled = true; e.on = true; changed = true; }
                if (Mathf.Abs(f - e.shown) > 0.012f || (f >= 1f && e.shown < 1f)) { e.light.intensity = e.intensity * f; e.shown = f; changed = true; }
                if (changed) entries[i] = e;
            }
            LastOn = on;
            // nie mehr, als die Pipeline verarbeitet: bei Überfülle rückt die Reichweite sanft heran
            if (on > Budget) gate = Mathf.Max(0.3f, gate * 0.985f);
            else if (on < Budget * 0.8f && gate < 1f) gate = Mathf.Min(1f, gate * 1.006f);
        }

        /// <summary>Alle verwalteten Lichter voll einschalten (für Messungen ohne das Feld).</summary>
        public void RestoreAll()
        {
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (e.light == null) continue;
                e.light.enabled = true; e.light.intensity = e.intensity; e.on = true; e.shown = 1f;
                entries[i] = e;
            }
        }
    }
}
