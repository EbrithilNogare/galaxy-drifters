using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Fit.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Fit.View
{
    /// <summary>The inside of the Fit screen (design/gdd-data.js → ui.screens → fit; the user's round 3 pick "ship centre stage" with the floor keys of its phone version): the ship's numbers across the top as the HUD's
    /// stat rows, the floor keys at the left (Deck 1, Deck 2, Hull), the ship in the middle (the interior render of the deck, or its outside for the hull) with the modules drawn on its own grid cells, and the modules you own
    /// as a square grid of pictures with their names at the right. Drag a module from the grid onto a place (or tap it, then tap a place); onto a fitted module it swaps; drag a fitted one to another place to move it; tap a fitted
    /// one to take it out. Places where the module fits get an orange edge, and the numbers show what it would change. It sends commands and draws what the Sim says; the Sim decides what is legal. Rebuilt whenever the fitting,
    /// the stock or its own state changes, but never in the middle of a drag.</summary>
    public sealed partial class FitScreen : MonoBehaviour, IScreenRefresh
    {
        static readonly FrameStyle Orange = FrameStyle.Chosen;

        sealed class Spot { public Image Frame; public int Cell; public FrameStyle Normal; }

        ViewContext view;
        FitRules rules;
        bool big;
        RectTransform root;
        long shown = -1;
        int layer, ui;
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
            ModuleIcons.Ensure(view, Wanted());
            Build();
        }

        /// <summary>Every module model at every size a mark gives it, with its footprint in grid cells (lasers and thrusters: as drawn).</summary>
        List<(string, int, int)> Wanted()
        {
            var list = new List<(string, int, int)>();
            foreach (var kind in rules.Modules)
                foreach (var mark in rules.Marks)
                {
                    var (w, h) = mark.SizeFor(kind);
                    var id = kind.ModelOf(w, h);
                    if (list.Exists(e => e.Item1 == id)) continue;
                    list.Add(kind.Kind == SlotKind.Inner ? (id, w, h) : (id, 0, 0));
                }
            return list;
        }

        public void Refresh()
        {
            if (drag == null && Key() != shown) Build();
        }

        void Update() => ModuleIcons.Settle();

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
            if (p.IsDrawer) { if (held == p.Module && heldMark == p.Mark) { held = null; ui++; Build(); } else Pick(p.Module, p.Mark); return; }
            if (held != null) { Send(FitFeature.PlaceOf(held, heldMark), p.Cell); held = null; ui++; }
            else if (p.IsFitted) Send(FitFeature.Take, p.Cell);
        }

        /// <summary>Takes a module in hand and shows the layer it goes on (lasers on the hull, engines and the rest inside): the places it fits get the orange edge, the numbers show what it would change.</summary>
        void Pick(string module, int mark)
        {
            held = module; heldMark = mark;
            if (Read(out _, out var cls, out _, out _) && rules.Module(module) is ModuleKind kind)
            {
                var floors = rules.Ship(cls).Shape.Floors;
                layer = kind.Kind == SlotKind.Outer ? floors : layer == floors ? 0 : layer;
            }
            if (drag == null) Build(); else { BuildShip(); Highlight(); }
        }

        internal void BeginDrag(FitPointer p)
        {
            if (!p.IsDrawer && !p.IsFitted) return;
            drag = p;
            if (p.IsDrawer) Pick(p.Module, p.Mark);
            var size = Mathf.RoundToInt(28 * (big ? 1.6f : 1f));
            ghost = Kit.Card(root, 0, 0, size, size, 3, FrameStyle.Tint(Colour(p.Module), 1f, .3f)).rectTransform;
            Picture(ghost, p.Module, p.Mark, 2, 2, size - 4, size - 4);
            Highlight();
        }

        public void Drag(Vector2 screen)
        {
            if (drag == null || !ghost) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out var local);
            ghost.anchoredPosition = local + new Vector2(-ghost.sizeDelta.x / 2f, ghost.sizeDelta.y / 2f);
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

        /// <summary>Shows a layer of the ship: a floor (0 up), or the hull (the number of floors).</summary>
        public void ShowLayer(int index) { layer = index; held = null; ui++; Build(); }

        static void Kill(GameObject go) { if (Application.isPlaying) Destroy(go); else DestroyImmediate(go); }

        /// <summary>Takes a module in hand, as a tap on its picture does (the pictures and tests use it): the places it fits get the orange edge.</summary>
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
                s.Frame.sprite = Frames.Panel(2, fits ? Orange : s.Normal);
            }
        }

        /// <summary>The picture of a module (its render; <paramref name="w"/> × <paramref name="h"/> units at x, y, the picture kept in proportion and centred) on <paramref name="parent"/>.</summary>
        RawImage Picture(Transform parent, string module, int mark, float x, float y, float w, float h, bool turned = false)
        {
            var kind = rules.Module(module);
            var m = rules.MarkOf(mark);
            if (kind == null || m == null) return null;
            var (mw, mh) = m.SizeFor(kind);
            if (!ModuleIcons.TryGet(kind.ModelOf(mw, mh), out var tex, out var uv)) return null;
            float aspect = uv.width * tex.width / Mathf.Max(1f, uv.height * tex.height), pw = w, ph = h;
            if (turned) aspect = 1f / aspect;
            if (pw / ph > aspect) pw = ph * aspect; else ph = pw / aspect;
            var rt = Kit.Rect("Picture", parent, x + (w - pw) / 2f, y + (h - ph) / 2f, turned ? ph : pw, turned ? pw : ph);
            var img = rt.gameObject.AddComponent<RawImage>();
            img.texture = tex; img.uvRect = uv; img.raycastTarget = false;
            if (turned)
            {
                rt.pivot = new Vector2(.5f, .5f);
                rt.anchoredPosition = new Vector2(x + w / 2f, -(y + h / 2f));
                rt.localEulerAngles = new Vector3(0, 0, -90f);
            }
            return img;
        }

        static string Label(string key) => key switch
        {
            "shield" => "Shield", "regen" => "Regen /s", "dps" => "Damage /s", "thrust" => "Thrust", "cargo" => "Cargo", "power" => "Power", "energy" => "Battery", "repair" => "Repair %", "pickup" => "Pickup %", _ => key,
        };
    }
}
