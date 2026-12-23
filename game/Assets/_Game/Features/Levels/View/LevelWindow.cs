using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Levels.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GD.Features.Levels.View
{
    /// <summary>The level window (docs/design/07-ui-controls.md → GUI): a press on the level badge hangs a narrow panel under the status panel, at the left edge, so the ship in the middle stays in sight while the game goes on. On top the XP
    /// to the next level and, until it is reached, to the last level of the year plan (data/levels.json), under them the lane of levels (<see cref="LevelLane"/>), opened at the player's. A press outside closes it (and still works the HUD key it lands on),
    /// so do the badge, Escape and any menu screen that opens. Its own canvas, above the HUD and under the screens.</summary>
    [DefaultExecutionOrder(151)]
    public sealed class LevelWindow : MonoBehaviour
    {
        /// <summary>Above the daily reward's panel (45), under the HUD's screens (50).</summary>
        const int Order = 46;

        sealed class Outside : MonoBehaviour, IPointerClickHandler
        {
            public System.Action<PointerEventData> Do;
            public void OnPointerClick(PointerEventData e) => Do(e);
        }

        ViewContext view;
        UiRoot root;
        LevelTuning tuning;
        UiStatRow next, total;
        LevelLane lane;
        RectTransform card;
        int shownXp, shownLevel;
        readonly List<RaycastResult> hits = new List<RaycastResult>();

        public bool Open { get; private set; }
        public UiRoot Root => root;
        public RectTransform Card => card;
        public LevelLane Lane => lane;
        /// <summary>The two bars' numbers, "have/need" (the tests read them).</summary>
        public string NextText => next.Value;
        public string TotalText => total ? total.Value : "";

        public static LevelWindow Start(ViewContext view, Transform parent)
        {
            var self = new GameObject("Level window").AddComponent<LevelWindow>();
            self.transform.SetParent(parent, false);
            self.view = view;
            self.tuning = LevelTuning.Of(view.Data);
            self.root = UiRoot.Create("Level window", Order, self.transform);
            self.root.Resized += () => { self.at = null; self.Rebuild(); };   // another screen: the usual place
            view.Hud.LevelPress = self.Toggle;
            return self;
        }

        Vector2? at;   // where the player dragged it, until it is closed
        /// <summary>What drags the window (pictures and tests).</summary>
        public UiMove Bar { get; private set; }

        public void Toggle() => Show(!Open);

        public void Show(bool open)
        {
            Open = open; at = null;
            view.Hud.LevelOpen = open;
            Rebuild();
        }

        void Update()
        {
            if (!Open) return;
            var keys = Keyboard.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame) Show(false);
            Refresh();
        }

        /// <summary>Closes under a menu screen, else follows the Sim: new numbers when XP came, the lane again when a level did (tests and pictures call it; they have no frames).</summary>
        public void Refresh()
        {
            if (Open && view.Hud.HeaderBand != null) Show(false);   // a menu screen opened over it
            if (!Open || !Now(out var x)) return;
            if (!card || x.Level != shownLevel) Rebuild();
            else if (x.Xp != shownXp) Numbers(x);
        }

        bool Now(out Experience x)
        {
            x = default;
            var store = view.Driver.Sim?.World.Find<Experience>();
            if (store == null || !store.Has(view.Player)) return false;
            x = store.Get(view.Player);
            return true;
        }

        /// <summary>Draws the window's canvas through a camera at this size (the editor's pictures and the tests).</summary>
        public void DrawThrough(Camera camera, int width, int height, bool big)
        {
            root.DrawThrough(camera);
            root.Apply(width, height, big);
            Rebuild();   // the HUD may have moved the status panel's end since
        }

        static void Clear(Transform parent)
        {
            for (var i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child); else DestroyImmediate(child);
            }
        }

        void Rebuild()
        {
            Clear(root.Full); Clear(root.Art);
            card = null; lane = null;
            if (!Open || !Now(out var x)) return;
            var zf = root.Big ? 1.6f : 1f;
            if (!at.HasValue)   // dragged aside, a press beside it is the game's
            {
                var back = Kit.Rect("Outside", root.Full, 0, 0, root.FullWidth, root.FullHeight).gameObject.AddComponent<Image>();
                back.color = Color.clear; back.canvasRenderer.cullTransparentMesh = false;
                back.gameObject.AddComponent<Outside>().Do = PressOutside;
            }

            int left = Mathf.RoundToInt(view.Hud.StatusLeft), y = Mathf.RoundToInt(view.Hud.StatusBottom) + 6, pad = R(9 * zf);
            int w = Mathf.Min(R(250 * zf), root.Width - left - 8), h = Mathf.Min(R(330 * zf), root.Height - y - 8);
            var panel = Kit.Notch(root.Art, left, y, w, h, Frames.NotchSmall, FrameStyle.Screen);
            panel.raycastTarget = true;   // a press on the panel is not a press outside it
            card = panel.rectTransform;
            var cross = root.Big ? view.Hud.TapMin : 20;
            Bar = Kit.TitleBar(card, w, cross + 16, cross, 8, 8, () => Show(false), () => { if (!at.HasValue) Clear(root.Full); at = card.anchoredPosition; });
            if (at.HasValue) card.anchoredPosition = at.Value;

            float size = .8f * zf;
            var toGo = x.Level < tuning.Last;   // the year plan's last level is behind: only the next one is left to count to
            string toNext = "XP to level " + (x.Level + 1), toLast = "XP to level " + tuning.Last;
            int rowH = R(14 * zf), words = Mathf.Max(UiFont.WidthUnits(toNext, size), UiFont.WidthUnits(toLast, size)) + R(4 * zf);
            var most = LevelsFeature.TotalAt(tuning.Last, tuning.PerLevel);
            var numbers = UiFont.WidthUnits("/" + most, size) + R(3 * zf);
            UiStatRow Row(int top, string name, string icon)
            {
                Kit.Text(card, name, pad, top + (rowH - UiFont.Cap * size) / 2f, Palette.Label, size);
                return Kit.StatRow(card, pad + words, top, w - 2 * pad - words - cross - 4, rowH, R(10 * zf), icon, Palette.Holo, size, numbers);
            }
            next = Row(pad, toNext, "Chevron");
            total = toGo ? Row(pad + R(17 * zf), toLast, "Star") : null;
            var listTop = pad + R((toGo ? 37 : 20) * zf);
            Kit.Rule(card, pad, listTop - R(3 * zf), w - 2 * pad, .25f);

            var unlocks = new List<Unlock>();
            view.Hud.CollectUnlocks(view.Driver.Sim, view.Player, unlocks);
            lane = LevelLane.Build(card, 4, listTop, w - 8, h - listTop - 6, zf, x.Level, tuning, view.Hud.Rank, unlocks);
            shownLevel = x.Level;
            Numbers(x);
        }

        void Numbers(in Experience x)
        {
            shownXp = x.Xp;
            next.Set(x.Have, x.Need, 0f);
            if (total) total.Set(x.Xp, LevelsFeature.TotalAt(tuning.Last, tuning.PerLevel), 0f);
            lane.Light(x.Need > 0 ? (float)x.Have / x.Need : 0f);
        }

        /// <summary>A press beside the window: it goes on to the HUD's key under it, if there is one (one press opens a menu from here; the badge itself closes), and the window closes. The world never gets it: the ship does not turn.</summary>
        void PressOutside(PointerEventData e)
        {
            hits.Clear();
            if (EventSystem.current) EventSystem.current.RaycastAll(e, hits);
            foreach (var hit in hits)
            {
                if (hit.gameObject.transform.IsChildOf(root.transform)) continue;
                var key = hit.gameObject.GetComponentInParent<Button>();
                if (key) ExecuteEvents.Execute(key.gameObject, e, ExecuteEvents.pointerClickHandler);
                break;
            }
            if (Open) Show(false);
        }

        static int R(float v) => Mathf.RoundToInt(v);
    }
}
