using System;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Trade.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GD.Features.Trade.View
{
    /// <summary>A press on the hall's picture.</summary>
    sealed class TradeClick : MonoBehaviour, IPointerClickHandler
    {
        public Action<PointerEventData> Do;

        public void OnPointerClick(PointerEventData e) => Do?.Invoke(e);
    }

    /// <summary>The inside of the Trade screen (cards #441 "Crane line", #481 "Platforms like in Buy"): the hall as the game's 3D model over the whole screen (<see cref="TradeHall"/>),
    /// two tabs, lode and antimatter top right. Both are the hall itself, and the camera slides from one side to the other: Buy has the station's modules on the crane's platforms, a press opens a pop-up with Buy (TradeShop.cs), and the key for fuel cells (TradeLists.cs); Sell has the hold on ten more, with keys at the foot (TradeSell.cs). Rebuilt whenever the lode, the cargo, the modules owned, the dock or the last refusal change, so a press shows at once.</summary>
    public sealed partial class TradeScreen : MonoBehaviour, IScreenRefresh, IScreenPose
    {
        public static readonly string[] TabNames = { "Sell", "Buy" };
        /// <summary>Where the hall's models come from (a test swaps in a load that fails).</summary>
        public static Func<ModelSet> HallModels = () => Resources.Load<ModelSet>(TradeHall.Models);
        /// <summary>A failed load of the hall was already logged: once a run, not on every rebuild.</summary>
        public static bool HallReported;
        static int tab;   // Sell at every opening; kept while the screen is made again (the window's size, the UI scale)

        ViewContext view;
        bool big;
        long shown = -1;
        RectTransform root;
        float zf;
        int z, w, h, th, top;
        TradeHall hall;
        bool still;   // a picture or a scenario holds the hall at a second
        Transform pictureFrame;

        internal void Init(ViewContext view, bool big)
        {
            this.view = view; this.big = big;
            if (view.Hud.Opening) tab = 0;
            root = (RectTransform)transform;
            Backdrop.Show(root, MenuPattern.Circuit);
            Build();
        }

        public void Refresh()
        {
            if (Key() != shown) Build();
        }

        void Update() => Tick(Time.unscaledDeltaTime);

        /// <summary>One frame of the hall: it sways, turns, slides and is drawn. Tests call it too (Unity runs no Update in edit mode).</summary>
        public void Tick(float dt) => hall?.Frame(dt, !still);

        /// <summary>Whether the camera is on its way between Buy and Sell.</summary>
        public bool Sliding => hall != null && hall.Sliding;

        /// <summary>Whether the crane is taking a platform away or bringing it back.</summary>
        public bool Fetching(int slot) => hall != null && hall.Moving(slot);

        /// <summary>Shows the screen as a picture or scenario wants it: a tab name, then optionally "-Pick-&lt;n&gt;" (the pop-up of platform n) or "-Ore-&lt;id&gt;" (the ore chosen), e.g. "Buy-Pick-3", "Sell-Ore-copper". <paramref name="seconds"/>: the hall stands still at that second (negative: it goes on).</summary>
        public void Pose(float seconds, string tabName)
        {
            if (tabName == null) return;
            var parts = tabName.Split('-');
            var i = Array.IndexOf(Names(view.Driver.Sim), parts[0]);
            if (i < 0) return;
            tab = i; picked = -1;
            still = seconds >= 0f;
            for (var k = 1; k < parts.Length; k++)
            {
                if (parts[k] == "Pick" && k + 1 < parts.Length && int.TryParse(parts[k + 1], out var n)) picked = n;
                if (parts[k] == "Ore" && k + 1 < parts.Length) chosen = parts[k + 1];
            }
            Build();
            if (still) hall?.Set(seconds);
            hall?.Draw(true);
        }

        /// <summary>The tab that is open, by its place in <see cref="TabNames"/>; after them the pages of other features (TradePages.cs).</summary>
        public int Tab => tab;

        public void Show(int index) { turning = index != tab; tab = index; picked = -1; Build(); }

        bool turning;   // the tab was pressed: the camera slides over; every other way it is there at once

        long Key()
        {
            var sim = view.Driver.Sim;
            var purses = sim?.World.Find<Purse>();
            if (purses == null || !purses.Has(view.Player)) return 0;
            ref var p = ref purses.Get(view.Player);
            var holds = sim.World.Find<Hold>();
            var hold = holds != null && holds.Has(view.Player) ? (long)Hold.Hash(0, holds.Get(view.Player)) : 0;
            var dock = Dock.At(sim.World, sim.World.Bodies.Get(view.Player).Pos, out var d) ? d.Name.GetHashCode() : 0;
            return (long)p.Lode * 1000003L ^ hold * 31 ^ (sim.World.Lockers.Has(view.Player) ? (long)Locker.Hash(7, sim.World.Lockers.Get(view.Player)) : 0) ^ p.Version * 7919L ^ (long)p.Refused << 40
                ^ Pages(sim) ^ (sim.World.Spares.Has(view.Player) ? (long)Spare.Hash(11, sim.World.Spares.Get(view.Player)) : 0) ^ Held(sim) ^ (long)dock << 24 ^ Heard(sim) * 7368787L ^ (long)Antimatter(sim) * 65599L;
        }

        /// <summary>What the lab keeps for Trade (Core's cells and module parts) and the player's level, folded into the key, so a press on Buy shows at once.</summary>
        long Held(Simulation sim)
        {
            var cells = sim.World.Find<Cells>();
            var parts = sim.World.Find<ModuleParts>();
            var salvage = sim.World.Find<Salvage>();
            long k = 0;
            if (cells != null && cells.Has(view.Player)) { var c = cells.Get(view.Player); k = c.Count * 31L + c.Max * 7L + c.Queued; }
            if (parts != null && parts.Has(view.Player)) k = k * 131 + parts.Get(view.Player).Count;
            var spent = salvage != null && salvage.Has(view.Player) ? (long)Salvage.Hash(3, salvage.Get(view.Player)) : 0;   // spending salvage on a module changes the rows too
            return ((k * 1009 + Rank.LevelOf(sim.World, view.Player)) << 20) ^ spent;
        }

        /// <summary>Core's premium currency, -1 when the game keeps none.</summary>
        int Antimatter(Simulation sim)
        {
            var amounts = sim.World.Find<GD.Core.Sim.Antimatter>();
            return amounts == null ? -1 : amounts.Has(view.Player) ? amounts.Get(view.Player).Amount : 0;
        }

        void Send(string type) => view.Driver.Sim.Send(new Command(type, view.Player));

        void Build()
        {
            for (var i = root.childCount - 1; i >= 0; i--) { var child = root.GetChild(i); if (child != pictureFrame) Scrap.Kill(child.gameObject); }
            var sim = view.Driver.Sim;
            var names = Names(sim);
            shown = Key();
            var purses = sim?.World.Find<Purse>();
            if (purses == null || !purses.Has(view.Player)) return;
            var purse = purses.Get(view.Player);
            z = big ? 2 : 1; zf = big ? 1.6f : 1f;
            w = (int)root.sizeDelta.x; h = (int)root.sizeDelta.y; th = big ? view.Hud.TapMin : 22; top = th + 8 * z;
            var made = !pictureFrame;
            EnsureHall();
            if (tab >= names.Length) tab = 0;   // this station has no such page
            var tabs = Kit.Tabs(root, 0, 0, th, names, tab, Show, zf, 4 * z);
            var shop = ShopHere(sim);
            var foreign = Foreign(sim, out var here);
            if (shop == null || foreign) picked = -1;   // undocked: no pop-up stays open
            StockHall(sim, purse, shop);
            StockSell(sim);
            hall?.Mark(tab == 0 ? PlatformOf(chosen) : tab == 1 ? picked : -1);
            hall?.Open(tab == 0 ? TradeHall.Selling : TradeHall.Buying, !turning && !hall.Sliding);
            turning = false;
            Money(sim, purse);
            var message = purse.Message != null ? 16 * z : 0;
            CellKey = null;
            if (tab == 1) CellBar(sim, purse, tabs[tabs.Count - 1]);   // the station sells cells to anyone, whatever it speaks
            else if (tab == 0 && !foreign) CargoBar(sim, tabs[tabs.Count - 1]);
            if (foreign) NoWords(sim, here);
            else if (tab == 1) Shop(sim, purse, shop, message);
            else if (tab == 0) Sell(sim);
            else Page();
            if (purse.Message != null && tab < TabNames.Length) Kit.Text(root, purse.Message, w / 2f, tab == 1 || foreign ? h - 10 * z : h - SellFoot, Palette.Bad, z, .5f);
            if (made && hall != null) { hall.Set(0f); hall.Draw(true); }   // at once: until the next frame the picture would show the hall from above
        }

        /// <summary>Lode and antimatter top right, each a picture and a number (antimatter only when the game keeps it).</summary>
        void Money(Simulation sim, in Purse purse)
        {
            var y = (th - UiFont.Cap * 1.4f * zf) / 2f;
            var money = UiWords.Spaced(purse.Lode);
            float x = w - 4 * z;
            var am = Antimatter(sim);
            var wide = UiFont.Width(money, 1.4f * zf) + 18 * zf + (am < 0 ? 0f : 22 * zf + UiFont.Width(UiWords.Spaced(am), 1.4f * zf) + 18 * zf);
            Kit.Card(root, Mathf.Floor(w - 2 * z - wide), 2 * z, Mathf.Ceil(wide), th - 4 * z, 3, FrameStyle.Screen);   // a lamp of the hall may stand right behind the numbers
            Kit.Text(root, money, x, y, Palette.LodeText, 1.4f * zf, 1f);
            x -= UiFont.Width(money, 1.4f * zf) + 12 * zf;
            Kit.Icon(root, "Lode", x, th / 2f, .7f * zf);
            if (am < 0) return;
            x -= 22 * zf;
            var amText = UiWords.Spaced(am);
            Kit.Text(root, amText, x, y, Palette.AntimatterText, 1.4f * zf, 1f);
            x -= UiFont.Width(amText, 1.4f * zf) + 12 * zf;
            Kit.Icon(root, "Antimatter", x, th / 2f, .7f * zf);
        }

        // ---- the hall's picture

        void EnsureHall()
        {
            if (pictureFrame) return;
            var canvas = GetComponentInParent<Canvas>();
            var scale = canvas ? Mathf.Max(1f, canvas.scaleFactor) : 1f;
            if (lastOwner == null && lastHall != null) lastHall.Dispose();   // a screen thrown away without OnDestroy (edit mode): its picture's layer is free again
            lastHall = null;
            var fit = Mathf.Min(scale, ShipPicture.MaxSide / (float)Mathf.Max(w, h));   // a texture's longest side is held to MaxSide: both sides shrink alike, or the picture is stretched
            hall = TradeHall.Make(view, Mathf.RoundToInt(w * fit), Mathf.RoundToInt(h * fit), (top + (big ? PhoneHead : DeskHead)) / Mathf.Max(1, h), (big ? PhoneFoot : DeskFoot) / Mathf.Max(1, h), SellFoot / Mathf.Max(1, h), w, big);
            if (hall == null) return;
            var image = Kit.Rect("Hall picture", root, 0, 0, w, h).gameObject.AddComponent<RawImage>();
            image.texture = hall.Texture;
            image.raycastTarget = true;
            image.gameObject.AddComponent<TradeClick>().Do = PressHall;
            pictureFrame = image.transform;
            pictureFrame.SetAsFirstSibling();
            lastHall = hall; lastOwner = this;
        }

        /// <summary>A press on the hall: on Buy the platform under it opens its pop-up, a press beside every platform closes it; on Sell it is chosen.</summary>
        void PressHall(PointerEventData e)
        {
            if (hall == null) return;
            var rect = (RectTransform)pictureFrame;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out var local)) return;
            var r = rect.rect;
            PressAt((local.x - r.xMin) / r.width, (r.yMax - local.y) / r.height);
        }

        /// <summary>A press at (x, y) of the hall's picture (0..1 from the top left).</summary>
        public void PressAt(float x, float y)
        {
            if (tab >= TabNames.Length) return;
            var slot = HitAt(x, y);
            if (tab == 1) Pick(slot);
            else if (WareAt(slot, out var ware) && !hall.Moving(slot)) { chosen = ware; Build(); }   // one on its way still shows the goods before
        }

        void OnDestroy() { hall?.Dispose(); if (lastOwner == this) { lastHall = null; lastOwner = null; } }

        static TradeHall lastHall;
        static TradeScreen lastOwner;

    }
}
