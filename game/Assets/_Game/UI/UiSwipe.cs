using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GD.UI
{
    /// <summary>A sideways swipe over a rect: one pointer (a finger or the mouse) goes down inside it and comes up at least <see cref="MinFraction"/> of its width to the side,
    /// more sideways than up or down, and <see cref="Swiped"/> is told 1 (the finger went left: the next card) or -1 (right: the one before). It only watches the pointer and takes no event, so a list that scrolls up and down inside
    /// keeps its drag and a key inside keeps its press. Make it with <see cref="Add"/>.</summary>
    public sealed class UiSwipe : MonoBehaviour
    {
        public const float MinFraction = .12f, MinPixels = 40f;   // a drag shorter than a small slip is a tap, whatever the rect's size

        public event Action<int> Swiped;

        RectTransform rect;
        Vector2 down;
        bool tracking;

        public static UiSwipe Add(RectTransform on, Action<int> swiped)
        {
            var swipe = on.gameObject.AddComponent<UiSwipe>();
            swipe.rect = on; swipe.Swiped += swiped;
            return swipe;
        }

        /// <summary>1 when a pointer that moved by <paramref name="delta"/> (screen pixels) swiped left, -1 right, 0 when it moved less than <paramref name="min"/> or more up and down than sideways.</summary>
        public static int Direction(Vector2 delta, float min) =>
            Mathf.Abs(delta.x) >= min && Mathf.Abs(delta.x) > 1.5f * Mathf.Abs(delta.y) ? (delta.x < 0f ? 1 : -1) : 0;

        /// <summary>Tells <see cref="Swiped"/> the way as if the pointer had gone down at <paramref name="from"/> and come up at <paramref name="to"/> (screen pixels): the tests use it, the pointer's own watch calls it.</summary>
        public int Release(Vector2 from, Vector2 to)
        {
            var scale = rect.lossyScale.x;
            var way = Direction(to - from, Mathf.Max(MinPixels, MinFraction * rect.rect.width * (scale > 0f ? scale : 1f)));
            if (way != 0) Swiped?.Invoke(way);
            return way;
        }

        void Update()
        {
            var pointer = Pointer.current;
            if (pointer == null || !rect) return;
            var at = pointer.position.ReadValue();
            if (pointer.press.wasPressedThisFrame)
            {
                var canvas = rect.GetComponentInParent<Canvas>();
                tracking = RectTransformUtility.RectangleContainsScreenPoint(rect, at, canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null);
                down = at;
            }
            else if (tracking && pointer.press.wasReleasedThisFrame)
            {
                tracking = false;
                Release(down, at);
            }
        }
    }
}
