using UnityEngine;

namespace Y2555.Core
{
    /// <summary>Wie heiß der Kampf gerade ist. Gegner melden sich, Musik und Tiere lesen den Wert.</summary>
    public static class Combat
    {
        static float heat;
        static float lastReport = -100f;
        static bool inCombat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { heat = 0f; lastReport = -100f; inCombat = false; }

        /// <summary>0..1, klingt nach dem letzten Schusswechsel langsam ab.</summary>
        public static float Heat => Mathf.Clamp01(heat - Mathf.Max(0f, Time.time - lastReport - 4f) * 0.12f);
        public static bool Active => Heat > 0.15f;

        public static void Report(float amount)
        {
            heat = Mathf.Clamp01(Heat + amount);
            lastReport = Time.time;
            bool now = Active;
            if (now != inCombat) { inCombat = now; GameEvents.RaiseCombatChanged(now); }
        }

        public static void Tick()
        {
            bool now = Active;
            if (now != inCombat) { inCombat = now; GameEvents.RaiseCombatChanged(now); }
        }
    }
}
