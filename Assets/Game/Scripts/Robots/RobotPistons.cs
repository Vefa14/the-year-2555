using UnityEngine;

namespace Y2555.Robots
{
    /// <summary>
    /// Hydraulikzylinder, die zwischen zwei bewegten Gliedern sitzen: Zylinder und Kolbenstange
    /// richten sich jedes Bild aufeinander aus, die Stange fährt dabei sichtbar ein und aus.
    /// </summary>
    public class RobotPistons : MonoBehaviour
    {
        [System.Serializable]
        public struct Link
        {
            public Transform barrel;   // am ersten Glied befestigt, Zylinder entlang +Z
            public Transform rod;      // am zweiten Glied befestigt, Stange entlang +Z
        }

        public Link[] links;

        void LateUpdate() => Apply();

        public void Apply()
        {
            if (links == null) return;
            for (int i = 0; i < links.Length; i++)
            {
                var l = links[i];
                if (l.barrel == null || l.rod == null) continue;
                Vector3 d = l.rod.position - l.barrel.position;
                if (d.sqrMagnitude < 1e-8f) continue;
                Vector3 up = l.barrel.parent != null ? l.barrel.parent.up : Vector3.up;
                l.barrel.rotation = Quaternion.LookRotation(d, up);
                l.rod.rotation = Quaternion.LookRotation(-d, up);
            }
        }
    }
}
