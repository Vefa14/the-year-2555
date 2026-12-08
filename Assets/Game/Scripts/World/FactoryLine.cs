using System.Collections.Generic;
using UnityEngine;
using Y2555.Audio;
using Y2555.Core;

namespace Y2555.World
{
    /// <summary>
    /// Fließband einer Roboterfabrik: Die Fabriken produzieren noch. In stetem Takt fahren neue Maschinen
    /// aus der Halle, rollen das Band entlang und verschwinden im Hof.
    /// </summary>
    public class FactoryLine : MonoBehaviour
    {
        public Transform start, end;
        public string[] models = { "Sentinel A", "Sentinel B", "Wasp A" };
        public float speed = 2.2f;
        public float interval = 6.5f;
        public float activeDistance = 420f;
        /// <summary>So viele Maschinen dürfen gleichzeitig vom Band in den Hof entlassen sein.</summary>
        public int maxReleased = 5;
        public bool Halted { get; private set; }

        class Unit { public GameObject go; public float t; }
        readonly List<Unit> units = new List<Unit>();
        readonly List<GameObject> released = new List<GameObject>();
        float timer;
        int counter;

        void Update()
        {
            if (start == null || end == null) return;
            float dist = Vector3.Distance(Game.PlayerPosition, start.position);
            if (dist > activeDistance && Game.Player != null)
            {
                if (units.Count > 0) { foreach (var u in units) if (u.go != null) Destroy(u.go); units.Clear(); }
                return;
            }
            float length = Vector3.Distance(start.position, end.position);
            timer -= Time.deltaTime;
            if (timer <= 0f && !Halted)
            {
                timer = interval;
                var prefab = GameLibrary.Prefab(models[counter++ % models.Length]);
                if (prefab != null)
                {
                    var go = Instantiate(prefab, start.position, Quaternion.LookRotation(end.position - start.position), transform);
                    // frisch vom Band: noch ohne Bewusstsein – reine Fracht
                    foreach (var b in go.GetComponents<Behaviour>()) if (!(b is Robots.RobotMotor)) b.enabled = false;
                    foreach (var c in go.GetComponentsInChildren<Collider>()) c.enabled = false;
                    foreach (var l in go.GetComponentsInChildren<Light>()) l.enabled = false;
                    units.Add(new Unit { go = go });
                    Sfx.Play("Einrasten schwer", start.position, 0.7f);
                }
            }
            for (int i = units.Count - 1; i >= 0; i--)
            {
                var u = units[i];
                u.t += speed * Time.deltaTime / length;
                if (u.go == null || u.t >= 1f)
                {
                    released.RemoveAll(g => g == null);
                    if (u.go != null && !Halted && released.Count < maxReleased) Release(u.go);
                    else if (u.go != null) Destroy(u.go);
                    units.RemoveAt(i);
                    continue;
                }
                Vector3 p = Vector3.Lerp(start.position, end.position, u.t);
                u.go.transform.position = new Vector3(p.x, Mathf.Max(u.go.transform.position.y, p.y - 0.5f), p.z);
            }
        }

        /// <summary>Das Band steht still: Die Fabrik baut nichts mehr.</summary>
        public void Halt()
        {
            Halted = true;
            Sfx.Play("Servo schwer", start != null ? start.position : transform.position, 1f, 0.5f);
        }

        /// <summary>Am Bandende erwacht die Maschine und geht in den Hof hinaus.</summary>
        void Release(GameObject go)
        {
            Vector3 dir = (end.position - start.position).normalized;
            Vector3 p = end.position + dir * 9f + Vector3.Cross(Vector3.up, dir) * Random.Range(-6f, 6f);
            Robots.RobotMotor.SampleGround(p, out float gy, out _);
            go.transform.SetParent(null, true);
            go.transform.position = new Vector3(p.x, gy, p.z);
            foreach (var c in go.GetComponentsInChildren<Collider>()) c.enabled = true;
            foreach (var l in go.GetComponentsInChildren<Light>()) l.enabled = true;
            foreach (var b in go.GetComponents<Behaviour>()) b.enabled = true;
            var robot = go.GetComponent<Robots.Robot>();
            if (robot != null) robot.groupId = 61000 + Mathf.Abs(name.GetHashCode()) % 900;
            var motor = go.GetComponent<Robots.RobotMotor>();
            if (motor != null) motor.Warp(go.transform.position, go.transform.eulerAngles.y);
            Fx.Spawn("Dampfstoss", go.transform.position + Vector3.up, Quaternion.LookRotation(Vector3.up), 2f);
            released.Add(go);
        }
    }
}
