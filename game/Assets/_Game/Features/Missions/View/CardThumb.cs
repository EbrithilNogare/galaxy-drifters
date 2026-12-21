using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Missions.View
{
    /// <summary>A thin bar at the edge of a card that scrolls (the thumb deck): where the part in view lies in the whole. It shows only while the card is longer than its room.</summary>
    sealed class CardThumb : MonoBehaviour
    {
        UiScroll scroll;
        RectTransform bar;
        int x;

        public static void Add(UiScroll scroll, int x)
        {
            var thumb = scroll.Viewport.gameObject.AddComponent<CardThumb>();
            thumb.scroll = scroll; thumb.x = x;
            thumb.bar = Kit.Rect("Thumb", scroll.Viewport, x, 0, 3, 16);
            var image = thumb.bar.gameObject.AddComponent<Image>();
            image.color = Palette.A(Palette.Holo, .7f); image.raycastTarget = false;
            thumb.LateUpdate();
        }

        void LateUpdate()
        {
            float view = scroll.Viewport.rect.height, whole = scroll.Content.sizeDelta.y;
            bar.gameObject.SetActive(whole > view + .5f);
            if (whole <= view + .5f) return;
            float len = Mathf.Max(16f, view * view / whole), at = Mathf.Clamp01(scroll.Content.anchoredPosition.y / (whole - view)) * (view - len);
            bar.sizeDelta = new Vector2(3, Mathf.Round(len));
            bar.anchoredPosition = new Vector2(x, -Mathf.Round(at));
        }
    }
}
