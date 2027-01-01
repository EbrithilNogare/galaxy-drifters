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
    /// <summary>A ship and what is fitted in it: lasers on every laser slot (module, level), a thruster of that level in every engine slot, the inner modules in order (module, level, how many), put where they first fit.</summary>
    sealed class LairKit
    {
        public string Ship, Laser = "heavy";
        public int Mark = 2;
        public (string Module, int Count)[] Inner = Array.Empty<(string, int)>();
        public override string ToString() => $"{Ship} {Laser}{Mark} " + string.Join(" ", Inner.Select(i => $"{i.Count}x{i.Module}{Mark}"));

        /// <summary>The whole game in that system, the player in this ship at <paramref name="at"/>, its shield full.</summary>
        public Simulation Game(DataSet data, ulong seed, Vec2 at, out int player, string system = "fence", Action<SaveData> also = null)
        {
            var shape = Ships.Find(data, Ship).Shape;
            var setup = new ShipSetup { Ship = Ship };
            var save = new SaveData { System = system, Flying = Ship, X = at.X, Y = at.Y, Shield = 100000 };
            if (Ship != "nano") save.Ships.Add(new OwnedShip { Id = Ship, Hp = (int)Ships.Find(data, Ship).Hull });
            void Put(string module, int mark, int cell, bool turned = false) { setup.Fitting.Add(new Placed(module, mark, cell, turned)); }
            for (int e = 0; e < shape.Engines; e++) Put("thruster", Mark, shape.Inner + e);
            for (int l = 0; l < shape.Outer; l++) Put(Laser, Mark, shape.Inner + shape.Engines + l);
            save.Stock.Add(new Stocked("thruster", Mark, shape.Engines));
            save.Stock.Add(new Stocked(Laser, Mark, shape.Outer));
            var taken = new bool[shape.Floors, shape.W, shape.H];
            foreach (var (module, count) in Inner)
            {
                save.Stock.Add(new Stocked(module, Mark, count));
                var (wide, high) = GD.Core.Sim.Mark.Find(data, Mark).SizeFor(ModuleKind.Find(data, module));
                for (var n = 0; n < count; n++)
                    if (!Place(shape, taken, wide, high, out var cell) && !Place(shape, taken, high, wide, out cell)) throw new InvalidOperationException($"{this}: no room for {module}");
                    else Put(module, Mark, cell.at, cell.turned && wide != high);
            }
            save.Setups.Add(setup);
            also?.Invoke(save);
            return NewGame.Create(seed, data, out player, save, 0);
        }

        /// <summary>The first free place for a module w by h, floor by floor; it is taken then.</summary>
        static bool Place(ShipShape shape, bool[,,] taken, int w, int h, out (int at, bool turned) cell)
        {
            for (var f = 0; f < shape.Floors; f++)
                for (var y = 0; y + h <= shape.H; y++)
                    for (var x = 0; x + w <= shape.W; x++)
                    {
                        var free = true;
                        for (var dy = 0; dy < h; dy++) for (var dx = 0; dx < w; dx++) free &= !taken[f, x + dx, y + dy];
                        if (!free) continue;
                        for (var dy = 0; dy < h; dy++) for (var dx = 0; dx < w; dx++) taken[f, x + dx, y + dy] = true;
                        cell = (f * shape.W * shape.H + y * shape.W + x, w > h);
                        return true;
                    }
            cell = default;
            return false;
        }
    }

    /// <summary>Plays a lair fight through commands only, as a player would: the nearest of the boss's helpers first, then the boss, from <see cref="Range"/> cells. One that does <see cref="Rest"/> leaves when its shield is down, out of their
    /// reach (and out of the storm), and comes back when it is up again; the other stays until one side is dead.</summary>
    sealed class LairPilot
    {
        public bool Rest;
        /// <summary>It never turns from the boss to a helper.</summary>
        public bool OnlyBoss;
        /// <summary>It stops its engines and guns while the boss listens (the Listener).</summary>
        public bool Hushes;
        /// <summary>It flies back when the boss opens its mouth, to the edge of its own guns, and shoots on from there; with <see cref="Rest"/> it also stays out of the boss's guns while the mouth is shut (the Hive).</summary>
        public bool BacksOff;
        const float Edge = 36f, Reach = 39f, Out = 47f;
        public float Range = 29f;
        /// <summary>How far from the nearest of them it stops to rest: out of their guns.</summary>
        public float Clear = 45f;
        /// <summary>The side it comes from (degrees from east toward north) when no lane through mines says it: away from the rim, or its rests end in the rocks beyond it.</summary>
        public float From = 90f;

        /// <summary><c>Shooting</c>: the seconds its guns burned, with the short rests between the beams.</summary>
        public struct Result { public bool Won; public float Seconds, Shooting, Left; public int Passes, Blown; }

        public Result Fight(DataSet data, LairKit kit, string lairId, ulong seed, float most = 600f)
        {
            var plan = data.Get(LairPlan.Topic()).Single(l => l.Id == lairId);
            var gap = (plan.Mines?.GapDegrees ?? From) * MathF.PI / 180f;
            var outward = new Vec2(MathF.Cos(gap), MathF.Sin(gap));
            var sim = kit.Game(data, seed, plan.At + outward * (plan.Reach + 110f), out var player, plan.System, plan.Poster == null ? null : (Action<SaveData>)(d => d.Bounties.Taken.Add(lairId)));   // a bounty is there only once taken
            sim.Step(4);
            var world = sim.World;
            var lairs = world.Find<Lair>();
            var fighters = world.Find<Fighter>();
            int lair = Enumerable.Range(1, world.NextId - 1).First(id => lairs.Has(id) && lairs.Get(id).Id == lairId);
            var boss = lairs.Get(lair).Boss;
            var r = new Result();
            var tuning = CombatTuning.Of(data);
            int from = -1, resting = 0;
            for (int tick = 0; tick < most * Simulation.TickRate; tick++)
            {
                sim.Step();
                if (world.Ships.Get(player).Class != kit.Ship || lairs.Get(lair).Lives == 0) return r;
                if (from < 0 && lairs.Get(lair).Alarmed) from = tick;
                r.Seconds = from < 0 ? 0f : (tick - from) / (float)Simulation.TickRate;
                r.Blown = lairs.Get(lair).Blown;
                if (fighters.Get(player).Beaming) r.Shooting += (tuning.BeamOn + tuning.BeamOff) / tuning.BeamOn / Simulation.TickRate;
                if (!world.Alive(boss))
                {
                    r.Won = true;
                    r.Left = (fighters.Get(player).Hp + fighters.Get(player).Shield) / (fighters.Get(player).HpMax + fighters.Get(player).ShieldMax);
                    return r;
                }
                if (tick % 5 != 0) continue;
                var me = world.Bodies.Get(player).Pos;
                if (Rest && Lane(world, fighters, player, me) is { } aside) { sim.Send(new Command(Commands.MoveTo, player, me + aside * 12f)); continue; }   // out of the lane of a lance that stands still
                var f = fighters.Get(player);
                var target = Target(world, lairs.Get(lair), me, out var nearest);
                if (OnlyBoss) target = boss;
                if (Rest && !BacksOff && resting == 0 && f.Shield < f.ShieldMax * 0.1f && nearest < 60f) { resting = 1; r.Passes++; }
                if (resting == 1 && f.Shield > f.ShieldMax * 0.95f) resting = 0;
                if (Hushes && lairs.Get(lair).Listening > 0)
                {
                    sim.Send(new Command(Commands.Stop, player));
                    if (f.Firing) sim.Send(new Command(CombatApi.Fire, f.Target));   // a second press: the guns stop
                    continue;
                }
                if (resting == 1)
                {
                    var away = me - world.Bodies.Get(boss).Pos;
                    var d = away.Length;
                    var inStorm = lairs.Get(lair).Storm > 0f && (me - plan.At).Length < plan.Storm + 6f;
                    if (inStorm || nearest < Clear) sim.Send(new Command(Commands.MoveTo, player, me + away * (30f / Math.Max(d, 0.1f))));
                    else sim.Send(new Command(Commands.MoveTo, player, me));
                    continue;
                }
                var at = world.Bodies.Get(target).Pos;
                var to = at - me;
                if (BacksOff && Rest && from >= 0 && lairs.Get(lair).Mouth == MawPhase.Shut && (world.Bodies.Get(boss).Pos - me).Length is var off && off < Out)
                {
                    sim.Send(new Command(Commands.MoveTo, player, me + (me - world.Bodies.Get(boss).Pos) * (20f / Math.Max(off, 0.1f))));   // it shoots now and nothing hurts it: out of its guns
                    if (target != boss && to.Length < 34f && !(f.Target == target && f.Firing)) sim.Send(new Command(CombatApi.Fire, target));
                    continue;
                }
                if (BacksOff && lairs.Get(lair).Mouth != MawPhase.Shut)
                {
                    var gone = me - world.Bodies.Get(boss).Pos;
                    var far = Math.Max(gone.Length, 0.1f);
                    sim.Send(new Command(Commands.MoveTo, player, world.Bodies.Get(boss).Pos + gone * ((far < Edge ? Edge + 14f : Edge) / far)));
                    if (far < Reach && !(f.Target == boss && f.Firing)) sim.Send(new Command(CombatApi.Fire, boss));
                    continue;
                }
                sim.Send(new Command(Commands.MoveTo, player, from < 0 ? plan.At : at - to * (Range / Math.Max(to.Length, 0.1f))));
                if (to.Length < 34f && !(f.Target == target && f.Firing)) sim.Send(new Command(CombatApi.Fire, target));
            }
            return r;
        }

        /// <summary>The way out of the lane of an enemy's lance that is about to burn through the ship, or null: to the side the ship is on already.</summary>
        static Vec2? Lane(World world, Store<Fighter> fighters, int player, Vec2 me)
        {
            for (int id = 1; id < world.NextId; id++)
            {
                if (!fighters.Has(id) || !world.Bodies.Has(id) || fighters.Get(id) is not { LanceLocked: true } f || f.Target != player) continue;
                var to = me - world.Bodies.Get(id).Pos;
                var side = new Vec2(-f.LanceWay.Y, f.LanceWay.X);
                var off = to.X * side.X + to.Y * side.Y;
                if (Math.Abs(off) <= f.Lance.Near + 1f) return side * (off < 0f ? -1f : 1f);
            }
            return null;
        }

        /// <summary>The nearest helper of the boss within 45 cells, else the boss; and how far the nearest of them all is.</summary>
        static int Target(World world, in Lair l, Vec2 me, out float nearest)
        {
            var target = l.Boss;
            nearest = (world.Bodies.Get(l.Boss).Pos - me).Length;
            var best = 45f;
            foreach (var id in l.Escort.Concat(l.Drones))
            {
                if (id == 0 || !world.Alive(id) || world.Npcs.Get(id).Apart > 0) continue;   // nobody aims at one in pieces
                var d = (world.Bodies.Get(id).Pos - me).Length;
                nearest = Math.Min(nearest, d);
                if (d < best) { best = d; target = id; }
            }
            return target;
        }

        static readonly (string, int)[] None = Array.Empty<(string, int)>();

        /// <summary>The well fitted ships of the year plan (design/gdd-data.js → balance.path): their hour, level and kit.</summary>
        public static readonly (string When, LairKit Kit)[] Path =
        {
            ("h3 level 3", new LairKit { Ship = "mili", Laser = "laser", Mark = 1, Inner = new[] { ("generator", 2), ("shield", 7) } }),
            ("h7 level 5", new LairKit { Ship = "mili", Mark = 2, Inner = new[] { ("generator", 2), ("shield", 2) } }),
            ("h11 level 8, pulse", new LairKit { Ship = "mids", Laser = "laser", Mark = 2, Inner = new[] { ("generator", 2), ("shield", 8) } }),
            ("h12-24 level 9-11", new LairKit { Ship = "mids", Mark = 2, Inner = new[] { ("generator", 3), ("shield", 7) } }),
            ("h25 level 11", new LairKit { Ship = "midt", Mark = 2, Inner = new[] { ("generator", 4), ("shield", 14) } }),
            ("h47 level 16", new LairKit { Ship = "bigs", Mark = 2, Inner = new[] { ("generator", 5), ("shield", 15) } }),
        };
    }
}
