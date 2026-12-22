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
    /// those. A press beside it closes it, and so do the row, Escape and any menu screen that opens. It follows the hold while it is open. Its own canvas, above the HUD and under the screens.</summary>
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
            self.root.Resized += self.Rebuild;
            view.Hud.CargoPress = self.Toggle;
            return self;
        }

        public void Toggle() => Show(!Open);

        public void Show(bool open)
        {
            Open = open;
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
            return (long)h;
        }

        void Wanted() { wants.Clear(); view.Hud.Wants?.Invoke(view.Driver.Sim, view.Player, wants); }

        static int R(float v) => Mathf.RoundToInt(v);

        void Rebuild()
        {
            Clear(root.Full); Clear(root.Art);
            card = null; rows.Clear();
            if (!Open || !Now(out var hold)) return;
            shown = Key();
            var zf = root.Big ? 1.6f : 1f;
            var back = Kit.Rect("Outside", root.Full, 0, 0, root.FullWidth, root.FullHeight).gameObject.AddComponent<Image>();
            back.color = Color.clear; back.canvasRenderer.cullTransparentMesh = false;
            back.gameObject.AddComponent<Press>().Do = PressOutside;

            int left = 8, y = R(view.Hud.StatusBottom) + 6, pad = R(10 * zf);
            int h = Mathf.Min(R(250 * zf), root.Height - y - 8), head = R(24 * zf);
            var cell = Mathf.Min(R(24 * zf), Mathf.FloorToInt((h - head - 2 * pad) / (.75f * (2 * HoldGrid.Side - 2) + 1f)));   // the height of one cell: nine rows of them
            float across = Frames.HexWidth(cell), gridW = across * (2 * HoldGrid.Side - 1), gridH = cell * (.75f * (2 * HoldGrid.Side - 2) + 1f);
            int list = R(175 * zf), w = Mathf.Min(R(gridW) + list + 3 * pad, root.Width - 2 * left);
            h = R(gridH) + head + 2 * pad;
            var panel = Kit.Notch(root.Art, left, y, w, h, Frames.NotchSmall, FrameStyle.Screen);
            panel.raycastTarget = true;   // a press on the panel is not a press outside it
            card = panel.rectTransform;

            var total = hold.Items.Total;
            Kit.Icon(card, "Cargo", pad + 8 * zf, pad + 6 * zf, .7f * zf);
            Kit.Text(card, "Cargo", pad + R(20 * zf), pad + R(2 * zf), Palette.Ink, 1.2f * zf);
            Kit.Text(card, UiWords.Spaced(total) + " / " + UiWords.Spaced(hold.Capacity), w - pad, pad + R(2 * zf), total >= hold.Capacity ? Palette.Amber : Palette.White, 1.2f * zf, 1);

            Grid(hold, pad, pad + head, across, cell);
            var scroll = UiScroll.Make(card, R(gridW) + 2 * pad, pad + head, w - R(gridW) - 3 * pad, h - head - 2 * pad);
            int tall = List(scroll.Content, hold, w - R(gridW) - 3 * pad, zf);
            scroll.SetContentHeight(tall);
            scrolled = Mathf.Clamp(scrolled, 0f, Mathf.Max(0f, tall - (h - head - 2 * pad)));   // built anew with every change: the list stays where it was
            var content = scroll.Content;
            content.anchoredPosition = new Vector2(0f, scrolled);
            scroll.GetComponent<ScrollRect>().onValueChanged.AddListener(_ => { if (content) scrolled = content.anchoredPosition.y; });
        }

        void Grid(in Hold hold, float left, float top, float across, int cell)
        {
            var fill = HoldGrid.Fill(hold.Items, hold.Capacity);
            var places = HoldGrid.Places();
            int size = Mathf.Max(6, cell - 2);
            var dark = Frames.Hex(size, new FrameStyle(Palette.A(Palette.Holo, .2f), Palette.Hex("#081a22ff")));
            for (int i = 0; i < places.Length; i++)
            {
                float cx = left + across * (HoldGrid.Side - .5f + places[i].x), cy = top + cell / 2f + cell * .75f * (places[i].row + HoldGrid.Side - 1);
                var width = Frames.HexWidth(size);
                var img = Kit.Rect("Cell", card, cx - width / 2f, cy - size / 2f, width, size).gameObject.AddComponent<Image>();
                if (fill[i] < 0) { img.sprite = dark; img.raycastTarget = false; continue; }
                var ore = hold.Items.IdAt(fill[i]);
                Color32 colour = Palette.Hex(Resource.Find(view.Data, ore).Color);
                var dim = chosen != null && chosen != ore;
                img.sprite = Frames.Hex(size, new FrameStyle(Shade(colour, dim ? .3f : 1.15f), Shade(colour, dim ? .18f : .62f)));
                img.alphaHitTestMinimumThreshold = .1f;
                img.gameObject.AddComponent<Press>().Do = _ => Choose(ore);
            }
        }

        /// <summary>The ores aboard, most first, then the ones an order wants and the hold has none of, then the salvage. Returns the height.</summary>
        int List(RectTransform into, in Hold hold, int w, float zf)
        {
            var y = 0;
            var order = new List<int>();
            var items = hold.Items;
            for (int i = 0; i < items.Count; i++) if (items.AmountAt(i) > 0 || Want(items.IdAt(i), out _)) order.Add(i);
            order.Sort((a, b) => items.AmountAt(a) != items.AmountAt(b) ? items.AmountAt(b).CompareTo(items.AmountAt(a)) : a.CompareTo(b));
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
            int h = R((ore ? root.Big ? 28 : 23 : 13) * zf), mark = R(10 * zf);
            if (ore)
            {
                var plate = Kit.Rect("Ore " + id, into, 0, y, w, h - 2).gameObject.AddComponent<Image>();
                plate.color = chosen == id ? Palette.A(Palette.Chosen, .28f) : Palette.A(Palette.Holo, .06f);
                plate.gameObject.AddComponent<Press>().Do = _ => Choose(id);
            }
            var middle = y + (h - 2) / 2f;
            Kit.Hex(into, R(3 * zf), middle - mark / 2f, Frames.HexWidth(mark), mark, Palette.Hex(res.Color));
            float x = R(17 * zf), line = wanted ? middle - 8 * zf : middle - UiFont.Cap * zf / 2f;
            Kit.Text(into, res.Name, x, line, amount > 0 ? Palette.White : Palette.Dim, zf);
            Kit.Text(into, UiWords.Spaced(amount), w - R(4 * zf), line, amount > 0 ? Palette.White : Palette.Dim, zf, 1);
            var said = res.Name + " " + amount;
            if (wanted)
            {
                var words = want.Have >= want.Need ? "All " + want.Need + " for the order" : "Order: " + want.Have + " / " + want.Need;
                Kit.Text(into, words, x, middle + 2 * zf, want.Have >= want.Need ? Palette.Good : Palette.ChosenText, .8f * zf);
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

        static Color32 Shade(Color32 c, float k) => new Color32((byte)Mathf.Min(255, c.r * k), (byte)Mathf.Min(255, c.g * k), (byte)Mathf.Min(255, c.b * k), 255);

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
                if (Application.isPlaying) Destroy(child); else DestroyImmediate(child);
            }
        }
    }
}
