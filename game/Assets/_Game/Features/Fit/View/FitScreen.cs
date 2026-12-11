using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Fit.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Fit.View
{
    /// <summary>The inside of the Fit screen (design/gdd-data.js → ui.screens → fit, docs/design/07-ui-controls.md): the ship drawn one layer at a time (a floor with its grid and engine slots, or the hull with its laser slots,
    /// chosen on the lift at the left) over the ship's own console with three screens: the numbers, the drawers with the modules you own, the module in hand. Drag a module from a drawer onto a place (or tap it, then tap
    /// a place); onto a fitted module it swaps; drag a fitted one to another place to move it; tap a fitted one to take it out. Places where the module fits get an orange edge. It sends commands and draws what the Sim says;
    /// the Sim decides what is legal. Rebuilt whenever the fitting, the stock or its own state changes, but never in the middle of a drag.</summary>
    public sealed partial class FitScreen : MonoBehaviour, IScreenRefresh
    {
        static readonly FrameStyle Orange = new("#ffb45f", "#a8661c", "#2a1a0a");

        sealed class Spot { public Image Frame; public int Cell, Corner; public FrameStyle Normal; }

        ViewContext view;
        FitRules rules;
        bool big;
        RectTransform root;
        long shown = -1;
        int layer, tab, ui;
        string held;
        int heldMark;
        FitPointer drag;
        RectTransform ghost;
        readonly List<Spot> spots = new List<Spot>();
        readonly Dictionary<string, Color32> colours = new Dictionary<string, Color32>();

        public string Held => held;
        public int Layer => layer;

        internal void Init(ViewContext view, FitRules rules, bool big)
        {
            this.view = view; this.rules = rules; this.big = big;
            root = (RectTransform)transform;
            foreach (var c in view.Data.Get(Category.Topic())) colours[c.Id] = Palette.Hex(c.Color);
            Build();
        }

        public void Refresh()
        {
            if (drag == null && Key() != shown) Build();
        }

        // ---- what the Sim says

        Simulation Sim => view.Driver.Sim;

        bool Read(out Fitted fitted, out string cls, out List<Placed> fitting, out ModuleStock stock)
        {
            fitted = default; cls = null; fitting = null; stock = null;
            var store = Sim?.World.Find<Fitted>();
            if (store == null || !store.Has(view.Player)) return false;
            fitted = store.Get(view.Player);
            cls = Sim.World.Ships.Get(view.Player).Class;
            fitting = FitFeature.Of(fitted, cls) ?? new List<Placed>();
            stock = Sim.World.Lockers.Has(view.Player) ? Sim.World.Lockers.Get(view.Player).Items : new ModuleStock();
            return true;
        }

        long Key()
        {
            if (!Read(out var f, out _, out _, out var stock)) return 0;
            return f.Version * 1000003L ^ f.Refused * 7919L ^ (long)stock.Hash(3) ^ ui * 104729L;
        }

        Color32 Colour(string module)
        {
            var kind = rules.Module(module);
            return kind != null && colours.TryGetValue(kind.Cat, out var c) ? c : Palette.Dim;
        }

        // ---- what the player does

        void Send(string type, float x, float y = 0f) => Sim.Send(new Command(type, view.Player, new Vec2(x, y)));

        internal void Clicked(FitPointer p)
        {
            if (p.IsDrawer) { if (held == p.Module && heldMark == p.Mark) { held = null; BuildShip(); BuildConsole(); } else Pick(p.Module, p.Mark); return; }
            if (held != null) { Send(FitFeature.PlaceOf(held, heldMark), p.Cell); held = null; ui++; }
            else if (p.IsFitted) Send(FitFeature.Take, p.Cell);
        }

        /// <summary>Takes a module in hand and shows the layer it goes on (lasers on the hull, the rest inside): the places it fits get the orange edge. The drawer rows stay, so a drag from one goes on.</summary>
        void Pick(string module, int mark)
        {
            held = module; heldMark = mark;
            if (Read(out _, out var cls, out _, out _) && rules.Module(module) is ModuleKind kind)
            {
                var floors = rules.Ship(cls).Shape.Floors;
                layer = kind.Kind == SlotKind.Outer ? floors : layer == floors ? 0 : layer;
                var categories = view.Data.Get(Category.Topic());
                for (var i = 0; i < categories.Count; i++) if (categories[i].Id == kind.Cat) tab = i;
            }
            BuildShip();
            if (drag == null) BuildConsole();
        }

        internal void BeginDrag(FitPointer p)
        {
            if (!p.IsDrawer && !p.IsFitted) return;
            drag = p;
            if (p.IsDrawer) Pick(p.Module, p.Mark);
            ghost = Kit.Card(root, 0, 0, 30, 30, 3, new FrameStyle(Colour(p.Module), Colour(p.Module), Palette.Hex("#0b1020"))).rectTransform;
            Kit.Text(ghost, Abbreviation(p.Module), 15, 11, Palette.White, 1, .5f);
            Highlight();
        }

        public void Drag(Vector2 screen)
        {
            if (drag == null || !ghost) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out var local);
            ghost.anchoredPosition = local + new Vector2(-15, 15);
        }

        public void EndDrag()
        {
            if (ghost) Destroy(ghost.gameObject);
            ghost = null; drag = null; held = null; ui++;
            Highlight();
        }

        internal void Drop(FitPointer target)
        {
            if (drag == null || target.Cell < 0) return;
            if (drag.IsDrawer) Send(FitFeature.PlaceOf(drag.Module, drag.Mark), target.Cell);
            else if (drag.Cell != target.Cell) Send(FitFeature.Move, drag.Cell, target.Cell);
        }

        void Again() { ui++; Build(); }

        /// <summary>Shows a layer of the ship: a floor (0 up), or the hull (the number of floors).</summary>
        public void ShowLayer(int index) { layer = index; held = null; BuildShip(); BuildConsole(); }

        static void Kill(GameObject go) { if (Application.isPlaying) Destroy(go); else DestroyImmediate(go); }

        /// <summary>Takes a module in hand, as a tap on its drawer row does (the pictures and tests use it): the places it fits get the orange edge.</summary>
        public void Select(string module, int mark) => Pick(module, mark);

        /// <summary>The places the module in hand (or the one being moved) fits in get the orange edge.</summary>
        void Highlight()
        {
            if (!Read(out _, out var cls, out var fitting, out var stock)) return;
            var shape = rules.Ship(cls).Shape;
            foreach (var s in spots)
            {
                var fits = false;
                var copy = new List<Placed>(fitting);
                if (drag != null && drag.IsFitted) fits = s.Cell != drag.Cell && rules.Move(shape, copy, drag.Cell, s.Cell) == null;
                else if (held != null) fits = rules.Put(shape, stock, copy, new Placed(held, heldMark, s.Cell)) == null;
                s.Frame.sprite = Frames.Card(s.Corner, fits ? Orange : s.Normal);
            }
        }

        // ---- small things the drawing shares

        /// <summary>Words in lines no wider than <paramref name="width"/> art pixels, from y down; returns the y under the last line.</summary>
        int Wrapped(Transform parent, string text, int x, int y, int width, Color32 colour)
        {
            var line = "";
            foreach (var word in text.Split(' '))
            {
                var next = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && PixelFont.Width(PixelFont.Normalize(next), z) > width) { Kit.Text(parent, line, x, y, colour, z); y += 11 * z; next = word; }
                line = next;
            }
            if (line.Length > 0) { Kit.Text(parent, line, x, y, colour, z); y += 11 * z; }
            return y;
        }

        /// <summary>How many lines <see cref="Wrapped"/> makes of a text.</summary>
        int Lines(string text, int width)
        {
            int lines = 1, at = 0;
            var line = "";
            foreach (var word in text.Split(' '))
            {
                var next = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && PixelFont.Width(PixelFont.Normalize(next), z) > width) { lines++; next = word; }
                line = next; at++;
            }
            return lines;
        }

        public static string Abbreviation(string module) => module.Length < 2 ? module.ToUpperInvariant() : module.Substring(0, 2).ToUpperInvariant();

        static string Label(string key) => key switch
        {
            "shield" => "Shield", "regen" => "Regen /s", "dps" => "Damage /s", "thrust" => "Thrust", "cargo" => "Cargo", "power" => "Power", "energy" => "Battery", "repair" => "Repair %", "pickup" => "Pickup %", _ => key,
        };
    }
}
