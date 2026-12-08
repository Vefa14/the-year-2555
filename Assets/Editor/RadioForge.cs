using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Y2555.Vehicles;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Bordradio: übernimmt die frei lizenzierten Titel aus Quellen/musik_archive_org (Verzeichnis mit Titel, Urheber, Lizenz),
    /// stellt sie auf Streaming um und ordnet sie den sechs Sendern zu.
    /// </summary>
    public static class RadioForge
    {
        const string Source = "Quellen/musik_archive_org";
        public const string Folder = "Assets/Game/Art/Audio/Radio";

        [System.Serializable] class Entry { public string sender, datei, titel, interpret, lizenz, quelle, url; }
        [System.Serializable] class Wrap { public Entry[] items; }

        static readonly string[][] Stations =
        {
            new[] { "Krachwerk", "KRACHWERK", "91,5" },
            new[] { "Nachtfunk", "NACHTFUNK", "98,2" },
            new[] { "Funkhaus", "FUNKHAUS", "104,0" },
            new[] { "Stromschlag", "STROMSCHLAG", "107,7" },
            new[] { "Tiefgang", "TIEFGANG", "88,8" },
            new[] { "Alte Welt", "ALTE WELT", "101,3" },
        };

        /// <summary>
        /// Titelverzeichnis (Sender, Titel, Urheber, Lizenz, Herkunft). Es liegt im Repository unter Tools/ –
        /// die heruntergeladenen Originale in Quellen/ braucht nur, wer neue Titel aufnimmt; die übernommenen liegen unter Assets/.
        /// </summary>
        public const string ListFile = "Tools/radio_verzeichnis.json";

        static Entry[] Load()
        {
            string file = File.Exists(ListFile) ? ListFile : Path.Combine(Source, "verzeichnis.json");
            if (!File.Exists(file)) { Forge.Fail("Musikverzeichnis fehlt: " + ListFile); return new Entry[0]; }
            return JsonUtility.FromJson<Wrap>("{\"items\":" + File.ReadAllText(file) + "}").items;
        }

        static string AssetPath(Entry e) => $"{Folder}/{e.sender}/{e.datei}.mp3";

        [MenuItem("Y2555/Radiomusik übernehmen")]
        public static void Import()
        {
            var list = Load();
            int copied = 0;
            foreach (var e in list)
            {
                string src = Path.Combine(Source, e.sender, e.datei + ".mp3");
                string dst = AssetPath(e);
                // Ohne die heruntergeladenen Originale bleibt, was schon übernommen ist; ein Fehler ist es nur, wenn der Titel nirgends liegt.
                if (!File.Exists(src)) { if (!File.Exists(dst)) Forge.Fail("Titel fehlt: " + src); continue; }
                Directory.CreateDirectory(Path.GetDirectoryName(dst));
                if (!File.Exists(dst) || new FileInfo(dst).Length != new FileInfo(src).Length) { File.Copy(src, dst, true); copied++; }
            }
            AssetDatabase.Refresh();
            foreach (var e in list)
            {
                var imp = AssetImporter.GetAtPath(AssetPath(e)) as AudioImporter;
                if (imp == null) continue;
                var st = imp.defaultSampleSettings;
                bool change = st.loadType != AudioClipLoadType.Streaming || st.compressionFormat != AudioCompressionFormat.Vorbis || Mathf.Abs(st.quality - 0.78f) > 0.01f || imp.forceToMono;
                if (!change) continue;
                st.loadType = AudioClipLoadType.Streaming;
                st.compressionFormat = AudioCompressionFormat.Vorbis;
                st.quality = 0.78f;
                st.preloadAudioData = false;
                imp.defaultSampleSettings = st;
                imp.forceToMono = false;
                imp.loadInBackground = true;
                imp.SaveAndReimport();
            }
            Forge.Log($"Radiomusik: {list.Length} Titel, {copied} neu übernommen");
        }

        /// <summary>Trägt Sender und Titel in das Radio der Drohne ein.</summary>
        public static void Assign(DroneRadio radio)
        {
            var list = Load();
            var stations = new List<DroneRadio.Station>();
            foreach (var s in Stations)
            {
                var tracks = new List<DroneRadio.Track>();
                foreach (var e in list)
                {
                    if (e.sender != s[0]) continue;
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetPath(e));
                    if (clip == null) continue;
                    tracks.Add(new DroneRadio.Track { clip = clip, title = e.titel, artist = e.interpret });
                }
                if (tracks.Count > 0) stations.Add(new DroneRadio.Station { name = s[1], frequency = s[2], tracks = tracks.ToArray() });
            }
            radio.stations = stations.ToArray();
            int n = 0; foreach (var st in stations) n += st.tracks.Length;
            Forge.Log($"Bordradio: {stations.Count} Sender, {n} Titel");
        }
    }
}
