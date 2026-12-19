using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Combat.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Combat.View
{
    /// <summary>The marker of the ship you clicked (docs/design/07-ui-controls.md → Fighting; the user's round 3 pick "Corner brackets", with HP and the shield on top): the GUI's four corner brackets round the ship on the screen,
    /// in the colour of who it is (green ally, grey neutral, orange hostile, red under attack: <see cref="CombatView.Mark"/>, data/beam.json), and above it, for a ship that can be fought, its name and two thin bars,
    /// the shield over HP; on a phone the words are as large as the HUD's and the bars and corners grow with them. Your own HP, shield and salvage are on the HUD (Features/Hud): CombatView puts them on <c>ViewContext.Hud</c>. Its own canvas, so removing the feature takes it away.</summary>
    public sealed class FightHud
    {
        /// <summary>The sizes of the marker in GUI units: on a phone (<see cref="UiRoot.Big"/>) the name is as large as the HUD's words (docs/design-system.md: 1.6) and the rest grows with it.</summary>
        readonly struct Sizes
        {
            public readonly int Arm, Line, BarW, BarH, Gap, Top;
            public readonly float Name;
            public Sizes(bool big)
            {
                Arm = big ? 12 : 7; Line = big ? 2 : 1; BarW = big ? 84 : 44; BarH = big ? 5 : 3; Gap = big ? 3 : 2; Name = big ? 1.6f : .85f;
                Top = big ? 16 : 9;   // where the first bar starts under the name
            }
            public int Height => Top + 2 * BarH + Gap + 1;
        }

        /// <summary>The empty part of a bar: pale over the dark of space (the round 3 mockup's track), so a bar half gone shows how much is gone.</summary>
        public static Color32 Track => new Color32(255, 255, 255, 36);

        readonly UiRoot root;
        readonly RectTransform marker;
        readonly UiRects corners;
        RectTransform label;
        UiText nameText;
        Image shield, hp;
        Sizes sizes;
        bool built, big;
        int shownW = -1, shownH = -1;
        Color32 shownColor;

        FightHud(UiRoot root, RectTransform marker, UiRects corners)
        {
            this.root = root; this.marker = marker; this.corners = corners;
            Build();
        }

        public bool Shown => marker.gameObject.activeSelf;
        /// <summary>The rect of the brackets (the tests read where it is).</summary>
        public RectTransform Marker => marker;
        public bool LabelShown => Shown && label.gameObject.activeSelf;
        /// <summary>The name above the brackets and the height of a bar, in GUI units (the tests read how large they are).</summary>
        public UiText Name => nameText;
        public float BarHeight => hp.rectTransform.sizeDelta.y;
        /// <summary>The colour of the brackets now (the tests read it).</summary>
        public Color32 Color => shownColor;

        public static FightHud Create(ViewContext view)
        {
            var root = UiRoot.Create("Fight HUD", 10);
            var marker = Kit.Rect("Marker", root.Full, 0, 0, 10, 10);   // on the whole screen, not the safe area: it follows a ship
            var corners = Kit.Rect("Brackets", marker, 0, 0, 10, 10).gameObject.AddComponent<UiRects>();
            corners.raycastTarget = false;
            marker.gameObject.SetActive(false);
            return new FightHud(root, marker, corners);
        }

        /// <summary>The name and the bars at the sizes of this screen; made again only when it turns from a desktop's into a phone's or back (a browser window made small).</summary>
        void Build()
        {
            if (built && big == root.Big) return;
            if (label) { if (Application.isPlaying) Object.Destroy(label.gameObject); else Object.DestroyImmediate(label.gameObject); }
            built = true; big = root.Big; sizes = new Sizes(big); shownW = -1;   // the corners are drawn again too
            label = Kit.Rect("Target", marker, 0, 0, sizes.BarW, sizes.Height);
            nameText = Kit.Text(label, "", sizes.BarW / 2f, 0, Palette.White, sizes.Name, .5f, TextLook.Rim);
            shield = Bar(label, sizes.Top, Palette.Of(BarKind.Shield));
            hp = Bar(label, sizes.Top + sizes.BarH + sizes.Gap, Palette.Of(BarKind.Hp));
        }

        /// <summary>A thin bar: a dark track and the fill (its width set by <see cref="Show"/>).</summary>
        Image Bar(RectTransform parent, int y, Color32 colour)
        {
            var track = Kit.Rect("Track", parent, 0, y, sizes.BarW, sizes.BarH).gameObject.AddComponent<Image>();
            track.color = Track; track.raycastTarget = false;
            var fill = Kit.Rect("Fill", track.transform, 0, 0, sizes.BarW, sizes.BarH).gameObject.AddComponent<Image>();
            fill.color = colour; fill.raycastTarget = false;
            return fill;
        }

        /// <summary>The brackets round a ship whose middle is <paramref name="at"/> and whose size on the plane is <paramref name="radius"/> cells, in <paramref name="color"/>; with a <paramref name="fighter"/> its name and bars above
        /// (a friendly pilot's name and rank are on its own tag, drawn by the feature that flies it).</summary>
        public void Show(Vector3 at, float radius, Color32 color, Camera camera, string name = null, Fighter? fighter = null)
        {
            var c = camera.WorldToViewportPoint(at);   // the viewport, so a picture of another size than the screen places it right too
            if (c.z <= 0f) { Hide(); return; }
            Build();
            var right = camera.WorldToViewportPoint(at + camera.transform.right * radius);
            var up = camera.WorldToViewportPoint(at + new Vector3(0f, 0f, radius));
            float aw = root.FullWidth, ah = root.FullHeight, half = Mathf.Max(Mathf.Abs(right.x - c.x) * aw, 6f), halfH = Mathf.Max(Mathf.Abs(up.y - c.y) * ah, 6f);
            int w = Mathf.RoundToInt(2 * half), h = Mathf.RoundToInt(2 * halfH);
            marker.gameObject.SetActive(true);
            marker.anchoredPosition = new Vector2(Pixel.Round(c.x * aw) - w / 2, -(Pixel.Round((1f - c.y) * ah) - h / 2));
            marker.sizeDelta = new Vector2(w, h);
            if (w != shownW || h != shownH || !color.Equals(shownColor))
            {
                shownW = w; shownH = h; shownColor = color;
                var rt = corners.rectTransform;
                rt.sizeDelta = new Vector2(w, h);
                corners.Clear();
                int arm = Mathf.Min(sizes.Arm, w / 3, h / 3), t = sizes.Line;
                corners.Add(0, 0, arm, t, color); corners.Add(0, 0, t, arm, color);
                corners.Add(w - arm, 0, arm, t, color); corners.Add(w - t, 0, t, arm, color);
                corners.Add(0, h - t, arm, t, color); corners.Add(0, h - arm, t, arm, color);
                corners.Add(w - arm, h - t, arm, t, color); corners.Add(w - t, h - arm, t, arm, color);
            }
            label.gameObject.SetActive(fighter.HasValue);
            if (!fighter.HasValue) return;
            var f = fighter.Value;
            label.anchoredPosition = new Vector2((w - sizes.BarW) / 2f, label.sizeDelta.y + 3);   // above the brackets
            nameText.Text = name ?? "";
            nameText.Color = color;
            shield.rectTransform.sizeDelta = new Vector2(sizes.BarW * Share(f.Shield, f.ShieldMax), sizes.BarH);
            hp.rectTransform.sizeDelta = new Vector2(sizes.BarW * Share(f.Hp, f.HpMax), sizes.BarH);
        }

        static float Share(float v, float max) => max > 0 ? Mathf.Clamp01(v / max) : 0f;

        public void Hide() => marker.gameObject.SetActive(false);

        /// <summary>Draws the canvas through a camera at this size (the editor's pictures).</summary>
        public void DrawThrough(Camera camera, int width, int height, bool big, SafeInset inset = default)
        {
            root.DrawThrough(camera);
            root.Apply(width, height, big, inset);
        }
    }
}
