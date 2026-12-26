using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GD.Features.Mining.View
{
    /// <summary>The cargo window (the user's idea, card cargo-window; docs/design/07-ui-controls.md → GUI): a press on the cargo row hangs a panel under the status panel. On its left the hold as a honeycomb
    /// (<see cref="HoldGrid"/>) in the ores' own colours, on its right each ore with its amount and what an order still wants of it, then the salvage, which takes no room. A press on an ore or its cells lights only
    /// those. A ship that can sell away from a station (<see cref="ICargoSale"/>: a Ledger) gets a key on every ore that sells all of it, with what it brings. A press beside it closes it, and so do the row, Escape and any menu screen that opens. It follows the hold while it is open. Its own canvas, above the HUD and under the screens.</summary>
    [DefaultExecutionOrder(151)]
    public sealed class CargoWindow : MonoBehaviour
    {
        /// <summary>Above the daily reward's panel (45), under the HUD's screens (50).</summary>
        const int Order = 46;

        sealed class Press : MonoBehaviour, IPointerClickHandler
        {
            public System.Action<PointerEventData> Do;
            public void OnPointerClick(PointerEventData e) => Do(e);
        }

        ViewContext view;
        UiRoot root;
        RectTransform card;
        string chosen;
        long shown;
        float scrolled, nextLook;
        readonly List<CargoWant> wants = new List<CargoWant>();
        readonly List<RaycastResult> hits = new List<RaycastResult>();
        readonly List<string> rows = new List<string>();

        public bool Open { get; private set; }
        public UiRoot Root => root;
        public RectTransform Card => card;
        /// <summary>The ore lit alone, or null.</summary>
        public string Chosen => chosen;
        /// <summary>The lines of the list, "Copper 5 / Order: 5 / 200" (the tests read them).</summary>
        public IReadOnlyList<string> Rows => rows;

        public static CargoWindow Start(ViewContext view, Transform parent)
        {
            var self = new GameObject("Cargo window").AddComponent<CargoWindow>();
            self.transform.SetParent(parent, false);
            self.view = view;
            self.root = UiRoot.Create("Cargo window", Order, self.transform);
            self.root.Resized += () => { self.at = null; self.Rebuild(); };   // another screen: the usual place
            view.Hud.CargoPress = self.Toggle;
            return self;
        }

        Vector2? at;   // where the player dragged it, until it is closed
        /// <summary>What drags the window (pictures and tests).</summary>
        public UiMove Bar { get; private set; }

        public void Toggle() => Show(!Open);

        public void Show(bool open)
        {
            Open = open; at = null;
            chosen = null; scrolled = 0f;
            view.Hud.CargoOpen = open;
            Rebuild();
        }

        /// <summary>Lights one ore's cells, or all of them again (null, or the same once more).</summary>
        public void Choose(string ore) { chosen = chosen == ore ? null : ore; Rebuild(); }

        void Update()
        {
            if (!Open) return;
            var keys = Keyboard.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame) Show(false);
            if (Time.unscaledTime < nextLook) return;
            nextLook = Time.unscaledTime + .1f;   // ten looks a second are enough
            Refresh();
        }

        /// <summary>Closes under a menu screen, else follows the hold (tests and pictures call it; they have no frames).</summary>
        public void Refresh()
        {
            if (Open && view.Hud.HeaderBand != null) Show(false);
            if (Open && Key() != shown) Rebuild();
        }

        public void DrawThrough(Camera camera, int width, int height, bool big)
        {
            root.DrawThrough(camera);
            root.Apply(width, height, big);
            Rebuild();   // the HUD may have moved the status panel's end since
        }

        bool Now(out Hold hold)
        {
            hold = default;
            var store = view.Driver.Sim?.World.Find<Hold>();
            if (store == null || !store.Has(view.Player)) return false;
            hold = store.Get(view.Player);
            return true;
        }

        Stock SalvageNow() => view.Driver.Sim.World.Find<Salvage>() is { } s && s.Has(view.Player) ? s.Get(view.Player).Items : null;

        /// <summary>Changes with everything the window shows.</summary>
        long Key()
        {
            if (!Now(out var hold)) return 0;
            var h = hold.Items.Hash((ulong)hold.Capacity + 17ul);
            if (SalvageNow() is { } salvage) h = salvage.Hash(h);
            Wanted();
            foreach (var w in wants) h = SimHash.Mix(SimHash.Text(h, w.Order), ((ulong)(uint)w.Have << 32) | (uint)w.Need);
            if (Sells(out var percent)) h = SimHash.Mix(h, 1000ul + (ulong)percent);
            return (long)h;
        }

        void Wanted() { wants.Clear(); view.Hud.Wants?.Invoke(view.Driver.Sim, view.Player, wants); }

        /// <summary>After a sale the next ore moves up under the finger: a second press this soon (seconds) sells nothing.</summary>
        const float Rest = .3f;
        float soldAt = -Rest;

        void Sell(string id)
        {
            if (Time.unscaledTime - soldAt < Rest) return;
            soldAt = Time.unscaledTime;
            view.Hud.Sale.Sell(id);
        }

        /// <summary>The ship sells from here (its window has the keys): for that share of a station's price, 0 = not just now, in a fight.</summary>
        bool Sells(out int percent) { percent = 0; return view.Hud.Sale != null && view.Hud.Sale.Here(view.Driver.Sim, view.Player, out percent); }

        static int R(float v) => Mathf.RoundToInt(v);

        void Rebuild()
        {
            Clear(root.Full); Clear(root.Art);
            card = null; rows.Clear();
            if (!Open || !Now(out var hold)) return;
            shown = Key();
            var zf = root.Big ? 1.6f : 1f;
            if (!at.HasValue)   // dragged aside, a press beside it is the game's
            {
                var back = Kit.Rect("Outside", root.Full, 0, 0, root.FullWidth, root.FullHeight).gameObject.AddComponent<Image>();
                back.color = Color.clear; back.canvasRenderer.cullTransparentMesh = false;
                back.gameObject.AddComponent<Press>().Do = PressOutside;
            }

            int left = Mathf.RoundToInt(view.Hud.StatusLeft), y = R(view.Hud.StatusBottom) + 6, pad = R(10 * zf);
            int h = Mathf.Min(R(250 * zf), root.Height - y - 8), cross = root.Big ? view.Hud.TapMin : 20, head = Mathf.Max(R(24 * zf), cross + 12 - pad);
            var cell = Mathf.Min(R(24 * zf), Mathf.FloorToInt((h - head - 2 * pad) / (.75f * (2 * HoldGrid.Side - 2) + 1f)));   // the height of one cell: nine rows of them
            float gridW = HoldGrid.Size(cell).x, gridH = HoldGrid.Size(cell).y;
            int list = R((Sells(out _) ? 215 : 175) * zf), w = Mathf.Min(R(gridW) + list + 3 * pad, root.Width - left - 8);
            h = R(gridH) + head + 2 * pad;
            var panel = Kit.Notch(root.Art, left, y, w, h, Frames.NotchSmall, FrameStyle.Screen);
            panel.raycastTarget = true;   // a press on the panel is not a press outside it
            card = panel.rectTransform;
            Bar = Kit.TitleBar(card, w, cross + 16, cross, 8, 8, () => Show(false), () => { if (!at.HasValue) Clear(root.Full); at = card.anchoredPosition; });
            if (at.HasValue) card.anchoredPosition = at.Value;
            var line = (cross + 16 - UiFont.Cap * 1.2f * zf) / 2f;   // the title and the numbers stand in the middle of the cross's height

            var total = hold.Items.Total;
            Kit.Icon(card, "Cargo", pad + 8 * zf, (cross + 16) / 2f, .7f * zf);
            Kit.Text(card, "Cargo", pad + R(20 * zf), line, Palette.Ink, 1.2f * zf);
            Kit.Text(card, UiWords.Spaced(total) + " / " + UiWords.Spaced(hold.Capacity), w - 16 - cross, line, total >= hold.Capacity ? Palette.Amber : Palette.White, 1.2f * zf, 1);

            HoldGrid.Draw(card, view.Data, hold, pad, pad + head, cell, chosen, Choose);
            var scroll = UiScroll.Make(card, R(gridW) + 2 * pad, pad + head, w - R(gridW) - 3 * pad, h - head - 2 * pad);
            int tall = List(scroll.Content, hold, w - R(gridW) - 3 * pad, zf);
            scroll.SetContentHeight(tall);
            scrolled = Mathf.Clamp(scrolled, 0f, Mathf.Max(0f, tall - (h - head - 2 * pad)));   // built anew with every change: the list stays where it was
            var content = scroll.Content;
            content.anchoredPosition = new Vector2(0f, scrolled);
            scroll.GetComponent<ScrollRect>().onValueChanged.AddListener(_ => { if (content) scrolled = content.anchoredPosition.y; });
        }

        /// <summary>The ores aboard, most first, then the ones an order wants and the hold has none of, then the salvage. Returns the height.</summary>
        int List(RectTransform into, in Hold hold, int w, float zf)
        {
            var y = 0;
            var order = new List<int>();
            var items = hold.Items;
            for (int i = 0; i < items.Count; i++) if (items.AmountAt(i) > 0 || Want(items.IdAt(i), out _)) order.Add(i);
            order.Sort((a, b) => items.AmountAt(a) != items.AmountAt(b) ? items.AmountAt(b).CompareTo(items.AmountAt(a)) : a.CompareTo(b));
            if (Sells(out var percent) && order.Count > 0)
            {
                var line = percent == 0 ? "The Ledger does not sell in a fight." : percent == 100 ? "Sells for the station's price" : "Sells for " + percent + "% of a station's price";
                Kit.Text(into, line, 0, y, percent == 0 ? Palette.Amber : Palette.Label, .8f * zf); y += R(12 * zf);
                rows.Add(line);
            }
            if (order.Count == 0) { Kit.Text(into, "The hold is empty.", 0, y, Palette.Dim, zf); rows.Add("The hold is empty."); y += R(18 * zf); }
            foreach (var i in order) y = Row(into, items.IdAt(i), items.AmountAt(i), w, y, zf, true);
            var salvage = SalvageNow();
            if (salvage == null || salvage.Total <= 0) return y;
            y += R(4 * zf);
            Kit.Text(into, "Salvage, takes no room", 0, y, Palette.Label, .8f * zf); y += R(12 * zf);
            for (int i = 0; i < salvage.Count; i++) if (salvage.AmountAt(i) > 0) y = Row(into, salvage.IdAt(i), salvage.AmountAt(i), w, y, zf, false);
            return y;
        }

        int Row(RectTransform into, string id, int amount, int w, int y, float zf, bool ore)
        {
            var res = Resource.Find(view.Data, id);
            var wanted = Want(id, out var want);
            int h = R((ore ? root.Big ? 28 : 23 : 13) * zf), mark = R(10 * zf), sum = 0, percent = 0;
            var sells = ore && amount > 0 && Sells(out percent);
            if (sells) h = Mathf.Max(h, (root.Big ? view.Hud.TapMin : 20) + 4);
            if (ore)
            {
                var plate = Kit.Rect("Ore " + id, into, 0, y, w, h - 2).gameObject.AddComponent<Image>();
                plate.color = chosen == id ? Palette.A(Palette.Chosen, .28f) : Palette.A(Palette.Holo, .06f);
                plate.gameObject.AddComponent<Press>().Do = _ => Choose(id);
            }
            var middle = y + (h - 2) / 2f;
            Kit.Hex(into, R(3 * zf), middle - mark / 2f, Frames.HexWidth(mark), mark, Palette.Hex(res.Color));
            var said = res.Name + " " + amount;
            var right = w - R(4 * zf);
            if (sells)
            {
                int kw = Mathf.Max(R(38 * zf), root.Big ? view.Hud.TapMin : 0), kh = h - 4;
                sum = percent > 0 ? view.Hud.Sale.Pays(view.Driver.Sim, view.Player, id, percent) : 0;
                var key = Kit.Button(into, w - kw, y + 1, kw, kh, "Sell", () => Sell(id), zf);
                key.name = "Sell " + id;
                key.Interactable = sum > 0;
                right = w - kw - R(6 * zf);
                if (percent > 0) Kit.Text(into, "+" + UiWords.Spaced(sum) + UiWords.LD, right, middle + 2 * zf, Palette.LodeText, .9f * zf, 1);
                said += " +" + sum;
            }
            float x = R(17 * zf), line = wanted ? middle - 8 * zf : middle - UiFont.Cap * zf / 2f;
            Kit.Text(into, res.Name, x, line, amount > 0 ? Palette.White : Palette.Dim, zf);
            Kit.Text(into, UiWords.Spaced(amount), right, percent > 0 ? middle - 8 * zf : line, amount > 0 ? Palette.White : Palette.Dim, zf, 1);
            if (wanted)
            {
                var words = want.Have >= want.Need ? "All " + want.Need + " for the order" : "Order: " + want.Have + " / " + want.Need;
                var room = right - x - (percent > 0 ? UiFont.Width("+" + UiWords.Spaced(sum) + UiWords.LD, .9f * zf) + 4 * zf : 0f);   // never under the price beside it
                Kit.Text(into, words, x, middle + 2 * zf, want.Have >= want.Need ? Palette.Good : Palette.ChosenText, Mathf.Min(.8f * zf, room / Mathf.Max(1f, UiFont.Width(words, 1f))));
                said += " / " + words;
            }
            rows.Add(said);
            return y + h;
        }

        /// <summary>The first order that still misses some of this resource (the source lists the tracked one first), or the first that has all of it.</summary>
        bool Want(string resource, out CargoWant want) => Want(wants, resource, out want);

        public static bool Want(List<CargoWant> wants, string resource, out CargoWant want)
        {
            want = default;
            var any = false;
            foreach (var w in wants)
            {
                if (w.Resource != resource || any && w.Have >= w.Need) continue;
                want = w; any = true;
                if (w.Have < w.Need) break;
            }
            return any;
        }

        /// <summary>A press beside the window goes on to the HUD's key under it, if there is one, and the window closes; the row itself only closes.</summary>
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

        static void Clear(Transform parent)
        {
            for (var i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                Scrap.Kill(child);
            }
        }
    }
}
