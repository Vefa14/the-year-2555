using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Y2555.Audio;
using Y2555.Core;

namespace Y2555.Capsules
{
    /// <summary>
    /// Der Aufbau aus der Kapsel: Ein Projektor klappt auf, das Objekt entsteht Schicht für Schicht von unten nach oben –
    /// Drahtgitter, Abtastlinien, Lichtpartikel, steigender Ton –, dann ein Lichtblitz, und es ist fest und echt.
    /// Nach Ablauf der Zeit oder bei Zerstörung zerfällt es in Lichtpixel.
    /// </summary>
    public class Deployable : MonoBehaviour, IDamageable
    {
        public float buildTime = 2.4f;
        public float lifetime = 75f;
        public float height = 2.2f;
        public float maxHealth = 300f;
        public Transform projector;
        /// <summary>Verhalten, die erst nach dem Aufbau laufen (Geschütz, Fahrzeug, Schildlogik).</summary>
        public Behaviour[] activateWhenBuilt;
        public Collider[] solidColliders;

        public bool Built { get; private set; }
        public bool IsAlive { get; private set; } = true;
        public float Health { get; private set; }
        public float Remaining { get; private set; }
        /// <summary>Solange jemand das Gerät benutzt, läuft die Zeit nicht ab.</summary>
        public bool InUse { get; set; }
        public event System.Action<DamageInfo> Damaged;
        public event System.Action Dissolved;

        Renderer[] renderers;
        Material[][] original;
        Material holo;
        bool dissolving;
        static readonly int BuildId = Shader.PropertyToID("_Build"), BaseId = Shader.PropertyToID("_BuildBase"), HeightId = Shader.PropertyToID("_BuildHeight");

        void Awake()
        {
            Health = maxHealth;
            Remaining = lifetime;
            if (activateWhenBuilt != null) foreach (var b in activateWhenBuilt) if (b != null) b.enabled = false;
            if (solidColliders != null) foreach (var c in solidColliders) if (c != null) c.enabled = false;
        }

        public void Begin(bool nano)
        {
            if (nano) StartCoroutine(Assemble());
            else StartCoroutine(Build());
        }

        void Swap(Material mat)
        {
            renderers = GetComponentsInChildren<MeshRenderer>();
            original = new Material[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++)
            {
                original[i] = renderers[i].sharedMaterials;
                if (projector != null && renderers[i].transform.IsChildOf(projector)) continue;
                var mats = new Material[original[i].Length];
                for (int k = 0; k < mats.Length; k++) mats[k] = mat;
                renderers[i].sharedMaterials = mats;
            }
        }

        void Restore()
        {
            for (int i = 0; i < renderers.Length; i++) if (renderers[i] != null) renderers[i].sharedMaterials = original[i];
        }

        IEnumerator Build()
        {
            var template = GameLibrary.Material("HoloAufbau");
            holo = template != null ? new Material(template) : null;
            if (holo != null)
            {
                holo.SetFloat(BaseId, transform.position.y);
                holo.SetFloat(HeightId, height);
                holo.SetFloat(BuildId, 0f);
                Swap(holo);
            }
            // Projektor klappt auf
            Sfx.Play("Servo", transform.position, 0.8f, 1.5f);
            if (projector != null)
            {
                float t0 = 0f;
                while (t0 < 0.35f) { t0 += Time.deltaTime; projector.localScale = Vector3.one * Mathf.SmoothStep(0.1f, 1f, t0 / 0.35f); yield return null; }
            }
            var tone = Sfx.Play("Holo Aufbau", transform.position);
            float t = 0f, pixels = 0f;
            while (t < buildTime)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / buildTime);
                if (holo != null) holo.SetFloat(BuildId, k);
                if (tone != null) tone.pitch = 0.7f + k * 0.9f;
                pixels -= Time.deltaTime;
                if (pixels <= 0f)
                {
                    pixels = 0.12f;
                    Fx.Spawn("Lichtpixel", transform.position + Vector3.up * (k * height), Quaternion.identity, 1.2f, null, 0.35f + height * 0.1f);
                }
                yield return null;
            }
            Solidify();
        }

        /// <summary>Nanotech: Das Fahrzeug setzt sich Teil für Teil zusammen.</summary>
        IEnumerator Assemble()
        {
            var template = GameLibrary.Material("Nanomasse");
            if (template != null) Swap(template);
            else renderers = GetComponentsInChildren<MeshRenderer>();
            var parts = new List<Transform>();
            var home = new List<Vector3>(); var homeRot = new List<Quaternion>(); var homeScale = new List<Vector3>();
            foreach (var r in renderers)
            {
                if (r == null) continue;
                parts.Add(r.transform); home.Add(r.transform.localPosition); homeRot.Add(r.transform.localRotation); homeScale.Add(r.transform.localScale);
                r.transform.localScale = Vector3.zero;
            }
            var tone = Sfx.Play("Holo Aufbau", transform.position, 1f, 0.6f);
            float per = Mathf.Max(0.08f, buildTime / Mathf.Max(parts.Count, 1));
            for (int i = 0; i < parts.Count; i++)
            {
                Vector3 from = home[i] + Random.onUnitSphere * 1.6f + Vector3.up * 0.8f;
                Quaternion fromRot = Random.rotation;
                float t = 0f, dur = per * 2.2f;
                Sfx.Play("Einrasten", parts[i].position, 0.35f, 1.6f + i * 0.03f);
                Fx.Spawn("Lichtpixel", parts[i].parent.TransformPoint(home[i]), Quaternion.identity, 1f, null, 0.3f);
                while (t < dur)
                {
                    t += Time.deltaTime;
                    float k = Mathf.SmoothStep(0f, 1f, t / dur);
                    parts[i].localPosition = Vector3.Lerp(from, home[i], k);
                    parts[i].localRotation = Quaternion.Slerp(fromRot, homeRot[i], k);
                    parts[i].localScale = homeScale[i] * k;
                    if (tone != null) tone.pitch = 0.6f + (float)i / parts.Count;
                    if (t > per) break;       // das nächste Teil startet, bevor dieses eingerastet ist
                    yield return null;
                }
                int index = i;
                StartCoroutine(Settle(parts[index], from, fromRot, home[index], homeRot[index], homeScale[index], t, dur));
            }
            yield return new WaitForSeconds(per * 2.4f);
            Solidify();
        }

        IEnumerator Settle(Transform part, Vector3 from, Quaternion fromRot, Vector3 home, Quaternion homeRot, Vector3 scale, float t, float dur)
        {
            while (t < dur && part != null)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / dur);
                part.localPosition = Vector3.Lerp(from, home, k);
                part.localRotation = Quaternion.Slerp(fromRot, homeRot, k);
                part.localScale = scale * k;
                yield return null;
            }
            if (part != null) { part.localPosition = home; part.localRotation = homeRot; part.localScale = scale; }
        }

        void Solidify()
        {
            if (original != null) Restore();
            Built = true;
            // Lichtblitz: jetzt ist es fest und echt
            Fx.Spawn("Aufbaublitz", transform.position + Vector3.up * height * 0.5f, Quaternion.identity, 1f, null, Mathf.Max(1f, height * 0.6f));
            Sfx.Play("Einrasten schwer", transform.position, 0.9f, 1.2f);
            if (solidColliders != null) foreach (var c in solidColliders) if (c != null) c.enabled = true;
            if (activateWhenBuilt != null) foreach (var b in activateWhenBuilt) if (b != null) b.enabled = true;
            if (Game.View != null && Vector3.Distance(Game.View.Eye.position, transform.position) < 12f) Game.View.Shake(0.2f, 0.2f);
        }

        void Update()
        {
            if (!Built || dissolving) return;
            if (!InUse) Remaining -= Time.deltaTime;
            if (Remaining <= 0f) Dissolve();
        }

        public void Damage(DamageInfo info)
        {
            if (!IsAlive || !Built || info.fromPlayer) return;
            Health -= info.amount;
            Damaged?.Invoke(info);
            if (Health <= 0f) Dissolve();
        }

        /// <summary>Zerfällt in Lichtpixel.</summary>
        public void Dissolve()
        {
            if (dissolving) return;
            dissolving = true;
            IsAlive = false;
            Dissolved?.Invoke();
            StartCoroutine(DissolveRoutine());
        }

        IEnumerator DissolveRoutine()
        {
            if (activateWhenBuilt != null) foreach (var b in activateWhenBuilt) if (b != null) b.enabled = false;
            var template = GameLibrary.Material("HoloAufbau");
            if (template != null)
            {
                holo = new Material(template);
                holo.SetFloat(BaseId, transform.position.y);
                holo.SetFloat(HeightId, height);
                holo.SetFloat(BuildId, 1f);
                Swap(holo);
            }
            Sfx.Play("Holo Zerfall", transform.position);
            float t = 0f;
            while (t < 0.9f)
            {
                t += Time.deltaTime;
                float k = 1f - t / 0.9f;
                if (holo != null) holo.SetFloat(BuildId, k);
                if (Random.value < 0.5f) Fx.Spawn("Lichtpixel", transform.position + Vector3.up * (k * height) + Random.insideUnitSphere * 0.5f, Quaternion.identity, 1.4f, null, 0.5f + height * 0.12f);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
