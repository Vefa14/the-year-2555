using UnityEngine;
using Y2555.Core;

namespace Y2555.Robots
{
    /// <summary>Lässt einen Roboter eine Zeit lang durch Wände hindurch glühen (UNIT-7s Infrarot-Sensor).</summary>
    public class RobotXRay : MonoBehaviour
    {
        float until;
        bool active;
        Renderer[] renderers;
        Material[][] original;

        public static void Show(Robot robot, float seconds)
        {
            if (robot == null) return;
            var x = robot.GetComponent<RobotXRay>();
            if (x == null) x = robot.gameObject.AddComponent<RobotXRay>();
            x.until = Mathf.Max(x.until, Time.time + seconds);
            x.Activate();
        }

        void Activate()
        {
            if (active) return;
            var mat = GameLibrary.Material("Infrarot");
            if (mat == null) return;
            active = true;
            renderers = GetComponentsInChildren<MeshRenderer>();
            original = new Material[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++)
            {
                var mats = renderers[i].sharedMaterials;
                original[i] = mats;
                var with = new Material[mats.Length + 1];
                mats.CopyTo(with, 0);
                with[mats.Length] = mat;
                renderers[i].sharedMaterials = with;
            }
        }

        void Update()
        {
            if (!active || Time.time < until) return;
            Restore();
        }

        void Restore()
        {
            if (!active) return;
            active = false;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].sharedMaterials = original[i];
        }

        void OnDisable() => Restore();
    }
}
