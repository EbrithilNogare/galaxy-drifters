using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Lab.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Lab.View
{
    /// <summary>The inside of the Lab screen (design/gdd-data.js → ui.screens → lab, docs/design/10-lab.md): on the left the ship's own lab as the game's 3D model, zoomed onto from the whole-ship view of the Fit screen while the camera
    /// tilts (<see cref="LabPicture"/>), with a plate on every machine (LabPlates.cs); on the right the tabs Collect, Craft and Research (CollectTab.cs, CraftTab.cs, ResearchTab.cs) and the strip of what runs now (LabStrip.cs).
    /// It sends <see cref="LabFeature"/> commands and draws what the lab says (<see cref="LabRoom"/>); the Sim decides what is allowed and says why not. The list on the right is made again only when the lab's state changes
    /// (<see cref="LabRoom.Version"/>); the plates' bars and times follow it every frame, the numbers on the right five times a second.</summary>
    public sealed partial class LabScreen : MonoBehaviour, IScreenRefresh, IScreenPose
    {
        static readonly FrameStyle Orange = FrameStyle.Chosen, Plain = FrameStyle.Row;
        public const int TabCollect = 0, TabCraft = 1, TabResearch = 2;
        static readonly string[] TabNames = { "Collect", "Craft", "Research" };

        ViewContext view;
        LabState state;
        LabLook look;
        bool big;
        RectTransform root;
        int z, w, h, rw, picW, btn, tab, ui;
        string chosen = "hydrogen";
        bool closeup, flowOn;
        float focus;
        LabStage stage;
        long shown = -1;
        float clock, nextLive;
        bool posed;
        LabPicture picture;
        UiScroll body;   // the list of the tab; its place is kept when the screen is made again
        float scrollY;
        Transform pictureFrame;
        readonly List<Action<LabRoom>> live = new List<Action<LabRoom>>();
        readonly Dictionary<string, Color32> colours = new Dictionary<string, Color32>();
        readonly Dictionary<string, string> symbols = new Dictionary<string, string>();

        public int Tab => tab;
        public string Chosen => chosen;
        /// <summary>True while the camera is on one machine and its panel is open; false in the whole room.</summary>
        public bool Closeup => closeup;
        public bool FlowOn => flowOn;
        /// <summary>How far the camera has gone from the room to the chosen machine, 0 to 1 (the tests read it).</summary>
        public float Focus => focus;
        /// <summary>How far the zoom has come, 0 to 1 (the tests read it).</summary>
        public float Zoom => look.ZoomSeconds <= 0f ? 1f : Mathf.Clamp01(clock / look.ZoomSeconds);

        internal void Init(ViewContext view, LabState state, bool big)
        {
            this.view = view; this.state = state; this.big = big;
            look = LabLook.Of(view.Data);
            root = (RectTransform)transform;
            foreach (var g in view.Data.Get(Gas.Topic())) { colours[g.Id] = Palette.Hex(g.Color); symbols[g.Id] = g.Symbol; }
            Build();
        }

        // ---- what the Sim says

        Simulation Sim => view.Driver.Sim;

        LabRoom Room => Sim == null ? null : LabFeature.RoomOf(Sim.World, view.Player);

        int PlayerLevel()
        {
            var ranks = Sim?.World.Find<Rank>();
            return ranks != null && ranks.Has(view.Player) ? Math.Max(1, ranks.Get(view.Player).Level) : 1;
        }

        long Key(LabRoom room)
        {
            long k = room.Version * 1000003L ^ room.Refused * 7919L ^ room.Cells * 31L ^ room.Parts * 131L ^ room.QueueCount * 524287L ^ PlayerLevel() * 65599L ^ ui * 104729L ^ (long)tab << 40 ^ (closeup ? 7L : 0L) ^ (flowOn ? 11L << 8 : 0L);
            return k ^ chosen.GetHashCode();
        }

        void Send(string type) => Sim.Send(new Command(type, view.Player));

        public void Refresh()
        {
            var room = Room;
            if (room == null) return;
            state.Seen = room.DoneCount;   // while the screen is open the dot of the Lab button is off
            if (Key(room) != shown) Build();
        }

        // ---- the animation and the live numbers

        void Update() => Tick(Time.unscaledDeltaTime);

        /// <summary>One frame: the zoom goes on (unless a picture holds it), the plates follow the camera, the numbers are made right. Pictures and tests call it too (Unity runs no Update in edit mode).</summary>
        public void Tick(float dt, bool all = false)
        {
            var room = Room;
            if (room == null) return;
            if (!posed) clock += dt;
            focus = posed || look.ZoomSeconds <= 0f ? (closeup ? 1f : 0f) : Mathf.MoveTowards(focus, closeup ? 1f : 0f, dt / 0.45f);
            if (stage != null && stage.Update(room, closeup ? GasIndex(chosen) : -1, flowOn)) picture.Touch();
            picture?.Pose(Zoom, focus);
            PlaceAndFill(room);
            nextLive -= dt;
            if (nextLive > 0f && !all) return;
            nextLive = 0.2f;
            foreach (var update in live) update(room);
        }

        /// <summary>Holds the screen at <paramref name="seconds"/> into its zoom (negative: let it run) and shows a tab ("Collect", "Craft", "Research": the camera goes to that machine; "Room": back to the whole room, "Flow": the room with the gas lines lit; "Pick-store": one machine by id; null: as it is). The pictures and scenarios use it.</summary>
        public void Pose(float seconds, string tabName)
        {
            var index = tabName == null ? -1 : Array.IndexOf(TabNames, tabName);
            if (tabName == "Room" || tabName == "Flow") { closeup = false; flowOn = tabName == "Flow"; ui++; }
            else if (tabName != null && tabName.StartsWith("Pick-", StringComparison.Ordinal)) Pick(tabName.Substring(5));
            else if (index >= 0) ShowTab(index);
            posed = seconds >= 0f;
            if (posed) { clock = seconds; focus = closeup ? 1f : 0f; }
            var room = Room;
            if (room != null && Key(room) != shown) Build();
            Tick(0f, true);
        }

        /// <summary>Shows a tab (a press on a tab button): the part chosen on it stays when it belongs there, else the first one.</summary>
        public void ShowTab(int index)
        {
            var crafting = chosen == "crafter" || chosen == "rack" || chosen == "store";
            var collector = chosen != "desk" && !crafting;
            Pick(index == TabCollect ? (collector ? chosen : "hydrogen") : index == TabCraft ? (crafting ? chosen : "crafter") : "desk");
        }

        /// <summary>Chooses a machine or collector by its id (hydrogen, helium, neon, xenon, crafter, desk, rack, store): its plate gets the orange outline and its tab opens at its part.</summary>
        public void Pick(string id)
        {
            if (id == "specimen") id = "desk";
            chosen = id;
            closeup = true;
            var was = tab;
            if (id == "desk") tab = TabResearch;
            else if (id == "crafter" || id == "rack" || id == "store") tab = TabCraft;
            else tab = TabCollect;
            if (tab != was) scrollY = 0f;   // another tab starts at its top; the same one stays where the player scrolled to
            ui++;
            Build();
        }

        /// <summary>Back to the whole room: the camera leaves the machine and its panel closes.</summary>
        public void Back()
        {
            closeup = false;
            ui++;
            Build();
        }

        int GasIndex(string id) { var room = Room; var part = room == null ? -1 : room.Plan.PartOf(id); return part >= 0 && part < room.Plan.Gases ? part : -1; }

        /// <summary>What the camera frames for a machine: the four tanks together, or the machine itself (the desk with the specimen tube).</summary>
        string Group(string id) => id == "crafter" || id == "desk" || id == "store" || id == "rack" ? id : id == "specimen" ? "desk" : "tanks";

        // ---- the screen

        void Build()
        {
            if (body) scrollY = body.Content.anchoredPosition.y;
            live.Clear();
            for (var i = root.childCount - 1; i >= 0; i--) if (root.GetChild(i) != pictureFrame) Kill(root.GetChild(i).gameObject);
            var room = Room;
            z = big ? 2 : 1;
            w = (int)root.sizeDelta.x; h = (int)root.sizeDelta.y;
            if (room == null) { Kit.Text(root, "No lab on this ship.", w / 2f, h / 2f, Palette.Dim, 2, .5f); return; }
            shown = Key(room);
            btn = big ? view.Hud.TapMin : 22;
            rw = Mathf.Clamp(Mathf.RoundToInt(w * 0.42f), 340, 520);
            picW = w;
            EnsurePicture();
            picture?.FocusOn(closeup ? Group(chosen) : null, (w - rw - 16f) / w);
            picture?.Reserve(closeup ? 0f : (float)LaneBlock / h);   // the lanes cover the bottom of the room's picture: the room is framed above them
            BuildPlates(room);
            BuildTop(room);
            if (closeup) BuildRight(room); else BuildLanes(room);
            picture?.Pose(Zoom, focus);
            PlaceAndFill(room);
            foreach (var update in live) update(room);
        }

        void EnsurePicture()
        {
            if (pictureFrame) return;
            var canvas = GetComponentInParent<Canvas>();
            var scale = canvas ? Mathf.Max(1f, canvas.scaleFactor) : 1f;
            var frame = Kit.Card(root, 0, 0, picW, h, 6, FrameStyle.Field);
            pictureFrame = frame.transform;
            picture = LabPicture.Make(view, Mathf.RoundToInt((picW - 6) * scale), Mathf.RoundToInt((h - 6) * scale));
            if (picture == null) return;
            var plan = Room.Plan;
            stage = new LabStage(picture.Ship, plan, g => GasColor(plan.GasId[g]));
            var image = Kit.Rect("Picture", pictureFrame, 3, 3, picW - 6, h - 6).gameObject.AddComponent<RawImage>();
            image.texture = picture.Texture;
            image.raycastTarget = false;
        }

        void OnDestroy() { stage?.Dispose(); picture?.Dispose(); }

        static void Kill(GameObject go) { if (Application.isPlaying) Destroy(go); else DestroyImmediate(go); }

        void BuildRight(LabRoom room)
        {
            Kit.Card(root, w - rw - 6, 0, rw + 6, h, 6, FrameStyle.Screen).raycastTarget = true;   // the panel is nearly solid: a press on it is not a press on the room
            var right = Kit.Rect("Right", root, w - rw - 2, 0, rw, h);
            var tabW = (rw - 12) / 4;
            Kit.Button(right, 0, 4, tabW, btn, "Room", Back, z * .8f);
            for (var i = 0; i < 3; i++)
            {
                var index = i;
                Kit.Button(right, (i + 1) * (tabW + 4), 4, tabW, btn, TabNames[i], () => ShowTab(index), z * .8f).SetOn(i == tab);
            }
            var stripH = StripHeight();
            var top = btn + 10;
            // the Collect tab keeps the chosen collector's upgrade card whole under its list (smaller text on a phone, so list and card both have room)
            var part = room.Plan.PartOf(chosen);
            var pinned = tab == TabCollect && part >= 0 && part < room.Plan.Gases && room.Level[part] > 0;
            var pinSize = big ? 1 : 0;
            var pinH = pinned ? UpgradeHeight(room, part, pinSize) + 6 : 0;
            var viewport = h - top - stripH - 6 - pinH;
            body = UiScroll.Make(right, 0, top, rw, viewport);
            var end = tab == TabCollect ? CollectTab(room, body.Content) : tab == TabCraft ? CraftTab(room, body.Content) : ResearchTab(room, body.Content);
            body.SetContentHeight(end);
            body.Content.anchoredPosition = new Vector2(0f, Mathf.Clamp(scrollY, 0f, Mathf.Max(0f, end - viewport)));   // the list stays where it was
            if (pinned) UpgradeCard(room, right, h - stripH - pinH, part, pinSize);
            Strip(room, right, h - stripH, stripH);
        }

        // ---- small things the tabs share

        int Line => 11 * z;

        UiText Txt(Transform parent, string text, int x, int y, Color32 colour, float align = 0f) => Kit.Text(parent, text, x, y, colour, z, align);

        /// <summary>A card of a list, <paramref name="height"/> high, in the plain frame or (<paramref name="on"/>) the orange one of the chosen part.</summary>
        Image Card(Transform parent, int y, int height, bool on) => Kit.Card(parent, 0, y, rw, height, 3, on ? Orange : Plain);

        /// <summary>A row-wide bar of two colours (the tank, a job's progress), set by a live closure: share 0 to 1. Returns the closure's setter.</summary>
        Action<float> Bar(Transform parent, int x, int y, int width, int height, Color32 colour)
        {
            var back = Kit.Rect("Bar", parent, x, y, width, height).gameObject.AddComponent<UiRects>();
            back.raycastTarget = false;
            var last = -1;
            return share =>
            {
                var filled = Mathf.Clamp(Mathf.RoundToInt((width - 2) * Mathf.Clamp01(share)), 0, width - 2);
                if (filled == last) return;
                last = filled;
                back.Clear();
                back.Add(0, 0, width, height, Palette.A(Palette.Holo, .3f));
                back.Add(1, 1, width - 2, height - 2, Palette.Hex("#03090d"));
                back.Add(1, 1, filled, height - 2, colour);
            };
        }

        Color32 GasColor(string id) => colours.TryGetValue(id, out var c) ? c : Palette.White;
    }

    /// <summary>What the Lab's View remembers between the screen being open and shut: how many finished things it had shown when it was last open (the dot on the Lab button).</summary>
    sealed class LabState
    {
        public int Seen;
    }
}
