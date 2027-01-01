using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;
using GD.DevTools.Scenarios;

namespace GD.DevTools.Bot
{
    /// <summary>An AI player (task playthrough): plays a new game on the Sim like a slightly slow human, through the commands the TestBridge knows and the state document that <c>gd.state()</c> answers, nothing else.
    /// It mines, docks, sells, hands in the mission and contracts, buys and fits modules, buys the next ship, runs the lab, fights a crew ship when it can win and jumps to a neighbour system when a mission or a Mark 2 module is there. <c>skill</c> (0 to 1] is how good it is next to the best it could do:
    /// it rests (1 / skill - 1) of the time each action took and picks a worse rock now and then (1 - skill of the time), from its own seeded random numbers, so a run is the same every time.
    /// It writes <see cref="Ms"/>: what happened first, and when. Rules of play are in AiPlayer.Dock.cs, AiPlayer.Mine.cs, AiPlayer.Fight.cs, AiPlayer.Kit.cs, AiPlayer.Lab.cs and AiPlayer.Travel.cs.</summary>
    public sealed partial class AiPlayer
    {
        /// <summary>No progress (XP, lode or a milestone) for this many ticks: the bot is stuck and stops.</summary>
        public const int StuckTicks = 30 * 60 * Simulation.TickRate;
        const int UiTicks = 15;   // the time one click or one command takes the player

        enum Mode { Idle, Mining, ToDock, Fighting, Jumping }

        Simulation sim;   // the system the bot is in: a jump gives the next one (Arrive)
        int earlier;   // the ticks played in the Sims before this one
        bool jumped;
        readonly BotData data;
        readonly BotPlan plan;
        readonly float skill;
        readonly Rng rng;
        BotView v;
        Mode mode;
        int readyAt, actionStart, lastProgress, lastLode, lastXp, lastMilestones;
        bool visitDone, tookOrder;
        string pendingSell, pendingModule, pendingShip;
        int missionPaid, contractsSeen, shipsLost, craftSent;
        readonly List<KeyValuePair<int, int>> kills = new List<KeyValuePair<int, int>>();   // wreck id, tick of the kill

        public readonly Milestones Ms = new Milestones();
        public bool Stuck { get; private set; }
        /// <summary>When stuck: where and with what the bot stood still.</summary>
        public string StuckNote { get; private set; } = "";
        public int Ticks => Now;
        /// <summary>The Sim of the system the bot is in.</summary>
        public Simulation Sim => sim;
        /// <summary>The game time of the run so far, in ticks, over every system.</summary>
        int Now => earlier + sim.Tick;

        public AiPlayer(Simulation sim, BotData data, BotPlan plan, float skill, ulong seed, IBotGalaxy galaxy = null)
        {
            this.galaxy = galaxy;
            if (!(skill > 0f && skill <= 1f)) throw new ArgumentException("skill must be above 0 and at most 1");
            this.sim = sim; this.data = data; this.plan = plan; this.skill = skill;
            rng = new Rng(seed * 0x9E3779B97F4A7C15UL + 0xB07UL);
        }

        /// <summary>Plays until the game clock reaches <paramref name="endTick"/> (or the bot is stuck).</summary>
        public void Run(int endTick)
        {
            while (Now < endTick && !Stuck)
            {
                if (Now >= readyAt) Think();
                CountTick();
                sim.Step();
                for (int i = 0; i < sim.Events.Count; i++) OnEvent(sim.Events.Items[i]);
                var next = galaxy?.Follow(sim, v == null ? 1 : v.Id, Now);
                if (next != null) Arrive(next);
            }
        }

        /// <summary>Where the bot ended: the numbers a report shows next to the milestones.</summary>
        public Json Summary()
        {
            var end = BotView.Read(StateJson.Of(sim));
            var owned = Json.Arr();
            foreach (var s in end.Owned) owned.Add(Json.Of(s));
            return Json.Obj().Add("tick", Json.Of(Now)).Add("level", Json.Of(end.Level)).Add("xp", Json.Of(end.Xp)).Add("lode", Json.Of(end.Lode)).Add("ship", Json.Of(end.Ship))
                .Add("owned", owned).Add("contractsDone", Json.Of(end.ContractsDone)).Add("shipsLost", Json.Of(shipsLost)).Add("fights", Json.Of(fights)).Add("time", TimeSpent());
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
                    if (v.QueueLength > 0 && (looting || v.Free01 >= 0.1f)) { readyAt = sim.Tick + 12; return; }   // a wreck needs no room in the hold
                    looting = false;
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
                case Mode.Jumping:
                    if (v.JumpCharging) { readyAt = Now + 12; return; }
                    mode = Mode.Idle;   // cancelled (a hit): fly in and press again
                    break;
            }
            Decide();
        }

        /// <summary>An action ended: the bot rests a share of the time it took (what makes it a human), then decides again. Returns true when it rests.</summary>
        bool Complete()
        {
            mode = Mode.Idle;
            var pause = (int)((Now - actionStart) * (1f / skill - 1f));
            if (pause <= 0) return false;
            readyAt = restUntil = Now + pause;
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
            if (TravelStep()) return;
            if (!v.Docked && full) { GoDock(); return; }
            if (HandInStep()) return;
            if (TryFight()) return;
            Mine();
        }

        void GoDock()
        {
            Send(Commands.MoveTo, v.Id, v.StationPos);
            Begin(Mode.ToDock);
            Ui(1);
        }

        void Begin(Mode m) { mode = m; actionStart = Now; }

        /// <summary>The time one more click takes the player (and the rest after it).</summary>
        void Ui(int clicks) => readyAt = Math.Max(readyAt, Now + (int)Math.Ceiling(UiTicks * clicks / skill));

        void Send(string type, int entity, Vec2 point = default) => sim.Send(new Command(type, entity, point));

        // ---- noting what happens

        void Observe()
        {
            var t = Now;
            for (int l = 2; l <= v.Level; l++) Ms.Add("level:" + l, t, "XP " + v.Xp);
            foreach (var w in plan.Watch)
            {
                v.Cargo.TryGetValue(w.Key, out var have);
                if (have >= w.Value) Ms.Add("has:" + w.Key + ":" + w.Value, t, have + " in the hold");
            }
            if (v.LabQueue > 0 || v.CellsCount > 0) Ms.Add("lab:job", craftSent > 0 ? craftSent : t, "fuel cell");
            foreach (var topic in v.Studied) Ms.Add("research:" + topic, t, "studied in the lab");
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
            var t = Now;
            switch (e.Type)
            {
                case "jump.done": jumped = true; break;
                case "ore.taken": rocksTaken++; piecesTaken += (int)e.Value; Ms.Add("ore:first", t, (int)e.Value + " pieces taken"); break;
                case "wreck.lode": fromWrecks += (int)e.Value; break;
                case "cargo.sold": fromMarket += e.Other; if (pendingSell != null) Ms.Add("sold:" + pendingSell, t, (int)e.Value + " for " + e.Other + " lode"); break;
                case "module.bought": Ms.Add("module:any", t, "for " + e.Other); if (pendingModule != null) Ms.Add("module:" + pendingModule, t, "for " + e.Other); break;
                case "ship.bought": if (pendingShip != null) Ms.Add("ship:" + pendingShip, t, "for " + e.Other); break;
                case "mission.done": fromMissions += e.Other; missionPaid = e.Other; break;   // which one, the event after it says
                case "contract.done": contractsSeen++; fromContracts += e.Other; Ms.Add("contracts:" + contractsSeen, t, "paid " + e.Other); break;
                case "ship.destroyed": if (e.Other > 0) kills.Add(new KeyValuePair<int, int>(e.Other, t)); break;
                case "ship.lost": shipsLost++; Ms.Add("lost:" + shipsLost, t, "the ship was lost"); break;
                default:
                    if (!e.Type.StartsWith("mission.done:", StringComparison.Ordinal)) break;
                    var mission = e.Type.Substring("mission.done:".Length);
                    if (data.Missions.Contains(mission)) Ms.Add("mission:" + mission, t, "paid " + missionPaid);   // a side mission is none of the bot's
                    break;
            }
        }
    }
}
