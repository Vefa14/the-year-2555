using System.Collections.Generic;
using UnityEngine;
using Y2555.Core;

namespace Y2555.Audio
{
    /// <summary>Spielt Klänge aus der Bibliothek über einen Vorrat an Quellen.</summary>
    public static class Sfx
    {
        static readonly List<AudioSource> sources = new List<AudioSource>();
        static Transform root;
        static int cursor;
        const int PoolSize = 36;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { sources.Clear(); root = null; cursor = 0; }

        static void Ensure()
        {
            if (root != null) return;
            var go = new GameObject("Klangquellen");
            Object.DontDestroyOnLoad(go);
            root = go.transform;
            for (int i = 0; i < PoolSize; i++)
            {
                var s = new GameObject("Quelle " + i).AddComponent<AudioSource>();
                s.transform.SetParent(root, false);
                s.playOnAwake = false;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.dopplerLevel = 0f;
                sources.Add(s);
            }
        }

        static AudioSource Next()
        {
            Ensure();
            for (int i = 0; i < PoolSize; i++)
            {
                cursor = (cursor + 1) % PoolSize;
                if (!sources[cursor].isPlaying) return sources[cursor];
            }
            cursor = (cursor + 1) % PoolSize;
            return sources[cursor];
        }

        /// <summary>Räumlicher Klang an einer Position.</summary>
        public static AudioSource Play(string name, Vector3 position, float volume = 1f, float pitch = 1f)
        {
            var entry = GameLibrary.Clip(name);
            if (entry == null || entry.clips == null || entry.clips.Length == 0) return null;
            var s = Next();
            s.transform.position = position;
            s.clip = entry.clips[Random.Range(0, entry.clips.Length)];
            s.volume = entry.volume * volume;
            s.pitch = pitch * (1f + Random.Range(-entry.pitchVariation, entry.pitchVariation));
            s.spatialBlend = 1f;
            s.minDistance = entry.range * 0.08f;
            s.maxDistance = entry.range;
            s.loop = false;
            s.Play();
            return s;
        }

        /// <summary>Klang ohne Ort (Anzug, Oberfläche, eigene Waffe).</summary>
        public static AudioSource Play2D(string name, float volume = 1f, float pitch = 1f)
        {
            var entry = GameLibrary.Clip(name);
            if (entry == null || entry.clips == null || entry.clips.Length == 0) return null;
            var s = Next();
            s.clip = entry.clips[Random.Range(0, entry.clips.Length)];
            s.volume = entry.volume * volume;
            s.pitch = pitch * (1f + Random.Range(-entry.pitchVariation, entry.pitchVariation));
            s.spatialBlend = 0f;
            s.loop = false;
            s.Play();
            return s;
        }

        /// <summary>Dauerklang an einem Objekt; die Quelle gehört dem Aufrufer.</summary>
        public static AudioSource Loop(GameObject owner, string name, float volume = 1f, float spatial = 1f)
        {
            var entry = GameLibrary.Clip(name);
            if (entry == null || entry.clips == null || entry.clips.Length == 0) return null;
            var s = owner.AddComponent<AudioSource>();
            s.clip = entry.clips[0];
            s.volume = entry.volume * volume;
            s.loop = true;
            s.spatialBlend = spatial;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = entry.range * 0.08f;
            s.maxDistance = entry.range;
            s.dopplerLevel = 0f;
            s.playOnAwake = false;
            s.Play();
            return s;
        }
    }
}
