using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Lab.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GD.Features.Lab.View
{
    /// <summary>A press on the room's picture.</summary>
    sealed class LabClick : MonoBehaviour, IPointerClickHandler
    {
        public Action<PointerEventData> Do;

        public void OnPointerClick(PointerEventData e) => Do?.Invoke(e);
    }

    /// <summary>The inside of the Lab screen (design/gdd-data.js → ui.screens → lab, docs/design/10-lab.md; decisions 2026-12-18 "Lab screen": the room alone, the displays in the room, card lab-displays): the standalone room as the
    /// game's 3D model over the whole screen (<see cref="LabPicture"/>), its gas stacks at the collectors' levels and their liquids as the tanks' gauges; every machine's own display says how it is doing (LabDisplays.cs); a press on
    /// a machine selects it (never zooms): its display is lit and a big screen comes down on the other side with what that machine does and its keys (LabCard.cs); one line of news at the bottom (LabNews.cs); the chosen gas's floor pipe and the pipes of the job
    /// that crafts light up (<see cref="LabStage"/>). It sends <see cref="LabFeature"/> commands and draws what the lab says (<see cref="LabRoom"/>): the Sim decides and says why not. The screen is made again only when the
    /// lab's state changes (<see cref="LabRoom.Version"/> and the rest of <see cref="Key"/>); the displays' bars and words follow it every frame, the card's times five times a second.</summary>
    public sealed partial class LabScreen : MonoBehaviour, IScreenRefresh, IScreenPose
    {
        ViewContext view;
        LabState state;
        bool big;
        RectTransform root;
        int z, w, h, btn, ui;
        string chosen;
        LabPicture picture;
        LabStage stage;
        Transform pictureFrame;
        long shown = -1;
        float nextLive;
        readonly List<Action<LabRoom>> live = new List<Action<LabRoom>>();
        readonly Dictionary<string, Color32> colours = new Dictionary<string, Color32>();
        readonly Dictionary<string, string> symbols = new Dictionary<string, string>();

        /// <summary>The machine chosen (a gas id, crafter, rack, store, desk or specimen), or null.</summary>
        public string Chosen => chosen;

        internal void Init(ViewContext view, LabState state, bool big)
        {
            this.view = view; this.state = state; this.big = big;
            root = (RectTransform)transform;
            Backdrop.Show(root, MenuPattern.AlienPages);
            foreach (var g in view.Data.Get(Gas.Topic())) { colours[g.Id] = Palette.Hex(g.Color); symbols[g.Id] = g.Symbol; }
            Build();
        }

        // ---- what the Sim says

        Simulation Sim => view.Driver.Sim;

        LabRoom Room => Sim == null ? null : LabFeature.RoomOf(Sim.World, view.Player);

        int PlayerLevel() => Sim == null ? 1 : Rank.LevelOf(Sim.World, view.Player);

        bool Fighting => Sim.World.Ships.Has(view.Player) && Sim.Tick < Sim.World.Ships.Get(view.Player).CombatUntil;

        /// <summary>Why the lab would refuse this upgrade or this job now, or null (the Sim's own rules): its key is grey then.</summary>
        string NoUpgrade(LabRoom room, int part)
        {
            var wallets = Sim.World.Find<Wallet>();
            var premiums = Sim.World.Find<Antimatter>();
            return Fighting ? LabRoom.InFight : room.NoUpgrade(part, PlayerLevel(), wallets != null && wallets.Has(view.Player) ? wallets.Get(view.Player) : default, premiums != null && premiums.Has(view.Player) ? premiums.Get(view.Player) : default);
        }

        string NoCraft(LabRoom room, int recipe) => Fighting ? LabRoom.InFight : room.NoCraft(recipe, PlayerLevel());

        long Key(LabRoom room)
        {
            long k = room.Version * 1000003L ^ room.Refused * 7919L ^ room.Cells * 31L ^ room.Parts * 131L ^ room.QueueCount * 524287L ^ PlayerLevel() * 65599L ^ ui * 104729L ^ (SkillPoint ? 1L << 50 : 0);
            if (chosen == null) return k;
            k = k * 31L + (NoUpgrade(room, room.Plan.PartOf(chosen == "specimen" ? "desk" : chosen)) ?? "").GetHashCode();
            for (var r = 0; r < room.Plan.Recipes; r++) k = k * 31L + (NoCraft(room, r) ?? "").GetHashCode();   // gas comes in, a fight ends: the card's keys follow
            return k ^ chosen.GetHashCode();
        }

        void Send(string type) => Sim.Send(new Command(type, view.Player));

        public void Refresh()
        {
            var room = Room;
            if (room == null) return;
            state.Look(room);   // while the screen is open the dot of the Lab button is off
            if (Key(room) != shown) Build();
        }

        // ---- every frame

        void Update()
        {
            pictures.Next();
            Tick(Time.unscaledDeltaTime);
        }

        /// <summary>One frame: the stacks and liquids follow the lab, the lit pipes run, the picture is drawn when it changed, the displays say what their machines do, and five times a second the card's live lines. Pictures and
        /// tests call it too (Unity runs no Update in edit mode).</summary>
        public void Tick(float dt, bool all = false)
        {
            var room = Room;
            if (room == null) return;
            if (picture != null)
            {
                picture.Show(room);
                Flow(stage != null && stage.Update(room, GasIndex(chosen)), dt);
                FillDisplays(room);
                DropBoard(dt);
                picture.Draw();
            }
            nextLive -= dt;
            if (nextLive > 0f && !all) return;
            nextLive = 0.2f;
            foreach (var update in live) update(room);
        }

        /// <summary>Pictures of the room a second while nothing but the dashes in the lit pipes moves: a phone need not draw the whole room more often for them.</summary>
        const float FlowDraws = 30f;
        bool flowing;
        float sinceFlow;

        void Flow(bool lit, float dt)
        {
            sinceFlow += dt;
            if (lit != flowing) { flowing = lit; picture.Touch(); }
            else if (lit && sinceFlow >= 1f / FlowDraws - .002f) { sinceFlow = 0f; picture.Stir(); }   // a hair early, so a 60 Hz screen gets every second frame
        }

        /// <summary>Shows the screen as a picture or scenario wants it: <paramref name="tab"/> "Room" chooses nothing, "Pick-&lt;id&gt;" chooses that machine (a gas id, crafter, rack, store, desk, specimen); null leaves it.
        /// The lab has no animation of its own: <paramref name="seconds"/> changes nothing.</summary>
        public void Pose(float seconds, string tab)
        {
            if (tab == "Room") { chosen = null; ui++; }
            else if (tab != null && tab.StartsWith("Pick-", StringComparison.Ordinal)) { Pick(tab.Substring(5)); return; }
            Build();
            Tick(0f, true);
        }

        /// <summary>Selects a machine by its id (a gas id, crafter, rack, store, desk, specimen; null: none): its display is lit and its card opens. The camera stays.</summary>
        public void Pick(string id)
        {
            var room = Room;
            if (id != null && room != null && room.Plan.PartOf(id) < 0 && id != "specimen") return;
            chosen = id;
            ui++;
            Build();
            Tick(0f, true);
        }

        int GasIndex(string id) { var room = Room; var part = room == null || id == null ? -1 : room.Plan.PartOf(id); return part >= 0 && part < room.Plan.Gases ? part : -1; }

        /// <summary>A press on the room: the machine under it is chosen; a press on the floor or a wall chooses nothing.</summary>
        void PressRoom(PointerEventData e)
        {
            if (picture == null) return;
            var rect = (RectTransform)pictureFrame;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out var local)) return;
            var r = rect.rect;
            Pick(picture.Hit((local.x - r.xMin) / r.width, (r.yMax - local.y) / r.height));
        }

        // ---- the screen

        void Build()
        {
            live.Clear();
            for (var i = root.childCount - 1; i >= 0; i--) if (root.GetChild(i) != pictureFrame) Scrap.Kill(root.GetChild(i).gameObject);
            var room = Room;
            z = big ? 2 : 1;
            w = (int)root.sizeDelta.x; h = (int)root.sizeDelta.y;
            if (room == null) { Kit.Text(root, "No lab on this ship.", w / 2f, h / 2f, Palette.Dim, 2, .5f); return; }
            shown = Key(room);
            btn = big ? view.Hud.TapMin : 22;
            var fresh = EnsurePicture(room);
            if (picture == null) { Kit.Text(root, "The lab is dark. Its room did not load.", w / 2f, h / 2f, Palette.Dim, z, .5f); return; }
            picture.Show(room);
            BuildDisplays(room);
            BuildCard(room);
            HangBoard();
            BuildNews(room);
            FillDisplays(room);
            picture.Layered();
            foreach (var update in live) update(room);
            if (!Application.isPlaying) pictures.Finish();   // the editor's pictures and tests run no frames
            if (fresh) picture.Draw(true);   // at once: until the next frame the picture would show the room from above
        }

        /// <summary>Makes the room's picture once; whether it was made now.</summary>
        bool EnsurePicture(LabRoom room)
        {
            if (pictureFrame) return false;
            var canvas = GetComponentInParent<Canvas>();
            var scale = canvas ? Mathf.Max(1f, canvas.scaleFactor) : 1f;
            if (lastOwner == null && last.picture != null) { last.stage?.Dispose(); last.picture.Dispose(); }   // a screen thrown away without OnDestroy (edit mode): its picture's layer is free again
            picture = LabPicture.Make(view, room.Plan, GasColor, Mathf.RoundToInt(w * scale), Mathf.RoundToInt(h * scale));
            if (picture == null) return false;
            stage = new LabStage(picture, g => GasColor(room.Plan.GasId[g]), room.Plan.Gases);
            var image = Kit.Rect("Room picture", root, 0, 0, w, h).gameObject.AddComponent<RawImage>();
            image.texture = picture.Texture;
            image.raycastTarget = true;
            image.gameObject.AddComponent<LabClick>().Do = PressRoom;
            pictureFrame = image.transform;
            pictureFrame.SetAsFirstSibling();
            last = (picture, stage); lastOwner = this;
            return true;
        }

        void OnDestroy() { pictures.Dispose(); board?.Dispose(); stage?.Dispose(); picture?.Dispose(); if (lastOwner == this) last = default; }

        static (LabPicture picture, LabStage stage) last;
        static LabScreen lastOwner;


        Color32 GasColor(string id) => colours.TryGetValue(id, out var c) ? c : Palette.White;

        string Symbol(LabPlan plan, int gas) => symbols.TryGetValue(plan.GasId[gas], out var s) ? s : plan.GasName[gas];

        // ---- what the tests read

        /// <summary>The level of stack the picture shows for a gas, its liquid's share of the tank and tint, and whether its floor pipe is lit; 0, clear or false without a picture.</summary>
        public int Draws => picture?.Draws ?? 0;
        public int StackLevel(int gas) => picture?.ShownLevel(gas) ?? 0;
        public bool StackShown(int gas, int level) => picture != null && picture.StackShown(gas, level);
        public float LiquidShare(int gas) => picture?.LiquidShare(gas) ?? 0f;
        /// <summary>The level of look the picture shows for a machine (crafter, rack, store, desk).</summary>
        public (int stored, int room) StoreCells => picture?.Cells ?? (0, 0);
        public System.Collections.Generic.List<string> QueueThings => picture?.Jobs ?? new System.Collections.Generic.List<string>();
        public int MachineLook(string id) => picture?.ShownMachine(id) ?? 0;
        public Color LiquidTint(int gas) => picture?.LiquidTint(gas) ?? Color.clear;
        public bool PipeLit(int gas) => stage != null && stage.Lit(gas);
        /// <summary>Which machine a press at (x, y) of the room's picture (0..1 from the top left) would choose.</summary>
        public string HitAt(float x, float y) => picture?.Hit(x, y);
        /// <summary>The room's lamps (null without a picture).</summary>
        public Lamps Lamps => picture?.Lamps;
        public IReadOnlyList<Light> Spots => picture?.Spots;
        /// <summary>The box a machine takes on the screen, in the screen's units (x, y from the top left); a zero rect when the model has none.</summary>
        public Rect MachineRect(string id)
        {
            if (picture == null) return Rect.zero;
            var g = GasIndex(id);
            var box = g >= 0 ? picture.BoxOfGas(g) : picture.Box(id);
            return new Rect(box.x * w, box.y * h, box.width * w, box.height * h);
        }
    }

    /// <summary>What the Lab's View remembers between the screen being open and shut: how many finished things it had shown when it was last open (the dot on the Lab button).</summary>
    sealed class LabState
    {
        int done, full;   // what the player has seen: how many things had finished, and which tanks were full (a bit each)

        public void Look(LabRoom room) { done = room.DoneCount; full = Tanks(room); }

        /// <summary>Something finished or a tank filled up since the screen was last open. A tank that has room again counts as new when it fills the next time.</summary>
        public bool News(LabRoom room)
        {
            var now = Tanks(room);
            full &= now;
            return room.DoneCount != done || now != full;
        }

        static int Tanks(LabRoom room)
        {
            var bits = 0;
            for (var g = 0; g < room.Plan.Gases; g++) if (room.Full(g)) bits |= 1 << g;
            return bits;
        }
    }
}
