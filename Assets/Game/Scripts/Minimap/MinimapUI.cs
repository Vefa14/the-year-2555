using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Y2555.Core;
using Y2555.UI;
using Y2555.World;

namespace Y2555.Minimap
{
    /// <summary>
    /// Runde Minimap unten links, die sich mit dem Spieler dreht, und die große Karte auf M:
    /// zoomen, verschieben, Unerforschtes bleibt verhüllt.
    /// </summary>
    public class MinimapUI : MonoBehaviour
    {
        public static MinimapUI Instance { get; private set; }

        public float footRadius = 115f;
        public float rideRadius = 270f;
        public const int ExploreRes = 256;
        const string SaveKey = "Y2555.Erkundung";

        public bool BigMapOpen { get; private set; }
        /// <summary>Wird von Fahrzeugen gesetzt: Minimap zoomt beim Fahren heraus.</summary>
        public bool Riding { get; set; }

        Hud hud;
        Material miniMat, bigMat;
        RawImage mini, big;
        RectTransform miniRoot, bigRoot, bigPanel;
        Image arrow, bigArrow;
        Text north;
        Texture2D explored;
        byte[] exploredData;
        float exploreTimer, radius;
        Vector2 bigCenter = new Vector2(0.5f, 0.5f);
        float bigZoom = 1f;
        readonly List<Image> miniIcons = new List<Image>();
        readonly List<Image> bigIcons = new List<Image>();
        CanvasGroup bigGroup;
        bool exploredDirty;

        struct StaticMark { public Vector2 pos; public MarkerKind kind; }
        readonly List<StaticMark> statics = new List<StaticMark>();

        static readonly int CenterId = Shader.PropertyToID("_Center"), ScaleId = Shader.PropertyToID("_Scale"), RotationId = Shader.PropertyToID("_Rotation");

        void Start()
        {
            Instance = this;
            hud = GetComponent<Hud>();
            if (hud == null) hud = Hud.Instance;
            radius = footRadius;
            var lib = GameLibrary.Instance;
            var template = GameLibrary.Material("Karte");
            if (hud == null || template == null || lib == null) { enabled = false; return; }

            explored = new Texture2D(ExploreRes, ExploreRes, TextureFormat.R8, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            exploredData = new byte[ExploreRes * ExploreRes];
            // Jeder Start ist eine neue Landung: Die Karte beginnt verhüllt. (Ein Spielstand, der Karte, Ruf und Freunde
            // gemeinsam sichert, steht als V23 in der Roadmap.) Reste früherer Fassungen werden entfernt.
            if (PlayerPrefs.HasKey(SaveKey)) { PlayerPrefs.DeleteKey(SaveKey); PlayerPrefs.Save(); }
            explored.LoadRawTextureData(exploredData);
            explored.Apply();

            miniMat = new Material(template);
            miniMat.SetTexture("_Explored", explored);
            miniMat.SetFloat("_Circle", 1f);
            miniMat.SetFloat("_Veil", 0f);
            bigMat = new Material(template);
            bigMat.SetTexture("_Explored", explored);
            bigMat.SetFloat("_Circle", 0f);
            bigMat.SetFloat("_Veil", 1f);
            bigMat.SetFloat("_Opacity", 0.97f);

            // Minimap
            miniRoot = hud.MinimapSlot;
            var mgo = new GameObject("Karte", typeof(RectTransform));
            mgo.transform.SetParent(miniRoot, false);
            mgo.transform.SetAsFirstSibling();
            mini = mgo.AddComponent<RawImage>();
            mini.material = miniMat;
            mini.raycastTarget = false;
            var mrt = (RectTransform)mgo.transform;
            mrt.anchorMin = Vector2.zero; mrt.anchorMax = Vector2.one; mrt.offsetMin = new Vector2(2, 2); mrt.offsetMax = new Vector2(-2, -2);

            arrow = Hud.MakeImage(miniRoot, "Spieler", "Pfeil", new Color(1f, 1f, 1f, 0.98f), new Vector2(26, 26));
            north = hud.MakeText(miniRoot, "Nord", 22, new Color(1f, 1f, 1f, 0.9f), TextAnchor.MiddleCenter, true);
            north.text = "N";
            var no = north.gameObject.AddComponent<Outline>();
            no.effectColor = new Color(0, 0, 0, 0.8f);

            // Große Karte
            var bgo = new GameObject("Grosse Karte", typeof(RectTransform));
            bgo.transform.SetParent(hud.Root, false);
            bigRoot = (RectTransform)bgo.transform;
            bigRoot.anchorMin = Vector2.zero; bigRoot.anchorMax = Vector2.one; bigRoot.offsetMin = bigRoot.offsetMax = Vector2.zero;
            bigGroup = bgo.AddComponent<CanvasGroup>();
            bigGroup.alpha = 0f; bigGroup.blocksRaycasts = false;
            var dim = Hud.MakeImage(bigRoot, "Abdunkeln", "Punkt", new Color(0f, 0.01f, 0.02f, 0.72f), Vector2.zero);
            var drt = (RectTransform)dim.transform; drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one; drt.offsetMin = drt.offsetMax = Vector2.zero;
            dim.sprite = null;
            var pgo = new GameObject("Blatt", typeof(RectTransform));
            pgo.transform.SetParent(bigRoot, false);
            bigPanel = (RectTransform)pgo.transform;
            bigPanel.sizeDelta = new Vector2(940, 940);
            big = pgo.AddComponent<RawImage>();
            big.material = bigMat;
            big.raycastTarget = false;
            var frame = Hud.MakeImage(bigPanel, "Rahmen", "Kachel", new Color(0.8f, 0.95f, 0.92f, 0.0f), Vector2.zero);
            bigArrow = Hud.MakeImage(bigPanel, "Spieler", "Pfeil", Color.white, new Vector2(30, 30));
            _ = frame;

            foreach (var f in WorldMap.Factories) statics.Add(new StaticMark { pos = f.pos, kind = MarkerKind.Factory });
            foreach (var o in WorldMap.Outposts) statics.Add(new StaticMark { pos = o.pos, kind = MarkerKind.Outpost });
            foreach (var h in WorldMap.Havens) statics.Add(new StaticMark { pos = h.pos, kind = h.pos == WorldMap.HomeSite ? MarkerKind.Home : MarkerKind.Haven });
            statics.Add(new StaticMark { pos = WorldMap.TitanSite, kind = MarkerKind.Landmark });
            statics.Add(new StaticMark { pos = WorldMap.ElevatorAnchor, kind = MarkerKind.Landmark });
            statics.Add(new StaticMark { pos = WorldMap.FreighterSite, kind = MarkerKind.Landmark });
            statics.Add(new StaticMark { pos = WorldMap.DamSite, kind = MarkerKind.Landmark });
        }

        void OnDestroy()
        {
            Save();
            if (Instance == this) Instance = null;
        }

        void OnApplicationQuit() => Save();

        void Save()
        {
            // bewusst leer: die Erkundung gilt für diese Landung (siehe oben)
            exploredDirty = false;
        }

        public static Vector2 WorldToUV(Vector3 p) => new Vector2((p.x + WorldMap.Half) / WorldMap.Size, (p.z + WorldMap.Half) / WorldMap.Size);

        void Reveal(Vector3 pos, float meters)
        {
            Vector2 uv = WorldToUV(pos);
            int cx = Mathf.RoundToInt(uv.x * ExploreRes), cy = Mathf.RoundToInt(uv.y * ExploreRes);
            float r = meters / WorldMap.Size * ExploreRes;
            int ir = Mathf.CeilToInt(r);
            bool changed = false;
            for (int y = cy - ir; y <= cy + ir; y++)
            for (int x = cx - ir; x <= cx + ir; x++)
            {
                if (x < 0 || y < 0 || x >= ExploreRes || y >= ExploreRes) continue;
                float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                byte v = (byte)(Mathf.Clamp01((r - d) / (r * 0.35f)) * 255f);
                int i = y * ExploreRes + x;
                if (v > exploredData[i]) { exploredData[i] = v; changed = true; }
            }
            if (changed)
            {
                explored.LoadRawTextureData(exploredData);
                explored.Apply(false);
                exploredDirty = true;
            }
        }

        static Color KindColor(MarkerKind k)
        {
            switch (k)
            {
                case MarkerKind.Friend: return new Color(0.3f, 0.7f, 1f);
                case MarkerKind.Enemy: return new Color(1f, 0.2f, 0.12f);
                case MarkerKind.Capsule: return new Color(0.2f, 1f, 1f);
                case MarkerKind.Factory: return new Color(1f, 0.5f, 0.2f);
                case MarkerKind.Haven: return new Color(0.45f, 1f, 0.6f);
                case MarkerKind.Vehicle: return new Color(0.9f, 0.9f, 1f);
                case MarkerKind.Home: return new Color(1f, 0.86f, 0.5f);
                case MarkerKind.Outpost: return new Color(1f, 0.24f, 0.14f);
                default: return new Color(1f, 1f, 1f);
            }
        }

        static string KindSprite(MarkerKind k)
        {
            switch (k)
            {
                case MarkerKind.Friend: return "Punkt";
                case MarkerKind.Enemy: return "Dreieck";
                case MarkerKind.Capsule: return "Raute";
                case MarkerKind.Factory: return "Symbol Fabrik";
                case MarkerKind.Haven: return "Symbol Ort";
                case MarkerKind.Vehicle: return "Quadrat";
                case MarkerKind.Home: return "Symbol Haus";
                case MarkerKind.Outpost: return "Symbol Vorposten";
                default: return "Symbol Ort";
            }
        }

        static float KindSize(MarkerKind k) => k == MarkerKind.Factory ? 26f : (k == MarkerKind.Home ? 24f : k == MarkerKind.Outpost ? 22f : (k == MarkerKind.Landmark || k == MarkerKind.Haven ? 20f : (k == MarkerKind.Friend ? 12f : 14f)));

        Image Icon(List<Image> pool, int index, Transform parent)
        {
            while (pool.Count <= index)
            {
                var img = Hud.MakeImage(parent, "Marke", "Punkt", Color.white, new Vector2(12, 12));
                pool.Add(img);
            }
            return pool[index];
        }

        void LateUpdate()
        {
            if (mini == null || Game.Player == null) return;
            var input = Game.Input;
            Vector3 pos = Game.Player.transform.position;
            float yaw = Game.View != null ? Game.View.Yaw : Game.Player.transform.eulerAngles.y;
            float dt = Time.unscaledDeltaTime;

            exploreTimer -= dt;
            if (exploreTimer <= 0f) { exploreTimer = 0.35f; Reveal(pos, Riding ? 230f : 170f); }

            if (input != null && input.MapPressed) ToggleBig();

            // ---------------- Minimap
            radius = Mathf.Lerp(radius, Riding ? rideRadius : footRadius, 1f - Mathf.Exp(-2.5f * dt));
            Vector2 uv = WorldToUV(pos);
            float rad = yaw * Mathf.Deg2Rad;
            float sn = Mathf.Sin(rad), cs = Mathf.Cos(rad);
            miniMat.SetVector(CenterId, uv);
            float span = radius * 2f / WorldMap.Size;
            miniMat.SetVector(ScaleId, new Vector2(span, span));
            miniMat.SetVector(RotationId, new Vector4(-sn, cs, 0, 0));

            float px = miniRoot.rect.width * 0.5f - 2f;
            float scale = px / radius;
            int n = 0;
            void Place(Vector2 world, MarkerKind kind, bool clamp)
            {
                Vector2 d = new Vector2(world.x - pos.x, world.y - pos.z);
                Vector2 local = new Vector2(d.x * cs - d.y * sn, d.x * sn + d.y * cs) * scale;
                float len = local.magnitude;
                if (len > px - 8f)
                {
                    if (!clamp) return;
                    local = local / len * (px - 8f);
                }
                var img = Icon(miniIcons, n++, miniRoot);
                img.enabled = true;
                img.sprite = GameLibrary.Sprite(KindSprite(kind));
                Color c = KindColor(kind);
                img.color = len > px - 8f ? new Color(c.r, c.g, c.b, 0.6f) : c;
                float size = KindSize(kind);
                img.rectTransform.sizeDelta = new Vector2(size, size);
                img.rectTransform.anchoredPosition = local;
            }
            // Fabriken und Wahrzeichen bleiben am Rand stehen; Vorposten nur die im Umkreis eines Fußmarschs – sonst wäre der Rand voller Zeichen
            foreach (var s in statics)
                Place(s.pos, s.kind, s.kind == MarkerKind.Factory || s.kind == MarkerKind.Landmark
                    || (s.kind == MarkerKind.Outpost && (s.pos - new Vector2(pos.x, pos.z)).sqrMagnitude < 950f * 950f));
            for (int i = 0; i < MapMarker.All.Count; i++)
            {
                var m = MapMarker.All[i];
                if (m == null || !m.Shown) continue;
                Place(new Vector2(m.transform.position.x, m.transform.position.z), m.kind, m.clampToEdge);
            }
            for (int i = n; i < miniIcons.Count; i++) miniIcons[i].enabled = false;
            arrow.transform.SetAsLastSibling();
            // Nordmarke auf dem Rand
            Vector2 northDir = new Vector2(-sn, cs);
            north.rectTransform.anchoredPosition = northDir * (px + 16f);

            // ---------------- Große Karte
            bigGroup.alpha = Mathf.MoveTowards(bigGroup.alpha, BigMapOpen ? 1f : 0f, dt * 6f);
            if (BigMapOpen || bigGroup.alpha > 0.01f)
            {
                var mouse = Mouse.current;
                if (BigMapOpen && mouse != null)
                {
                    float scroll = mouse.scroll.ReadValue().y;
                    if (Mathf.Abs(scroll) > 0.01f) bigZoom = Mathf.Clamp(bigZoom * (scroll > 0f ? 1.15f : 1f / 1.15f), 1f, 8f);
                    if (mouse.leftButton.isPressed)
                    {
                        Vector2 delta = mouse.delta.ReadValue();
                        float uvPerPx = 1f / bigZoom / (bigPanel.rect.width * hud.Root.lossyScale.x);
                        bigCenter -= delta * uvPerPx;
                    }
                }
                var kb = Keyboard.current;
                if (BigMapOpen && kb != null)
                {
                    Vector2 pan = new Vector2((kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0), (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0));
                    bigCenter += pan * dt * 0.35f / bigZoom;
                }
                float half = 0.5f / bigZoom;
                bigCenter.x = Mathf.Clamp(bigCenter.x, half, 1f - half);
                bigCenter.y = Mathf.Clamp(bigCenter.y, half, 1f - half);
                bigMat.SetVector(CenterId, bigCenter);
                bigMat.SetVector(ScaleId, new Vector2(1f / bigZoom, 1f / bigZoom));
                bigMat.SetVector(RotationId, new Vector4(0, 1, 0, 0));

                float size = bigPanel.rect.width;
                int bn = 0;
                void PlaceBig(Vector2 world, MarkerKind kind, bool needExplored)
                {
                    Vector2 muv = new Vector2((world.x + WorldMap.Half) / WorldMap.Size, (world.y + WorldMap.Half) / WorldMap.Size);
                    if (needExplored)
                    {
                        int ex = Mathf.Clamp((int)(muv.x * ExploreRes), 0, ExploreRes - 1), ey = Mathf.Clamp((int)(muv.y * ExploreRes), 0, ExploreRes - 1);
                        if (exploredData[ey * ExploreRes + ex] < 90) return;
                    }
                    Vector2 local = (muv - bigCenter) * bigZoom * size;
                    if (Mathf.Abs(local.x) > size * 0.5f - 10f || Mathf.Abs(local.y) > size * 0.5f - 10f) return;
                    var img = Icon(bigIcons, bn++, bigPanel);
                    img.enabled = true;
                    img.sprite = GameLibrary.Sprite(KindSprite(kind));
                    img.color = KindColor(kind);
                    float s = KindSize(kind) * 1.25f;
                    img.rectTransform.sizeDelta = new Vector2(s, s);
                    img.rectTransform.anchoredPosition = local;
                }
                // Vorposten im Umkreis eines Fußmarschs kennt man, auch ohne dort gewesen zu sein (man hört und sieht sie nachts leuchten)
                foreach (var s in statics)
                    PlaceBig(s.pos, s.kind, !(s.kind == MarkerKind.Outpost && (s.pos - new Vector2(pos.x, pos.z)).sqrMagnitude < 950f * 950f));
                for (int i = 0; i < MapMarker.All.Count; i++)
                {
                    var m = MapMarker.All[i];
                    if (m == null || !m.Shown) continue;
                    PlaceBig(new Vector2(m.transform.position.x, m.transform.position.z), m.kind, false);
                }
                for (int i = bn; i < bigIcons.Count; i++) bigIcons[i].enabled = false;
                Vector2 pl = (uv - bigCenter) * bigZoom * size;
                bigArrow.enabled = Mathf.Abs(pl.x) < size * 0.5f && Mathf.Abs(pl.y) < size * 0.5f;
                bigArrow.rectTransform.anchoredPosition = pl;
                bigArrow.rectTransform.localRotation = Quaternion.Euler(0, 0, -yaw);
                bigArrow.transform.SetAsLastSibling();
            }
        }

        public void ToggleBig()
        {
            BigMapOpen = !BigMapOpen;
            if (BigMapOpen && Game.Player != null)
            {
                bigCenter = WorldToUV(Game.Player.transform.position);
                bigZoom = 2.2f;
            }
            if (Game.Input != null) Game.Input.Enabled = !BigMapOpen;
            if (GameDirector.Instance != null) GameDirector.Instance.FreeCursor(BigMapOpen);
            if (!BigMapOpen) Save();
        }
    }
}
