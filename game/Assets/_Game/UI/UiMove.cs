using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GD.UI
{
    /// <summary>What drags a window: its title bar (<see cref="Kit.TitleBar"/>), or the whole of a small card. The title bar and the cross at its right end can never leave the screen, the rest may hang over the edge. Nothing is
    /// remembered: a window made again stands in its usual place.</summary>
    public sealed class UiMove : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        RectTransform window;
        float bar, keep;
        Action moved;
        Vector2 grab;

        /// <param name="handle">What is grabbed; it must take presses.</param>
        /// <param name="barHigh">How much of the window's top always stays on the screen, and <paramref name="keepRight"/> how much of its right end.</param>
        public static UiMove On(RectTransform window, GameObject handle, float barHigh, float keepRight, Action moved = null)
        {
            var move = handle.AddComponent<UiMove>();
            move.window = window; move.bar = barHigh; move.keep = keepRight; move.moved = moved;
            return move;
        }

        public void OnBeginDrag(PointerEventData e) { if (Local(e.pressPosition, e, out var at)) grab = window.anchoredPosition - at; }
        public void OnDrag(PointerEventData e) { if (Local(e.position, e, out var at)) Put(at + grab); }

        bool Local(Vector2 screen, PointerEventData e, out Vector2 at) => RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)window.parent, screen, e.pressEventCamera, out at);

        /// <summary>Puts the window there (its anchored position), as far as its title bar stays on the screen (the pointer does it; pictures and tests call it).</summary>
        public void Put(Vector2 at)
        {
            Vector2 room = ((RectTransform)window.parent).rect.size, size = window.rect.size, a = window.anchorMin, p = window.pivot;
            float left = a.x * room.x + at.x - p.x * size.x, top = (1f - a.y) * room.y - at.y - (1f - p.y) * size.y;
            left = Mathf.Clamp(left, keep - size.x, Mathf.Max(keep - size.x, room.x - size.x));
            top = Mathf.Clamp(top, 0f, Mathf.Max(0f, room.y - bar));
            window.anchoredPosition = new Vector2(Mathf.Round(left - a.x * room.x + p.x * size.x), Mathf.Round((1f - a.y) * room.y - top - (1f - p.y) * size.y));
            moved?.Invoke();
        }
    }
}
