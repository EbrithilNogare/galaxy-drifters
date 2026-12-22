using GD.Core.View;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Hud.View
{
    /// <summary>The player's level on the HUD (docs/design-system.md → The look; the user's round 3 ranks: "Star classes" with the step stars of "Orbits"): a hexagon of glass standing on a point (decisions 2026-12-13),
    /// the XP to the next level as light running along its edge from the top point, clockwise. Inside it the rank (<see cref="RankMark"/>, data/ranks.json): the star of the class (its colour and size tell
    /// the classes apart, it changes every few levels) and on one orbit round it a small star for each step inside the class; no bar inside. The level's number small under them. Without ranks
    /// (the Levels feature not in the game) the number alone, large.</summary>
    public sealed class LevelBadge
    {
        RectTransform root;
        Image xp, glow;
        RankStar star;
        UiText number, alone;
        float h, w, zf;
        int shownLevel = -1, shownSteps = -1;
        float shownShare = -1f;
        string shownLetter;

        public static int Height(bool big) => big ? 86 : 58;
        public static int Width(bool big) => Mathf.CeilToInt(Frames.HexWidth(Height(big)));

        /// <summary>How many step stars show now, and the class's letter (the tests read them).</summary>
        public int StepsShown => star.StepsShown;
        public string Letter => shownLetter;
        public float XpShare => xp.fillAmount;

        public static LevelBadge Build(Transform parent, float x, float y, bool big)
        {
            var self = new LevelBadge();
            int hh = Height(big);
            self.h = hh; self.w = Frames.HexWidth(hh); self.zf = big ? 1.6f : 1f;
            var rt = Kit.Rect("Level", parent, x, y, self.w, hh);
            self.root = rt;
            var glow = self.glow = Kit.Rect("Glow", rt, -4, -4, self.w + 8, hh + 8).gameObject.AddComponent<Image>();
            glow.sprite = Frames.HexGlow(hh, 4, Palette.Holo); glow.raycastTarget = false; glow.enabled = false;
            var glass = rt.gameObject.AddComponent<Image>();
            glass.sprite = Frames.Hex(hh, new FrameStyle(Palette.A(Palette.Holo, .3f), Palette.A(Palette.Glass, .88f))); glass.raycastTarget = false;
            var track = Kit.Rect("Track", rt, 0, 0, self.w, hh).gameObject.AddComponent<Image>();
            track.sprite = Frames.HexRing(hh, 2f * self.zf); track.color = Palette.A(Palette.Holo, .14f); track.raycastTarget = false;
            self.xp = Kit.Rect("Xp", rt, 0, 0, self.w, hh).gameObject.AddComponent<Image>();
            self.xp.sprite = Frames.HexRing(hh, 2f * self.zf); self.xp.color = Palette.Holo; self.xp.raycastTarget = false;
            self.xp.type = Image.Type.Filled; self.xp.fillMethod = Image.FillMethod.Radial360; self.xp.fillOrigin = (int)Image.Origin360.Top; self.xp.fillClockwise = true;
            float cx = self.w / 2f, cy = hh * .4f;
            self.star = RankStar.Build(rt, cx, cy, hh, 7f * self.zf);   // the same part as the tag over a friendly pilot (Sol)
            self.number = Kit.Text(rt, "1", cx, hh * .72f, Palette.Ink, .85f * self.zf, .5f, TextLook.Glow);
            self.alone = Kit.Text(rt, "1", cx, (hh - UiFont.Cap * 2f * self.zf) / 2f, Palette.White, 2f * self.zf, .5f, TextLook.Glow);   // no ranks: the number alone, large
            return self;
        }

        /// <summary>Makes the badge a key: the whole rect takes the press (a finger's size on a phone).</summary>
        public void Press(UnityEngine.Events.UnityAction click)
        {
            var area = Parts.Catcher(root, 0, 0, Mathf.CeilToInt(w), Mathf.CeilToInt(h));
            area.name = "Level key";
            var key = area.gameObject.AddComponent<Button>();
            key.transition = Selectable.Transition.None;
            key.navigation = new Navigation { mode = Navigation.Mode.None };
            key.onClick.AddListener(click);
        }

        /// <summary>A soft light round the hexagon while its window is open.</summary>
        public void Light(bool on) { if (glow.enabled != on) glow.enabled = on; }

        public void Set(int level, float xpHave, float xpMax, RankMark? rank)
        {
            var share = xpMax > 0 ? Mathf.Clamp01(xpHave / xpMax) : 0f;
            var steps = rank?.Step ?? 0;
            if (level == shownLevel && steps == shownSteps && Mathf.Abs(share - shownShare) < .002f && rank?.Letter == shownLetter) return;
            shownLevel = level; shownShare = share; shownSteps = steps; shownLetter = rank?.Letter;
            xp.fillAmount = share;
            number.Text = alone.Text = level.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var has = rank.HasValue;
            star.Show(has);
            number.gameObject.SetActive(has); alone.gameObject.SetActive(!has);
            if (!has) return;
            var r = rank.Value;
            star.Set(r.Color, r.Size, r.Step, r.Steps);
        }
    }
}
