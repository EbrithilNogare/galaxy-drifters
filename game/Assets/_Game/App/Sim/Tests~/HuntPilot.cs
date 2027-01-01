using System;
using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Lairs.Sim;
using CombatApi = GD.Features.Combat.Sim.Combat;

namespace GD.App.Sim.Tests
{
    /// <summary>Hunts the ordinary enemies of one system through commands only, as a player would who knows where they live: flies to the nearest, shoots, steps out of half the heavy shots it sees, loots when nobody hunts it,
    /// and lets its shield come back between fights. It measures what an hour of hunting is (<see cref="HuntTests"/>).</summary>
    sealed class HuntPilot
    {
        const float Range = 24f, Shoots = 30f, Calm = 0.8f, Flees = 0.25f, Sight = 60f, LairRoom = 90f;
        /// <summary>The seconds a hull that is nearly through costs: the way to a station and back.</summary>
        const float RepairSeconds = 90f;
        const int LootSeconds = 15, RestSeconds = 25;

        public sealed class Result
        {
            public int Kills, Fights, Repairs, Deaths, Most;
            public float Seconds, Searching, Fighting, Resting, Looting, Left;
            public long Lode;
            public float PerHour(float n) => n * 3600f / Math.Max(1f, Seconds);
            /// <summary>The mean of the least share of hull and shield left during a fight.</summary>
            public float MeanLeft => Left / Math.Max(1, Fights);
            public float Gap => Searching / Math.Max(1, Fights);
        }

        public Result Hunt(DataSet data, LairKit kit, string system, int minutes, ulong seed)
        {
            var r = new Result();
            for (ulong life = 0; r.Seconds < minutes * 60f && life < 12; life++) Live(data, kit, system, minutes * 60f, seed + life * 100, r);
            return r;
        }

        static void Live(DataSet data, LairKit kit, string system, float end, ulong seed, Result r)
        {
            var place = GD.Features.Sol.Sim.StarSystem.Find(data, system);
            var sim = kit.Game(data, seed, place.Start, out var player, system);
            sim.Step(4);
            var world = sim.World;
            var fighters = world.Find<Fighter>();
            var wrecks = world.Find<Wreck>();
            var lairs = data.Get(LairPlan.Topic()).Where(l => l.System == system).ToArray();
            var foes = data.Get(Foe.Topic()).ToDictionary(f => f.Id);
            var circles = new List<(Vec2 At, float Near, int Until, bool Seen)>();
            var fighting = false; var low = 1f;
            int wreck = 0, seenHunters = 0, lootBy = 0, restBy = 0;
            var left = new HashSet<int>();   // wrecks it gave up
            var rng = new Random((int)seed);
            var dodges = new Dictionary<int, bool>();
            for (;;)
            {
                sim.Step();
                r.Seconds += 1f / Simulation.TickRate;
                foreach (var e in sim.Events.Items)
                {
                    if (e.Type == CombatApi.Destroyed && e.Other != 0 && e.Entity != player) r.Kills++;
                    if (e.Type == CombatApi.Paid) r.Lode += (long)e.Value;
                    if (e.Type == CombatApi.LanceLocks) dodges[e.Entity] = rng.Next(2) == 0;
                    if (e.Type == CombatApi.SalvoMarks && fighters.Has(e.Entity)) { var s = fighters.Get(e.Entity).Salvo; circles.Add((e.Point, s.Near, sim.Tick + (int)((s.Fuse + s.Stay) * Simulation.TickRate), s.Stay > 0f || rng.Next(2) == 0)); }
                }
                if (world.Ships.Get(player).Class != kit.Ship) { r.Deaths++; return; }
                if (r.Seconds >= end) return;
                ref var me = ref fighters.Get(player);
                var at = world.Bodies.Get(player).Pos;
                var hunters = 0;
                int target = 0;
                float best = float.MaxValue;
                for (int id = 1; id < world.NextId; id++)
                {
                    if (!fighters.Has(id) || !world.Npcs.Has(id) || !world.Bodies.Has(id)) continue;
                    var npc = world.Npcs.Get(id);
                    if (npc.Friendly || npc.Apart > 0 || !foes.TryGetValue(npc.FoeId, out var foe)) continue;
                    var p = world.Bodies.Get(id).Pos;
                    var d = (p - at).Length;
                    if (fighters.Get(id).Angry && fighters.Get(id).Target == player) { hunters++; d -= 1000f; }   // who hunts it comes first
                    else if (foe.Boss || foe.Mends > 0f || lairs.Any(l => (l.At - p).Length < LairRoom)) continue;
                    if (d < best) { best = d; target = id; }
                }
                seenHunters = Math.Max(seenHunters, hunters);
                var all = me.Hp + me.Shield; var full = me.HpMax + me.ShieldMax;
                if (hunters > 0 && !fighting) { fighting = true; r.Fights++; seenHunters = hunters; low = all / full; }
                else if (fighting && hunters == 0) { fighting = false; r.Left += low; r.Most = Math.Max(r.Most, seenHunters); }
                if (fighting) { r.Fighting += 1f / Simulation.TickRate; low = Math.Min(low, all / full); }
                if (sim.Tick % 5 != 0) continue;
                const float Step = 5f / Simulation.TickRate;

                circles.RemoveAll(c => c.Until < sim.Tick);
                if (Aside(world, fighters, player, at, dodges, circles) is { } way) { sim.Send(new Command(Commands.MoveTo, player, at + way * 12f)); continue; }
                if (fighting && all < full * Flees)   // away from them, and the shield comes back
                {
                    var away = at - world.Bodies.Get(target).Pos;
                    sim.Send(new Command(Commands.MoveTo, player, at + away * (40f / Math.Max(away.Length, 0.1f))));
                    continue;
                }
                if (!fighting)
                {
                    if (wreck != 0 && sim.Tick > lootBy) { left.Add(wreck); sim.Send(new Command(Pickups.Cancel, player)); wreck = 0; }
                    if (wreck != 0 && (!world.Pickups.Has(wreck) || world.Pickups.Get(wreck).Taken != 0)) wreck = 0;
                    if (wreck == 0)
                        for (int id = 1; id < world.NextId && wreck == 0; id++)
                            if (wrecks.Has(id) && !left.Contains(id) && world.Pickups.Has(id) && world.Pickups.Get(id).Taken == 0 && (world.Bodies.Get(id).Pos - at).Length < Sight) { wreck = id; lootBy = sim.Tick + LootSeconds * Simulation.TickRate; sim.Send(new Command(Pickups.Take, id)); }
                    if (wreck != 0) { r.Looting += Step; continue; }
                    if (me.Hp < me.HpMax * 0.4f) { r.Repairs++; r.Seconds += RepairSeconds; sim.Send(new Command(CombatApi.Heal, player)); continue; }
                    if (me.Shield >= me.ShieldMax * Calm) restBy = 0;
                    else if (restBy == 0) restBy = sim.Tick + RestSeconds * Simulation.TickRate;
                    if (restBy > sim.Tick) { r.Resting += Step; continue; }   // where radiation eats the shield it does not wait for ever
                }
                if (target == 0) { r.Searching += Step; continue; }   // nobody left: it waits for them to come back
                var to = world.Bodies.Get(target).Pos - at;
                if (!fighting) r.Searching += Step;
                sim.Send(new Command(Commands.MoveTo, player, world.Bodies.Get(target).Pos - to * (Range / Math.Max(to.Length, 0.1f))));
                if (to.Length < Shoots && !(me.Target == target && me.Firing)) sim.Send(new Command(CombatApi.Fire, target));
            }
        }

        /// <summary>The way out of a heavy shot this pilot noticed, or null.</summary>
        internal static Vec2? Aside(World world, Store<Fighter> fighters, int player, Vec2 me, Dictionary<int, bool> dodges, List<(Vec2 At, float Near, int Until, bool Seen)> circles)
        {
            for (int id = 1; id < world.NextId; id++)
            {
                if (!fighters.Has(id) || !world.Bodies.Has(id) || fighters.Get(id) is not { LanceLocked: true } f || f.Target != player || !(dodges.TryGetValue(id, out var sees) && sees)) continue;
                var to = me - world.Bodies.Get(id).Pos;
                var side = new Vec2(-f.LanceWay.Y, f.LanceWay.X);
                var off = to.X * side.X + to.Y * side.Y;
                if (Math.Abs(off) <= f.Lance.Near + 1f) return side * (off < 0f ? -1f : 1f);
            }
            foreach (var c in circles)
            {
                var out_ = me - c.At;
                if (c.Seen && out_.Length < c.Near + 1f) return out_.Length < 0.1f ? new Vec2(1f, 0f) : out_ * (1f / out_.Length);
            }
            return null;
        }

        static LairKit Kit(string ship, int mark, int shields, int generators) => new LairKit { Ship = ship, Laser = "laser", Mark = mark, Inner = new[] { ("generator", generators), ("shield", shields) } };

        /// <summary>The same ship as most players fly it: half of its room is for cargo, pickup and repair, not for shields and generators.</summary>
        public static LairKit Everyday(LairKit kit) => new LairKit { Ship = kit.Ship, Laser = kit.Laser, Mark = kit.Mark, Inner = kit.Inner.Select(i => (i.Module, (i.Count + 1) / 2)).ToArray() };

        /// <summary>The ship of the year plan (design/gdd-data.js → balance.path) that hunts in each system, fitted with shields and generators as tools/balance.js does.</summary>
        public static readonly (string System, LairKit Kit)[] Path =
        {
            ("sol", Kit("micro", 1, 3, 3)), ("narrows", Kit("mili", 1, 5, 4)),
            ("drain", Kit("mids", 2, 5, 5)), ("sieve", Kit("mids", 2, 5, 5)), ("breakers", Kit("mids", 2, 5, 5)), ("lastlight", Kit("mids", 2, 5, 5)), ("fence", Kit("mids", 2, 5, 5)),
            ("swallow", Kit("midt", 2, 9, 9)), ("kilns", Kit("midt", 2, 9, 9)), ("trikk", Kit("midt", 2, 9, 9)),
            ("burn", Kit("bigs", 2, 10, 10)), ("wehla", Kit("bigs", 2, 10, 10)), ("ulwen", Kit("bigs", 2, 10, 10)), ("kett", Kit("bigs", 2, 10, 10)), ("skarr", Kit("bigs", 2, 10, 10)), ("senn", Kit("bigs", 2, 10, 10)),
            ("leaving", Kit("max", 3, 8, 8)), ("lohun", Kit("max", 3, 8, 8)), ("tessar", Kit("max", 3, 8, 8)), ("setik", Kit("max", 3, 8, 8)), ("uloh", Kit("max", 3, 8, 8)),
            ("scar", Kit("maxf", 3, 6, 6)),
        };
    }
}
