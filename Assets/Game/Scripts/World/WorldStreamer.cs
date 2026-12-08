using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Y2555.World
{
    /// <summary>
    /// Weltstreaming: Jede Geländekachel hat eine Abschnitts-Szene mit allen Details.
    /// In der Ferne steht stattdessen ein zusammengefasster Stellvertreter.
    /// </summary>
    public class WorldStreamer : MonoBehaviour
    {
        [System.Serializable]
        public class Section
        {
            public int tx, tz;
            public string sceneName;
            public GameObject proxy;
            [System.NonSerialized] public bool loaded;
            [System.NonSerialized] public AsyncOperation op;
        }

        public static WorldStreamer Instance { get; private set; }

        public List<Section> sections = new List<Section>();
        public Transform focus;
        public float loadDistance = 520f;
        public float unloadDistance = 700f;

        float timer;

        public static string SceneName(int tx, int tz) => $"Abschnitt_{tx}_{tz}";

        void Awake()
        {
            Instance = this;
        }

        void Start()
        {
            // Beim Start alles Nötige sofort laden, damit der erste Blick vollständig ist
            if (focus == null && Camera.main != null) focus = Camera.main.transform;
            if (focus != null) Refresh(focus.position, true);
        }

        void Update()
        {
            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer = 0.4f;
            if (focus == null && Camera.main != null) focus = Camera.main.transform;
            if (focus != null) Refresh(focus.position, false);
        }

        /// <summary>Abstand eines Punkts zum Rechteck der Kachel (0 = innerhalb).</summary>
        public static float DistanceToTile(Vector3 pos, int tx, int tz)
        {
            float x0 = -WorldMap.Half + tx * WorldMap.TileSize, z0 = -WorldMap.Half + tz * WorldMap.TileSize;
            float dx = Mathf.Max(x0 - pos.x, 0f, pos.x - (x0 + WorldMap.TileSize));
            float dz = Mathf.Max(z0 - pos.z, 0f, pos.z - (z0 + WorldMap.TileSize));
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        public void Refresh(Vector3 pos, bool immediate)
        {
            foreach (var s in sections)
            {
                float d = DistanceToTile(pos, s.tx, s.tz);
                if (!s.loaded && s.op == null && d < loadDistance)
                {
                    if (!Application.CanStreamedLevelBeLoaded(s.sceneName)) continue;
                    if (immediate)
                    {
                        SceneManager.LoadScene(s.sceneName, LoadSceneMode.Additive);
                        s.loaded = true;
                        if (s.proxy != null) s.proxy.SetActive(false);
                    }
                    else
                    {
                        var section = s;
                        s.op = SceneManager.LoadSceneAsync(s.sceneName, LoadSceneMode.Additive);
                        s.op.priority = 0;
                        s.op.completed += _ =>
                        {
                            section.loaded = true;
                            section.op = null;
                            if (section.proxy != null) section.proxy.SetActive(false);
                        };
                    }
                }
                else if (s.loaded && s.op == null && d > unloadDistance)
                {
                    var section = s;
                    if (s.proxy != null) s.proxy.SetActive(true);
                    s.op = SceneManager.UnloadSceneAsync(s.sceneName);
                    if (s.op != null) s.op.completed += _ => { section.loaded = false; section.op = null; };
                    else { s.loaded = false; }
                }
            }
        }

        public bool IsLoaded(int tx, int tz)
        {
            foreach (var s in sections) if (s.tx == tx && s.tz == tz) return s.loaded;
            return false;
        }
    }
}
