using GD.UI;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>A warning line at the top of the screen (<see cref="Kit.Banner"/>), the one place where the features' lines are put (no engine, weapons locked, a refused jump, the rim). With no menu screen open it stands in its own
    /// row, <c>top</c> units down (<c>phoneTop</c> on a phone). While one is open it stands centred in the screen's header band (<see cref="HudSlots.HeaderBand"/>: between the title and the Close key), drawn above the screen, and is made smaller if it would
    /// not fit; one too long for the band of a small panel stands in its own row instead, when that row is above the panel. The band holds one line: of those that show, the one of the highest <c>rank</c>. It follows a screen that opens or closes at once.
    /// On a phone a line in its own row makes room for the HUD (TopLine.Room.cs).</summary>
    public sealed partial class TopLine
    {
        /// <summary>The canvas order of a line in a header: above the menu screens (50) and under the popups (60).</summary>
        public const int OverScreens = 55;
        /// <summary>The row under a phone's status panel, for a line too long for the gap beside it.</summary>
        public const int UnderStatus = 156;

        readonly HudSlots hud;
        readonly UiRoot root;
        readonly int row, phoneRow, rank;
        Canvas lift;
        string text;
        Color32 colour;
        string builtText;
        Color32 builtColour;
        int builtWidth = -1;
        float builtSize, textWide;
        int builtTop;
        string measured;

        /// <summary>The line's rect (nothing of its own: a fade or a pulse goes on it).</summary>
        public RectTransform Holder { get; }

        /// <summary>How far down its own row is now: on a phone the status panel and the menu keys leave no room beside them, so a line with a <c>phoneTop</c> stands under them there.</summary>
        int Top => root.Big ? phoneRow : row;

        public TopLine(HudSlots hud, UiRoot root, string name, int top, int rank, int phoneTop = -1)
        {
            this.hud = hud; this.root = root; row = top; phoneRow = phoneTop < 0 ? top : phoneTop; this.rank = rank;
            Holder = Kit.Rect(name, root.Art, 0, 0, 0, 0);
            Holder.gameObject.SetActive(false);
            hud.HeaderChanged += Place;
            hud.TopChanged += Place;
        }

        /// <summary>Whether the line is drawn now.</summary>
        public bool Shown => Holder && Holder.gameObject.activeSelf && Holder.childCount > 0;

        /// <summary>Says words in a colour (call it every frame the line shows: it is made again only when words, colour or size change); null or empty words take the line away.</summary>
        public void Show(string words, Color32 ink)
        {
            text = string.IsNullOrEmpty(words) ? null : words;
            colour = ink;
            Place();
        }

        public void Hide()
        {
            text = null;
            Place();
        }

        void Place()
        {
            if (!Holder || !root) return;
            var open = hud.HeaderBand;
            var band = open;   // the header band the line goes in; null: its own row
            float size = root.Big ? 2 : 1;
            if (text != null && text != measured) { measured = text; textWide = UiFont.Width(text, 1) + 14f; }   // the pill's width at size 1 (Kit.Banner); measured once per text
            if (text != null && band.HasValue)
            {
                if (textWide * size > band.Value.width - 4f)
                {
                    if (Top + PillHigh(size) <= hud.HeaderClear) band = null;   // too long for the band and there is room above the panel: its own row, over no content
                    else size = Mathf.Max(.5f, (band.Value.width - 4f) / textWide);
                }
            }
            hud.HeaderClaim(this, rank, text != null && band.HasValue);
            var on = text != null && (!band.HasValue || hud.HeaderHolds(this));
            if (Holder.gameObject.activeSelf != on) Holder.gameObject.SetActive(on);
            if (!on)
            {
                if (text == null) heldY = -1f;
                hud.TopClaim(this, null);
                return;
            }
            var offset = Vector2.zero;
            Rect? stands = null;   // where it is in its own row on a phone, in the HUD's units
            if (!open.HasValue && root.Big && hud.TopTaken.Count > 0)
            {
                var at = Room(textWide, size);
                size = at.size > 0f ? at.size : size;
                offset = new Vector2(Mathf.Round(at.x - root.Width / 2f), Top - at.y);
                var k = root.Scale / hud.TopScale;
                stands = new Rect((at.x - textWide * size / 2f) * k, at.y * k, textWide * size * k, PillHigh(size) * k);
            }
            Make(size);
            if (band.HasValue)
            {
                var b = band.Value;
                var high = PillHigh(size);
                offset = new Vector2(Mathf.Round(b.center.x - root.Width / 2f), Top - Mathf.Round(b.y + (b.height - high) / 2f));
            }
            if (Holder.anchoredPosition != offset) Holder.anchoredPosition = offset;
            Raise(open.HasValue);   // with a screen open it is over the screen's dim too
            hud.TopClaim(this, stands);
        }

        /// <summary>How high the pill is (Kit.Banner).</summary>
        static int PillHigh(float size) => Mathf.RoundToInt(UiFont.Cap * size + 8 * size);

        void Make(float size)
        {
            if (text == builtText && Top == builtTop && root.Width == builtWidth && size == builtSize && colour.r == builtColour.r && colour.g == builtColour.g && colour.b == builtColour.b && Holder.childCount > 0) return;
            builtText = text; builtTop = Top; builtWidth = root.Width; builtSize = size; builtColour = colour;
            for (var i = Holder.childCount - 1; i >= 0; i--)
            {
                var child = Holder.GetChild(i).gameObject;
                Scrap.Kill(child);
            }
            var pill = Kit.Banner(Holder, text, root.Width / 2f, Top, colour, size);
            SetLayer(pill.transform, Holder.gameObject.layer);
        }

        /// <summary>Lifts the line over the screens, or lets it lie in its own canvas's order (Unity takes the override only on an active object).</summary>
        void Raise(bool over)
        {
            if (!lift)
            {
                if (!over) return;
                lift = Holder.gameObject.AddComponent<Canvas>();
            }
            lift.overrideSorting = over;
            if (over) lift.sortingOrder = OverScreens;
        }

        static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            foreach (Transform child in t) SetLayer(child, layer);
        }
    }
}
