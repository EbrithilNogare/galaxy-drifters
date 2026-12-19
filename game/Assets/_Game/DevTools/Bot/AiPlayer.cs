using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;
using GD.DevTools.Scenarios;

namespace GD.DevTools.Bot
{
    /// <summary>An AI player (task playthrough): plays a new game on the Sim like a slightly slow human, through the commands the TestBridge knows and the state document that <c>gd.state()</c> answers, nothing else.
    /// It mines, docks, sells, hands in the mission and contracts, buys and fits modules, buys the next ship, runs the lab and fights a crew ship when it can win. <c>skill</c> (0 to 1] is how good it is next to the best it could do:
    /// it rests (1 / skill - 1) of the time each action took and picks a worse rock now and then (1 - skill of the time), from its own seeded random numbers, so a run is the same every time.
    /// It writes <see cref="Ms"/>: what happened first, and when. Rules of play are in AiPlayer.Dock.cs, AiPlayer.Mine.cs, AiPlayer.Fight.cs, AiPlayer.Kit.cs and AiPlayer.Lab.cs.</summary>
    public sealed partial class AiPlayer
    {
        /// <summary>No progress (XP, lode or a milestone) for this many ticks: the bot is stuck and stops.</summary>
        public const int StuckTicks = 30 * 60 * Simulation.TickRate;
        const int UiTicks = 15;   // the time one click or one command takes the player

        enum Mode { Idle, Mining, ToDock, Fighting }

        readonly Simulation sim;
        readonly BotData data;
        readonly BotPlan plan;
        readonly float skill;
        readonly Rng rng;
        BotView v;
        Mode mode;
        int readyAt, actionStart, lastProgress, lastLode, lastXp, lastMilestones;
        bool visitDone, tookOrder;
        string pendingSell, pendingModule, pendingShip;
        int missionsSeen, contractsSeen, shipsLost, craftSent;
        readonly List<KeyValuePair<int, int>> kills = new List<KeyValuePair<int, int>>();   // wreck id, tick of the kill

        public readonly Milestones Ms = new Milestones();
        public bool Stuck { get; private set; }
        /// <summary>When stuck: where and with what the bot stood still.</summary>
        public string StuckNote { get; private set; } = "";
        public int Ticks => sim.Tick;
        /// <summary>The game time of the run so far, in ticks.</summary>
        public Simulation Sim => sim;

        public AiPlayer(Simulation sim, BotData data, BotPlan plan, float skill, ulong seed)
        {
            if (!(skill > 0f && skill <= 1f)) throw new ArgumentException("skill must be above 0 and at most 1");
            this.sim = sim; this.data = data; this.plan = plan; this.skill = skill;
            rng = new Rng(seed * 0x9E3779B97F4A7C15UL + 0xB07UL);
        }

        /// <summary>Plays until the game clock reaches <paramref name="endTick"/> (or the bot is stuck).</summary>
        public void Run(int endTick)
        {
            while (sim.Tick < endTick && !Stuck)
            {
                if (sim.Tick >= readyAt) Think();
                sim.Step();
                for (int i = 0; i < sim.Events.Count; i++) OnEvent(sim.Events.Items[i]);
            }
        }

        /// <summary>Where the bot ended: the numbers a report shows next to the milestones.</summary>
        public Json Summary()
        {
            var end = BotView.Read(StateJson.Of(sim));
            var owned = Json.Arr();
            foreach (var s in end.Owned) owned.Add(Json.Of(s));
            return Json.Obj().Add("tick", Json.Of(sim.Tick)).Add("level", Json.Of(end.Level)).Add("xp", Json.Of(end.Xp)).Add("lode", Json.Of(end.Lode)).Add("ship", Json.Of(end.Ship))
                .Add("owned", owned).Add("contractsDone", Json.Of(end.ContractsDone)).Add("shipsLost", Json.Of(shipsLost)).Add("fights", Json.Of(fights));
        }

        // ---- looking

        void Think()
        {
            v = BotView.Read(StateJson.Of(sim));
            Observe();
            if (Stuck) return;
            if (!tookOrder && v.MainDone < data.Missions.Count)   // the first step of the Night shift chain: take Earth's order (a new game tracks nothing); it takes no game time worth counting
            {
                tookOrder = true;
                if (v.Track != "m") Send("missions.track:m", v.Id);
            }
            if (!v.Docked) { visitDone = false; tried.Clear(); }
            switch (mode)
            {
                case Mode.Mining:
                    if (v.QueueLength > 0 && v.Free01 >= 0.1f) { readyAt = sim.Tick + 12; return; }
                    if (v.QueueLength > 0) Send(Pickups.Cancel, v.Id);
                    if (Complete()) return;
                    break;
                case Mode.ToDock:
                    if (v.Moving && !v.Docked) { readyAt = sim.Tick + 12; return; }
                    if (Complete()) return;
                    break;
                case Mode.Fighting:
                    FightThink();
                    return;
            }
            Decide();
        }

        /// <summary>An action ended: the bot rests a share of the time it took (what makes it a human), then decides again. Returns true when it rests.</summary>
        bool Complete()
        {
            mode = Mode.Idle;
            var pause = (int)((sim.Tick - actionStart) * (1f / skill - 1f));
            if (pause <= 0) return false;
            readyAt = sim.Tick + pause;
            return true;
        }

        void Decide()
        {
            var full = v.Free01 < 0.15f || (v.Rocks.Count == 0 && v.CargoUsed > 0);
            if (v.Docked && (!visitDone || full))
            {
                if (DockStep()) return;
                visitDone = true;
            }
            if (Deliver()) return;
            if (!v.Docked && full) { GoDock(); return; }
            if (TryFight()) return;
            Mine();
        }

        void GoDock()
        {
            Send(Commands.MoveTo, v.Id, v.StationPos);
            Begin(Mode.ToDock);
            Ui(1);
        }

        void Begin(Mode m) { mode = m; actionStart = sim.Tick; }

        /// <summary>The time one more click takes the player (and the rest after it).</summary>
        void Ui(int clicks) => readyAt = Math.Max(readyAt, sim.Tick + (int)Math.Ceiling(UiTicks * clicks / skill));

        void Send(string type, int entity, Vec2 point = default) => sim.Send(new Command(type, entity, point));

        // ---- noting what happens

        void Observe()
        {
            var t = sim.Tick;
            for (int l = 2; l <= v.Level; l++) Ms.Add("level:" + l, t, "XP " + v.Xp);
            foreach (var w in plan.Watch)
            {
                v.Cargo.TryGetValue(w.Key, out var have);
                if (have >= w.Value) Ms.Add("has:" + w.Key + ":" + w.Value, t, have + " in the hold");
            }
            if (v.LabQueue > 0 || v.CellsCount > 0) Ms.Add("lab:job", craftSent > 0 ? craftSent : t, "fuel cell");
            for (int l = 2; l <= 5; l++)
            {
                int all = int.MaxValue, open = int.MaxValue, opened = 0;
                foreach (var g in data.Gases)
                {
                    v.Collectors.TryGetValue(g, out var level);
                    if (level >= l) Ms.Add("lab:" + g + ":" + l, t, g + " collector");
                    all = Math.Min(all, level);
                    if (level > 0) { open = Math.Min(open, level); opened++; }
                }
                if (all >= l) Ms.Add("lab:collectors:" + l, t, "all " + data.Gases.Count + " collectors");
                if (opened > 0 && open >= l) Ms.Add("lab:open:" + l, t, opened + " open collectors");
            }
            for (int i = kills.Count - 1; i >= 0; i--)
            {
                var kill = kills[i];
                Thing wreck = null;
                foreach (var w in v.Wrecks) if (w.Id == kill.Key) wreck = w;
                if (wreck != null) Ms.Add("kill:" + wreck.Kind, kill.Value, "wreck " + wreck.Id);
                if (wreck != null || t - kill.Value > 3 * Simulation.TickRate) kills.RemoveAt(i);
            }
            if (v.Xp != lastXp || v.Lode != lastLode || Ms.Items.Count != lastMilestones) lastProgress = t;
            lastXp = v.Xp; lastLode = v.Lode; lastMilestones = Ms.Items.Count;
            if (t - lastProgress >= StuckTicks)
            {
                Stuck = true;
                StuckNote = $"no XP, lode or milestone for 30 game minutes: at {v.Pos}, ship {v.Ship}, mode {mode}, lode {v.Lode}, hold {v.CargoUsed}/{v.CargoMax}, level {v.Level}, docked {v.Docked}, rocks {v.Rocks.Count}";
            }
        }

        void OnEvent(in Event e)
        {
            var t = sim.Tick;
            switch (e.Type)
            {
                case "ore.taken": Ms.Add("ore:first", t, (int)e.Value + " pieces taken"); break;
                case "cargo.sold": if (pendingSell != null) Ms.Add("sold:" + pendingSell, t, (int)e.Value + " for " + e.Other + " lode"); break;
                case "module.bought": Ms.Add("module:any", t, "for " + e.Other); if (pendingModule != null) Ms.Add("module:" + pendingModule, t, "for " + e.Other); break;
                case "ship.bought": if (pendingShip != null) Ms.Add("ship:" + pendingShip, t, "for " + e.Other); break;
                case "mission.done":
                    if (missionsSeen < data.Missions.Count) Ms.Add("mission:" + data.Missions[missionsSeen], t, "paid " + e.Other);
                    missionsSeen++;
                    break;
                case "contract.done": contractsSeen++; Ms.Add("contracts:" + contractsSeen, t, "paid " + e.Other); break;
                case "ship.destroyed": if (e.Other > 0) kills.Add(new KeyValuePair<int, int>(e.Other, t)); break;
                case "ship.lost": shipsLost++; Ms.Add("lost:" + shipsLost, t, "the ship was lost"); break;
            }
        }
    }
}
