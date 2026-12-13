using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Hud.View
{
    /// <summary>The player's level on the HUD (docs/design-system.md → The look): a ring of light round the number, filled as far as the XP has come to the next level,
    /// the way a projector draws a gauge. Under the number, the pilot's grade as up to three chevrons: one more for every ten levels (Earth's licence grades).</summary>
    public sealed class LevelBadge
    {
        UiText number;
        Image arc;
        Image[] chevrons;
        int shownLevel = -1;
        float shownShare = -1f;

        public static int Width(bool big) => big ? 84 : 54;

        public static LevelBadge Build(Transform parent, float x, float y, bool big)
        {
            var self = new LevelBadge();
            int d = Width(big);
            float zf = big ? 1.6f : 1f;
            var rt = Kit.Rect("Level", parent, x, y, d, d);
            var xp = Palette.Of(BarKind.Xp);
            var disc = Kit.Rect("Disc", rt, 3, 3, d - 6, d - 6).gameObject.AddComponent<Image>();
            disc.sprite = Frames.Disc(); disc.color = Palette.A(Palette.Glass, .9f); disc.raycastTarget = false;
            var track = Kit.Rect("Track", rt, 0, 0, d, d).gameObject.AddComponent<Image>();
            track.sprite = Frames.Ring(.09f); track.color = Palette.A(Palette.Holo, .22f); track.raycastTarget = false;
            self.arc = Kit.Rect("Xp", rt, 0, 0, d, d).gameObject.AddComponent<Image>();
            self.arc.sprite = Frames.Ring(.09f); self.arc.color = xp; self.arc.raycastTarget = false;
            self.arc.type = Image.Type.Filled; self.arc.fillMethod = Image.FillMethod.Radial360; self.arc.fillOrigin = (int)Image.Origin360.Top; self.arc.fillClockwise = true;
            Kit.Text(rt, "LV", d / 2f, d * .17f, Palette.Label, .75f * zf, .5f);
            self.number = Kit.Text(rt, "1", d / 2f, d * .32f, Palette.White, 2.1f * zf, .5f, TextLook.Glow);
            self.Chevrons(rt, d / 2f, d * .79f, zf);
            return self;
        }

        /// <summary>Three small chevrons under the number; the ones of the grade lit.</summary>
        void Chevrons(Transform parent, float cx, float y, float zf)
        {
            chevrons = new Image[3];
            float s = 8 * zf;
            for (var i = 0; i < 3; i++)
            {
                var img = Kit.Icon(parent, "Chevron", cx + (i - 1) * s * .95f, y, s / 24f);
                chevrons[i] = img;
            }
        }

        /// <summary>The pilot's grade: one chevron at the start, two from level 10, three from level 20.</summary>
        public static int Grade(int level) => Mathf.Clamp(1 + level / 10, 1, 3);

        public void Set(int level, float xp, float xpMax)
        {
            var share = xpMax > 0 ? Mathf.Clamp01(xp / xpMax) : 0f;
            if (level == shownLevel && Mathf.Abs(share - shownShare) < .002f) return;
            shownLevel = level; shownShare = share;
            number.Text = level.ToString();
            arc.fillAmount = share;
            var grade = Grade(level);
            for (var i = 0; i < 3; i++) chevrons[i].color = i < grade ? Palette.Holo : Palette.A(Palette.Holo, .12f);
        }
    }
}
