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
    /// with Earth's words, the objective and its progress, the reward and the buttons Hand in, Set course, Track and Drop (design 01's right column is left out: its reward and buttons sit under the order).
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
            return Away(o) * 524287L ^ o.Version * 1000003L ^ o.Refused * 7919L ^ hold * 31 ^ docked * 131L ^ MinutesLeft(o) * 65599L ^ (long)tab << 40 ^ (long)offer << 48 ^ (chosen ?? "").GetHashCode();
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
            for (var i = root.childCount - 1; i >= 0; i--) { var child = root.GetChild(i).gameObject; if (Application.isPlaying) Destroy(child); else DestroyImmediate(child); }
            shown = Key();
            if (!Orders(out var o)) return;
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
            int lw = Mathf.Clamp(w * 38 / 100, 150 * z, 340 * z), y = top;
            var all = view.Data.Get(MainMission.Topic());
            Kit.Text(root, "Main / Milky Way", 4 * z, y, Palette.Dim, z);
            Kit.Text(root, o.MainDone.Count + " / " + all.Count, lw - 4 * z, y, Palette.Dim, z, 1);
            y += 12 * z;
            if (main != null && main.Delivers) y = ListRow(o, MissionsFeature.Main, main.Name, !main.Loads ? "Fly to " + main.Goal.Who : o.Progress < 1 ? "Load at " + main.Station : "Carry to " + main.Goal.Who, o.Progress, 2, y, lw);
            else if (main != null) y = ListRow(o, MissionsFeature.Main, main.Name, "Bring " + o.Progress + " / " + main.N + " " + ResName(main.Resource), o.Progress, main.N, y, lw);
            else { Kit.Text(root, "Earth has no new orders yet.", 6 * z, y + 4 * z, Palette.Dim, z); y += rh; }
            y += 8 * z;
            var tuning = ContractTuning.Of(view.Data);
            Kit.Text(root, "Contracts", 4 * z, y, Palette.Dim, z);
            Kit.Text(root, o.Active.Count + " / " + tuning.Slots + " slots", lw - 4 * z, y, Palette.Dim, z, 1);
            y += 12 * z;
            for (int i = 0; i < o.Active.Count; i++)
            {
                var j = o.Active[i];
                y = ListRow(o, MissionsFeature.Contract(i), j.N + " " + ResName(j.Resource), tuning.From + " / " + j.Pay + " LD", j.Done, j.N, y, lw);
            }
            if (o.Active.Count < tuning.Slots && y + rh <= top + h)
                Kit.Button(root, 0, y, lw, rh, "Take a contract", () => Show(TabContracts), z);
            if (chosen == null) { Empty(lw + 16 * z, top, w - lw - 16 * z); return; }
            Detail(o, lw + 16 * z, top, w - lw - 16 * z, h);
        }

        int ListRow(in Orders o, string key, string name, string sub, int have, int need, int y, int lw)
        {
            int rowH = 38 * z;
            var on = key == chosen;
            var card = Kit.Card(root, 0, y, lw, rowH, 6, on ? FrameStyle.Tint(Palette.Holo, .9f, .2f) : FrameStyle.Row);
            card.raycastTarget = true;
            card.gameObject.AddComponent<Button>().onClick.AddListener(() => Show(TabActive, key));
            Kit.Text(card.transform, name, 8 * z, 6 * z, Palette.White, z);
            Kit.Text(card.transform, sub, 8 * z, 17 * z, Palette.Dim, z);
            if (o.Track == key) Kit.Text(card.transform, "HUD", lw - 8 * z, 6 * z, Palette.Good, z, 1);
            Progress(card.transform, 8 * z, 29 * z, lw - 16 * z, 3 * z, have, need);
            return y + rowH + 4 * z;
        }

        void Empty(int x, int top, int w)
        {
            Kit.Text(root, "No orders.", x + w / 2f, top + 40 * z, Palette.Dim, 2 * z, .5f);
            Kit.Text(root, "Earth says that is normal. Take a contract.", x + w / 2f, top + 64 * z, Palette.Dim, z, .5f);
            Kit.Button(root, x + w / 2 - 70 * z, top + 84 * z, 140 * z, rh, "Contracts", () => Show(TabContracts), z);
        }

        void Detail(in Orders o, int x, int top, int w, int h)
        {
            var isMain = chosen == MissionsFeature.Main;
            var main = MissionsFeature.Current(view.Data, o);
            var tuning = ContractTuning.Of(view.Data);
            MissionsView.Want(view, o, chosen, out var station, out var resource, out var left);
            var deliver = isMain && main.Delivers;
            int index = isMain ? -1 : int.Parse(chosen.Substring(1)), n = isMain ? main.N : o.Active[index].N, lode = isMain ? main.Lode : o.Active[index].Pay;
            var all = view.Data.Get(MainMission.Topic());
            int number = 1;
            for (int i = 0; i < all.Count; i++) if (main != null && all[i].Id == main.Id) number = i + 1;
            var y = top;
            if (!big) { Kit.Text(root, isMain ? "Milky Way / mission " + number + " of " + all.Count + " / " + (deliver ? (main.Loads ? "deliver" : "find") : "collect") : "Contract / collect / slot " + (index + 1) + " of " + tuning.Slots, x, y, Palette.Dim, z); y += 13 * z; }
            Kit.Text(root, isMain ? main.Name : n + " " + ResName(resource), x, y, Palette.White, 2 * z);
            y += 22 * z;
            var words = UiWords.WrapChars(isMain ? "\"" + main.Ask + "\"" : "\"" + MissionsFeature.Line(view.Data, tuning, o.Active[index]) + "\"", (w - 24 * z) / (UiFont.Advance * z));
            int qh = 23 * z + words.Count * 12 * z;
            var quote = Kit.Card(root, x, y, w, qh, 6, FrameStyle.Row);
            Kit.Text(quote.transform, "Earth Station Control / relay 0.4 s", 12 * z, 7 * z, Palette.Dim, z);
            for (int i = 0; i < words.Count; i++) Kit.Text(quote.transform, words[i], 12 * z, 19 * z + i * 12 * z, Palette.White, z);
            y += qh + 8 * z;

            if (!big) { Kit.Text(root, "Objective", x, y, Palette.Dim, z); y += 11 * z; }
            var goal = Kit.Card(root, x, y, w, 30 * z, 6, FrameStyle.Row);
            if (deliver)
            {
                var onWay = !main.Loads || o.Progress >= 1;   // a find has nothing to load
                Kit.Text(goal.transform, !main.Loads ? "Fly to " + main.Goal.Who : o.Progress < 1 ? "Load " + main.Cargo + " at " + station : "Carry " + main.Cargo + " to " + main.Goal.Who, 10 * z, 7 * z, Palette.White, z);
                Kit.Text(goal.transform, !onWay ? "not loaded" : MissionsView.InSystem(view, main) && Sim.World.Bodies.Has(view.Player) ? MissionsView.Away(Sim.World.Bodies.Get(view.Player).Pos, main.Goal) : "in " + main.Goal.Where, w - 10 * z, 7 * z, Palette.ChosenText, z, 1);
                Progress(goal.transform, 10 * z, 20 * z, w - 20 * z, 4 * z, o.Progress, 2);   // half: aboard, full: handed over (the mission is then done)
            }
            else
            {
                Kit.Text(goal.transform, "Bring " + n + " " + ResName(resource) + " to " + station, 10 * z, 7 * z, Palette.White, z);
                Kit.Text(goal.transform, (n - left) + " / " + n, w - 10 * z, 7 * z, Palette.ChosenText, z, 1);
                Progress(goal.transform, 10 * z, 20 * z, w - 20 * z, 4 * z, n - left, n);
            }
            y += 30 * z + 8 * z;
            if (isMain && main.PlaceSystem != null)
            {
                Kit.Text(root, "Found in " + main.PlaceWhere, x, y, Palette.Dim, z);
                y += 14 * z;
            }

            var have = deliver ? 0 : Hold.Count(Sim.World, view.Player, resource);
            Kit.Text(root, "Reward", x, y + 4 * z, Palette.Dim, z);
            var gift = isMain ? main.GivesName : null;
            if (lode > 0 || gift == null) Kit.Text(root, lode + " LD", x + 60 * z, y, Palette.Lode, 2 * z);
            if (gift != null && lode > 0) Kit.Text(root, "+ " + gift, x + 60 * z + UiFont.WidthUnits(lode + " LD", 2 * z) + 12 * z, y + 4 * z, Palette.Good, z);
            else if (gift != null) Kit.Text(root, gift, x + 60 * z, y, Palette.Good, 2 * z);   // the gift is the whole pay
            if (!deliver) Kit.Text(root, "In the hold " + have + " " + ResName(resource), x + w, y + 4 * z, have > 0 ? Palette.Good : Palette.Dim, z, 1);   // a delivery says "not loaded" and the way in its objective
            y += 22 * z;

            int count = isMain ? 3 : 4, gap = 6 * z, bw = Mathf.Min(110 * z, (w - (count - 1) * gap) / count), by = Mathf.Min(y, top + h - rh), bx = x;
            var key = chosen;
            var give = Kit.Button(root, bx, by, bw, rh, deliver && main.Loads ? "Load" : "Hand in", () => Send(MissionsFeature.GiveOf(key)), z);
            give.Interactable = MissionsView.CanGive(view, Sim, view.Player, o, key);
            give.SetOn(give.Interactable);
            bx += bw + gap;
            var toPlace = deliver && (!main.Loads || o.Progress >= 1) && MissionsView.InSystem(view, main);   // the parts are aboard: the miners, else the station first
            Kit.Button(root, bx, by, bw, rh, "Set course", () => { if (toPlace) Sim.Send(new Command(Commands.MoveTo, view.Player, main.Goal.At)); else Course(station); }, z);
            bx += bw + gap;
            var tracked = o.Track == key;
            var taking = isMain && MissionsFeature.OpenStep(view.Data, o)?.Check == MissionStep.Took;   // the chain's first step: the key that takes the order says so
            Kit.Button(root, bx, by, bw, rh, tracked ? "On HUD" : taking ? "Take" : "Track", () => Send(MissionsFeature.TrackOf(tracked ? null : key)), z).SetOn(tracked);
            bx += bw + gap;
            if (!isMain) Kit.Button(root, bx, by, bw, rh, "Drop", () => Send(MissionsFeature.DropOf(index)), z);
        }

        /// <summary>Flies the ship to the order's station (Core's move command, like a tap there) and closes nothing: the screen stays until Close.</summary>
        void Course(string station)
        {
            if (MissionsView.DockOf(Sim.World, station, out var pos)) Sim.Send(new Command(Commands.MoveTo, view.Player, pos));
        }

        // ---- Done

        void Done(in Orders o, int top, int w)
        {
            var y = top;
            if (o.MainDone.Count == 0 && o.ContractsDone == 0) { Kit.Text(root, "Nothing done yet. Earth keeps count anyway.", w / 2f, top + 40 * z, Palette.Dim, z, .5f); return; }
            Kit.Text(root, "Main missions", 4 * z, y, Palette.Dim, z);
            y += 12 * z;
            foreach (var m in view.Data.Get(MainMission.Topic()))
            {
                if (!o.MainDone.Contains(m.Id)) continue;
                var card = Kit.Card(root, 0, y, w, 30 * z, 6, FrameStyle.Row);
                Kit.Text(card.transform, m.Name, 10 * z, 6 * z, Palette.White, z);
                Kit.Text(card.transform, m.Lode > 0 || m.GivesName == null ? m.Lode + " LD" : m.GivesName, w - 10 * z, 6 * z, Palette.LodeText, z, 1);
                Kit.Text(card.transform, m.Learn, 10 * z, 17 * z, Palette.Dim, z);
                y += 34 * z;
            }
            y += 8 * z;
            Kit.Text(root, "Contracts done  " + o.ContractsDone, 4 * z, y, Palette.Normal, z);
        }

        // ---- parts

        string ResName(string id) => Resource.Find(view.Data, id).Name;

        static void Progress(Transform parent, int x, int y, int w, int h, int have, int need)
        {
            Box(parent, x, y, w, h, Line);
            var f = need <= 0 ? 0 : Mathf.Clamp(w * have / need, 0, w);
            if (f > 0) Box(parent, x, y, f, h, Fill);
        }

        static void Box(Transform parent, int x, int y, int w, int h, Color32 c)
        {
            var img = Kit.Rect("Box", parent, x, y, w, h).gameObject.AddComponent<Image>();
            img.color = c; img.raycastTarget = false;
        }
    }
}
