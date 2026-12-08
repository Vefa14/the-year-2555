using System.Collections.Generic;
using UnityEngine;

namespace Y2555.Core
{
    /// <summary>Effekte aus einem Vorrat: Funken, Staub, Mündungsfeuer, Explosionen.</summary>
    public static class Fx
    {
        class Pool { public readonly Queue<GameObject> free = new Queue<GameObject>(); }
        static readonly Dictionary<string, Pool> pools = new Dictionary<string, Pool>();
        static Transform root;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { pools.Clear(); root = null; }

        static Transform Root
        {
            get
            {
                if (root == null)
                {
                    var go = new GameObject("Effekte");
                    Object.DontDestroyOnLoad(go);
                    root = go.transform;
                }
                return root;
            }
        }

        public static GameObject Spawn(string name, Vector3 position, Quaternion rotation, float life = 2.5f, Transform parent = null, float scale = 1f)
        {
            var prefab = GameLibrary.Prefab(name);
            if (prefab == null) return null;
            if (!pools.TryGetValue(name, out var pool)) { pool = new Pool(); pools[name] = pool; }
            GameObject go = null;
            while (pool.free.Count > 0 && go == null) go = pool.free.Dequeue();
            if (go == null) go = Object.Instantiate(prefab);
            go.transform.SetParent(parent != null ? parent : Root, false);
            go.transform.SetPositionAndRotation(position, rotation);
            go.transform.localScale = Vector3.one * scale;
            go.SetActive(true);
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>()) { ps.Clear(true); ps.Play(true); }
            var ret = go.GetComponent<FxReturn>();
            if (ret == null) ret = go.AddComponent<FxReturn>();
            ret.Arm(name, life);
            return go;
        }

        public static GameObject Spawn(string name, Vector3 position, Vector3 normal, float life = 2.5f, float scale = 1f)
        {
            Quaternion rot = normal.sqrMagnitude > 0.001f ? Quaternion.LookRotation(normal) : Quaternion.identity;
            return Spawn(name, position, rot, life, null, scale);
        }

        /// <summary>Bleibende Spur auf einer Fläche (Einschuss, Schmauch).</summary>
        public static void Mark(Vector3 point, Vector3 normal, float size, float life = 28f)
        {
            if (normal.sqrMagnitude < 0.001f) return;
            var rot = Quaternion.LookRotation(normal) * Quaternion.Euler(0, 0, Random.value * 360f);
            var go = Spawn("Brandfleck", point + normal * 0.025f, rot, life, null, size);
            var decal = go != null ? go.GetComponent<FxDecal>() : null;
            if (decal != null) decal.Begin(life);
        }

        /// <summary>Brandfleck unter einer Explosion, falls Boden in Reichweite ist.</summary>
        public static void Scorch(Vector3 position, float radius, float life = 45f)
        {
            if (Physics.Raycast(position + Vector3.up * 0.6f, Vector3.down, out var hit, radius + 2.5f, Layers.Solid, QueryTriggerInteraction.Ignore))
                Mark(hit.point, hit.normal, radius * 1.5f, life);
        }

        /// <summary>Legt Effekte auf Vorrat an, damit der erste Schuss oder die erste Explosion nicht ruckelt.</summary>
        public static void Prewarm(string name, int count)
        {
            var prefab = GameLibrary.Prefab(name);
            if (prefab == null) return;
            if (!pools.TryGetValue(name, out var pool)) { pool = new Pool(); pools[name] = pool; }
            for (int i = pool.free.Count; i < count; i++)
            {
                var go = Object.Instantiate(prefab, Root);
                go.SetActive(false);
                pool.free.Enqueue(go);
            }
        }

        internal static void Return(string name, GameObject go)
        {
            if (go == null) return;
            go.SetActive(false);
            if (root != null) go.transform.SetParent(root, false);
            if (pools.TryGetValue(name, out var pool)) pool.free.Enqueue(go);
        }
    }
}
