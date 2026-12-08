using UnityEngine;

namespace Y2555.World
{
    /// <summary>Systeme, die sich vor einer Aufnahme auf die Kameraposition einstellen (Zonen, Streaming).</summary>
    public interface IShotAware
    {
        void PrepareForShot(Vector3 cameraPosition);
    }
}
