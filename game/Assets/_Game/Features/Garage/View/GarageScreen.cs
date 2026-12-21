using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Garage.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Garage.View
{
    /// <summary>The inside of the Garage screen (decision 2026-12-12: hangar carousel + requisition form; 2026-12-13: the ships as their 3D models): on the left the chosen class large, its own 3D model seen from above
    /// as the Fit screen sees a ship (<see cref="ShipPicture.OfModel"/>), arrows to step through every class and a strip of all of them under it, each its model too (yours lit, the one you fly marked, the ones out of reach faint with their level); on the right the Mining Office's form for it: what it is, its numbers, its price, and
    /// Board (one of yours), Sign and pay (a new one) or Repair (a lost one: 10 % of its price, played as an animation on its picture, <see cref="RepairLook"/>, that never holds anything up). It turns presses into <see cref="GarageFeature.Board"/> and <see cref="GarageFeature.Buy"/> commands and draws
    /// what the Sim says; rebuilt when the hangar, the lode or the level change. Parts that other features put on this screen (<see cref="HudSlots.Part"/>: the paints row) are drawn under the model, and every class is
    /// drawn in the paint it wears (<see cref="ViewContext.Paint"/>). What it keeps across its own rebuilds (a repair under way, the line about the loss that opened it) is <see cref="GarageLoss"/>.</summary>
    sealed partial class GarageScreen : MonoBehaviour, IScreenRefresh, IScreenPose
    {
        static string chosen;   // kept for the run
        static readonly Color Wrecked = new Color(.36f, .38f, .43f, 1f);   // a ship that was lost, until it is repaired

        ViewContext view;
        bool big;
        RectTransform root;
        float zf;
        int shownKey;
        List<ShipClass> classes;
        ShipSpeeds speeds;
        ModelSet models;
        /// <summary>The pictures of the classes drawn so far, by class and size in pixels: each is drawn once while the screen is open (the screen is made again when the lode changes).</summary>
        readonly Dictionary<string, RenderTexture> pictures = new Dictionary<string, RenderTexture>();
        /// <summary>Pictures asked for and not drawn yet, with the images waiting for each; a few start every frame (a layer each), and one is kept a frame after it started (<see cref="ShipPicture.Keep"/>).</summary>
        readonly List<(string key, ShipClass c, int w, int h, PaintColours? paint)> asked = new List<(string, ShipClass, int, int, PaintColours?)>();
        readonly List<(string key, ShipPicture picture, int frames)> drawing = new List<(string, ShipPicture, int)>();
        readonly Dictionary<string, List<RawImage>> waiting = new Dictionary<string, List<RawImage>>();
        /// <summary>The picture of the large class (one at a time: stepping to another frees it; the strip's small ones stay for the screen's life).</summary>
        string largeKey;
        /// <summary>The repair being played on the large picture (null: none), the class it is for, its dark picture, how long it takes, and the moment a picture or test froze it at (negative: it runs).</summary>
        RepairLook look;
        string lookClass;
        RawImage lookImage;
        float repairSeconds, posed = -1f;

        public string Chosen => chosen;
        public static string Last => chosen;

        public void Init(ViewContext view, bool big)
        {
            this.view = view; this.big = big;
            GarageLoss.Opened();
            repairSeconds = GarageTuning.Of(view.Data).RepairSeconds;
            root = (RectTransform)transform;
            classes = new List<ShipClass>(view.Data.Get(Ships.Topic()));
            speeds = new ShipSpeeds(view.Data);   // the class's speed with a standard M1 engine in every slot: what the list can promise
            models = Resources.Load<ModelSet>(ModelSet.Ships);
            Build();
        }

        /// <summary>Every frame (the HUD calls it): the screen follows the Sim, and the repair under way moves on.</summary>
        public void Refresh()
        {
            if (Key() != shownKey) Build();
            Animate();
        }

        /// <summary>The pictures choose a class by its id (the tab).</summary>
        public void Pose(float seconds, string tab)
        {
            if (Find(tab) == null) return;
            chosen = tab; posed = seconds; Build();
            if (!Application.isPlaying) for (var i = 0; i < 60 && (asked.Count > 0 || drawing.Count > 0); i++) Next();   // the editor's pictures run no frames: the queue of pictures is drawn out now
            Animate();
        }

        ShipClass Find(string id) { foreach (var c in classes) if (c.Id == id) return c; return null; }

        Hangar Hangar => view.Driver.Sim.World.Find<Hangar>() is { } s && s.Has(view.Player) ? s.Get(view.Player) : default;
        string Flying => view.Driver.Sim.World.Ships.Get(view.Player).Class;
        int Level => Rank.LevelOf(view.Driver.Sim.World, view.Player);
        int Lode => Wallet.FreeOf(view.Driver.Sim.World, view.Player);

        /// <summary>What the screen shows, as one number (read every frame: no text is made).</summary>
        int Key()
        {
            var g = Hangar;
            return System.HashCode.Combine(chosen, Flying, g.Version, g.Owned == null ? 0 : g.Owned.Count, Lode, Level, view.Hud.PartsKey(GarageView.Screen, view.Driver.Sim, view.Player, chosen));
        }

        void Choose(string id) { chosen = id; Build(); }

        void Step(int by)
        {
            var i = Mathf.Max(0, classes.FindIndex(c => c.Id == chosen));
            Choose(classes[(i + by + classes.Count) % classes.Count].Id);
        }

        float Now() => (view.Driver.Sim.Tick + view.Driver.Alpha) / Simulation.TickRate;

        void Build()
        {
            look = null; lookImage = null; lookClass = null;
            for (var i = root.childCount - 1; i >= 0; i--) { var child = root.GetChild(i).gameObject; if (Application.isPlaying) Destroy(child); else DestroyImmediate(child); }
            if (view.Driver.Sim == null || !view.Driver.Sim.World.Ships.Has(view.Player)) return;
            if (Find(chosen) == null) chosen = Flying;
            GarageLoss.Track(Hangar, classes, Now(), repairSeconds);
            shownKey = Key();
            zf = big ? 1.6f : 1f;
            int w = (int)root.sizeDelta.x, h = (int)root.sizeDelta.y, formW = Mathf.RoundToInt(w * .36f), leftW = w - formW - Mathf.RoundToInt(14 * zf);
            Carousel(leftW, h);
            Form(leftW + Mathf.RoundToInt(14 * zf), formW, h);
            Animate();
        }

        /// <summary>What a class is to you: flying, yours, lost, or for sale (out of reach below its level).</summary>
        string Status(ShipClass c, out Color32 colour)
        {
            var g = Hangar;
            if (c.Id == Flying) { colour = Palette.Holo; return "Flying"; }
            if (g.Owns(c.Id)) { colour = Palette.Good; return "Yours"; }
            if (g.HasLost(c.Id)) { colour = Palette.Bad; return "Lost"; }
            if (Level < c.Level) { colour = Palette.Dim; return "Level " + c.Level; }
            colour = Palette.LodeText;
            return UiWords.Spaced(c.Price) + " LD";
        }

        void Carousel(int w, int h)
        {
            var ship = Find(chosen);
            int strip = Mathf.RoundToInt(big ? 92 : 58), arrow = big ? view.Hud.TapMin : 30, top = Mathf.RoundToInt(44 * zf);
            var parts = view.Hud.PartsOf(GarageView.Screen);   // what other features put under the model
            float partsH = parts.Count == 0 ? 0f : 10 * zf;
            foreach (var part in parts) partsH += part.Height(zf) + 6 * zf;
            var bay = Kit.Card(root, 0, 0, w, h - strip - 8 * zf, 6, FrameStyle.Glass).rectTransform;
            float bh = h - strip - 8 * zf;
            Kit.Text(bay, ship.Name, 14 * zf, 12 * zf, Palette.White, 2.4f * zf, 0, TextLook.Glow);
            var status = Status(ship, out var colour);
            Kit.Text(bay, ship.Size + " / " + ship.Role, 14 * zf, 12 * zf + 22 * zf, Palette.Label, zf);
            Kit.Banner(bay, status, w - 14 * zf - (UiFont.Width(status, zf) + 14 * zf) / 2f, 12 * zf, colour, zf);
            // with parts under it the model may rise beside the name (it is centred, the name is at the left); a name that reaches the middle of the bay (Max Transporter on a phone) keeps it below the title row
            bool beside = parts.Count > 0 && 14 * zf + UiFont.Width(ship.Name, 2.4f * zf) < w / 2f - 40 * zf;
            float mtop = beside ? 8 * zf : top + 8 * zf;
            Model(bay, ship, arrow + 16 * zf, mtop, w - 2 * (arrow + 16 * zf), bh - mtop - 24 * zf - partsH, Level < ship.Level && !Hangar.Owns(ship.Id), true);
            Kit.Text(bay, ship.Length.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " m long", 14 * zf, bh - partsH - 14 * zf, Palette.A(Palette.Label, .7f), .8f * zf);
            float py = bh - partsH;
            foreach (var part in parts) { part.Draw(bay, 10 * zf, py, w - 20 * zf, zf, big, ship.Id); py += part.Height(zf) + 6 * zf; }
            float ay = mtop + (bh - mtop - partsH) / 2f - arrow / 2f;
            ay = Mathf.Min(ay, bh - partsH - 14 * zf - arrow - 4 * zf);   // a small model (a long name below its title) leaves the arrows clear of the length
            Kit.Button(bay, 10 * zf, ay, arrow, arrow, "", () => Step(-1), zf, "Left", .7f * zf);
            Kit.Button(bay, w - 10 * zf - arrow, ay, arrow, arrow, "", () => Step(1), zf, "Right", .7f * zf);
            // the strip: every class, small
            float sy = h - strip, cw = (w - (classes.Count - 1) * 4f) / classes.Count;
            for (var i = 0; i < classes.Count; i++)
            {
                var c = classes[i];
                var id = c.Id;
                var key = Kit.Button(root, i * (cw + 4), sy, Mathf.FloorToInt(cw), strip, "", () => Choose(id), zf);
                key.SetOn(id == chosen);
                var mine = Hangar.Owns(id);
                Model(key.transform, c, 3, 3, cw - 6, strip - 14 * zf - 3, !mine && Level < c.Level);
                var label = id == Flying ? "Flying" : mine ? "Yours" : Hangar.HasLost(id) ? "Lost" : Level < c.Level ? "Lv " + c.Level : c.Name;
                var tc = id == Flying ? Palette.Holo : mine ? Palette.Good : Hangar.HasLost(id) ? Palette.Bad : Palette.Dim;
                var size = Mathf.Min(.75f * zf, (cw - 4) / Mathf.Max(1f, UiFont.Width(label, 1)));
                Kit.Text(key.transform, label, cw / 2f, strip - 11 * zf, tc, size, .5f);
            }
        }

        void Form(int x, int w, int h)
        {
            var ship = Find(chosen);
            var g = Hangar;
            var form = Kit.Card(root, x, 0, w, h, 6, FrameStyle.Glass).rectTransform;
            Kit.Brackets(form, 0, 0, w, h, Mathf.RoundToInt(10 * zf), Palette.A(Palette.Holo, .7f), big ? 2 : 1);
            float px = 12 * zf, y = 12 * zf, line = 13 * zf;
            Kit.Text(form, "Mining Office", px, y, Palette.Label, .8f * zf); y += 11 * zf;
            Kit.Text(form, "Vessel requisition", px, y, Palette.Ink, 1.2f * zf); y += 16 * zf;
            Kit.Rule(form, px, y, w - 2 * px, .3f); y += 8 * zf;
            var s = ship.Shape;
            var rows = new (string, string)[]
            {
                ("HP", ship.Hull.ToString()), ("Cargo", ship.Cargo.ToString()), ("Speed M1", speeds.Pixels(ship.Id).ToString("0", System.Globalization.CultureInfo.InvariantCulture)),
                ("Grid", s.W + " x " + s.H + (s.Floors > 1 ? " x " + s.Floors : "")), ("Engines", s.Engines.ToString()), ("Laser slots", s.Outer.ToString()), ("Level", ship.Level.ToString()),
            };
            foreach (var (name, value) in rows)
            {
                Kit.Text(form, name, px, y, Palette.Dim, zf);
                Kit.Text(form, value, w - px, y, Level < ship.Level && name == "Level" ? Palette.Bad : Palette.Text, zf, 1f);
                y += line;
            }
            var bh = big ? view.Hud.TapMin : 30;
            float by = h - bh - 12 * zf, pay = by - 30 * zf;
            var yours = new (string, string, Color32)[] { ("Your level", Level.ToString(), Palette.Text), ("Your lode", UiWords.Spaced(Lode) + " LD", Palette.LodeText), ("Ships in your hangar", (g.Owned == null ? 0 : g.Owned.Count).ToString(), Palette.Text) };
            y += 6 * zf;
            var note = g.Message == null ? GarageLoss.Shown(ship.Id, g.Version) : null;
            if (g.Message == null && note == null && y + 8 * zf + yours.Length * line < pay - 10 * zf)   // what you have (not while a refusal takes its place), when the form has room for it (a phone's is shorter)
            {
                Kit.Rule(form, px, y, w - 2 * px, .15f); y += 8 * zf;
                foreach (var (name, value, colour) in yours)
                {
                    Kit.Text(form, name, px, y, Palette.Dim, zf);
                    Kit.Text(form, value, w - px, y, colour, zf, 1f); y += line;
                }
            }
            Kit.Rule(form, px, pay - 8 * zf, w - 2 * px, .3f);
            var lost = g.HasLost(ship.Id);
            if (ship.Id == Flying || g.Owns(ship.Id))
            {
                Kit.Text(form, ship.Id == Flying ? "You fly this ship." : "In your hangar, repaired.", px, pay, Palette.Good, zf);
                var b = Kit.Button(form, px, by, Mathf.RoundToInt(w - 2 * px), bh, ship.Id == Flying ? "Flying" : "Board", () => Send(GarageFeature.BoardOf(ship.Id)), 1.2f * zf);
                b.Interactable = ship.Id != Flying;
                b.SetOn(ship.Id != Flying);
            }
            else
            {
                var price = GarageFeature.PriceOf(ship, lost, GarageTuning.Of(view.Data));
                Kit.Text(form, lost ? "Repair" : "Price", px, pay + 3 * zf, Palette.Dim, zf);
                Kit.Text(form, UiWords.Spaced(price) + " LD", w - px, pay, Lode >= price ? Palette.LodeText : Palette.Bad, 1.6f * zf, 1f);
                var can = Lode >= price && GarageFeature.Meets(ship, lost, Level);
                var b = Kit.Button(form, px, by, Mathf.RoundToInt(w - 2 * px), bh, lost ? "Repair" : "Sign and pay", () => Send(GarageFeature.BuyOf(ship.Id)), 1.2f * zf);
                b.Interactable = can;
                b.SetOn(can);
            }
            if (g.Message != null) Kit.Text(form, g.Message, w / 2f, pay - 26 * zf, Palette.Bad, .9f * zf, .5f);
            else if (note != null) GarageLoss.Say(form, note, w, pay - 14 * zf, zf);
        }

        /// <summary>The class's model as a picture <paramref name="w"/> × <paramref name="h"/> units at (x, y) of <paramref name="parent"/>; faint when out of reach. Nothing when the class has no model.</summary>
        void Model(Transform parent, ShipClass c, float x, float y, float w, float h, bool dim, bool large = false)
        {
            var canvas = GetComponentInParent<Canvas>();
            var scale = canvas ? Mathf.Max(1f, canvas.scaleFactor) : 1f;
            int pw = Mathf.Clamp(Mathf.RoundToInt(w * scale), 16, 2048), ph = Mathf.Clamp(Mathf.RoundToInt(h * scale), 16, 2048);
            var paint = view.Paint.Of(view.Driver.Sim, view.Player, c.Id);   // the class in the paint it wears
            var key = c.Id + "/" + (paint?.Key ?? 0) + "/" + pw + "x" + ph;
            if (large && largeKey != key) { if (largeKey != null) Free(largeKey); largeKey = key; }
            if (!models || !models.Find(c.Id)) return;
            var image = Kit.Rect("Model " + c.Id, parent, x, y, w, h).gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.color = new Color(1f, 1f, 1f, dim ? .35f : 1f);
            RepairLook twin = null;
            if (large && Hangar.HasLost(c.Id)) image.color = Wrecked;
            if (large && repairSeconds > 0f && GarageLoss.Repairing(c.Id))   // being repaired: dark under a scan line that leaves it whole
            {
                image.color = Wrecked;
                twin = look = RepairLook.Of(image, zf, ShipPicture.WidthOf(models.Find(c.Id), w, h)); lookClass = c.Id; lookImage = image;
            }
            if (pictures.TryGetValue(key, out var texture) && texture) { image.texture = texture; if (twin != null) twin.Whole.texture = texture; return; }
            image.enabled = false;   // shown once its picture is drawn (a frame or two)
            if (twin != null) twin.Whole.enabled = false;
            if (!waiting.TryGetValue(key, out var list))
            {
                waiting[key] = list = new List<RawImage>();
                asked.Add((key, c, pw, ph, paint));
            }
            list.Add(image);
            if (twin != null) list.Add(twin.Whole);
            if (!Application.isPlaying) Next();   // the editor's pictures and tests run no Update: draw now (their own frame passes before the picture is taken)
        }

        void Update() => Next();

        /// <summary>One frame of the repair: the scan line a share of the way down by the Sim's clock (or the moment it was posed at); when it is done the picture is whole and the look is gone.</summary>
        void Animate()
        {
            if (look == null) return;
            var seconds = posed >= 0f ? posed : Now() - GarageLoss.StartOf(lookClass);
            if (seconds >= repairSeconds)
            {
                look.Hide();
                lookImage.color = Color.white;
                GarageLoss.Done(lookClass);
                look = null;
                return;
            }
            look.Set(Mathf.Clamp01(seconds / repairSeconds), Mathf.Max(0f, seconds));
        }

        void OnDestroy()
        {
            GarageLoss.Closed();
            foreach (var (_, picture, _) in drawing) picture.Dispose();
            drawing.Clear();
            foreach (var t in pictures.Values) if (t) { t.Release(); if (Application.isPlaying) Destroy(t); else DestroyImmediate(t); }
            pictures.Clear();
        }

        void Send(string type) => view.Driver.Sim.Send(new Command(type, view.Player));
    }
}
