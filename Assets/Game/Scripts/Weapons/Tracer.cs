using UnityEngine;

namespace Y2555.Weapons
{
    /// <summary>Leuchtspur: ein kurzer heller Strich, der vom Lauf zum Einschlag jagt.</summary>
    [RequireComponent(typeof(LineRenderer))]
    public class Tracer : MonoBehaviour
    {
        public float speed = 420f;
        public float length = 9f;
        public float width = 0.035f;

        LineRenderer line;
        Vector3 from, to;
        float travelled, total;
        bool active;

        void Awake()
        {
            line = GetComponent<LineRenderer>();
            line.positionCount = 2;
            line.useWorldSpace = true;
        }

        public void Launch(Vector3 start, Vector3 end)
        {
            if (line == null) line = GetComponent<LineRenderer>();
            from = start; to = end;
            total = Vector3.Distance(start, end);
            travelled = Mathf.Min(2f, total);
            active = true;
            line.enabled = true;
            line.startWidth = width * 0.4f;
            line.endWidth = width;
            Apply();
        }

        void Update()
        {
            if (!active) return;
            travelled += speed * Time.deltaTime;
            if (travelled - length > total)
            {
                active = false;
                line.enabled = false;
                return;
            }
            Apply();
        }

        void Apply()
        {
            Vector3 dir = total > 0.001f ? (to - from) / total : Vector3.forward;
            float head = Mathf.Min(travelled, total);
            float tail = Mathf.Clamp(travelled - length, 0f, total);
            line.SetPosition(0, from + dir * tail);
            line.SetPosition(1, from + dir * head);
        }
    }
}
