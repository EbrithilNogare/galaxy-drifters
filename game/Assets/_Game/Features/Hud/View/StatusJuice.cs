using GD.UI;
using UnityEngine;

namespace GD.Features.Hud.View
{
    /// <summary>The feedback when the lode change (task polish-batch, the user's playtest list): they count up or down to the new number, their text takes the colour of a gain or a loss for a moment and a small +N or -N
    /// rises beside them. The bars have their own effects, never a number (decisions 2026-12-13 "no jumping numbers"; <see cref="UiStatRow"/>). Cheap: the floaters are made once (a few per stat) and reused, nothing is made
    /// while a number stays the same, and a number that changes every tick (the shield recharging) shows nothing. A new number is judged against the last one drawn, so the first look and a new game
    /// show nothing, and a change of the maximum (a new level) only moves the baseline.</summary>
    sealed class StatusJuice
    {
        /// <summary>How long a bar flashes, and how long a floater lives, in seconds.</summary>
        public const float FlashSeconds = 0.3f, FloatSeconds = 0.9f, CountSeconds = 0.45f;
        const float SettleSeconds = 0.15f, MergeSeconds = 0.6f, Rise = 8f;
        const int Pool = 3;

        /// <summary>What a stat shows: which way a change is news, and the colours of a gain and a loss.</summary>
        public readonly struct Rule
        {
            public readonly bool Gain, Loss;
            public readonly Color32 GainColor, LossColor;

            public Rule(bool gain, bool loss, Color32 gainColor, Color32 lossColor) { Gain = gain; Loss = loss; GainColor = gainColor; LossColor = lossColor; }
        }

        sealed class Floater
        {
            public UiText Text;
            public float Born = -100f;
            public float X, Y;
        }

        sealed class Stat
        {
            public Rule Rule;
            public bool Known;
            public double Last, Max, Pending;   // doubles: money is a whole number of up to nine digits
            public float PendingSince, ChangedAt;
            public float FlashAt = -100f;
            public Color32 FlashColor;
            public UnityEngine.UI.Image Flash;
            public Floater[] Floaters;
            public int Next;
            public float X, Y;   // where a floater starts (units)
        }


        readonly Stat[] stats;

        // lode
        double lodeFrom;
        long lodeTo;
        float lodeAt = -100f;
        bool lodeKnown;

        public StatusJuice(int count) { stats = new Stat[count]; }

        /// <summary>Makes the pieces of one stat: a white copy of the bar's shape to flash and the floaters, in <paramref name="parent"/> (the art rect). <paramref name="bar"/> is the bar's rect; x, y a floater's start.</summary>
        public void Add(int index, Rule rule, RectTransform bar, Transform parent, float x, float y, float size)
        {
            var s = new Stat { Rule = rule, X = x, Y = y, Floaters = new Floater[Pool] };
            if (bar != null)   // the lode have none: their plate changes width with the number, so their text takes the colour instead (<see cref="Tint"/>)
            {
                var rt = bar.sizeDelta;
                var white = new Color32(255, 255, 255, 255);
                s.Flash = Kit.Track(bar, -1, -1, rt.x + 2, rt.y + 2, new FrameStyle(white, white, white));
                s.Flash.canvasRenderer.SetAlpha(0f);
                s.Flash.gameObject.SetActive(false);
            }
            for (var i = 0; i < Pool; i++)
            {
                var text = Kit.Text(parent, "", x, y, Palette.White, size, 0, TextLook.Rim);   // left-aligned, beside the stat (outside it: the numbers on the bar stay readable)
                text.gameObject.SetActive(false);
                s.Floaters[i] = new Floater { Text = text };
            }
            stats[index] = s;
        }

        /// <summary>Moves where the next floaters of a stat start (the lode' plate grows with the number).</summary>
        public void SetStart(int index, float x) { if (stats[index] != null) stats[index].X = x; }

        /// <summary>The number of stat <paramref name="index"/> now. <paramref name="now"/> is the clock the animation runs on.</summary>
        public void Set(int index, double value, double max, float now)
        {
            var s = stats[index];
            if (s == null) return;
            if (!s.Known || max != s.Max) { s.Known = true; s.Last = value; s.Max = max; s.Pending = 0f; return; }   // the first look, or a new maximum: a new baseline, no news
            var delta = value - s.Last;
            s.Last = value;
            Note(s, delta, now);
        }

        /// <summary>A change of <paramref name="delta"/>: news if the stat's rule says so; it flashes the bar and is gathered for one floater.</summary>
        void Note(Stat s, double delta, float now)
        {
            if (delta == 0 || delta > 0 && !s.Rule.Gain || delta < 0 && !s.Rule.Loss) return;
            if (s.Pending != 0 && s.Pending > 0 != delta > 0) Emit(s, now);   // the other way: what was gathered goes out first
            if (s.Pending == 0f) s.PendingSince = now;
            s.Pending += delta;
            s.ChangedAt = now;
            s.FlashAt = now;
            s.FlashColor = delta > 0f ? s.Rule.GainColor : s.Rule.LossColor;
        }

        /// <summary>The lode now: they count to the new number over <see cref="CountSeconds"/> and a floater says the difference. Returns the number to show.</summary>
        public long Lode(long value, float now, int stat)
        {
            if (!lodeKnown) { lodeKnown = true; lodeFrom = lodeTo = value; return value; }
            if (value != lodeTo)
            {
                var shown = ShownLode(now);
                if (stats[stat] != null) Note(stats[stat], value - lodeTo, now);
                lodeFrom = shown; lodeTo = value; lodeAt = now;
            }
            return (long)System.Math.Round(ShownLode(now));
        }

        /// <summary>Counting: eased, ending exactly on the new number.</summary>
        double ShownLode(float now)
        {
            double t = (now - lodeAt) / CountSeconds;
            if (t >= 1) return lodeTo;
            if (t <= 0) return lodeFrom;
            return lodeFrom + (lodeTo - lodeFrom) * (1 - (1 - t) * (1 - t));
        }

        public bool CountingLode(float now) => now - lodeAt < CountSeconds;

        /// <summary>Moves the animations to <paramref name="now"/>: the flash steps, the floaters rise, gathered changes go out. Call every frame; it makes nothing while nothing animates.</summary>
        public void Update(float now)
        {
            foreach (var s in stats)
            {
                if (s == null) continue;
                if (s.Pending != 0f && (now - s.ChangedAt >= SettleSeconds || now - s.PendingSince >= MergeSeconds)) Emit(s, now);
                var age = now - s.FlashAt;
                var alpha = age < 0.08f ? 0.6f : age < 0.18f ? 0.35f : age < FlashSeconds ? 0.15f : 0f;
                if (s.Flash != null)
                {
                    if (alpha > 0f) { s.Flash.gameObject.SetActive(true); s.Flash.canvasRenderer.SetColor(s.FlashColor); s.Flash.canvasRenderer.SetAlpha(alpha); }
                    else if (s.Flash.gameObject.activeSelf) s.Flash.gameObject.SetActive(false);
                }
                foreach (var f in s.Floaters)
                {
                    var t = (now - f.Born) / FloatSeconds;
                    var live = t >= 0f && t < 1f;
                    if (!live) { if (f.Text.gameObject.activeSelf) f.Text.gameObject.SetActive(false); continue; }
                    if (!f.Text.gameObject.activeSelf) f.Text.gameObject.SetActive(true);
                    f.Text.MoveTo(f.X, f.Y - Rise * Mathf.Min(1f, t * 1.6f));   // up, quickly at first
                }
            }
        }

        /// <summary>Do any of the stat's pieces show now (the tests ask).</summary>
        public bool Flashing(int index) => stats[index] != null && (stats[index].Flash != null ? stats[index].Flash.gameObject.activeSelf : stats[index].FlashAt > -50f && Time.unscaledTime - stats[index].FlashAt < FlashSeconds);

        /// <summary>The colour a stat's text takes while it flashes (the lode): the gain or loss colour for the first moments, then <paramref name="normal"/>.</summary>
        public Color32 Tint(int index, float now, Color32 normal) => stats[index] != null && now - stats[index].FlashAt < FlashSeconds ? stats[index].FlashColor : normal;

        public string FloaterText(int index)
        {
            if (stats[index] == null) return null;
            foreach (var f in stats[index].Floaters) if (f.Text.gameObject.activeSelf) return f.Text.Text;
            return null;
        }

        void Emit(Stat s, float now)
        {
            var amount = (long)System.Math.Round(s.Pending);
            s.Pending = 0f;
            if (amount == 0) return;
            var f = s.Floaters[s.Next];
            s.Next = (s.Next + 1) % Pool;
            f.Born = now; f.X = s.X; f.Y = s.Y;
            f.Text.Color = amount > 0 ? s.Rule.GainColor : s.Rule.LossColor;
            f.Text.Text = (amount > 0 ? "+" : "-") + UiWords.Spaced(System.Math.Abs(amount));
            f.Text.MoveTo(f.X, f.Y);
            f.Text.gameObject.SetActive(true);
        }
    }
}
