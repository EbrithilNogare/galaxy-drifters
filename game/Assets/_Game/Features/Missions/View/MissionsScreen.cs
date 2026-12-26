using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Missions.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Missions.View
{
    /// <summary>The Missions screen: tabs Active, Contracts and Done on top. Active is the dispatch console (design 01): the orders on the left grouped Main and Contracts, on the right the holo table
    /// (MissionsScreen.Table.cs) and under it the chosen order's tactical briefing (MissionsDetail.cs, MissionsScreen.Console.cs): Situation, Mission, Conditions, Support, Payment, and the buttons Hand in,
    /// Set course, Track and Drop. On a phone the screen is the thumb deck (MissionsDeck.cs). Contracts is the exchange (design 08, ContractsTab.cs), Done the missions finished with their history lines;
    /// on a desktop the panel is as high as those two need. Rebuilt when the orders, the hold, the dock or the ship's place change.</summary>
    [ExecuteAlways]   // OnDestroy in edit mode too: the table's picture is let go with the screen
    public sealed partial class MissionsScreen : MonoBehaviour, IScreenRefresh, IScreenPose
    {
        public const int TabActive = 0, TabContracts = 1, TabDone = 2;
        static readonly Color32 Line = Palette.A(Palette.Holo, .15f), Fill = Palette.Chosen, RowOn = Palette.Hex("#0f3442e0");

        ViewContext view;
        bool big;
        int tab, z, rh;
        string chosen;   // the order shown on Active: "m" or "c<i>"
        int offer = -1;  // the row open on Contracts: an offer index, or -2 - i for contract i
        long shown = -1;
        RectTransform root;
        UiScroll orders;   // the left column of Active: it scrolls when the main order and three contracts do not fit; its place is kept across rebuilds
        float ordersAt;

        public int Tab => tab;

        public void Init(ViewContext view, bool big)
        {
            this.view = view; this.big = big;
            root = (RectTransform)transform;
            Backdrop.Show(root, MenuPattern.StarChart);
            z = big ? 2 : 1; rh = big ? view.Hud.TapMin : 24;
            if (Orders(out var o) && o.Track != null) chosen = o.Track;
            if (MissionsFeature.Current(view.Data, o) == null && o.Active.Count == 0) tab = TabContracts;   // nothing to do: show what can be taken
            Build();
        }

        /// <summary>Shows a tab and (on Active) an order; the pictures and tests use it.</summary>
        public void Show(int tabIndex, string order = null)
        {
            tab = tabIndex;
            if (order != null) chosen = order;
            Build();
        }

        /// <summary>For scenarios: shows the tab named "Active", "Contracts" or "Done" (the screen has no animation, so the seconds mean nothing).</summary>
        public void Pose(float seconds, string tabName)
        {
            var i = System.Array.IndexOf(new[] { "Active", "Contracts", "Done" }, tabName);
            if (i >= 0) Show(i);
        }

        /// <summary>Opens a row of the Contracts tab (an offer index); the pictures use it.</summary>
        public void OpenRow(int offerIndex)
        {
            offer = offerIndex;
            Build();
        }

        Simulation Sim => view.Driver.Sim;

        bool Orders(out Orders o)
        {
            var store = Sim?.World.Find<Orders>();
            if (store == null || !store.Has(view.Player)) { o = new Orders { MainDone = new List<string>(), Active = new List<Job>(), Offers = new List<Job>() }; return false; }
            o = store.Get(view.Player);
            return true;
        }

        void Send(string type) => Sim.Send(new Command(type, view.Player));

        public void Refresh()
        {
            if (Key() != shown) Build();
            if (Application.isPlaying) Tick(Time.unscaledDeltaTime);   // the hologram building and its running dashes
        }

        long Key()
        {
            if (!Orders(out var o)) return 0;
            var holds = Sim.World.Find<Hold>();
            long hold = holds != null && holds.Has(view.Player) ? (long)Hold.Hash(0, holds.Get(view.Player)) : 0;
            var salvage = Sim.World.Find<Salvage>();
            if (salvage != null && salvage.Has(view.Player)) hold = (long)Salvage.Hash((ulong)hold, salvage.Get(view.Player));   // a wreck picked up can fill an order
            var docked = Sim.World.Bodies.Has(view.Player) && Dock.At(Sim.World, Sim.World.Bodies.Get(view.Player).Pos, out var d) ? d.Name.GetHashCode() : 0;
            var place = !big && tab == TabActive ? Place() : 0;   // only the table shows where the ship is: elsewhere a flying ship must not remake a list being read
            return place * 15485863L ^ Away(o) * 524287L ^ o.Version * 1000003L ^ o.Refused * 7919L ^ hold * 31 ^ docked * 131L ^ MinutesLeft(o) * 65599L ^ Loadout.Quick(Sim.World, view.Player).Key * 104729L ^ (long)tab << 40 ^ (long)offer << 48 ^ (chosen ?? "").GetHashCode();
        }

        /// <summary>The words that say how far the place of a delivery is while the parts are aboard, hashed: the screen draws itself again when they change.</summary>
        long Away(in Orders o)
        {
            var m = MissionsFeature.Current(view.Data, o);
            if (m == null || !m.Delivers || (m.Loads && o.Progress < 1) || !Sim.World.Bodies.Has(view.Player)) return 0;
            return MissionsView.Away(Sim.World.Bodies.Get(view.Player).Pos, m.To(o.Progress)).GetHashCode();
        }

        /// <summary>The system the ship is in and, coarsely, where in it (the table's "You" follows).</summary>
        long Place()
        {
            var at = Sim.World.Bodies.Has(view.Player) ? Sim.World.Bodies.Get(view.Player).Pos : new Vec2(1e6f, 1e6f);
            return (view.Hud.Here?.Id.GetHashCode() ?? 0) * 7919L + Mathf.RoundToInt(at.X / 60f) * 4099L + Mathf.RoundToInt(at.Y / 60f);
        }

        int MinutesLeft(in Orders o) => System.Math.Max(0, (o.OffersAt - Sim.Tick + Simulation.TickRate * 60 - 1) / (Simulation.TickRate * 60));

        void Build()
        {
            if (orders != null) ordersAt = orders.Content.anchoredPosition.y;
            orders = null;
            SaveCard();
            for (var i = root.childCount - 1; i >= 0; i--) Scrap.Kill(root.GetChild(i).gameObject);
            shown = Key();
            if (!Orders(out var o)) return;
            ship = Loadout.Read(view.Data, Sim.World, view.Player);
            var panel = root.GetComponent<ScreenPanel>();
            int w = (int)root.sizeDelta.x, h = panel ? panel.Room : (int)root.sizeDelta.y, x = 0;
            if (big) { DropTable(); Phone(o, w, h); return; }   // a phone: the thumb deck (MissionsDeck.cs)
            string[] names = { "Active", "Contracts", "Done " + (o.MainDone.Count + o.ContractsDone) };
            for (int i = 0; i < names.Length; i++)
            {
                int index = i, bw = UiFont.WidthUnits((names[i]), z) + 28 * z;
                Kit.Button(root, x, 0, bw, rh, names[i], () => Show(index), z).SetOn(tab == i);
                x += bw + 6 * z;
            }
            int top = rh + 10 * z;
            var high = h;   // Active takes all the room, the lists only what they need
            if (tab != TabActive)
            {
                DropTable();
                high = tab == TabContracts ? Contracts(o, top, w, h - top) : Done(o, top, w, h - top);
            }
            else Active(o, top, w, h - top);
            if (panel) panel.Fit(high);
            if (o.Message != null) Kit.Text(root, o.Message, w, (rh - 7 * z) / 2f, Palette.Bad, z, 1);
        }

        // ---- Active

        void Active(in Orders o, int top, int w, int h)
        {
            var main = MissionsFeature.Current(view.Data, o);
            if (chosen == null || !MissionsView.Want(view, o, chosen, out _, out _, out _)) chosen = main != null ? MissionsFeature.Main : o.Active.Count > 0 ? MissionsFeature.Contract(0) : null;
            int lw = Mathf.Clamp(w * 38 / 100, 150 * z, 340 * z), y = 0;
            orders = UiScroll.Make(root, 0, top, lw, h);
            var list = orders.Content;
            var all = view.Data.Get(MainMission.Topic());
            Kit.Text(list, "Main / " + (main ?? all[all.Count - 1]).Chapter, 4 * z, y, Palette.Dim, z);
            Kit.Text(list, o.MainDone.Count + " / " + all.Count, lw - 4 * z, y, Palette.Dim, z, 1);
            y += 12 * z;
            var mainRows = main != null ? Check(o, MissionsFeature.Main) : null;
            if (main != null && main.Delivers) y = ListRow(o, MissionsFeature.Main, main.Name, !main.Loads ? "Fly to " + main.Goal.Who : o.Progress < 1 ? "Load at " + main.Station : "Carry to " + main.Goal.Who, o.Progress, main.Marks.Length > 0 ? main.N : 2, y, lw, mainRows, list);
            else if (main != null && main.Counts) y = ListRow(o, MissionsFeature.Main, main.Name, main.Count(o.Progress, main.Resource == null ? null : ResName(main.Resource)), o.Progress, main.N, y, lw, mainRows, list);
            else if (main != null) y = ListRow(o, MissionsFeature.Main, main.Name, Halves(o, MissionsFeature.Main, main.N, o.Progress, ResName(main.Resource)), o.Progress, main.N, y, lw, mainRows, list, Picked(o, MissionsFeature.Main));
            else { Kit.Text(list, "Earth has no new orders yet.", 6 * z, y + 4 * z, Palette.Dim, z); y += rh; }
            y += 8 * z;
            var tuning = ContractTuning.Of(view.Data);
            Kit.Text(list, "Contracts", 4 * z, y, Palette.Dim, z);
            Kit.Text(list, o.Active.Count + " / " + tuning.Slots + " slots", lw - 4 * z, y, Palette.Dim, z, 1);
            y += 12 * z;
            for (int i = 0; i < o.Active.Count; i++)
            {
                var j = o.Active[i];
                var dest = j.Delivers ? tuning.Deliver?.Route(j.To) : null;
                y = ListRow(o, MissionsFeature.Contract(i), MissionsFeature.JobName(view.Data, j), (dest != null ? tuning.From + " > " + dest.Name : Halves(o, MissionsFeature.Contract(i), j.N, j.Done, null)) + " / " + j.Pay + UiWords.LD, Have(j), Need(j), y, lw, Check(o, j), list, Picked(o, MissionsFeature.Contract(i)));
            }
            if (o.Active.Count < tuning.Slots)
            {
                Kit.Button(list, 0, y, lw, rh, "Take a contract", () => Show(TabContracts), z);
                y += rh;
            }
            orders.SetContentHeight(y + 4 * z);
            orders.Content.anchoredPosition = new Vector2(0, Mathf.Clamp(ordersAt, 0, Mathf.Max(0, y + 4 * z - h)));
            Console(o, lw + 16 * z, top, w - lw - 16 * z, top + h);
        }

        /// <summary>How much of a collect order is picked up: handed in or in the hold for it (<see cref="PickedUp"/>).</summary>
        int Picked(in Orders o, string key) => MissionsView.Picked(Sim, view.Player, MissionsFeature.Current(view.Data, o), o, key);

        /// <summary>The open half of a collect order, short: "Pick up 5 of 200 Copper", then "Deliver 0 of 200 Copper".</summary>
        string Halves(in Orders o, string key, int n, int done, string name)
        {
            var picked = Picked(o, key);
            return (picked < n ? "Pick up " + picked : "Deliver " + done) + " of " + n + (name == null ? "" : " " + name);
        }

        int ListRow(in Orders o, string key, string name, string sub, int have, int need, int y, int lw, List<ReadyRow> rows, Transform list, int picked = 0)
        {
            int rowH = 48 * z;
            var on = key == chosen;
            var card = Kit.Card(list, 0, y, lw, rowH, 5, on ? FrameStyle.Tint(Palette.Holo, .9f, .2f) : FrameStyle.Row);
            card.raycastTarget = true;
            card.gameObject.AddComponent<Button>().onClick.AddListener(() => Show(TabActive, key));
            Kit.Text(card.transform, name, 8 * z, 6 * z, Palette.White, z);
            Kit.Text(card.transform, sub, 8 * z, 17 * z, Palette.Dim, z);
            if (o.Track == key) Kit.Text(card.transform, "HUD", lw - 8 * z, 6 * z, Palette.Good, z, 1);
            Chip(card.transform, rows, 8 * z, 28 * z);
            Progress(card.transform, 8 * z, 40 * z, lw - 16 * z, 3 * z, have, need, picked);
            return y + rowH + 4 * z;
        }

        /// <summary>Set course: opens the Map on the star system of the order's open step with its flag picked (the Map's card tells the way), and, when that step is in the system the ship is in, points the ship at it
        /// (Core's move command, like a tap there): at <paramref name="place"/> when there is one, else the station's dock.</summary>
        void SetCourse(string key, Vec2? place, string station)
        {
            var flags = new List<OrderFlag>();
            if (Orders(out var o)) OrderFlags.Of(view.Data, MissionsView.Home(view), o, res => Held.Count(Sim.World, view.Player, res), flags);
            Vec2? dock = station != null && MissionsView.DockOf(Sim.World, station, out var pos) ? pos : (Vec2?)null;
            var (system, moveTo) = OrderFlags.Course(flags, key, view.Hud.Here?.Id, place, dock);
            if (moveTo.HasValue) Sim.Send(new Command(Commands.MoveTo, view.Player, moveTo.Value));
            if (system != null) ScreenRemote.Open?.Invoke("Map", -1f, "Universe-" + system);
        }
    }
}
