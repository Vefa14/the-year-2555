using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Y2555.Core;
using Y2555.Interaction;
using Y2555.Player;
using Y2555.Weapons;

namespace Y2555.UI
{
    /// <summary>
    /// Das gesamte HUD: Lebensring, Munition, Besänftigen-Anzeige, Interaktionssymbol, kurze Robotersätze.
    /// Wird vollständig im Code aufgebaut. Kein Text erklärt etwas.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        public static Hud Instance { get; private set; }

        public PlayerHealth health;
        public PlayerArsenal arsenal;
        public Interactor interactor;

        Canvas canvas;
        RectTransform root;
        Image healthRing, healthBack, crosshair, vignette, blackout, interactIcon, appeaseFill, appeaseBack, appeaseIcon;
        Text ammoText, reserveText, appeaseText, appeaseKey;
        CanvasGroup ammoGroup, appeaseGroup, hudGroup;
        float ammoAlpha, appeaseAlpha, interactAlpha, hudAlpha = 1f;
        Vector3 interactWorld;

        /// <summary>Wo der Minimap-Kreis sitzt (unten links) – die Minimap hängt sich hier ein.</summary>
        public RectTransform MinimapSlot { get; private set; }
        public RectTransform Root => root;
        public Font Font { get; private set; }
        public Font FontBold { get; private set; }

        class Speech { public Transform speaker; public Text text; public CanvasGroup group; public float age, life; public string full; }
        readonly List<Speech> speeches = new List<Speech>();

        bool appeaseVisible; float appeaseChance, appeaseProgress;
        public bool Hidden { get; set; }

        void Awake()
        {
            Instance = this;
            var lib = GameLibrary.Instance;
            Font = lib != null && lib.font != null ? lib.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            FontBold = lib != null && lib.fontBold != null ? lib.fontBold : Font;
            Build();
            GameEvents.Spoken += OnSpoken;
        }

        void OnDestroy()
        {
            GameEvents.Spoken -= OnSpoken;
            if (Instance == this) Instance = null;
        }

        // ------------------------------------------------------------------ Aufbau

        public static Image MakeImage(Transform parent, string name, string sprite, Color color, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = string.IsNullOrEmpty(sprite) ? null : GameLibrary.Sprite(sprite);
            img.color = color;
            img.raycastTarget = false;
            ((RectTransform)go.transform).sizeDelta = size;
            return img;
        }

        public Text MakeText(Transform parent, string name, int size, Color color, TextAnchor anchor, bool bold = false)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = bold ? FontBold : Font;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        static void Place(Component c, Vector2 anchor, Vector2 pos)
        {
            var rt = (RectTransform)c.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
        }

        void Build()
        {
            var cgo = new GameObject("HUD", typeof(RectTransform));
            cgo.transform.SetParent(transform, false);
            canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.6f;
            root = (RectTransform)cgo.transform;

            vignette = MakeImage(root, "Schaden", "Vignette", new Color(0.85f, 0.05f, 0.02f, 0f), Vector2.zero);
            Stretch(vignette);

            var hud = new GameObject("Anzeigen", typeof(RectTransform));
            hud.transform.SetParent(root, false);
            Stretch(hud.transform);
            hudGroup = hud.AddComponent<CanvasGroup>();
            hudGroup.blocksRaycasts = false;

            // Minimap-Platz mit Lebensring
            var slot = new GameObject("Minimap", typeof(RectTransform));
            slot.transform.SetParent(hud.transform, false);
            MinimapSlot = (RectTransform)slot.transform;
            MinimapSlot.sizeDelta = new Vector2(236, 236);
            Place(MinimapSlot, new Vector2(0, 0), new Vector2(158, 158));
            healthBack = MakeImage(MinimapSlot, "Leben Grund", "Ring", new Color(0f, 0f, 0f, 0.45f), new Vector2(262, 262));
            Place(healthBack, new Vector2(0.5f, 0.5f), Vector2.zero);
            healthRing = MakeImage(MinimapSlot, "Leben", "Ring", new Color(0.86f, 0.95f, 0.92f, 0.95f), new Vector2(262, 262));
            Place(healthRing, new Vector2(0.5f, 0.5f), Vector2.zero);
            healthRing.type = Image.Type.Filled;
            healthRing.fillMethod = Image.FillMethod.Radial360;
            healthRing.fillOrigin = (int)Image.Origin360.Bottom;
            healthRing.fillClockwise = true;

            // Munition
            var ammo = new GameObject("Munition", typeof(RectTransform));
            ammo.transform.SetParent(hud.transform, false);
            Place(ammo.transform, new Vector2(1, 0), new Vector2(-150, 92));
            ammoGroup = ammo.AddComponent<CanvasGroup>();
            ammoText = MakeText(ammo.transform, "Magazin", 58, new Color(0.93f, 0.97f, 0.95f, 0.96f), TextAnchor.MiddleRight, true);
            Place(ammoText, new Vector2(0.5f, 0.5f), new Vector2(-12, 0));
            ((RectTransform)ammoText.transform).pivot = new Vector2(1f, 0.5f);
            reserveText = MakeText(ammo.transform, "Vorrat", 26, new Color(0.93f, 0.97f, 0.95f, 0.55f), TextAnchor.MiddleLeft);
            Place(reserveText, new Vector2(0.5f, 0.5f), new Vector2(10, -10));
            ((RectTransform)reserveText.transform).pivot = new Vector2(0f, 0.5f);
            var bar = MakeImage(ammo.transform, "Strich", "Punkt", new Color(0.3f, 0.95f, 1f, 0.85f), new Vector2(3, 46));
            Place(bar, new Vector2(0.5f, 0.5f), new Vector2(-2, -2));

            crosshair = MakeImage(hud.transform, "Zielpunkt", "Punkt", new Color(1f, 1f, 1f, 0.8f), new Vector2(5, 5));
            Place(crosshair, new Vector2(0.5f, 0.5f), Vector2.zero);

            // Besänftigen
            var ap = new GameObject("Besaenftigen", typeof(RectTransform));
            ap.transform.SetParent(hud.transform, false);
            Place(ap.transform, new Vector2(0.5f, 0), new Vector2(0, 150));
            appeaseGroup = ap.AddComponent<CanvasGroup>();
            appeaseBack = MakeImage(ap.transform, "Grund", "Pille", new Color(0.02f, 0.05f, 0.06f, 0.62f), new Vector2(360, 58));
            appeaseBack.type = Image.Type.Sliced;
            appeaseFill = MakeImage(ap.transform, "Fortschritt", "Pille", new Color(0.25f, 0.95f, 0.8f, 0.5f), new Vector2(360, 58));
            appeaseFill.type = Image.Type.Filled;
            appeaseFill.fillMethod = Image.FillMethod.Horizontal;
            appeaseIcon = MakeImage(ap.transform, "Symbol", "Symbol Haende", new Color(0.8f, 1f, 0.95f, 1f), new Vector2(38, 38));
            Place(appeaseIcon, new Vector2(0.5f, 0.5f), new Vector2(-146, 0));
            appeaseKey = MakeText(ap.transform, "Taste", 26, new Color(0.02f, 0.06f, 0.07f, 1f), TextAnchor.MiddleCenter, true);
            var keyBack = MakeImage(ap.transform, "Tastenfeld", "Kachel", new Color(0.85f, 1f, 0.96f, 0.95f), new Vector2(34, 34));
            Place(keyBack, new Vector2(0.5f, 0.5f), new Vector2(-100, 0));
            appeaseKey.transform.SetParent(keyBack.transform, false);
            Place(appeaseKey, new Vector2(0.5f, 0.5f), new Vector2(0, 1));
            appeaseKey.text = "B";
            // keine Tastenhinweise im Bild: Symbol und Chance genügen
            keyBack.gameObject.SetActive(false);
            appeaseText = MakeText(ap.transform, "Text", 26, new Color(0.9f, 1f, 0.97f, 1f), TextAnchor.MiddleLeft);
            Place(appeaseText, new Vector2(0.5f, 0.5f), new Vector2(-112, 0));
            ((RectTransform)appeaseText.transform).pivot = new Vector2(0, 0.5f);
            appeaseGroup.alpha = 0f;

            interactIcon = MakeImage(root, "Interaktion", "Symbol Hand", new Color(1f, 1f, 1f, 0f), new Vector2(46, 46));

            blackout = MakeImage(root, "Blende", "Punkt", new Color(0, 0, 0, 0), Vector2.zero);
            Stretch(blackout);
            blackout.sprite = null;        // Vollbild-Abblende: ohne Punktbild, sonst steht ein dunkler Fleck in der Bildmitte
        }

        static void Stretch(Component c)
        {
            var rt = (RectTransform)c.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        // ------------------------------------------------------------------ Schnittstellen

        public void SetAppease(bool visible, float chance, float progress)
        {
            appeaseVisible = visible; appeaseChance = chance; appeaseProgress = progress;
        }

        void OnSpoken(Transform speaker, string text)
        {
            var t = MakeText(root, "Satz", 30, new Color(0.92f, 1f, 0.97f, 1f), TextAnchor.MiddleCenter, true);
            var outline = t.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0, 0, 0, 0.7f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            var g = t.gameObject.AddComponent<CanvasGroup>();
            speeches.Add(new Speech { speaker = speaker, text = t, group = g, full = text, life = 2.2f + text.Length * 0.07f });
        }

        bool ToScreen(Vector3 world, out Vector2 local)
        {
            local = default;
            var cam = Game.View != null ? Game.View.Camera : Camera.main;
            if (cam == null) return false;
            Vector3 sp = cam.WorldToScreenPoint(world);
            if (sp.z < 0.1f) return false;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sp, null, out local);
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            hudAlpha = Mathf.MoveTowards(hudAlpha, Hidden ? 0f : 1f, dt * 2.5f);
            hudGroup.alpha = hudAlpha;

            if (health != null)
            {
                float f = Mathf.Clamp01(health.Health / health.maxHealth);
                healthRing.fillAmount = f;
                healthRing.color = Color.Lerp(new Color(1f, 0.22f, 0.12f, 0.95f), new Color(0.86f, 0.95f, 0.92f, 0.9f), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.6f, f)));
                float low = 1f - Mathf.InverseLerp(0.15f, 0.5f, f);
                vignette.color = new Color(0.85f, 0.05f, 0.02f, Mathf.Clamp01(health.HurtFlash * 0.75f + low * 0.35f * (0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 5f))));
                blackout.color = new Color(0, 0, 0, health.Blackout);
            }

            if (arsenal != null)
            {
                bool show = arsenal.Drawn && !arsenal.Suppressed;
                ammoAlpha = Mathf.MoveTowards(ammoAlpha, show ? 1f : 0f, dt * 4f);
                ammoGroup.alpha = ammoAlpha;
                ammoText.text = arsenal.Ammo.ToString();
                reserveText.text = arsenal.Reserve.ToString();
                ammoText.color = arsenal.Ammo <= 6 ? new Color(1f, 0.35f, 0.2f, 0.96f) : new Color(0.93f, 0.97f, 0.95f, 0.96f);
                crosshair.color = new Color(1, 1, 1, ammoAlpha * (arsenal.Aiming ? 0.25f : 0.8f));
            }

            appeaseAlpha = Mathf.MoveTowards(appeaseAlpha, appeaseVisible ? 1f : 0f, dt * 5f);
            appeaseGroup.alpha = appeaseAlpha;
            if (appeaseAlpha > 0.01f)
            {
                appeaseText.text = "Besänftigen   " + Mathf.RoundToInt(appeaseChance * 100f) + " %";
                appeaseFill.fillAmount = appeaseProgress;
                Color c = Color.Lerp(new Color(1f, 0.35f, 0.2f), new Color(0.3f, 1f, 0.75f), Mathf.InverseLerp(0.1f, 0.7f, appeaseChance));
                appeaseFill.color = new Color(c.r, c.g, c.b, 0.5f);
                appeaseIcon.color = c;
            }

            // Interaktionssymbol schwebt am Gegenstand
            IInteractable cur = interactor != null ? interactor.Current : null;
            if (cur is Object gone && gone == null) cur = null;
            if (cur != null)
            {
                interactWorld = cur.IconPosition;
                var sp = GameLibrary.Sprite("Symbol " + cur.Icon);
                if (sp != null) interactIcon.sprite = sp;
            }
            interactAlpha = Mathf.MoveTowards(interactAlpha, cur != null ? 1f : 0f, dt * 6f);
            if (interactAlpha > 0.01f && ToScreen(interactWorld, out var ip))
            {
                ((RectTransform)interactIcon.transform).anchoredPosition = ip;
                float pulse = 1f + 0.06f * Mathf.Sin(Time.unscaledTime * 4f);
                interactIcon.transform.localScale = Vector3.one * pulse * Mathf.Lerp(0.6f, 1f, interactAlpha);
                interactIcon.color = new Color(1, 1, 1, interactAlpha * 0.95f * hudAlpha);
            }
            else interactIcon.color = new Color(1, 1, 1, 0);

            // Robotersätze
            for (int i = speeches.Count - 1; i >= 0; i--)
            {
                var s = speeches[i];
                s.age += Time.deltaTime;
                if (s.age > s.life || s.speaker == null)
                {
                    Destroy(s.text.gameObject);
                    speeches.RemoveAt(i);
                    continue;
                }
                int chars = Mathf.Clamp(Mathf.FloorToInt(s.age * 26f), 0, s.full.Length);
                s.text.text = s.full.Substring(0, chars);
                s.group.alpha = Mathf.Clamp01((s.life - s.age) * 2.5f);
                if (ToScreen(s.speaker.position, out var p))
                {
                    ((RectTransform)s.text.transform).anchoredPosition = p + new Vector2(0, 54);
                    s.text.enabled = true;
                }
                else s.text.enabled = false;
            }
        }
    }
}
