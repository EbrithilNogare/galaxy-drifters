using UnityEngine;
using UnityEngine.UI;

namespace GD.UI
{
    /// <summary>The star of a rank (docs/design-system.md → The look; the user's round 3 ranks: "Star classes" with the step stars of "Orbits"), one part for every badge that shows a rank: the level badge on the HUD
    /// and the tag over a friendly pilot. The class's star (its colour, bigger and whiter up the classes), a soft glow behind it, one orbit round it and a small star on the orbit for each step inside the class. A class with a shape of its own (<see cref="RankShapes"/>, levels 31 up) shows that in place of the disc and glow.
    /// Made for a badge <c>height</c> units high (the HUD's small badge is 58): the star, glow and orbit scale with it; the step star is <c>stepIcon</c> units, so a small badge can keep its steps readable.
    /// Built as children of <c>parent</c> in this order (orbit, glow, star, steps), with the star's middle at (cx, cy) from the parent's top-left corner.</summary>
    public sealed class RankStar
    {
        public const int MaxSteps = 6;

        readonly Image orbit, glow, core;
        readonly Image[] steps = new Image[MaxSteps];
        readonly float cx, cy, h;
        Image beams;   // the pulsar's, made when first needed

        RankStar(Image orbit, Image glow, Image core, float cx, float cy, float h) { this.orbit = orbit; this.glow = glow; this.core = core; this.cx = cx; this.cy = cy; this.h = h; }

        /// <summary>How many step stars show now, and the star's colour (the tests read them).</summary>
        public int StepsShown { get { var n = 0; foreach (var s in steps) if (s.enabled) n++; return n; } }
        public Color32 StarColor => core.color;
        /// <summary>The shape of the class that shows now ("": the plain star).</summary>
        public string Shape { get; private set; } = "";

        public static RankStar Build(Transform parent, float cx, float cy, float height, float stepIcon, float orbitWidth = .045f)
        {
            float or = height * .21f;
            var orbit = Kit.Rect("Orbit", parent, cx - or, cy - or, 2 * or, 2 * or).gameObject.AddComponent<Image>();
            orbit.sprite = Frames.Ring(orbitWidth); orbit.color = Palette.A(Palette.Holo, .3f); orbit.raycastTarget = false;
            var glow = Kit.Rect("Star glow", parent, cx, cy, 0, 0).gameObject.AddComponent<Image>();
            glow.sprite = Frames.Soft(); glow.raycastTarget = false;
            var core = Kit.Rect("Star", parent, cx, cy, 0, 0).gameObject.AddComponent<Image>();
            core.sprite = Frames.Disc(); core.raycastTarget = false;
            var self = new RankStar(orbit, glow, core, cx, cy, height);
            for (var i = 0; i < self.steps.Length; i++)
            {
                self.steps[i] = Kit.Icon(parent, "Star", 0, 0, stepIcon / Icons.Size);
                self.steps[i].enabled = false;
            }
            return self;
        }

        /// <summary>Shows or hides the whole star (a badge with no ranks draws the number alone); hiding also clears the steps.</summary>
        public void Show(bool on)
        {
            glow.enabled = core.enabled = orbit.enabled = on;
            if (on) return;
            foreach (var s in steps) s.enabled = false;
            if (beams) beams.enabled = false;
        }

        /// <summary>Draws the class's star in <paramref name="color"/>, <paramref name="size"/> 0 to 1 (data/ranks.json), with <paramref name="step"/> of the class's <paramref name="stepsInClass"/> step stars lit.
        /// A <paramref name="shape"/> draws that instead, at one size.</summary>
        public void Set(Color32 color, float size, int step, int stepsInClass, string shape = "")
        {
            float star = (4.5f + 5.5f * Mathf.Clamp01(size)) * h / 58f, glowR = star * 2.2f;   // the class's star: bigger and whiter up the classes
            Shape = shape ?? "";
            var pulsar = Shape == RankShapes.Pulsar;
            if (beams) beams.enabled = pulsar;
            if (Shape.Length == 0)
            {
                glow.enabled = true;
                glow.sprite = Frames.Soft(); core.sprite = Frames.Disc();
                Place(glow.rectTransform, glowR * 2);
                glow.color = Palette.A(color, .9f);
                Place(core.rectTransform, 2 * star);
                core.color = Color32.Lerp(color, Palette.White, .35f);
            }
            else
            {
                var side = 2f * RankShapes.Extent * h / 58f;
                glow.enabled = pulsar;
                if (pulsar)
                {
                    glow.sprite = RankShapes.Back(color); glow.color = Palette.White;
                    Place(glow.rectTransform, side);
                    if (!beams) beams = MakeBeams();
                    beams.sprite = RankShapes.Beams(color);
                    beams.rectTransform.sizeDelta = new Vector2(side, side);
                }
                core.sprite = RankShapes.Body(Shape, color); core.color = Palette.White;
                Place(core.rectTransform, side);
            }
            float or = h * .21f;
            var slots = Mathf.Clamp(stepsInClass, 1, steps.Length);
            for (var i = 0; i < steps.Length; i++) steps[i].enabled = false;
            for (var i = 0; i < Mathf.Min(step, slots); i++)
            {
                var a = Mathf.PI / 2f - i * 2f * Mathf.PI / slots;   // from the top, clockwise, evenly round the orbit
                var s = steps[i];
                s.enabled = true;
                s.color = Color32.Lerp(color, Palette.White, .55f);
                var size2 = s.rectTransform.sizeDelta.x;
                s.rectTransform.anchoredPosition = new Vector2(cx + Mathf.Cos(a) * or - size2 / 2f, -(cy - Mathf.Sin(a) * or) + size2 / 2f);
            }
        }

        /// <summary>Between the glow and the star, turning on its own middle.</summary>
        Image MakeBeams()
        {
            var rt = Kit.Rect("Beams", core.transform.parent, 0, 0, 0, 0);
            rt.pivot = new Vector2(.5f, .5f);
            rt.anchoredPosition = new Vector2(cx, -cy);
            rt.SetSiblingIndex(core.transform.GetSiblingIndex());
            var image = rt.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            rt.gameObject.AddComponent<RankShapes>();
            return image;
        }

        void Place(RectTransform rt, float d)
        {
            rt.sizeDelta = new Vector2(d, d);
            rt.anchoredPosition = new Vector2(cx - d / 2f, -(cy - d / 2f));
        }
    }
}
