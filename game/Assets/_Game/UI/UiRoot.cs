using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace GD.UI
{
    /// <summary>A screen's canvas, scaled to the GUI unit (a Full HD screen is 960 × 540 units, Pixel): Constant Pixel Size with the whole number of
    /// <see cref="Pixel.Scale"/>, kept right when the window changes. Everything of the kit is placed inside <see cref="Art"/>, a rect whose
    /// top-left corner is the screen's and whose size is a whole number of art pixels (<see cref="Width"/> × <see cref="Height"/>), so
    /// nothing lands between two real pixels. <see cref="Big"/> = a phone: the screen builds larger parts and size-2 text.
    /// On a phone build <see cref="Art"/> keeps in from the edges by the <see cref="SafeInset"/> (a rounded corner, a notch, the gesture bar), so keys, bars and text sit in the safe area
    /// and <see cref="Width"/> × <see cref="Height"/> are the safe part; on web and desktop it is the whole screen. <see cref="Full"/> is always the whole screen (the same top-left corner, <see cref="FullWidth"/> × <see cref="FullHeight"/>):
    /// what is drawn on the world (marks that follow a ship or a rock, a dimmed backdrop) goes there, so it lands on the same pixel with or without an inset.</summary>
    public sealed class UiRoot : MonoBehaviour
    {
        public Canvas Canvas { get; private set; }
        public RectTransform Art { get; private set; }
        /// <summary>The whole screen, under <see cref="Art"/> in the draw order; see the class summary.</summary>
        public RectTransform Full { get; private set; }
        /// <summary>Real pixels per art pixel: the whole-number <see cref="Pixel.Scale"/> times the GUI's factor (<see cref="UiScale"/>); held back where the layout would not fit.</summary>
        public float Scale { get; private set; } = 1f;
        /// <summary>The size of <see cref="Art"/> (the safe area) in art pixels.</summary>
        public int Width { get; private set; }
        public int Height { get; private set; }
        /// <summary>The size of <see cref="Full"/> (the whole screen) in art pixels.</summary>
        public int FullWidth { get; private set; }
        public int FullHeight { get; private set; }
        /// <summary>How far <see cref="Art"/> keeps in from each edge of the screen, in art pixels (rounded up: never into the unsafe part).</summary>
        public int InsetLeft { get; private set; }
        /// <summary>True when a cut-out (a camera) lies in the top left corner itself, where the HUD's block would stand if it left the safe area.</summary>
        public bool CornerCut { get; private set; }
        public int InsetTop { get; private set; }
        public int InsetRight { get; private set; }
        public int InsetBottom { get; private set; }
        public bool Big { get; private set; }

        /// <summary>The screen changed shape: parts that sit away from a corner place themselves again.</summary>
        public event Action Resized;

        /// <summary>The smallest stage (units) this canvas is laid out for; the GUI grows no further than it still fits. Nothing: the HUD's (<see cref="UiScale.HudLeast"/>).</summary>
        public (int w, int h)? Least
        {
            get => least;
            set { if (value == least) return; least = value; Again(); }
        }

        /// <summary>Always drawn at 100%, whatever UI scale the player tries (the question whether to keep it).</summary>
        public bool Fixed
        {
            get => atNormal;
            set { if (value == atNormal) return; atNormal = value; Again(); }
        }

        /// <summary>The scale the HUD has on this screen: a menu may be smaller (<see cref="Least"/>), so a place on it is this much another number of the HUD's units.</summary>
        public float HudScale => shownW < 0 ? Scale : Fit(UiScale.Percent, null);

        float Fit(int percent, (int w, int h)? room)
        {
            var scale = UiScale.Of(shownW, shownH, shownBig, percent, room);
            if (shownInset.IsNone) return scale;
            var need = room ?? UiScale.HudLeast(shownBig);   // the layout must fit into the safe part
            return Mathf.Min(scale, (shownW - shownInset.Left - shownInset.Right) / (float)need.w, (shownH - shownInset.Top - shownInset.Bottom) / (float)need.h);
        }

        /// <summary>The same screen, sized again at once.</summary>
        void Again()
        {
            if (shownW < 0) return;
            shownScale = -1;
            Apply(shownW, shownH, shownBig, shownInset);
        }

        (int w, int h)? least;
        bool atNormal;
        CanvasScaler scaler;
        bool manual;
        int shownW = -1, shownH = -1, shownScale = -1;
        bool shownBig;
        SafeInset shownInset;

        /// <summary>A new canvas. With a camera it draws through it (pictures made by the editor, <see cref="Apply"/> sets the size by hand); without, it covers the screen.</summary>
        public static UiRoot Create(string name, int sortingOrder, Transform parent = null, Camera camera = null)
        {
            var go = new GameObject(name);
            if (parent) go.transform.SetParent(parent, false);
            var root = go.AddComponent<UiRoot>();
            root.Canvas = go.AddComponent<Canvas>();
            root.Canvas.renderMode = camera ? RenderMode.ScreenSpaceCamera : RenderMode.ScreenSpaceOverlay;
            root.Canvas.worldCamera = camera;
            root.Canvas.sortingOrder = sortingOrder;
            root.scaler = go.AddComponent<CanvasScaler>();
            root.scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            root.scaler.referencePixelsPerUnit = 100f;   // the sprites are 100 per unit: a texel is an art pixel
            go.AddComponent<GraphicRaycaster>();
            root.Full = Kit.Rect("Full", go.transform, 0, 0, 0, 0);
            root.Art = Kit.Rect("Art", go.transform, 0, 0, 0, 0);
            root.manual = camera != null;
            if (!camera) root.ApplyScreen();
            return root;
        }

        /// <summary>Draws this canvas through a camera, sized by hand with <see cref="Apply"/> (the editor's pictures: an overlay canvas is not in a camera's picture).</summary>
        public void DrawThrough(Camera camera)
        {
            Canvas.renderMode = RenderMode.ScreenSpaceCamera;
            Canvas.worldCamera = camera;
            Canvas.planeDistance = camera.nearClipPlane + 0.5f;
            manual = true;
        }

        void Update()
        {
            if (!manual) ApplyScreen();   // every frame: a turn from landscape left to right moves the safe area
        }

        void ApplyScreen() =>
            Apply(Screen.width, Screen.height, Pixel.IsBig(Screen.width, Screen.height, Screen.dpi, Application.isMobilePlatform), SafeInset.Now(Screen.width, Screen.height));

        /// <summary>Sets the screen size in real pixels, whether it is a phone and how far to keep in from the edges (none: the whole screen).</summary>
        public void Apply(int screenW, int screenH, bool big, SafeInset inset = default)
        {
            if (screenW == shownW && screenH == shownH && big == shownBig && shownScale == UiScale.Version && inset.Equals(shownInset)) return;
            shownW = screenW; shownH = screenH; shownBig = big; shownScale = UiScale.Version; shownInset = inset;
            Scale = Fit(Fixed ? UiScale.Normal : UiScale.Percent, Least);
            Big = big;
            scaler.scaleFactor = Scale;
            Canvas.scaleFactor = Scale;
            FullWidth = (int)(screenW / Scale); FullHeight = (int)(screenH / Scale);
            Full.sizeDelta = new Vector2(FullWidth, FullHeight);
            CornerCut = inset.CornerCut;
            InsetLeft = Mathf.CeilToInt(inset.Left / Scale); InsetTop = Mathf.CeilToInt(inset.Top / Scale);
            InsetRight = Mathf.CeilToInt(inset.Right / Scale); InsetBottom = Mathf.CeilToInt(inset.Bottom / Scale);
            Width = Mathf.Max(1, FullWidth - InsetLeft - InsetRight); Height = Mathf.Max(1, FullHeight - InsetTop - InsetBottom);
            Art.sizeDelta = new Vector2(Width, Height);
            Art.anchoredPosition = new Vector2(InsetLeft, -InsetTop);
            Resized?.Invoke();
        }

        /// <summary>A place on <see cref="Art"/> (units from its top left corner) as shares of the whole screen from its lower left corner, as a camera counts them.</summary>
        public Rect Share(Rect on)
        {
            float w = Mathf.Max(1, shownW) / Scale, h = Mathf.Max(1, shownH) / Scale;
            return new Rect((InsetLeft + on.x) / w, 1f - (InsetTop + on.yMax) / h, on.width / w, on.height / h);
        }

        /// <summary>The Input System's UI module: one EventSystem for mouse, touch and pen, with the default actions made in code.</summary>
        public static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>()) return;
            var go = new GameObject("EventSystem");
            DontDestroyOnLoad(go); // the menu and the viewer scene share it
            var es = go.AddComponent<EventSystem>();
            es.pixelDragThreshold = 4;
            go.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }
    }
}
