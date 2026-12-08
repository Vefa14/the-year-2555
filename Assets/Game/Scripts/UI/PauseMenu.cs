using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Y2555.Core;
using Y2555.World;

namespace Y2555.UI
{
    /// <summary>
    /// Pause (Esc): Das Bild dunkelt ab, zwei Einträge – weiterspielen oder das Spiel verlassen.
    /// Das einzige Menü des Spiels. Bedienung mit Maus oder Pfeiltasten und Eingabe.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        static readonly string[] Entries = { "WEITER", "BEENDEN" };

        Canvas canvas;
        CanvasGroup group;
        Text[] labels;
        Image[] marks;
        int selected;
        float shown;
        GameDirector director;

        void Start()
        {
            director = GameDirector.Instance;
            var hud = Hud.Instance;
            var go = new GameObject("Pause", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.6f;
            group = go.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            var dim = Hud.MakeImage(go.transform, "Abdunkelung", null, new Color(0.02f, 0.03f, 0.04f, 0.72f), Vector2.zero);
            var drt = (RectTransform)dim.transform;
            drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one; drt.offsetMin = drt.offsetMax = Vector2.zero;

            Font bold = hud != null ? hud.FontBold : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Font regular = hud != null ? hud.Font : bold;
            var title = Label(go.transform, "Titel", bold, 78, new Color(0.9f, 0.96f, 0.95f, 1f), "THE YEAR 2555");
            Put(title, new Vector2(0.5f, 0.5f), new Vector2(0, 150f));
            var line = Hud.MakeImage(go.transform, "Linie", null, new Color(0.2f, 0.95f, 1f, 0.8f), new Vector2(420f, 2f));
            Put(line, new Vector2(0.5f, 0.5f), new Vector2(0, 92f));

            labels = new Text[Entries.Length];
            marks = new Image[Entries.Length];
            for (int i = 0; i < Entries.Length; i++)
            {
                labels[i] = Label(go.transform, Entries[i], regular, 40, Color.white, Entries[i]);
                Put(labels[i], new Vector2(0.5f, 0.5f), new Vector2(0, 10f - i * 68f));
                ((RectTransform)labels[i].transform).sizeDelta = new Vector2(360f, 56f);
                marks[i] = Hud.MakeImage(go.transform, "Marke " + i, null, new Color(0.2f, 0.95f, 1f, 1f), new Vector2(10f, 10f));
                Put(marks[i], new Vector2(0.5f, 0.5f), new Vector2(-150f, 10f - i * 68f));
                marks[i].transform.localRotation = Quaternion.Euler(0, 0, 45f);
            }
            canvas.enabled = false;
        }

        static Text Label(Transform parent, string name, Font font, int size, Color color, string text)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.color = color; t.text = text;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        static void Put(Component c, Vector2 anchor, Vector2 pos)
        {
            var rt = (RectTransform)c.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
        }

        void Update()
        {
            if (director == null) { director = GameDirector.Instance; if (director == null) return; }
            bool paused = director.Paused;
            shown = Mathf.MoveTowards(shown, paused ? 1f : 0f, Time.unscaledDeltaTime * 7f);
            if (canvas.enabled != shown > 0.001f) canvas.enabled = shown > 0.001f;
            group.alpha = shown;
            if (!paused) { selected = 0; return; }

            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb != null)
            {
                if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) selected = (selected + 1) % Entries.Length;
                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) selected = (selected + Entries.Length - 1) % Entries.Length;
            }
            bool click = false;
            if (mouse != null)
            {
                Vector2 mp = mouse.position.ReadValue();
                for (int i = 0; i < labels.Length; i++)
                {
                    if (!RectTransformUtility.RectangleContainsScreenPoint((RectTransform)labels[i].transform, mp, null)) continue;
                    if (mouse.delta.ReadValue().sqrMagnitude > 0.01f || mouse.leftButton.wasPressedThisFrame) selected = i;
                    if (mouse.leftButton.wasPressedThisFrame) click = true;
                }
            }
            for (int i = 0; i < labels.Length; i++)
            {
                bool on = i == selected;
                labels[i].color = on ? new Color(0.92f, 1f, 1f, 1f) : new Color(0.6f, 0.66f, 0.68f, 0.9f);
                marks[i].enabled = on;
            }
            bool confirm = click || (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame));
            if (!confirm) return;
            if (selected == 0) director.SetPaused(false);
            else
            {
                Application.Quit();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
            }
        }
    }
}
