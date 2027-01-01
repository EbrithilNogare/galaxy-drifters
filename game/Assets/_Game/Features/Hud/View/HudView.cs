using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Hud.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GD.Features.Hud.View
{
    /// <summary>The in-flight GUI (docs/design/07-ui-controls.md → GUI), built from the UI kit: the status panel top left, the round map top right with the place name, the menu row beside
    /// it, and the frames of the menu screens. It knows no other feature: what it shows is what the features put on <see cref="ViewContext.Hud"/> (their numbers, the station, who
    /// is angry, their screens), so a feature that is removed takes its part away. Reads the Sim afresh every frame. Runs after the other Views have drawn. Made again when the
    /// screen changes shape (phone or desktop, width).</summary>
    [DefaultExecutionOrder(140)]
    public sealed class HudView : MonoBehaviour
    {
        ViewContext view;
        HudTuning tuning;
        UiRoot root;
        ScreenFrame frame;
        StatusPanel status;
        MapPanel map;
        MenuPanel menu;

        public HudSlots Slots => view.Hud;
        public UiRoot Root => root;
        public UiRoot FrameRoot => frame.Root;
        /// <summary>The id of the menu screen that is open, or null.</summary>
        public string OpenScreen => frame.Open;
        public bool OverStation => map.OverStation;
        /// <summary>The title bar of the open screen: dragging it moves the window (pictures and tests).</summary>
        public UiMove ScreenBar => frame.Bar;
        public bool ScreenMoved => frame.Moved;
        /// <summary>The side of the map's rim that is lit toward the station (0 to 5, clockwise from the top point), -1 for none.</summary>
        public int StationSide => map.Side;
        /// <summary>The ships on the map corner now, without yours.</summary>
        public int ShipsOnMap => map.Ships;
        /// <summary>Where the key of that screen is on the row (its left edge, art pixels), NaN when it is not shown (the tests read it).</summary>
        public float MenuKeyX(string id) => menu.X(id);
        /// <summary>The key of that screen on the row (the tests press it); null when no key has it.</summary>
        public RectTransform MenuKey(string id) => menu.KeyOf(id);
        public int MenuButtons { get { var n = 0; for (var i = 0; i < MenuPanel.Entries.Length; i++) if (menu.Visible(i)) n++; return n; } }
        public bool BarShown(int i) => status.BarShown(i);
        public bool CaptionShown => menu.CaptionShown;

        /// <summary>The clock the status block's animations run on: real time, unless a picture or a test sets it (then the animation shows that moment).</summary>
        public float Clock => PoseTime ?? Time.unscaledTime;
        public float? PoseTime { get; set; }
        public bool StatFlashing(int stat) => status.Flashing(stat);
        public string StatFloater(int stat) => status.Floater(stat);
        public (string lode, string antimatter) Money => status.Money;

        public static HudView Start(ViewContext view)
        {
            var self = new GameObject("Hud").AddComponent<HudView>();
            self.view = view;
            self.tuning = HudTuning.Of(view.Data);
            view.Hud.TapMin = self.tuning.PhoneTapMin;
            view.Hud.Amount(HudSlots.Antimatter, (sim, id) => { var s = sim.World.Find<Antimatter>(); return s != null && s.Has(id) ? s.Get(id).Amount : (long?)null; });
            if (Application.isPlaying) UiRoot.EnsureEventSystem();   // the buttons need it (the Debug menu makes it too, when it is there)
            self.root = UiRoot.Create("Hud", 10, self.transform);
            self.frame = new ScreenFrame(self.transform, view.Hud, self.tuning.PhoneTapMin) { Outside = self.PressOutside, Leave = self.Back };
            view.Hud.Letters("close", "Esc");
            foreach (var (letter, screen) in Shortcuts) view.Hud.Letters(screen, letter.ToString());
            self.root.Resized += self.Build;
            self.Build();
            self.Draw();
            ScreenRemote.Open = self.opener = self.Show;
            view.ScreenNow = () => self ? self.OpenScreen : null;
            view.OpenScreen = self.Open;
            return self;
        }

        Action<string, float, string> opener;

        void OnDestroy()
        {
            if (ScreenRemote.Open == opener) ScreenRemote.Open = null;
            ShipLabels.Panels(Array.Empty<Rect>());
        }

        void Build()
        {
            Parts.Clear(root.Art);
            status = StatusPanel.Build(root, view.Hud);
            map = MapPanel.Build(root, view.Hud, tuning.MapRange, () => Open("Map"));
            menu = MenuPanel.Build(root, Open);
            menu.Refresh(map.OverStation);
            menu.SetOpen(frame.Open);
            Draw();
        }

        /// <summary>Makes the whole GUI again, as a change of the screen's shape does (a picture or a test wants a start with nothing seen before: the status block's animations judge a number by the last one they drew).</summary>
        public void Remake() => Build();

        string under;   // the screen the open one was opened from, when it is one that lies over others (HudSlots.Over)

        public void Open(string id)
        {
            under = !view.Hud.IsOver(id) ? null : frame.Open == id ? under : frame.Open;
            frame.Show(id);
            menu.SetOpen(id);
        }

        /// <summary>The player leaves the open screen (the cross, Escape, a press beside it): back to the one it was opened from, else to the flight.</summary>
        public void Back() { if (under != null) Open(under); else Close(); }

        public void Close()
        {
            under = null;
            frame.Close();
            menu.SetOpen(null);
        }

        /// <summary>A press beside the open screen's panel (the dim lies over the HUD): on another menu key it opens that screen, anywhere else it closes this one, unless the screen holds something
        /// half typed (<see cref="IScreenGuard"/>).</summary>
        public void PressOutside(Vector2 point, Camera camera)
        {
            var key = menu.KeyAt(point, camera);
            if (key != null && key != frame.Open) Open(key);
            else if (!frame.Guarded) Back();
        }

        /// <summary>What a scenario's snapshot asks, through <see cref="ScreenRemote"/>: opens a screen (empty text closes) and poses its own animation at a moment, on a tab.</summary>
        void Show(string id, float seconds, string tab)
        {
            if (string.IsNullOrEmpty(id)) { Close(); return; }
            Open(id);
            if (frame.Content) foreach (var screen in frame.Content.GetComponents<IScreenPose>()) screen.Pose(seconds, tab);
        }

        /// <summary>Pointing at a menu button (the pointer does it by itself; pictures and tests call it).</summary>
        public void Point(int index) => menu.Show(index);

        void Update()
        {
            var keys = Keyboard.current;
            if (keys == null) return;
            if (frame.Open != null && keys.escapeKey.wasPressedThisFrame) Back();
            foreach (var (letter, _) in Shortcuts) if (keys[letter].wasPressedThisFrame) Press(letter);
        }

        /// <summary>The letters that open a screen: the keys of the menu row from right to left, then the Map.</summary>
        public static readonly (Key letter, string screen)[] Shortcuts = MenuPanel.Letters();

        /// <summary>A letter of the keyboard (the user, 2027-01-01): P, O, I, U, Y, T open the keys of the menu row from right to left, M the Map; the same letter closes it again. Not while something is typed.</summary>
        public void Press(Key letter)
        {
            if (UiInput.Typing || frame.Guarded || menu.Of(letter) is not { } id) return;
            if (frame.Open == id) Close(); else Open(id);
        }

        void LateUpdate() => Draw();

        /// <summary>One frame of drawing (the editmode tests call it: Unity runs no LateUpdate there).</summary>
        public void Draw()
        {
            var sim = view.Driver.Sim;
            if (sim == null) return;
            status.Draw(view.Hud, sim, view.Player, root.Big, Clock);
            map.Draw(sim, view.Hud, view.Player, view.Camera);
            menu.Refresh(map.OverStation);
            menu.Badges(view.Hud, sim, view.Player);
            Cover();
            if (frame.Content) foreach (var screen in frame.Content.GetComponents<IScreenRefresh>()) screen.Refresh();   // an open screen follows the Sim
        }

        readonly List<Rect> covered = new List<Rect>(), shares = new List<Rect>();

        /// <summary>Tells the warning lines what of a phone's top is taken (<see cref="HudSlots.Take"/>), and the names over the ships what the HUD covers (<see cref="ShipLabels.Panels"/>).</summary>
        void Cover()
        {
            covered.Clear(); shares.Clear();
            var big = root.Big;
            status.Cover(view.Hud, covered);
            covered.Add(new Rect(MenuRow.MapX(root.Width, big), MenuRow.Margin, MenuRow.MapWidth(big), MenuRow.MapSize(big)));
            var keys = MenuButtons;
            if (keys > 0)
            {
                var from = MenuRow.Slot(0, keys, root.Width, big).x;
                covered.Add(new Rect(from, MenuRow.Margin, MenuRow.MapX(root.Width, big) - MenuRow.Gap - from, MenuRow.KeyHeight(big)));
            }
            foreach (var r in covered) shares.Add(root.Share(r));
            ShipLabels.Panels(shares);
            if (!big) covered.Clear();
            view.Hud.Take(covered, root.Scale);
        }

        /// <summary>Draws both canvases through a camera at this size (the editor's pictures: an overlay canvas is not in a camera's picture).</summary>
        public void DrawThrough(Camera camera, int width, int height, bool big)
        {
            root.DrawThrough(camera);
            frame.Root.DrawThrough(camera);
            root.Apply(width, height, big);
            frame.Root.Apply(width, height, big);
        }
    }
}
