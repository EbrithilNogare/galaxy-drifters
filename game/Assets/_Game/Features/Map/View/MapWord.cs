using GD.UI;
using UnityEngine;

namespace GD.Features.Map.View
{
    /// <summary>A word of the Universe (the name of a star or a galaxy, "You are here"): it is made once and hidden by its alpha alone, so a zoom that shows, hides or moves it makes no mesh again.</summary>
    sealed class MapWord
    {
        public readonly UiText Text;
        /// <summary>The star it belongs to, or -1.</summary>
        public readonly int System;
        /// <summary>It stands far out too.</summary>
        public readonly bool Far;
        /// <summary>How far under the top of its star's words it stands.</summary>
        public float Below;
        /// <summary>There is room for it at this zoom.</summary>
        public bool Laid = true;
        /// <summary>The open plate lies on it.</summary>
        public bool Covered;
        /// <summary>Where it stands on the stage; no size: nothing has to keep off it.</summary>
        public Rect Rect;

        readonly RectTransform at;
        readonly CanvasGroup group;

        public MapWord(Transform pin, string words, Color32 colour, float size, int system, bool far)
        {
            at = Kit.Rect("Word", pin, 0, 0, 0, 0);
            group = at.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            Text = Kit.Text(at, words, 0, 0, colour, size, .5f);
            System = system; Far = far;
        }

        public bool Shown => group.alpha > 0f;

        /// <summary>The middle of its top, from its pin (y down).</summary>
        public void Put(float x, float y) => at.anchoredPosition = new Vector2(x, -y);

        public void Show(bool farOut)
        {
            var alpha = Laid && !Covered && (Far || !farOut) ? 1f : 0f;
            if (group.alpha != alpha) group.alpha = alpha;
        }
    }
}
