using UnityEngine;
using Y2555.Audio;
using Y2555.Core;
using Y2555.Robots;

namespace Y2555.Enemies
{
    /// <summary>
    /// Mörsergranate: steigt im hohen Bogen und schlägt dort ein, wo ein roter Ring den Boden markiert.
    /// Der Ring zieht sich zusammen – wer ihn sieht, hat Zeit auszuweichen.
    /// </summary>
    public class MortarShell : MonoBehaviour
    {
        Vector3 from, to;
        float flight, age, radius, damage, apex;
        GameObject source;
        Transform ring, inner;

        public static void Launch(Vector3 from, Vector3 target, float flight, float radius, float damage, GameObject source)
        {
            var prefab = GameLibrary.Prefab("Moerser");
            if (prefab == null) return;
            if (Physics.Raycast(target + Vector3.up * 30f, Vector3.down, out var hit, 80f, Layers.Solid, QueryTriggerInteraction.Ignore)) target = hit.point;
            var go = Instantiate(prefab, from, Quaternion.identity);
            var shell = go.GetComponent<MortarShell>();
            shell.from = from; shell.to = target; shell.flight = flight; shell.radius = radius; shell.damage = damage; shell.source = source;
            shell.apex = Mathf.Max(12f, Vector3.Distance(from, target) * 0.42f);
            var marker = GameLibrary.Prefab("Zielring");
            if (marker != null)
            {
                var m = Instantiate(marker, target + Vector3.up * 0.12f, Quaternion.identity);
                m.transform.localScale = Vector3.one * radius;
                shell.ring = m.transform;
                shell.inner = m.transform.Find("Innen");
            }
            Sfx.Play("Moerser Abschuss", from);
            Fx.Spawn("Muendungsfeuer", from, Quaternion.LookRotation(Vector3.up), 0.4f, null, 4f);
        }

        void Update()
        {
            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / Mathf.Max(flight, 0.1f));
            Vector3 p = Vector3.Lerp(from, to, t) + Vector3.up * (apex * 4f * t * (1f - t));
            Vector3 v = p - transform.position;
            transform.position = p;
            if (v.sqrMagnitude > 1e-5f) transform.rotation = Quaternion.LookRotation(v);
            if (inner != null) inner.localScale = Vector3.one * Mathf.Lerp(1f, 0.06f, t);
            if (t >= 1f)
            {
                Explosion.Detonate(to + Vector3.up * 0.3f, radius, damage, source, false, 1.4f);
                if (ring != null) Destroy(ring.gameObject);
                Destroy(gameObject);
            }
        }

        void OnDestroy() { if (ring != null) Destroy(ring.gameObject); }
    }
}
