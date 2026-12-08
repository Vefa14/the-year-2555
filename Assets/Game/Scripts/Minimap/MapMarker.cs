using System.Collections.Generic;
using UnityEngine;

namespace Y2555.Minimap
{
    public enum MarkerKind { Friend, Enemy, Capsule, Factory, Landmark, Haven, Vehicle, Home, Outpost }

    /// <summary>Markiert ein Objekt für Minimap und große Karte.</summary>
    public class MapMarker : MonoBehaviour
    {
        public static readonly List<MapMarker> All = new List<MapMarker>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        public MarkerKind kind = MarkerKind.Landmark;
        /// <summary>Gegner erscheinen erst, wenn sie entdeckt oder von UNIT-7 gescannt wurden.</summary>
        public bool visible = true;
        /// <summary>Wird am Rand der Minimap festgehalten, wenn außer Reichweite (Fabriken, Wahrzeichen).</summary>
        public bool clampToEdge;
        public float revealedUntil;

        public bool Shown => visible || Time.time < revealedUntil;

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public void Reveal(float seconds) { revealedUntil = Mathf.Max(revealedUntil, Time.time + seconds); }

        public static MapMarker Add(GameObject go, MarkerKind kind, bool visible = true, bool clamp = false)
        {
            var m = go.GetComponent<MapMarker>();
            if (m == null) m = go.AddComponent<MapMarker>();
            m.kind = kind; m.visible = visible; m.clampToEdge = clamp;
            return m;
        }
    }
}
