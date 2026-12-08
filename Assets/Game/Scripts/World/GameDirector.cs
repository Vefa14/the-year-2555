using UnityEngine;
using Y2555.Core;

namespace Y2555.World
{
    /// <summary>Hält die Partie zusammen: Spieler in die Szene setzen, Maus fangen, Pause.</summary>
    public class GameDirector : MonoBehaviour
    {
        public static GameDirector Instance { get; private set; }

        public GameObject playerPrefab;
        public Transform spawnPoint;
        public float startHour = 7.2f;
        public bool lockCursor = true;

        public bool Paused { get; private set; }
        public event System.Action<bool> PauseChanged;

        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 1;
            if (Atmosphere.Instance != null) Atmosphere.Instance.hour = startHour;
            if (Game.Player == null && playerPrefab != null)
            {
                Vector3 pos = spawnPoint != null ? spawnPoint.position : WorldMap.OnGround(WorldMap.PodSite, 1f);
                float yaw = spawnPoint != null ? spawnPoint.eulerAngles.y : 80f;
                Game.Player = Instantiate(playerPrefab, pos, Quaternion.Euler(0, yaw, 0));
                Game.Player.name = "Spieler";
            }
            var streamer = FindFirstObjectByType<WorldStreamer>();
            if (streamer != null && Game.Player != null) streamer.focus = Game.Player.transform;
            if (AutoPilot.Requested(out string folder, out string scenario))
            {
                var pilot = gameObject.AddComponent<AutoPilot>();
                if (!string.IsNullOrEmpty(folder)) pilot.folder = folder;
                pilot.scenario = scenario;
                lockCursor = false;
            }
            SetCursor(true);
        }

        void Start()
        {
            // häufige Effekte vorab anlegen
            (string name, int count)[] warm =
            {
                ("Muendungsfeuer", 6), ("Treffer Funken", 10), ("Treffer Staub", 8), ("Huelse", 12), ("Leuchtspur", 10), ("Leuchtspur Rot", 12),
                ("Explosion", 4), ("Brandfleck", 14), ("Staubstoss", 2), ("Dampfstoss", 4), ("Lichtpixel", 6), ("Funkblitz", 4), ("Signalring", 2), ("Aufbaublitz", 2),
            };
            foreach (var w in warm) Fx.Prewarm(w.name, w.count);
        }

        void SetCursor(bool locked)
        {
            if (!lockCursor) return;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        public void SetPaused(bool value)
        {
            if (Paused == value) return;
            Paused = value;
            Game.Paused = value;
            Time.timeScale = value ? 0f : 1f;
            AudioListener.pause = value;
            SetCursor(!value);
            PauseChanged?.Invoke(value);
        }

        /// <summary>Andere Oberflächen (große Karte) geben die Maus frei, ohne die Zeit anzuhalten.</summary>
        public void FreeCursor(bool free) => SetCursor(!free);

        void Update()
        {
            var input = Game.Input;
            if (input != null && input.PausePressed) SetPaused(!Paused);
        }

        void OnApplicationFocus(bool focus)
        {
            if (focus && !Paused) SetCursor(true);
        }

        void OnDestroy()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (Instance == this) Instance = null;
        }
    }
}
