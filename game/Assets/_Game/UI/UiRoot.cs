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
    /// nothing lands between two real pixels. <see cref="Big"/> = a phone: the screen builds larger parts and size-2 text.</summary>
    public sealed class UiRoot : MonoBehaviour
    {
        public Canvas Canvas { get; private set; }
        public RectTransform Art { get; private set; }
        /// <summary>Real pixels per art pixel: the whole-number <see cref="Pixel.Scale"/> times the GUI's factor (<see cref="UiScale"/>); a whole number except on a desktop made smaller.</summary>
        public float Scale { get; private set; } = 1f;
        public int Width { get; private set; }
        public int Height { get; private set; }
        public bool Big { get; private set; }

        /// <summary>The screen changed shape: parts that sit away from a corner place themselves again.</summary>
        public event Action Resized;

        CanvasScaler scaler;
        bool manual;
        int shownW = -1, shownH = -1, shownScale = -1;
        bool shownBig;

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
            root.Art = Kit.Rect("Art", go.transform, 0, 0, 0, 0);
            root.manual = camera != null;
            if (!camera) root.Apply(Screen.width, Screen.height, Pixel.IsBig(Screen.width, Screen.height, Screen.dpi, Application.isMobilePlatform));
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
            if (!manual) Apply(Screen.width, Screen.height, Pixel.IsBig(Screen.width, Screen.height, Screen.dpi, Application.isMobilePlatform));
        }

        /// <summary>Sets the screen size in real pixels and whether it is a phone.</summary>
        public void Apply(int screenW, int screenH, bool big)
        {
            if (screenW == shownW && screenH == shownH && big == shownBig && shownScale == UiScale.Version) return;
            shownW = screenW; shownH = screenH; shownBig = big; shownScale = UiScale.Version;
            Scale = UiScale.Scale(Pixel.Scale(screenW, screenH), UiScale.Factor(big));
            Big = big;
            scaler.scaleFactor = Scale;
            Canvas.scaleFactor = Scale;
            Width = (int)(screenW / Scale); Height = (int)(screenH / Scale);
            Art.sizeDelta = new Vector2(Width, Height);
            Resized?.Invoke();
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
