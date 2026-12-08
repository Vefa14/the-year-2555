using UnityEngine;

namespace Y2555.World
{
    /// <summary>Dreht ein Objekt stetig um seine Hochachse (Leuchtfeuer, Radarschüsseln, Windräder).</summary>
    public class Spinner : MonoBehaviour
    {
        public float degreesPerSecond = 20f;
        public Vector3 axis = Vector3.up;

        void Update() => transform.Rotate(axis, degreesPerSecond * Time.deltaTime, Space.Self);
    }
}
