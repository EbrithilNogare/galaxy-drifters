using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Daily.Sim;
using GD.UI;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace GD.Features.Daily.View
{
    /// <summary>The daily reward's View (docs/design/08-progress.md → Daily reward): tells the Sim what calendar day it is on the player's own clock (<see cref="DailyFeature.DayOf"/>: on the first look at a Sim, and when midnight passes
    /// while the game runs; never to a frozen clock, so scenarios and pictures are not touched) and shows the panel (<see cref="DailyPanel"/>) while a reward waits: a Take key sends <see cref="DailyFeature.Take"/>, and when the Sim has paid
    /// the panel stays a moment showing the day done and what it gave. Its cross closes it: while the reward still waits a key with a dot stands in its place and opens it again (for that day; a new day or a new start shows the panel).
    /// The panel does not pause the game, and a start that finds the reward still waiting shows it again. Own canvas above the HUD; reads the state afresh every frame.</summary>
    [DefaultExecutionOrder(150)]
    public sealed class DailyView : MonoBehaviour
    {
        const float Thanks = 2.2f, Poll = 5f;
        /// <summary>Its name among the panels at the bottom centre (HudSlots.Bottom).</summary>
        const string Bottom = "daily";
        /// <summary>The canvas order: under the HUD's screens (50), so an open screen covers the panel and takes the presses, never the other way round.</summary>
        public const int Order = 45;
#if !(UNITY_WEBGL && !UNITY_EDITOR)
        static readonly System.DateTime Epoch = new System.DateTime(1970, 1, 1);
#endif

        ViewContext view;
        DailyTuning tuning;
        UiRoot root;
        Simulation reported;
        long reportedDay = -1;
        float nextPoll;
        int shownPlace;
        bool shownTaken, shownClosed;
        Simulation closedSim;   // the game and the day whose card the player closed
        long closedDay;
        UiButton closedKey;
        float thanksUntil;
        int thanksPlace;
        DailyCard card;

        /// <summary>Whether the panel is on screen.</summary>
        public bool Showing => card.Card;
        /// <summary>The Take key, or null when nothing waits (or the reward was just taken).</summary>
        public UiButton TakeKey => card.Take;
        /// <summary>The card's cross (null when the card is not shown) and the key that stands for a closed card (null while there is none).</summary>
        public UiButton CrossKey => card.Cross;
        public UiButton ClosedKey => closedKey;
        /// <summary>The panel's card (null when it is not shown) and the canvas it stands in.</summary>
        public RectTransform CardRect => card.Card ? card.Card.rectTransform : null;
        public UiRoot Root => root;
        /// <summary>The place in the row (1 = day 1) the panel shows.</summary>
        public int Place => shownPlace;

        public static DailyView Start(ViewContext view)
        {
            var self = new GameObject("Daily reward").AddComponent<DailyView>();
            self.view = view;
            self.tuning = DailyTuning.Of(view.Data);
            self.root = UiRoot.Create("Daily reward", Order, self.transform);
            self.root.Resized += self.Rebuild;
            view.Hud.Bottom(Bottom, 0f);   // the first panel at the bottom: others stand on it
            return self;
        }

        /// <summary>The calendar day of the player's own clock: whole days since 1 January 1970, by local time. On the web the browser says it (Plugins/DailyClock.jslib: Unity's DateTime.Now often answers UTC there); elsewhere DateTime.Now.</summary>
#if UNITY_WEBGL && !UNITY_EDITOR
        public static long Today() => GD_LocalDay();

        [DllImport("__Internal")] static extern int GD_LocalDay();
#else
        public static long Today() => (long)(System.DateTime.Now.Date - Epoch).TotalDays;
#endif

        void Update() => Refresh();

        /// <summary>One look: report the day when it is time, then show or hide the panel by what the Sim holds (tests and pictures call it; they have no frames).</summary>
        public void Refresh()
        {
            var sim = view.Driver.Sim;
            if (sim == null) return;
            if (!view.Driver.Frozen && (sim != reported || Time.unscaledTime >= nextPoll))
            {
                nextPoll = Time.unscaledTime + Poll;
                var day = Today();
                if (sim != reported || day != reportedDay)
                {
                    sim.Send(new Command(DailyFeature.DayOf(day), view.Player));
                    reported = sim; reportedDay = day;
                }
            }
            var state = DailyFeature.Of(sim.World, view.Player);
            bool waiting = state.HasValue && state.Value.Waiting;
            int place = waiting ? state.Value.Next : 0;
            if (waiting) thanksUntil = 0f;
            else if (shownPlace > 0 && !shownTaken && Showing && state.HasValue && state.Value.Taken > 0 && state.Value.Streak == shownPlace)
            {
                thanksUntil = Time.unscaledTime + Thanks; thanksPlace = shownPlace;   // the Sim paid what the panel offered: say so for a moment
            }
            bool thanks = thanksUntil > 0f && Time.unscaledTime < thanksUntil;
            if (thanksUntil > 0f && !thanks) thanksUntil = 0f;
            var want = waiting ? place : thanks ? thanksPlace : 0;
            if (!waiting) closedSim = null;
            var closed = waiting && closedSim == sim && closedDay == state.Value.Seen;
            if (want != shownPlace || thanks != shownTaken || closed != shownClosed) { shownPlace = want; shownTaken = thanks; shownClosed = closed; Rebuild(); }
        }

        /// <summary>The card's cross: the card goes, and if its reward still waits the key stands for it (drawn at the next look).</summary>
        void Close()
        {
            var sim = view.Driver.Sim;
            var state = sim == null ? null : DailyFeature.Of(sim.World, view.Player);
            if (!state.HasValue) return;
            closedSim = sim; closedDay = state.Value.Seen; thanksUntil = 0f;
        }

        /// <summary>Draws the panel's canvas through a camera at this size (the editor's pictures).</summary>
        public void DrawThrough(Camera camera, int width, int height, bool big)
        {
            root.DrawThrough(camera);
            root.Apply(width, height, big);
        }

        void Rebuild()
        {
            for (var i = root.Art.childCount - 1; i >= 0; i--)
            {
                var child = root.Art.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child); else DestroyImmediate(child);
            }
            card = default;
            closedKey = null;
            view.Hud.Bottom(Bottom, 0f);
            if (shownPlace <= 0) return;
            if (shownClosed) closedKey = DailyPanel.Closed(root, view.Hud.TapMin, () => closedSim = null);
            else card = DailyPanel.Build(root, tuning, shownPlace, shownTaken, view.Hud.TapMin, () => view.Driver.Sim?.Send(new Command(DailyFeature.Take, view.Player)), Close);
            var rt = shownClosed ? (RectTransform)closedKey.transform : card.Card.rectTransform;
            rt.anchoredPosition += new Vector2(0f, view.Hud.BottomUnder(Bottom));   // over the panels said before it (none today)
            view.Hud.Bottom(Bottom, root.Height + rt.anchoredPosition.y);   // from its top to the screen's bottom
        }
    }
}
