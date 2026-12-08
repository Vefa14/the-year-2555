using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Y2555.Audio;
using Y2555.Core;
using Y2555.World;

namespace Y2555.Home
{
    /// <summary>
    /// Der Spiegelring um das Zuhause. Von außen zeigen die Scheiben den Wald (Rundumbilder von festen Punkten vor dem Ring),
    /// von innen sind sie durchsichtig. Nähert sich der Chip im Arm des Spielers, fahren die Scheiben als Welle in den Boden
    /// und hinter ihm wieder hoch – mit Anlauf, Nachfedern, Staub, Kantenlicht und Grollen.
    /// </summary>
    public class MirrorRing : MonoBehaviour, IShotAware
    {
        /// <summary>Standbilder im Editor: Spiegelbilder aufnehmen, wenn die Aufnahme in der Nähe liegt.</summary>
        public void PrepareForShot(Vector3 position)
        {
            if ((position - transform.position).sqrMagnitude < 700f * 700f) CaptureAllNow();
        }

        public static MirrorRing Instance { get; private set; }

        [System.Serializable]
        public class Panel
        {
            public Transform slab;
            public Renderer mirror;
            public Collider wall;
            public int anchor;
            [System.NonSerialized] public Vector3 basePos, outward;
            [System.NonSerialized] public float lift, speed, target, pulse;
            [System.NonSerialized] public bool moving, down, up;
            [System.NonSerialized] public Material material;
        }

        public Panel[] panels;
        /// <summary>Aufnahmepunkte der Spiegelbilder: knapp vor dem Ring, auf halber Höhe.</summary>
        public Transform[] anchors;
        public Material mirrorMaterial;
        public float height = 13f;
        public float width = 5.6f;
        /// <summary>Ab dieser Entfernung zur Scheibe beginnt sie zu fahren; bei gut der Hälfte ist sie ganz unten.</summary>
        public float openRadius = 22f;
        public float stiffness = 7.5f;
        public float damping = 0.86f;
        public float maxSpeed = 15f;
        public int cubeSize = 768;
        public float proxyRadius = 24f;

        /// <summary>0..1: der Chip im Arm meldet sich (für die Anzeige am Unterarm).</summary>
        public static float ChipSignal { get; private set; }
        /// <summary>Größte Fahrgeschwindigkeit einer Scheibe in diesem Bild (m/s).</summary>
        public float Motion { get; private set; }

        RenderTexture[] cubes;
        bool[] ready;
        float[] stamp, stampHour;
        Camera cubeCam;
        TreeField trees;
        AudioSource rumble;
        Transform rumbleAt;
        bool wasNear;
        static readonly int CubeId = Shader.PropertyToID("_Cube"), CubePosId = Shader.PropertyToID("_CubePos"), ProxyId = Shader.PropertyToID("_Proxy"),
            MoveId = Shader.PropertyToID("_Move"), PulseId = Shader.PropertyToID("_Pulse"), ReadyId = Shader.PropertyToID("_Ready"), SizeId = Shader.PropertyToID("_Size");
        static readonly Vector3[] FaceDir = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        void Awake()
        {
            Instance = this;
            Prepare();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Release();
            if (panels != null) foreach (var p in panels) if (p != null && p.material != null) Destroy(p.material);
        }

        /// <summary>Legt je Scheibe ihren Werkstoff an und merkt sich die Ruhelage.</summary>
        public void Prepare()
        {
            if (panels == null) return;
            foreach (var p in panels)
            {
                if (p == null || p.slab == null) continue;
                p.basePos = p.slab.position;
                p.outward = p.slab.forward;
                if (p.mirror != null && mirrorMaterial != null && p.material == null)
                {
                    p.material = new Material(mirrorMaterial) { hideFlags = HideFlags.DontSave };
                    p.material.SetVector(SizeId, new Vector4(width, height, 0, 0));
                    p.material.SetFloat(ProxyId, proxyRadius);
                    p.material.SetFloat("_GroundY", transform.position.y);
                    if (anchors != null && p.anchor < anchors.Length && anchors[p.anchor] != null) p.material.SetVector(CubePosId, anchors[p.anchor].position);
                    p.mirror.sharedMaterial = p.material;
                }
            }
        }

        void OnEnable()
        {
            if (Application.isPlaying) StartCoroutine(CaptureLoop());
        }

        // ------------------------------------------------------------------ Fahrt der Scheiben

        void Update()
        {
            if (panels == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            bool present = Game.Player != null;
            Vector3 key = Game.PlayerPosition;
            float travel = height + 0.35f;
            float fastest = 0f, weight = 0f;
            Vector3 centre = Vector3.zero;
            bool near = false;
            for (int i = 0; i < panels.Length; i++)
            {
                var p = panels[i];
                if (p == null || p.slab == null) continue;
                float dx = key.x - p.basePos.x, dz = key.z - p.basePos.z;
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                float above = key.y - p.basePos.y;
                bool inReach = present && above < height + 10f && above > -6f;
                if (inReach && d < openRadius + 7f) near = true;
                float want = inReach ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(openRadius * 0.56f, openRadius, d)) : 0f;
                // kleine Schwankungen überhört die Steuerung, sonst zittern die Scheiben am Rand der Öffnung
                if (Mathf.Abs(want - p.target) > 0.03f || want <= 0f || want >= 1f) p.target = want;

                // Feder mit leichtem Nachschwingen: die schwere Scheibe läuft an, bremst, setzt sich
                float omega = Mathf.Sqrt(stiffness);
                float acc = (p.target - p.lift) * stiffness - p.speed * 2f * damping * omega;
                p.speed += acc * dt;
                p.speed = Mathf.Clamp(p.speed, -maxSpeed / travel, maxSpeed / travel);
                p.lift += p.speed * dt;
                float mps = Mathf.Abs(p.speed) * travel;
                bool atRest = mps < 0.03f && Mathf.Abs(p.target - p.lift) < 0.002f;
                if (atRest) { p.lift = p.target; p.speed = 0f; mps = 0f; }

                p.slab.position = p.basePos + Vector3.down * (p.lift * travel);
                if (p.wall != null) p.wall.enabled = p.lift < 0.86f;

                // Ereignisse: Anlauf, unten angekommen, oben eingerastet
                bool nowMoving = mps > 0.25f;
                if (nowMoving && !p.moving)
                {
                    Sfx.Play("Spiegel Anlauf", p.basePos + Vector3.up, 0.8f, Random.Range(0.92f, 1.08f));
                    Dust(p, 0.7f);
                }
                p.moving = nowMoving;
                bool isDown = p.lift > 0.975f;
                if (isDown && !p.down) { Sfx.Play("Spiegel Unten", p.basePos, 0.9f, Random.Range(0.9f, 1.05f)); Dust(p, 1f); Thump(p.basePos, 0.035f); }
                p.down = isDown;
                bool isUp = p.lift < 0.02f;
                if (isUp && !p.up && Time.timeSinceLevelLoad > 1f) { Sfx.Play("Spiegel Oben", p.basePos + Vector3.up * 2f, 0.85f, Random.Range(0.94f, 1.06f)); Thump(p.basePos, 0.022f); }
                p.up = isUp;

                p.pulse = p.pulse > 0f ? p.pulse + dt * 1.15f : 0f;
                if (p.pulse > 1f) p.pulse = 0f;
                if (p.material != null)
                {
                    p.material.SetFloat(MoveId, Mathf.Clamp01(mps / 5f));
                    p.material.SetFloat(PulseId, p.pulse);
                }
                if (mps > fastest) fastest = mps;
                centre += p.basePos * mps; weight += mps;
            }
            Motion = fastest;

            // der Chip meldet sich, sobald der Ring ihn erkennt: Lichtstreif über die nächsten Scheiben, leiser Ton
            if (near && !wasNear)
            {
                ChipSignal = 1f;
                Sfx.Play2D("Chip Erkannt", 0.55f);
                foreach (var p in panels)
                {
                    if (p == null) continue;
                    float d = Vector2.Distance(new Vector2(key.x, key.z), new Vector2(p.basePos.x, p.basePos.z));
                    if (d < openRadius + 14f) p.pulse = 0.001f;
                }
            }
            wasNear = near;
            ChipSignal = Mathf.MoveTowards(ChipSignal, near && fastest > 0.3f ? 0.55f : 0f, dt * 0.9f);

            // Grollen der Antriebe: ein Dauerton dort, wo gerade gefahren wird
            if (weight > 0.01f)
            {
                if (rumble == null)
                {
                    rumbleAt = new GameObject("Spiegel Antrieb").transform;
                    rumbleAt.SetParent(transform, false);
                    rumble = Sfx.Loop(rumbleAt.gameObject, "Spiegel Lauf", 0f, 1f);
                }
                if (rumbleAt != null) rumbleAt.position = centre / weight + Vector3.up * 1.5f;
            }
            if (rumble != null)
            {
                float vol = Mathf.Clamp01(weight / 26f);
                rumble.volume = Mathf.MoveTowards(rumble.volume, vol * 0.9f, dt * 2.5f);
                rumble.pitch = Mathf.Lerp(0.7f, 1.25f, Mathf.Clamp01(fastest / maxSpeed));
            }
        }

        void Dust(Panel p, float amount)
        {
            Vector3 right = Vector3.Cross(Vector3.up, p.outward).normalized;
            Fx.Spawn("Staubstoss", p.basePos + right * Random.Range(-1f, 1f) * width * 0.3f + p.outward * 0.3f + Vector3.up * 0.05f, Vector3.up, 3f, 0.38f * amount);
        }

        static void Thump(Vector3 at, float strength)
        {
            float d = Vector3.Distance(at, Game.PlayerPosition);
            if (d < 26f && Game.View != null) Game.View.Shake(strength * (1f - d / 26f), 0.22f);
        }

        // ------------------------------------------------------------------ Spiegelbilder

        void Ensure()
        {
            if (anchors == null || anchors.Length == 0) return;
            if (cubes == null || cubes.Length != anchors.Length)
            {
                cubes = new RenderTexture[anchors.Length];
                ready = new bool[anchors.Length];
                stamp = new float[anchors.Length];
                stampHour = new float[anchors.Length];
            }
            if (cubeCam == null)
            {
                var go = new GameObject("Spiegelkamera") { hideFlags = HideFlags.HideAndDontSave };
                cubeCam = go.AddComponent<Camera>();
                cubeCam.enabled = false;
                cubeCam.nearClipPlane = 0.25f; cubeCam.farClipPlane = 1200f;
                cubeCam.allowHDR = true; cubeCam.allowMSAA = false;
                cubeCam.clearFlags = CameraClearFlags.Skybox;
                var main = Camera.main;
                int mask = main != null ? main.cullingMask : ~0;
                if (Layers.ViewModel >= 0) mask &= ~(1 << Layers.ViewModel);
                if (Layers.Player >= 0) mask &= ~(1 << Layers.Player);
                cubeCam.cullingMask = mask;
                var data = go.AddComponent<UniversalAdditionalCameraData>();
                data.renderShadows = true;
                data.renderPostProcessing = false;
                data.antialiasing = AntialiasingMode.None;
            }
            if (trees == null) trees = FindAnyObjectByType<TreeField>();
        }

        RenderTexture Cube(int a)
        {
            if (cubes[a] == null)
            {
                cubes[a] = new RenderTexture(cubeSize, cubeSize, 24, RenderTextureFormat.DefaultHDR)
                {
                    dimension = TextureDimension.Cube, useMipMap = false, antiAliasing = 1, hideFlags = HideFlags.DontSave,
                    name = "Spiegelbild " + a, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
                };
                cubes[a].Create();
            }
            return cubes[a];
        }

        void Release()
        {
            if (cubes != null)
                for (int i = 0; i < cubes.Length; i++)
                    if (cubes[i] != null) { cubes[i].Release(); DestroyImmediate(cubes[i]); cubes[i] = null; if (ready != null) ready[i] = false; }
            if (panels != null) foreach (var p in panels) if (p != null && p.material != null) p.material.SetFloat(ReadyId, 0f);
            if (cubeCam != null) { DestroyImmediate(cubeCam.gameObject); cubeCam = null; }
        }

        /// <summary>Ist diese Würfelseite für die Spiegelung nötig? Die Seite, die zum Grundstück zeigt, sieht niemand.</summary>
        bool FaceNeeded(int a, int face)
        {
            Vector3 outward = (anchors[a].position - transform.position); outward.y = 0f;
            return Vector3.Dot(FaceDir[face], outward.normalized) > -0.8f;
        }

        void Shoot(int a, int face)
        {
            cubeCam.transform.SetPositionAndRotation(anchors[a].position, Quaternion.identity);
            if (trees != null && trees.isActiveAndEnabled) trees.DrawAround(cubeCam, 190f, 64f);
            cubeCam.RenderToCubemap(Cube(a), 1 << face);
        }

        void Publish(int a)
        {
            ready[a] = true;
            stamp[a] = Time.time;
            stampHour[a] = Atmosphere.Instance != null ? Atmosphere.Instance.hour : 0f;
            foreach (var p in panels)
            {
                if (p == null || p.anchor != a || p.material == null) continue;
                p.material.SetTexture(CubeId, cubes[a]);
                p.material.SetVector(CubePosId, anchors[a].position);
                p.material.SetFloat(ReadyId, 1f);
            }
        }

        /// <summary>Welches Bild ist als nächstes fällig? Erst fehlende (das nächste zum Spieler zuerst), dann veraltete.</summary>
        int NextAnchor(Vector3 eye, out bool due)
        {
            int best = -1; float bestScore = float.MinValue;
            due = false;
            float hour = Atmosphere.Instance != null ? Atmosphere.Instance.hour : 0f;
            for (int a = 0; a < anchors.Length; a++)
            {
                if (anchors[a] == null) continue;
                float d = Vector3.Distance(eye, anchors[a].position);
                float score;
                if (!ready[a]) score = 100000f - d;
                else
                {
                    float age = Time.time - stamp[a];
                    float drift = Mathf.Abs(Mathf.DeltaAngle(hour * 15f, stampHour[a] * 15f)) / 15f;
                    if (age < 22f && drift < 0.1f) continue;
                    score = age + drift * 200f - d * 0.1f;
                }
                if (score > bestScore) { bestScore = score; best = a; }
            }
            due = best >= 0;
            return best;
        }

        IEnumerator CaptureLoop()
        {
            var pause = new WaitForSeconds(0.6f);
            while (true)
            {
                Vector3 eye = Game.PlayerPosition;
                float d = Vector3.Distance(eye, transform.position);
                if (Game.Player == null || d > 460f) { if (cubes != null && d > 460f) Release(); yield return pause; continue; }
                if (d > 340f && (cubes == null || !AnyReady())) { yield return pause; continue; }
                // auf dem Grundstück sieht man nur die durchsichtige Rückseite: nichts aufzufrischen
                bool inside = WorldMap.HomeRingOval(eye.x, eye.z) < 0.97f;
                Ensure();
                if (cubeCam == null) { yield return pause; continue; }
                int a = NextAnchor(eye, out bool due);
                if (!due || (inside && ready[a])) { yield return pause; continue; }
                for (int face = 0; face < 6; face++)
                {
                    if (!FaceNeeded(a, face)) continue;
                    Shoot(a, face);
                    // jede Seite in einem eigenen Bild, damit keine Aufnahme das Spiel stocken lässt
                    yield return null;
                    yield return null;
                }
                Publish(a);
                yield return null;
            }
        }

        bool AnyReady()
        {
            if (ready == null) return false;
            foreach (bool r in ready) if (r) return true;
            return false;
        }

        /// <summary>Alle Spiegelbilder sofort aufnehmen (Standbilder im Editor, Probeläufe).</summary>
        public void CaptureAllNow(TreeField field = null)
        {
            Prepare();
            Ensure();
            if (cubeCam == null) return;
            if (field != null) trees = field;
            for (int a = 0; a < anchors.Length; a++)
            {
                if (anchors[a] == null) continue;
                for (int face = 0; face < 6; face++) if (FaceNeeded(a, face)) Shoot(a, face);
                Publish(a);
            }
        }
    }
}
