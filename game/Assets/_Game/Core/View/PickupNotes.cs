using System.Collections.Generic;
using GD.Core.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Core.View
{
    /// <summary>What was just picked up, written in the 3D scene beside the player's ship (docs/design/02-resources.md → How to collect): one short line for each thing ("+45 Iron", its icon in its colour) that
    /// counts up while the pieces flow in, stays a moment and fades. Another of the same thing while its line lives adds to it; lines keep their place, so they never pile up, and the block stands under the ship,
    /// or beside it, where no ship's label is (<see cref="ShipLabel.Overlaps"/>). The features that pick things up call <see cref="Add"/>; the class knows none of them. Timed by the Sim's ticks, so it holds still when the clock does.</summary>
    [DefaultExecutionOrder(140)]
    public sealed class PickupNotes : MonoBehaviour
    {
        const int Slots = 5;
        const int Spots = 5, RightSpot = 3, LeftSpot = 4;   // the spots before them are under the ship, each further down
        /// <summary>The share of the pickup's break-up in which the number counts up: the last ore piece is in by then.</summary>
        const float CountShare = .72f;
        public const float StaySeconds = 1.8f, FadeSeconds = .4f;

        sealed class Line
        {
            public bool Live, Hold;
            public string Id, Name, Icon;
            public Color32 Colour;
            public int Total, From;
            public float Born, Count;   // ticks
            public RectTransform Rect;
            public CanvasGroup Fade;
            public UiText Text;
            public int Written = -1;
        }

        ViewContext view;
        ShipLabels sizes;
        RectTransform root;
        Simulation game;
        readonly Line[] lines = new Line[Slots];
        Transform model;
        float radius;
        int thing, spot;
        bool big, fresh;

        public static PickupNotes Create(ViewContext view)
        {
            var self = new GameObject("Pickup notes").AddComponent<PickupNotes>();
            self.view = view;
            self.sizes = ShipLabels.Create(self.transform);
            for (var i = 0; i < Slots; i++) self.lines[i] = new Line();
            var go = new GameObject("Block", typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(self.transform, false);
            go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            self.root = (RectTransform)go.transform;
            self.root.pivot = new Vector2(0f, 1f);
            self.root.sizeDelta = Vector2.zero;
            go.SetActive(false);
            view.Driver.Ticked += self.Tick;
            return self;
        }

        /// <summary>Sizes the GUI for a picture of this many pixels, phone or not (the tests and the editor's pictures).</summary>
        public void Use(int width, int height, bool phone) => sizes.Use(width, height, phone);

        /// <summary>Lines that live now.</summary>
        public int Shown
        {
            get { var n = 0; foreach (var l in lines) if (l.Live) n++; return n; }
        }

        /// <summary>What the line in place <paramref name="slot"/> says, or null.</summary>
        public string TextAt(int slot) => lines[slot].Live && lines[slot].Text ? lines[slot].Text.Text : null;

        /// <summary>The block's place in the world.</summary>
        public Transform Block => root;

        /// <summary>Pieces taken into the hold that the lines have not counted up yet: the HUD's cargo bar counts them in with the line.</summary>
        public int Coming(Simulation sim)
        {
            if (sim != game) return 0;
            var n = 0;
            var now = Now(sim);
            foreach (var l in lines) if (l.Live && l.Hold) n += l.Total - At(l, now);
            return n;
        }

        /// <summary>The player took <paramref name="amount"/> of <paramref name="resource"/> from <paramref name="from"/> (the entity), whose break-up lasts <paramref name="breakTicks"/>.</summary>
        /// <param name="icon">An icon of <see cref="Icons"/>, tinted in the resource's colour.</param>
        /// <param name="hold">True when it went into the cargo hold.</param>
        public void Add(Resource resource, string icon, int amount, int breakTicks, int from, bool hold)
        {
            if (resource == null) return;
            ColorUtility.TryParseHtmlString(resource.Color, out var colour);
            Add(resource.Id, resource.Name, colour, icon, amount, breakTicks, from, hold);
        }

        /// <summary>The same for a thing that is no resource (pieces of a book): <paramref name="id"/> says which line counts on, <paramref name="name"/> what it reads.</summary>
        public void Add(string id, string name, Color colour, string icon, int amount, int breakTicks, int from, bool hold)
        {
            var sim = view.Driver.Sim;
            if (amount <= 0 || sim == null) return;
            Follow(sim);
            var now = Now(sim);
            Expire(now);
            if (Shown == 0) fresh = true;   // a new block picks its place again
            Line line = null;
            foreach (var l in lines) if (l.Live && l.Id == id) line = l;
            if (line != null) line.From = At(line, now);
            else
            {
                foreach (var l in lines) if (!l.Live) { line = l; break; }
                if (line == null) { line = lines[0]; foreach (var l in lines) if (l.Born < line.Born) line = l; }
                line.Id = id; line.Name = name; line.Icon = icon; line.Colour = Lift(colour); line.Hold = hold; line.Total = line.From = 0;
                Drop(line);
                line.Live = true;
            }
            line.Total += amount;
            line.Born = now;
            line.Count = Mathf.Max(1f, breakTicks * CountShare);
            line.Written = -1;
            thing = from;
        }

        /// <summary>A dark mineral (cobalt) is lifted toward white so its icon reads on space.</summary>
        static Color32 Lift(Color c) => .3f * c.r + .6f * c.g + .1f * c.b < .35f ? (Color32)Color.Lerp(c, Color.white, .35f) : (Color32)c;

        static int At(Line l, float now)
        {
            var k = (now - l.Born) / l.Count;
            return k >= 1f ? l.Total : l.From + Mathf.FloorToInt((l.Total - l.From) * Mathf.Max(0f, k));
        }

        float Now(Simulation sim) => sim.Tick + view.Driver.Alpha;

        void Follow(Simulation sim)
        {
            if (sim == game) return;
            game = sim;
            Clear();
        }

        void Tick(Simulation sim)
        {
            foreach (var e in sim.Events.Items)
                if (e.Type == ShipEvents.Lost && e.Entity == view.Player) Clear();
        }

        /// <summary>Every line gone at once.</summary>
        public void Clear()
        {
            foreach (var l in lines) { l.Live = false; Drop(l); }
            if (root) root.gameObject.SetActive(false);
        }

        void Expire(float now)
        {
            foreach (var l in lines)
                if (l.Live && (now - l.Born - l.Count) / Simulation.TickRate >= StaySeconds + FadeSeconds) { l.Live = false; Drop(l); }
        }

        static void Drop(Line l)
        {
            if (!l.Rect) return;
            if (Application.isPlaying) Destroy(l.Rect.gameObject); else DestroyImmediate(l.Rect.gameObject);
            l.Rect = null;
        }

        void OnDestroy() { if (view?.Driver) view.Driver.Ticked -= Tick; }

        void LateUpdate() => Draw();

        /// <summary>One frame of drawing (the editmode tests and pictures call it: Unity runs no LateUpdate there).</summary>
        public void Draw()
        {
            var sim = view.Driver.Sim;
            if (sim == null || !root) return;
            Follow(sim);
            var now = Now(sim);
            Expire(now);
            var cam = view.Camera.Camera;
            var ship = view.Bodies.Of(view.Player);
            if (Shown == 0 || !cam || !ship || !ship.gameObject.activeInHierarchy) { root.gameObject.SetActive(false); return; }
            if (sizes.Begin(cam)) foreach (var l in lines) Drop(l);
            big = sizes.Look.Name >= 1.5f;
            root.gameObject.SetActive(true);
            float text = big ? 1.6f : 1f, icon = big ? 18f : 12f, gap = big ? 4f : 3f, row = big ? 20f : 14f, wide = 0f;
            var rows = 0;
            for (var i = 0; i < Slots; i++)
            {
                var l = lines[i];
                if (!l.Live) continue;
                if (!l.Rect) Make(l, i, text, icon, gap, row);
                var n = At(l, now);
                if (n != l.Written) { l.Written = n; l.Text.Text = "+" + Mathf.Max(1, n) + " " + l.Name; }
                var past = (now - l.Born - l.Count) / Simulation.TickRate - StaySeconds;
                l.Fade.alpha = past <= 0f ? 1f : 1f - Mathf.Clamp01(past / FadeSeconds);
                wide = Mathf.Max(wide, icon + gap + l.Text.Width);
                rows = i + 1;
            }
            Place(cam, ship, wide, rows * row, row, icon, gap);
        }

        void Make(Line l, int slot, float text, float icon, float gap, float row)
        {
            l.Rect = Kit.Rect("Line", root, 0, slot * row, 0, row);
            l.Fade = l.Rect.gameObject.AddComponent<CanvasGroup>();
            l.Fade.blocksRaycasts = false; l.Fade.interactable = false;
            var image = Kit.Icon(l.Rect, l.Icon, icon / 2f, row / 2f, icon / Icons.Size);
            image.color = l.Colour;
            l.Text = Kit.Text(l.Rect, "", icon + gap, (row - UiFont.Cap * text) / 2f, Palette.Text, text, 0f, TextLook.Rim);
            l.Written = -1;
        }

        /// <summary>By the ship: under it (clear of its own name tag above it and of the HUD at the sides of a phone), else further under, right or left, wherever no ship's label stands. A new block also
        /// keeps off the thing taken; a block keeps its place while that stays free.</summary>
        void Place(Camera cam, Transform ship, float wide, float high, float row, float icon, float gap)
        {
            if (ship != model) { model = ship; radius = ShipLabels.RadiusOf(ship); }
            if (fresh || !Free(cam, ship, spot, wide, high, row, null))
            {
                var from = fresh ? view.Bodies.Of(thing) : null;
                var found = -1;
                for (var i = 0; i < Spots && found < 0; i++) if (Free(cam, ship, i, wide, high, row, from)) found = i;
                for (var i = 0; i < Spots && found < 0; i++) if (Free(cam, ship, i, wide, high, row, null)) found = i;
                spot = Mathf.Max(0, found);
                fresh = false;
            }
            At(cam, ship, spot, wide, high, row, out var at, out var unit);
            root.SetPositionAndRotation(at, cam.transform.rotation);
            root.localScale = new Vector3(unit, unit, unit);
            var share = spot == RightSpot ? 0f : spot == LeftSpot ? 1f : .5f;   // lines start at the ship's side: flush left right of it, flush right left of it, centred under it
            foreach (var l in lines)
                if (l.Live && l.Rect) l.Rect.anchoredPosition = new Vector2(share * (wide - (icon + gap + l.Text.Width)), l.Rect.anchoredPosition.y);
        }

        /// <summary>The top left corner of the block and the size of a GUI unit there, for one of the spots: three under the ship, each a row and a half further down, then right of it and left.</summary>
        void At(Camera cam, Transform ship, int where, float wide, float high, float row, out Vector3 at, out float unit)
        {
            var u = sizes.Unit(ship.position);
            var reach = radius / u;
            float x = -wide / 2f, y = -reach - 2f - 1.5f * row * where;
            if (where == RightSpot) { x = reach + 4f; y = row / 2f; }
            else if (where == LeftSpot) { x = -reach - 4f - wide; y = row / 2f; }
            at = sizes.Front(ship.position + cam.transform.right * (x * u) + cam.transform.up * (y * u), radius + ShipLabels.Push);
            unit = sizes.Unit(at);
        }

        /// <summary>On the screen, on no ship's label, and not over <paramref name="keepOff"/>.</summary>
        bool Free(Camera cam, Transform ship, int where, float wide, float high, float row, Transform keepOff)
        {
            At(cam, ship, where, wide, high, row, out var at, out var unit);
            var a = ShipLabel.Seen(cam, at);
            var b = ShipLabel.Seen(cam, at + (cam.transform.right * wide - cam.transform.up * high) * unit);
            var box = Rect.MinMaxRect(a.x, b.y, b.x, a.y);
            if (keepOff && box.Contains(ShipLabel.Seen(cam, keepOff.position))) return false;
            float side = cam.aspect * .98f;   // the picture is 2 high and 2 × aspect wide
            return box.xMin > -side && box.xMax < side && box.yMin > -.98f && box.yMax < .98f && !ShipLabel.Overlaps(cam, box);
        }
    }
}
