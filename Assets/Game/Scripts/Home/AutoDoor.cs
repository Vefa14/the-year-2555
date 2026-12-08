using UnityEngine;
using Y2555.Audio;
using Y2555.Core;

namespace Y2555.Home
{
    /// <summary>Schiebetür, die sich öffnet, wenn der Bewohner kommt: zwei Flügel gleiten zur Seite, ein Lichtband zeigt den Zustand.</summary>
    public class AutoDoor : MonoBehaviour
    {
        public Transform[] leaves;
        /// <summary>Verschiebung je Flügel im offenen Zustand (lokal).</summary>
        public Vector3[] openOffsets;
        public Collider blocker;
        public float radius = 3.4f;
        public float speed = 2.6f;

        Vector3[] closed;
        float open;
        bool wasOpening;

        void Start()
        {
            closed = new Vector3[leaves.Length];
            for (int i = 0; i < leaves.Length; i++) closed[i] = leaves[i].localPosition;
        }

        void Update()
        {
            if (closed == null) return;
            Vector3 p = Game.PlayerPosition;
            bool want = Game.Player != null && (p - transform.position).sqrMagnitude < radius * radius;
            if (want != wasOpening) Sfx.Play(want ? "Tuer Auf" : "Tuer Zu", transform.position, 0.6f);
            wasOpening = want;
            open = Mathf.MoveTowards(open, want ? 1f : 0f, Time.deltaTime * speed);
            float k = open * open * (3f - 2f * open);
            for (int i = 0; i < leaves.Length; i++) leaves[i].localPosition = closed[i] + openOffsets[i] * k;
            if (blocker != null) blocker.enabled = open < 0.55f;
        }
    }
}
