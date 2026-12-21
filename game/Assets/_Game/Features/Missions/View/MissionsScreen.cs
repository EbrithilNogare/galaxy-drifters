using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Missions.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Missions.View
{
    /// <summary>The Missions screen: tabs Active, Contracts and Done on top. Active is the dispatch console (design 01): the orders on the left grouped Main and Contracts, the chosen one on the right
    /// as the tactical briefing (MissionsDetail.cs): Situation, Mission, Conditions, Support, Payment, then the buttons Hand in, Set course, Track and Drop.
    /// Contracts is the exchange (design 08, ContractsTab.cs), Done the missions finished with their history lines. Rebuilt when the orders, the hold or the dock change.</summary>
    public sealed partial class MissionsScreen : MonoBehaviour, IScreenRefresh, IScreenPose
    {
        public const int TabActive = 0, TabContracts = 1, TabDone = 2;
        static readonly Color32 Line = Palette.A(Palette.Holo, .15f), Fill = Palette.Hex("#ff9f3a"), RowOn = Palette.Hex("#0f3442e0");

        ViewContext view;
        bool big;
        int tab, z, rh;
        string chosen;   // the order shown on Active: "m" or "c<i>"
        int offer = -1;  // the row open on Contracts: an offer index, or -2 - i for contract i
        long shown = -1;
        RectTransform root;
        UiScroll orders;   // the left column of Active: it scrolls when the main order and three contracts do not fit (a phone); its place is kept across rebuilds
        float ordersAt;

        public int Tab => tab;

        public void Init(ViewContext view, bool big)
        {
            this.view = view; this.big = big;
            root = (RectTransform)transform;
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

        /// <summary>Scrolls the orders list of Active to the end (the pictures use it); true when it scrolls.</summary>
        public bool ScrollOrdersToEnd()
        {
            if (orders == null || !orders.Scrolls) return false;
            ordersAt = orders.Content.sizeDelta.y - orders.Viewport.rect.height;
            orders.Content.anchoredPosition = new Vector2(0, ordersAt);
            return true;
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
        }

        long Key()
        {
            if (!Orders(out var o)) return 0;
            var holds = Sim.World.Find<Hold>();
            long hold = holds != null && holds.Has(view.Player) ? (long)Hold.Hash(0, holds.Get(view.Player)) : 0;
            var docked = Sim.World.Bodies.Has(view.Player) && Dock.At(Sim.World, Sim.World.Bodies.Get(view.Player).Pos, out var d) ? d.Name.GetHashCode() : 0;
            return Away(o) * 524287L ^ o.Version * 1000003L ^ o.Refused * 7919L ^ hold * 31 ^ docked * 131L ^ MinutesLeft(o) * 65599L ^ Loadout.Quick(Sim.World, view.Player).Key * 104729L ^ (long)tab << 40 ^ (long)offer << 48 ^ (chosen ?? "").GetHashCode();
        }

        /// <summary>The words that say how far the place of a delivery is while the parts are aboard, hashed: the screen draws itself again when they change.</summary>
        long Away(in Orders o)
        {
            var m = MissionsFeature.Current(view.Data, o);
            if (m == null || !m.Delivers || (m.Loads && o.Progress < 1) || !Sim.World.Bodies.Has(view.Player)) return 0;
            return MissionsView.Away(Sim.World.Bodies.Get(view.Player).Pos, m.Goal).GetHashCode();
        }

        int MinutesLeft(in Orders o) => System.Math.Max(0, (o.OffersAt - Sim.Tick + Simulation.TickRate * 60 - 1) / (Simulation.TickRate * 60));

        void Build()
        {
            if (orders != null) ordersAt = orders.Content.anchoredPosition.y;
            orders = null;
            for (var i = root.childCount - 1; i >= 0; i--) { var child = root.GetChild(i).gameObject; if (Application.isPlaying) Destroy(child); else DestroyImmediate(child); }
            shown = Key();
            if (!Orders(out var o)) return;
            ship = Loadout.Read(view.Data, Sim.World, view.Player);
            int w = (int)root.sizeDelta.x, h = (int)root.sizeDelta.y, x = 0;
            string[] names = { "Active", "Contracts", "Done " + (o.MainDone.Count + o.ContractsDone) };
            for (int i = 0; i < names.Length; i++)
            {
                int index = i, bw = UiFont.WidthUnits((names[i]), z) + 28 * z;
                Kit.Button(root, x, 0, bw, rh, names[i], () => Show(index), z).SetOn(tab == i);
                x += bw + 6 * z;
            }
            int top = rh + 10 * z;
            if (tab == TabContracts) Contracts(o, top, w, h - top);
            else if (tab == TabDone) Done(o, top, w);
            else Active(o, top, w, h - top);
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
            Kit.Text(list, "Main / Milky Way", 4 * z, y, Palette.Dim, z);
            Kit.Text(list, o.MainDone.Count + " / " + all.Count, lw - 4 * z, y, Palette.Dim, z, 1);
            y += 12 * z;
            var mainRows = main != null ? Check(o, MissionsFeature.Main) : null;
            if (main != null && main.Delivers) y = ListRow(o, MissionsFeature.Main, main.Name, !main.Loads ? "Fly to " + main.Goal.Who : o.Progress < 1 ? "Load at " + main.Station : "Carry to " + main.Goal.Who, o.Progress, 2, y, lw, mainRows, list);
            else if (main != null && main.Hunts) y = ListRow(o, MissionsFeature.Main, main.Name, "Destroy " + o.Progress + " / " + main.N + " " + MainMission.Foe, o.Progress, main.N, y, lw, mainRows, list);
            else if (main != null) y = ListRow(o, MissionsFeature.Main, main.Name, "Bring " + o.Progress + " / " + main.N + " " + ResName(main.Resource), o.Progress, main.N, y, lw, mainRows, list);
            else { Kit.Text(list, "Earth has no new orders yet.", 6 * z, y + 4 * z, Palette.Dim, z); y += rh; }
            y += 8 * z;
            var tuning = ContractTuning.Of(view.Data);
            Kit.Text(list, "Contracts", 4 * z, y, Palette.Dim, z);
            Kit.Text(list, o.Active.Count + " / " + tuning.Slots + " slots", lw - 4 * z, y, Palette.Dim, z, 1);
            y += 12 * z;
            for (int i = 0; i < o.Active.Count; i++)
            {
                var j = o.Active[i];
                y = ListRow(o, MissionsFeature.Contract(i), j.N + " " + ResName(j.Resource), tuning.From + " / " + j.Pay + " LD", j.Done, j.N, y, lw, Check(o, j), list);
            }
            if (o.Active.Count < tuning.Slots)
            {
                Kit.Button(list, 0, y, lw, rh, "Take a contract", () => Show(TabContracts), z);
                y += rh;
            }
            orders.SetContentHeight(y + 4 * z);
            orders.Content.anchoredPosition = new Vector2(0, Mathf.Clamp(ordersAt, 0, Mathf.Max(0, y + 4 * z - h)));
            if (chosen == null) { Empty(lw + 16 * z, top, w - lw - 16 * z); return; }
            Detail(o, lw + 16 * z, top, w - lw - 16 * z, h);
        }

        int ListRow(in Orders o, string key, string name, string sub, int have, int need, int y, int lw, List<ReadyRow> rows, Transform list)
        {
            int rowH = 48 * z;
            var on = key == chosen;
            var card = Kit.Card(list, 0, y, lw, rowH, 6, on ? FrameStyle.Tint(Palette.Holo, .9f, .2f) : FrameStyle.Row);
            card.raycastTarget = true;
            card.gameObject.AddComponent<Button>().onClick.AddListener(() => Show(TabActive, key));
            Kit.Text(card.transform, name, 8 * z, 6 * z, Palette.White, z);
            Kit.Text(card.transform, sub, 8 * z, 17 * z, Palette.Dim, z);
            if (o.Track == key) Kit.Text(card.transform, "HUD", lw - 8 * z, 6 * z, Palette.Good, z, 1);
            Chip(card.transform, rows, 8 * z, 28 * z);
            Progress(card.transform, 8 * z, 40 * z, lw - 16 * z, 3 * z, have, need);
            return y + rowH + 4 * z;
        }

        void Empty(int x, int top, int w)
        {
            Kit.Text(root, "No orders.", x + w / 2f, top + 40 * z, Palette.Dim, 2 * z, .5f);
            Kit.Text(root, "Earth says that is normal. Take a contract.", x + w / 2f, top + 64 * z, Palette.Dim, z, .5f);
            Kit.Button(root, x + w / 2 - 70 * z, top + 84 * z, 140 * z, rh, "Contracts", () => Show(TabContracts), z);
        }


        /// <summary>Set course: opens the Map on the star system of the order's open step with its flag picked (the Map's card tells the way), and, when that step is in the system the ship is in, points the ship at it
        /// (Core's move command, like a tap there): at <paramref name="place"/> when there is one, else the station's dock.</summary>
        void SetCourse(string key, Vec2? place, string station)
        {
            var flags = new List<OrderFlag>();
            if (Orders(out var o)) OrderFlags.Of(view.Data, MissionsView.Home(view), o, res => Hold.Count(Sim.World, view.Player, res), flags);
            Vec2? dock = station != null && MissionsView.DockOf(Sim.World, station, out var pos) ? pos : (Vec2?)null;
            var (system, moveTo) = OrderFlags.Course(flags, key, view.Hud.Here?.Id, place, dock);
            if (moveTo.HasValue) Sim.Send(new Command(Commands.MoveTo, view.Player, moveTo.Value));
            if (system != null) ScreenRemote.Open?.Invoke("Map", -1f, "Galaxy-" + system);
        }
    }
}
