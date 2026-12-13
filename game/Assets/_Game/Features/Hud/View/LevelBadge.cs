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
        Image xp, glow, core, orbit;
        readonly Image[] steps = new Image[6];
        UiText number, alone;
        float h, w, zf;
        int shownLevel = -1, shownSteps = -1;
        float shownShare = -1f;
        string shownLetter;

        public static int Height(bool big) => big ? 86 : 58;
        public static int Width(bool big) => Mathf.CeilToInt(Frames.HexWidth(Height(big)));

        /// <summary>How many step stars show now, and the class's letter (the tests read them).</summary>
        public int StepsShown { get { var n = 0; foreach (var s in steps) if (s.enabled) n++; return n; } }
        public string Letter => shownLetter;
        public float XpShare => xp.fillAmount;

        public static LevelBadge Build(Transform parent, float x, float y, bool big)
        {
            var self = new LevelBadge();
            int hh = Height(big);
            self.h = hh; self.w = Frames.HexWidth(hh); self.zf = big ? 1.6f : 1f;
            var rt = Kit.Rect("Level", parent, x, y, self.w, hh);
            var glass = rt.gameObject.AddComponent<Image>();
            glass.sprite = Frames.Hex(hh, new FrameStyle(Palette.A(Palette.Holo, .3f), Palette.A(Palette.Glass, .88f))); glass.raycastTarget = false;
            var track = Kit.Rect("Track", rt, 0, 0, self.w, hh).gameObject.AddComponent<Image>();
            track.sprite = Frames.HexRing(hh, 2f * self.zf); track.color = Palette.A(Palette.Holo, .14f); track.raycastTarget = false;
            self.xp = Kit.Rect("Xp", rt, 0, 0, self.w, hh).gameObject.AddComponent<Image>();
            self.xp.sprite = Frames.HexRing(hh, 2f * self.zf); self.xp.color = Palette.Holo; self.xp.raycastTarget = false;
            self.xp.type = Image.Type.Filled; self.xp.fillMethod = Image.FillMethod.Radial360; self.xp.fillOrigin = (int)Image.Origin360.Top; self.xp.fillClockwise = true;
            float cx = self.w / 2f, cy = hh * .4f, or = hh * .21f;
            self.orbit = Kit.Rect("Orbit", rt, cx - or, cy - or, 2 * or, 2 * or).gameObject.AddComponent<Image>();
            self.orbit.sprite = Frames.Ring(.045f); self.orbit.color = Palette.A(Palette.Holo, .3f); self.orbit.raycastTarget = false;
            self.glow = Kit.Rect("Star glow", rt, cx, cy, 0, 0).gameObject.AddComponent<Image>();
            self.glow.sprite = Frames.Soft(); self.glow.raycastTarget = false;
            self.core = Kit.Rect("Star", rt, cx, cy, 0, 0).gameObject.AddComponent<Image>();
            self.core.sprite = Frames.Disc(); self.core.raycastTarget = false;
            for (var i = 0; i < self.steps.Length; i++)
            {
                self.steps[i] = Kit.Icon(rt, "Star", 0, 0, 7f * self.zf / Icons.Size);
                self.steps[i].enabled = false;
            }
            self.number = Kit.Text(rt, "1", cx, hh * .72f, Palette.Ink, .85f * self.zf, .5f, TextLook.Glow);
            self.alone = Kit.Text(rt, "1", cx, (hh - UiFont.Cap * 2f * self.zf) / 2f, Palette.White, 2f * self.zf, .5f, TextLook.Glow);   // no ranks: the number alone, large
            return self;
        }

        public void Set(int level, float xpHave, float xpMax, RankMark? rank)
        {
            var share = xpMax > 0 ? Mathf.Clamp01(xpHave / xpMax) : 0f;
            var steps = rank?.Step ?? 0;
            if (level == shownLevel && steps == shownSteps && Mathf.Abs(share - shownShare) < .002f && rank?.Letter == shownLetter) return;
            shownLevel = level; shownShare = share; shownSteps = steps; shownLetter = rank?.Letter;
            xp.fillAmount = share;
            number.Text = alone.Text = level.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var has = rank.HasValue;
            glow.enabled = core.enabled = orbit.enabled = has;
            number.gameObject.SetActive(has); alone.gameObject.SetActive(!has);
            float cx = w / 2f, cy = h * .4f;
            for (var i = 0; i < this.steps.Length; i++) this.steps[i].enabled = false;
            if (!has) return;
            var r = rank.Value;
            float star = (4.5f + 5.5f * Mathf.Clamp01(r.Size)) * h / 58f, glowR = star * 2.2f;   // the class's star: bigger and whiter up the classes
            Place(glow.rectTransform, cx, cy, 2 * glowR);
            glow.color = Palette.A(r.Color, .9f);
            Place(core.rectTransform, cx, cy, 2 * star);
            core.color = Color32.Lerp(r.Color, Palette.White, .35f);
            float or = h * .21f;
            var slots = Mathf.Clamp(r.Steps, 1, this.steps.Length);
            for (var i = 0; i < Mathf.Min(r.Step, slots); i++)
            {
                var a = Mathf.PI / 2f - i * 2f * Mathf.PI / slots;   // from the top, clockwise, evenly round the orbit
                var s = this.steps[i];
                s.enabled = true;
                s.color = Color32.Lerp(r.Color, Palette.White, .55f);
                var size = s.rectTransform.sizeDelta.x;
                s.rectTransform.anchoredPosition = new Vector2(cx + Mathf.Cos(a) * or - size / 2f, -(cy - Mathf.Sin(a) * or) + size / 2f);
            }
        }

        static void Place(RectTransform rt, float cx, float cy, float d)
        {
            rt.sizeDelta = new Vector2(d, d);
            rt.anchoredPosition = new Vector2(cx - d / 2f, -(cy - d / 2f));
        }
    }
}
