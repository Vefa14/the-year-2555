using UnityEngine;
using Y2555.Audio;
using Y2555.Core;

namespace Y2555.Vehicles
{
    /// <summary>
    /// Das Bordradio der Drohne: sechs Sender, die immer weiterlaufen – wer umschaltet, platzt mitten ins Lied.
    /// Bedient wird es im Sitz: nächster/voriger Sender, nächster Titel, Ein/Aus. Die Anzeige im Pult nennt Sender und Titel.
    /// </summary>
    public class DroneRadio : MonoBehaviour
    {
        [System.Serializable]
        public class Track { public AudioClip clip; public string title, artist; }
        [System.Serializable]
        public class Station { public string name, frequency; public Track[] tracks; [System.NonSerialized] public float offset; [System.NonSerialized] public float length; }

        public static DroneRadio Instance { get; private set; }
        /// <summary>0..1: wie laut das Radio gerade spielt (die Spielmusik weicht entsprechend zurück).</summary>
        public static float Level { get; private set; }

        public Station[] stations;
        public TextMesh stationText, titleText;
        public Renderer dial;
        public float volume = 0.85f;

        public bool On { get; private set; }
        public int StationIndex { get; private set; }
        public int TrackIndex { get; private set; }
        public string NowPlaying => On && Current != null ? Current.title + " – " + Current.artist : "";
        public int Switches { get; private set; }

        AudioSource source, hiss;
        float tune, fade, skip;
        Track Current => stations != null && stations.Length > 0 && stations[StationIndex].tracks.Length > 0 ? stations[StationIndex].tracks[TrackIndex] : null;

        void Awake()
        {
            Instance = this;
            source = gameObject.AddComponent<AudioSource>();
            source.spatialBlend = 0f; source.playOnAwake = false; source.loop = false; source.priority = 8; source.volume = 0f;
            source.bypassReverbZones = true;
            if (stations != null)
                for (int i = 0; i < stations.Length; i++)
                {
                    float len = 0f;
                    foreach (var t in stations[i].tracks) if (t.clip != null) len += t.clip.length;
                    stations[i].length = Mathf.Max(len, 1f);
                    // jeder Sender ist schon irgendwo in seinem Programm
                    stations[i].offset = Mathf.Repeat(i * 97.3f + 41f, stations[i].length);
                }
            StationIndex = stations != null && stations.Length > 1 ? 1 : 0;
            Show();
        }

        void OnDestroy() { if (Instance == this) { Instance = null; Level = 0f; } }

        public void PowerOn()
        {
            if (On || stations == null || stations.Length == 0) return;
            On = true;
            Tune(StationIndex, false);
        }

        public void PowerOff()
        {
            if (!On) return;
            On = false;
            Sfx.Play2D("Radio Klick", 0.5f);
            Show();
        }

        /// <summary>Stellt einen Sender ein: kurzes Rauschen, dann mitten im laufenden Programm.</summary>
        public void Tune(int index, bool noise = true)
        {
            if (stations == null || stations.Length == 0) return;
            StationIndex = (index % stations.Length + stations.Length) % stations.Length;
            var st = stations[StationIndex];
            // Stelle im Programm des Senders
            float at = Mathf.Repeat(Time.time + st.offset + skip, st.length);
            TrackIndex = 0;
            for (int i = 0; i < st.tracks.Length; i++)
            {
                float len = st.tracks[i].clip != null ? st.tracks[i].clip.length : 0f;
                if (at < len || i == st.tracks.Length - 1) { TrackIndex = i; break; }
                at -= len;
            }
            Begin(TrackIndex, at);
            if (noise) { tune = 0.42f; Sfx.Play2D("Radio Rauschen", 0.5f, Random.Range(0.9f, 1.15f)); Switches++; }
            fade = 0f;
            Show();
        }

        void Begin(int track, float at)
        {
            var st = stations[StationIndex];
            TrackIndex = track % st.tracks.Length;
            var clip = st.tracks[TrackIndex].clip;
            if (clip == null) return;
            source.clip = clip;
            source.time = Mathf.Clamp(at, 0f, Mathf.Max(0f, clip.length - 1f));
            source.Play();
        }

        public void NextTrack()
        {
            if (!On) return;
            var st = stations[StationIndex];
            // das Programm des Senders springt um den Rest des laufenden Titels weiter
            if (source.clip != null) skip += source.clip.length - source.time;
            Begin(TrackIndex + 1, 0f);
            Sfx.Play2D("Radio Klick", 0.5f);
            fade = 0.3f; Switches++;
            Show();
            _ = st;
        }

        void Update()
        {
            var drone = Drone.Instance;
            var input = drone != null && drone.Ridden ? Game.Input : null;
            if (input != null && input.Enabled)
            {
                if (input.HolsterPressed) { if (On) PowerOff(); else { PowerOn(); Sfx.Play2D("Radio Klick", 0.5f); } }
                if (On && input.ReloadPressed) Tune(StationIndex + 1);
                if (On && input.ThrowPressed) Tune(StationIndex - 1);
                if (On && input.SendFriendsPressed) NextTrack();
            }
            tune = Mathf.Max(0f, tune - Time.deltaTime);
            fade = Mathf.MoveTowards(fade, On && tune <= 0f ? 1f : 0f, Time.deltaTime * (On ? 2.2f : 4f));
            source.volume = volume * fade * (Game.Paused ? 0f : 1f);
            Level = fade;
            if (On && tune <= 0f && !source.isPlaying && source.clip != null && !Game.Paused && Time.timeScale > 0f)
            {
                // Titel zu Ende: der nächste im Programm
                Begin(TrackIndex + 1, 0f);
                Show();
            }
            if (dial != null) dial.enabled = On;
        }

        void Show()
        {
            if (stationText != null) stationText.text = On ? stations[StationIndex].name + "  " + stations[StationIndex].frequency : "";
            if (titleText != null)
            {
                var c = Current;
                titleText.text = On && c != null ? c.title + "\n" + c.artist : "";
            }
        }
    }
}
