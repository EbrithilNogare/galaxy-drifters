using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Events;
using UnityEngine.UI;

namespace GD.DebugMenu
{
    /// <summary>Plain uGUI built from code, sized in art pixels (docs/design-system.md). Stand-in until the UI kit (task ui-kit) exists.</summary>
    public static class DebugUi
    {
        public static readonly Color Text = PixelFrames.Hex("#c9d2e2"), White = PixelFrames.Hex("#e9eef7"), Accent = PixelFrames.Hex("#ffd9a8"), Title = PixelFrames.Hex("#ffe09a");
        public const int FontSize = 8;   // art pixels
        public const int Touch = 24;     // art pixels of a button's height: 2 real pixels each at the least, so 48 px, above the 44 px of a finger
        static Font font;

        public static Canvas NewCanvas(string name, int order)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            go.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            go.AddComponent<GraphicRaycaster>();
            go.AddComponent<ArtScale>();
            return canvas;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        public static void Stretch(RectTransform rt, float inset = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
        }

        public static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 size, Vector2 offset)
        {
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot; rt.sizeDelta = size; rt.anchoredPosition = offset;
        }

        public static Text Label(Transform parent, string text, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, int size = FontSize)
        {
            font ??= Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var t = Rect("Label", parent).gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.color = color; t.alignment = anchor; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.text = text.ToUpperInvariant(); // always capitals (docs/design-system.md)
            return t;
        }

        public static Image Panel(Transform parent, string name)
        {
            var img = Rect(name, parent).gameObject.AddComponent<Image>();
            img.sprite = PixelFrames.Box(); img.type = Image.Type.Sliced;
            return img;
        }

        /// <summary>A hexagon plate with a label; w × Touch art pixels unless h is given.</summary>
        public static Button Plate(Transform parent, string label, int w, UnityAction click, int h = Touch)
        {
            var img = Rect(label, parent).gameObject.AddComponent<Image>();
            img.sprite = PixelFrames.Plate(w, h); img.type = Image.Type.Sliced;
            var button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            button.colors = new ColorBlock
            {
                normalColor = Color.white, highlightedColor = new Color(1.18f, 1.18f, 1.18f), pressedColor = new Color(0.7f, 0.7f, 0.7f),
                selectedColor = Color.white, disabledColor = new Color(1, 1, 1, 0.4f), colorMultiplier = 1, fadeDuration = 0.05f,
            };
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(click);
            var le = img.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = w; le.preferredHeight = h;
            var text = Label(img.transform, label, Text);
            Stretch(text.rectTransform);
            return button;
        }

        /// <summary>The Input System's UI module: one EventSystem for mouse, touch and pen, with the default actions made in code.</summary>
        public static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>()) return;
            var go = new GameObject("EventSystem");
            Object.DontDestroyOnLoad(go); // the menu and the viewer scene share it
            var es = go.AddComponent<EventSystem>();
            es.pixelDragThreshold = 4;
            go.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }
    }

    /// <summary>One art pixel = a whole number of real pixels (2 on Full HD), and enough of them that a 24-pixel button is at least 44 CSS pixels tall.</summary>
    public sealed class ArtScale : MonoBehaviour
    {
        const float MinTouch = 44f;
        CanvasScaler scaler;
        int height;

        void OnEnable() { scaler = GetComponent<CanvasScaler>(); height = -1; }

        void Update()
        {
            if (Screen.height == height) return;
            height = Screen.height;
            var dpr = Mathf.Max(1f, Screen.dpi / 96f);                       // device pixels per CSS pixel: 3 on a phone, 1 on a desktop (the web reports 96 dpi × ratio)
            var finger = Mathf.CeilToInt(MinTouch * dpr / DebugUi.Touch);    // the smallest whole scale that keeps a button at least 44 CSS pixels tall
            scaler.scaleFactor = Mathf.Max(finger, Mathf.RoundToInt(height / 540f));
        }
    }
}
