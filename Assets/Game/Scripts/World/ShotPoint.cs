using UnityEngine;

namespace Y2555.World
{
    /// <summary>Fester Kamerapunkt für die automatischen Screenshots.</summary>
    public class ShotPoint : MonoBehaviour
    {
        public string label = "Ansicht";
        [Tooltip("Tageszeit für diese Aufnahme, < 0 = Szenenzeit")]
        public float hour = -1f;
        public float fieldOfView = 62f;
        [Range(0f, 1f)] public float rain = -1f;
        [Range(0f, 1f)] public float sandstorm = -1f;

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.8f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawFrustum(Vector3.zero, fieldOfView, 4f, 0.2f, 1.777f);
        }
    }
}
