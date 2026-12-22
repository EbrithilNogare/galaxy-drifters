using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Garage.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Garage.View
{
    /// <summary>The inside of the Garage screen (card garage-3d, the user's pick "Dry dock"): the dock as the game's 3D model over the whole screen (<see cref="GarageDock"/>) with the chosen class standing in it at its real size and
    /// the three monitors on its back wall (GarageScreen.Monitors.cs: the class against the ship you fly, what it is, your hangar); over the room the GUI: arrows to step through every class, on a desktop a strip of all of them
    /// (each its model: GarageScreen.Pictures.cs), the parts other features put on this screen (<see cref="HudSlots.Part"/>: the paints row) and the deal card: name, state, price and Board (one of yours), Sign and pay (a new one) or
    /// Repair (a lost one: 10 % of its price, played by the dock's robots, <see cref="GarageRobots"/>, that never hold anything up). Presses become <see cref="GarageFeature.Board"/> and <see cref="GarageFeature.Buy"/> commands;
    /// rebuilt when the hangar, the lode, the level or the parts change. What it keeps across its own rebuilds (a repair under way, the line about the loss that opened it) is <see cref="GarageLoss"/>.</summary>
    public sealed partial class GarageScreen : MonoBehaviour, IScreenRefresh, IScreenPose
    {
        static string chosen;   // kept for the run
        static GarageDock lastDock;
        static GarageScreen lastOwner;

        ViewContext view;
        bool big, shownWorking;
        RectTransform root;
        float zf, pad;
        int shownKey, w, h;
        List<ShipClass> classes;
        ShipSpeeds speeds;
        ModelSet models;
        GarageDock dock;
        Transform pictureFrame;
        float repairSeconds, posed = -1f;

        public string Chosen => chosen;
        public static string Last => chosen;
        /// <summary>The deal key (Flying, Board, Sign and pay, Repair) and the arrows; null before the screen is drawn (the tests press them).</summary>
        public UiButton Action { get; private set; }
        public UiButton PreviousKey { get; private set; }
        public UiButton NextKey { get; private set; }
        /// <summary>The ship standing in the dock (null: none or no room), and whether the robots are at work on it (the tests read them).</summary>
        public GameObject Docked => dock?.Ship;
        public bool RobotsWorking => dock != null && dock.Working;
        /// <summary>How far the repair of the class shown is, in seconds (-1: none under way).</summary>
        public float RepairAt => Working(out var s) ? s : -1f;

        internal void Init(ViewContext view, bool big)
        {
            this.view = view; this.big = big;
            GarageLoss.Opened();
            repairSeconds = GarageTuning.Of(view.Data).RepairSeconds;
            root = (RectTransform)transform;
            Backdrop.Show(root, MenuPattern.Blueprint);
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

        /// <summary>The pictures choose a class by its id (the tab) and freeze a repair at <paramref name="seconds"/> (negative: it runs).</summary>
        public void Pose(float seconds, string tab)
        {
            if (Find(tab) == null) return;
            chosen = tab; posed = seconds; Build();
            if (!Application.isPlaying) for (var i = 0; i < 60 && (asked.Count > 0 || drawing.Count > 0); i++) Next();   // the editor's pictures run no frames: the queue of pictures is drawn out now
            Animate();
            dock?.Draw(true);
        }

        /// <summary>Shows another class: <paramref name="by"/> steps through the list, round at its ends.</summary>
        public void Step(int by)
        {
            var i = Mathf.Max(0, classes.FindIndex(c => c.Id == chosen));
            Choose(classes[(i + by + classes.Count) % classes.Count].Id);
        }

        ShipClass Find(string id) { foreach (var c in classes) if (c.Id == id) return c; return null; }

        Hangar Hangar => view.Driver.Sim.World.Find<Hangar>() is { } s && s.Has(view.Player) ? s.Get(view.Player) : default;
        string Flying => view.Driver.Sim.World.Ships.Get(view.Player).Class;
        int Level => Rank.LevelOf(view.Driver.Sim.World, view.Player);
        int Lode => Wallet.FreeOf(view.Driver.Sim.World, view.Player);
        int KeyH => big ? view.Hud.TapMin : 26;

        /// <summary>What the screen shows, as one number (read every frame: no text is made).</summary>
        int Key()
        {
            var g = Hangar;
            return System.HashCode.Combine(chosen, Flying, g.Version, g.Owned == null ? 0 : g.Owned.Count, Lode, Level, view.Hud.PartsKey(GarageView.Screen, view.Driver.Sim, view.Player, chosen));
        }

        void Choose(string id) { chosen = id; Build(); }

        float Now() => (view.Driver.Sim.Tick + view.Driver.Alpha) / Simulation.TickRate;

        void Build()
        {
            for (var i = root.childCount - 1; i >= 0; i--) { var child = root.GetChild(i); if (child != pictureFrame) Kill(child.gameObject); }
            Action = PreviousKey = NextKey = null;
            if (view.Driver.Sim == null || !view.Driver.Sim.World.Ships.Has(view.Player)) return;
            if (Find(chosen) == null) chosen = Flying;
            GarageLoss.Track(Hangar, classes, Now(), repairSeconds);
            shownKey = Key();
            zf = big ? 1.6f : 1f; pad = 6f * zf;
            w = (int)root.sizeDelta.x; h = (int)root.sizeDelta.y;
            var parts = view.Hud.PartsOf(GarageView.Screen);   // what other features put on this screen
            int strip = big ? 0 : 58, arrow = big ? view.Hud.TapMin : 30;   // the strip of every class on a desktop; a phone steps with the arrows
            float partsH = 0f;
            for (var i = 0; i < parts.Count; i++) partsH += parts[i].Height(zf) + (i > 0 ? 6f * zf : 0f);
            float aw = Mathf.Round(w * (big ? .34f : .28f)), band = Mathf.Max(parts.Count > 0 ? partsH + 2f * pad : 0f, DealHeight());
            float bandY = h - strip - (strip > 0 ? 6f : 0f) - band;
            EnsureDock(arrow + 2f * pad, bandY - 4f * zf);
            var ship = Find(chosen);
            if (dock != null)
            {
                var paint = view.Paint.Of(view.Driver.Sim, ~view.Player, ship.Id);   // ~player: the ship in the dock, in the paint tried on it or the one it wears
                dock.Dock(models ? models.Find(ship.Id) : null, models ? models.parts : null, paint, ship.Id + "/" + (paint?.Key ?? 0));
                Monitors();
            }
            else Kit.Text(root, "The dock is dark. Its room did not load.", w / 2f, bandY / 2f, Palette.Dim, zf, .5f);
            float ay = Mathf.Round((bandY - arrow) / 2f);
            PreviousKey = Kit.Button(root, pad, ay, arrow, arrow, "", () => Step(-1), zf, "Left", .7f * zf);
            NextKey = Kit.Button(root, w - pad - arrow, ay, arrow, arrow, "", () => Step(1), zf, "Right", .7f * zf);
            if (parts.Count > 0)
            {
                float pw = w - aw - 6f * zf;
                var card = Kit.Card(root, 0, bandY, pw, band, 6, FrameStyle.Glass).rectTransform;
                float py = pad + (band - 2f * pad - partsH) / 2f;
                foreach (var part in parts) { part.Draw(card, pad, py, pw - 2f * pad, zf, big, ship.Id); py += part.Height(zf) + 6f * zf; }
            }
            var compact = big && (dock == null || dock.Across("main") * w < ReadableMonitor);   // a phone too small to read the monitors: the first numbers on the deal card too
            Deal(ship, w - aw, bandY, aw, band, compact);
            Note(w - aw, bandY, aw);
            if (strip > 0) Strip(h - strip, strip);
            shownWorking = Working(out _);
            Animate();
        }

        void EnsureDock(float side, float bottom)
        {
            if (dock != null && !dock.Alive) { dock.Dispose(); dock = null; if (pictureFrame) Kill(pictureFrame.gameObject); pictureFrame = null; }
            if (pictureFrame) return;
            var canvas = GetComponentInParent<Canvas>();
            var scale = canvas ? Mathf.Max(1f, canvas.scaleFactor) : 1f;
            if (lastOwner == null && lastDock != null) lastDock.Dispose();   // a screen thrown away without OnDestroy (edit mode): its picture's layer is free again
            lastDock = null;
            dock = GarageDock.Make(view, Mathf.RoundToInt(w * scale), Mathf.RoundToInt(h * scale), side / Mathf.Max(1, w), side / Mathf.Max(1, w), 1f - bottom / Mathf.Max(1, h));
            if (dock == null) return;
            var image = Kit.Rect("Dock picture", root, 0, 0, w, h).gameObject.AddComponent<RawImage>();
            image.texture = dock.Texture;
            image.raycastTarget = false;
            pictureFrame = image.transform;
            pictureFrame.SetAsFirstSibling();
            lastDock = dock; lastOwner = this;
        }

        /// <summary>What a class is to you: flying, yours, lost, or for sale (out of reach below its level).</summary>
        string Status(ShipClass c, out Color32 colour, bool deal = false)
        {
            var g = Hangar;
            if (c.Id == Flying) { colour = Palette.Holo; return "Flying"; }
            if (g.Owns(c.Id)) { colour = Palette.Good; return "Yours"; }
            if (g.HasLost(c.Id)) { colour = Palette.Bad; return "Lost"; }
            if (Level < c.Level) { colour = Palette.Dim; return "Level " + c.Level; }
            colour = Palette.LodeText;
            return deal ? "For sale" : UiWords.Spaced(c.Price) + " LD";   // the deal card shows the price on its own line
        }

        /// <summary>How wide the main monitor must be on the screen, in units, for its words to be read (its canvas is <see cref="MainUnits"/> wide).</summary>
        const float ReadableMonitor = 200f;

        float DealHeight() => Mathf.Ceil(2f * pad + UiFont.Cap * 1.2f * zf + 5f * zf + UiFont.Cap * 1.6f * zf + 7f * zf + KeyH);

        /// <summary>The deal card: the class's name and state, what it costs (or that it is yours), and the one key that deals; <paramref name="compact"/>: the price and the key on the right, HP, cargo and speed against the ship you fly on the left.</summary>
        void Deal(ShipClass ship, float x, float y, float aw, float ah, bool compact)
        {
            var g = Hangar;
            var card = Kit.Card(root, x, y, aw, ah, 6, FrameStyle.Glass).rectTransform;
            Kit.Brackets(card, 0, 0, (int)aw, (int)ah, Mathf.RoundToInt(8 * zf), Palette.A(Palette.Holo, .7f), big ? 2 : 1);
            float tw = aw - 2f * pad, ty = pad;
            var status = Status(ship, out var colour, true);
            var statusW = UiFont.Width(status, .8f * zf);
            var nameSize = Mathf.Min(1.2f * zf, (tw - statusW - 8f * zf) / Mathf.Max(1f, UiFont.Width(ship.Name, 1f)));
            Kit.Text(card, ship.Name, pad, ty, Palette.White, nameSize, 0, TextLook.Glow);
            Kit.Text(card, status, aw - pad, ty + UiFont.Cap * (nameSize - .8f * zf), colour, .8f * zf, 1f);
            ty += UiFont.Cap * 1.2f * zf + 5f * zf;
            var by = ah - pad - KeyH;
            var lost = g.HasLost(ship.Id);
            if (compact) { Compact(card, ship, ty, tw, ah); return; }
            if (ship.Id == Flying || g.Owns(ship.Id))
            {
                Kit.Text(card, ship.Id == Flying ? "You fly this ship." : "In your hangar, repaired.", pad, ty + 3f * zf, Palette.Good, .9f * zf);
                Action = Kit.Button(card, pad, by, Mathf.RoundToInt(tw), KeyH, ship.Id == Flying ? "Flying" : "Board", () => Send(GarageFeature.BoardOf(ship.Id)), 1.2f * zf);
                Action.Interactable = ship.Id != Flying;
                Action.SetOn(ship.Id != Flying);
                return;
            }
            var price = GarageFeature.PriceOf(ship, lost, GarageTuning.Of(view.Data));
            var label = lost ? "Repair" : "Price";
            var money = UiWords.Spaced(price) + " LD";
            var size = Mathf.Min(1.6f * zf, (tw - UiFont.Width(label, .9f * zf) - 8f * zf) / Mathf.Max(1f, UiFont.Width(money, 1f)));
            Kit.Text(card, label, pad, ty + UiFont.Cap * (size - .9f * zf), Palette.Dim, .9f * zf);
            Kit.Text(card, money, aw - pad, ty, Lode >= price ? Palette.LodeText : Palette.Bad, size, 1f);
            var can = Lode >= price && GarageFeature.Meets(ship, lost, Level);
            Action = Kit.Button(card, pad, by, Mathf.RoundToInt(tw), KeyH, lost ? "Repair" : "Sign and pay", () => Send(GarageFeature.BuyOf(ship.Id)), 1.2f * zf);
            Action.Interactable = can;
            Action.SetOn(can);
        }

        void Compact(RectTransform card, ShipClass ship, float ty, float tw, float ah)
        {
            var g = Hangar;
            var lost = g.HasLost(ship.Id);
            float lw = Mathf.Round(tw * .55f), rx = pad + lw + 6f * zf, rw = tw - lw - 6f * zf, step = (ah - pad - ty) / 3f;
            Bars(card, Stats(ship), Stats(Find(Flying) ?? ship), Best(), 3, pad, ty, lw, step, Mathf.Min(.8f * zf, step * .4f / UiFont.Cap), zf, true);
            var mine = ship.Id == Flying || g.Owns(ship.Id);
            var price = mine ? 0 : GarageFeature.PriceOf(ship, lost, GarageTuning.Of(view.Data));
            var label = ship.Id == Flying ? "Flying" : mine ? "Board" : lost ? "Repair" : "Sign and pay";
            if (!mine)
            {
                var money = UiWords.Spaced(price) + " LD";
                Kit.Text(card, money, rx + rw, ty, Lode >= price ? Palette.LodeText : Palette.Bad, Mathf.Min(1.4f * zf, rw / Mathf.Max(1f, UiFont.Width(money, 1f))), 1f);
            }
            var can = mine ? ship.Id != Flying : Lode >= price && GarageFeature.Meets(ship, lost, Level);
            Action = Kit.Button(card, rx, ah - pad - KeyH, Mathf.RoundToInt(rw), KeyH, label, () => Send(mine ? GarageFeature.BoardOf(ship.Id) : GarageFeature.BuyOf(ship.Id)), Mathf.Min(1.2f * zf, (rw - 10f * zf) / Mathf.Max(1f, UiFont.Width(label, 1f))));
            Action.Interactable = can;
            Action.SetOn(can);
        }

        /// <summary>The Sim's refusal of the last deal or the line about the loss that opened the screen, on a small card over the deal card.</summary>
        void Note(float x, float bandY, float aw)
        {
            var g = Hangar;
            var text = g.Message ?? GarageLoss.Shown(chosen, g.Version);
            if (text == null) return;
            var lines = UiWords.Wrap(text, aw - 2f * pad, .9f * zf);
            float step = 11f * zf, nh = Mathf.Ceil(2f * pad + lines.Count * step - 4f * zf);
            var card = Kit.Card(root, x, bandY - 6f * zf - nh, aw, nh, 6, FrameStyle.Screen).rectTransform;
            var ty = pad;
            foreach (var line in lines) { Kit.Text(card, line, aw / 2f, ty, g.Message != null ? Palette.Bad : Palette.Normal, .9f * zf, .5f); ty += step; }
        }

        /// <summary>Whether the robots are repairing the class shown, and how far in (seconds of the Sim's clock, or the moment a picture or test froze it at).</summary>
        bool Working(out float seconds)
        {
            seconds = 0f;
            if (repairSeconds <= 0f || !GarageLoss.Repairing(chosen)) return false;
            seconds = posed >= 0f ? posed : Now() - GarageLoss.StartOf(chosen);
            return seconds < repairSeconds;
        }

        /// <summary>One frame of the dock: a repair over after its seconds is forgotten (whichever class is shown), the robots move, the ship turns whole from its nose to its tail; the picture is drawn while they work.</summary>
        void Animate()
        {
            if (view.Driver.Sim == null || !view.Driver.Sim.World.Ships.Has(view.Player)) return;
            if (posed < 0f) GarageLoss.Expire(Now(), repairSeconds);
            var working = Working(out var seconds);
            if (!working && GarageLoss.Repairing(chosen)) GarageLoss.Done(chosen);
            if (working != shownWorking) { shownWorking = working; Monitors(); }
            if (dock == null || !dock.Alive) return;
            dock.Wear(Hangar.HasLost(chosen) ? 0f : working ? seconds / repairSeconds : 1f);
            dock.Work(working, seconds, repairSeconds);
            dock.Draw(working);
        }

        void Update() => Next();

        void OnDestroy()
        {
            GarageLoss.Closed();
            dock?.Dispose();
            if (lastOwner == this) { lastDock = null; lastOwner = null; }
            foreach (var (_, picture, _) in drawing) picture.Dispose();
            drawing.Clear();
            foreach (var t in pictures.Values) if (t) { t.Release(); Kill(t); }
            pictures.Clear();
        }

        void Send(string type) => view.Driver.Sim.Send(new Command(type, view.Player));

        static void Kill(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }
    }
}
