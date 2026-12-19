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
    /// the shield over HP. Your own HP, shield and salvage are on the HUD (Features/Hud): CombatView puts them on <c>ViewContext.Hud</c>. Its own canvas, so removing the feature takes it away.</summary>
    public sealed class FightHud
    {
        const int Arm = 7, BarW = 44, BarH = 3, Gap = 2;

        /// <summary>The empty part of a bar: pale over the dark of space (the round 3 mockup's track), so a bar half gone shows how much is gone.</summary>
        public static Color32 Track => new Color32(255, 255, 255, 36);

        readonly UiRoot root;
        readonly RectTransform marker, label;
        readonly UiRects corners;
        readonly UiText nameText;
        readonly Image shield, hp;
        int shownW = -1, shownH = -1;
        Color32 shownColor;

        FightHud(UiRoot root, RectTransform marker, UiRects corners, RectTransform label, UiText nameText, Image shield, Image hp)
        {
            this.root = root; this.marker = marker; this.corners = corners; this.label = label; this.nameText = nameText; this.shield = shield; this.hp = hp;
        }

        public bool Shown => marker.gameObject.activeSelf;
        /// <summary>The rect of the brackets (the tests read where it is).</summary>
        public RectTransform Marker => marker;
        public bool LabelShown => Shown && label.gameObject.activeSelf;
        /// <summary>The colour of the brackets now (the tests read it).</summary>
        public Color32 Color => shownColor;

        public static FightHud Create(ViewContext view)
        {
            var root = UiRoot.Create("Fight HUD", 10);
            var marker = Kit.Rect("Marker", root.Full, 0, 0, 10, 10);   // on the whole screen, not the safe area: it follows a ship
            var corners = Kit.Rect("Brackets", marker, 0, 0, 10, 10).gameObject.AddComponent<UiRects>();
            corners.raycastTarget = false;
            var label = Kit.Rect("Target", marker, 0, 0, BarW, 7 + 2 * BarH + Gap + 3);
            var name = Kit.Text(label, "", BarW / 2f, 0, Palette.White, .85f, .5f, TextLook.Rim);
            var s = Bar(label, 9, Palette.Of(BarKind.Shield));
            var h = Bar(label, 9 + BarH + Gap, Palette.Of(BarKind.Hp));
            marker.gameObject.SetActive(false);
            return new FightHud(root, marker, corners, label, name, s, h);
        }

        /// <summary>A thin bar: a dark track and the fill (its width set by <see cref="Show"/>).</summary>
        static Image Bar(RectTransform parent, int y, Color32 colour)
        {
            var track = Kit.Rect("Track", parent, 0, y, BarW, BarH).gameObject.AddComponent<Image>();
            track.color = Track; track.raycastTarget = false;
            var fill = Kit.Rect("Fill", track.transform, 0, 0, BarW, BarH).gameObject.AddComponent<Image>();
            fill.color = colour; fill.raycastTarget = false;
            return fill;
        }

        /// <summary>The brackets round a ship whose middle is <paramref name="at"/> and whose size on the plane is <paramref name="radius"/> cells, in <paramref name="color"/>; with a <paramref name="fighter"/> its name and bars above
        /// (a friendly pilot's name and rank are on its own tag, drawn by the feature that flies it).</summary>
        public void Show(Vector3 at, float radius, Color32 color, Camera camera, string name = null, Fighter? fighter = null)
        {
            var c = camera.WorldToViewportPoint(at);   // the viewport, so a picture of another size than the screen places it right too
            if (c.z <= 0f) { Hide(); return; }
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
                int arm = Mathf.Min(Arm, w / 3, h / 3), t = 1;
                corners.Add(0, 0, arm, t, color); corners.Add(0, 0, t, arm, color);
                corners.Add(w - arm, 0, arm, t, color); corners.Add(w - t, 0, t, arm, color);
                corners.Add(0, h - t, arm, t, color); corners.Add(0, h - arm, t, arm, color);
                corners.Add(w - arm, h - t, arm, t, color); corners.Add(w - t, h - arm, t, arm, color);
            }
            label.gameObject.SetActive(fighter.HasValue);
            if (!fighter.HasValue) return;
            var f = fighter.Value;
            label.anchoredPosition = new Vector2((w - BarW) / 2f, label.sizeDelta.y + 3);   // above the brackets
            nameText.Text = name ?? "";
            nameText.Color = color;
            shield.rectTransform.sizeDelta = new Vector2(BarW * Share(f.Shield, f.ShieldMax), BarH);
            hp.rectTransform.sizeDelta = new Vector2(BarW * Share(f.Hp, f.HpMax), BarH);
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
