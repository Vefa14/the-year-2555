using System.Collections.Generic;
using UnityEngine;
using Y2555.Core;

namespace Y2555.Interaction
{
    /// <summary>Alle ansprechbaren Dinge melden sich hier an.</summary>
    public static class Interactables
    {
        public static readonly List<IInteractable> All = new List<IInteractable>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        public static void Register(IInteractable i) { if (!All.Contains(i)) All.Add(i); }
        public static void Unregister(IInteractable i) { All.Remove(i); }
    }

    /// <summary>
    /// Findet das Ding, das der Spieler ansieht, und löst E aus. Die Suche hängt nur am Blickpunkt –
    /// in VR übernimmt die Hand dieselbe Rolle.
    /// </summary>
    public class Interactor : MonoBehaviour
    {
        public float viewCone = 0.78f;

        public IInteractable Current { get; private set; }
        /// <summary>Sperrt Interaktionen (Sequenzen, Tod).</summary>
        public bool Locked { get; set; }

        void Update()
        {
            var view = Game.View;
            var input = Game.Input;
            if (view == null || Locked) { Current = null; return; }
            Vector3 eye = view.Eye.position, fwd = view.Eye.forward;
            IInteractable best = null;
            float bestScore = 0f;
            for (int i = 0; i < Interactables.All.Count; i++)
            {
                var it = Interactables.All[i];
                if (it == null || (it is Object uo && uo == null) || !it.CanInteract(gameObject)) continue;
                Vector3 to = it.IconPosition - eye;
                float dist = to.magnitude;
                if (dist > it.Range) continue;
                float dot = Vector3.Dot(fwd, to / Mathf.Max(dist, 0.01f));
                if (dot < viewCone && dist > 1.2f) continue;
                if (Physics.Linecast(eye, it.IconPosition - to.normalized * 0.35f, Layers.Sight, QueryTriggerInteraction.Ignore)) continue;
                float score = dot * 2f - dist / it.Range;
                if (best == null || score > bestScore) { best = it; bestScore = score; }
            }
            Current = best;
            if (Current != null && input != null && input.InteractPressed)
            {
                Current.Interact(gameObject);
                Current = null;        // das Ding kann sich dabei selbst entfernt haben (aufgehobene Kapsel)
            }
        }
    }
}
