using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Fit.Sim
{
    /// <summary>Runs before Combat, Flight and Mining (so they read this tick's <see cref="ShipStats"/>). On the first tick a ship exists it gets its <see cref="Fitted"/> and, for the class a new game
    /// flies, the start kit (data/start.json: the module copies owned and where they sit). Then it carries out the fitting commands and writes the ship's stats.
    /// Fitting changes anywhere, but not in combat, and never when the cargo would no longer fit (tools/ship-rules.js canFit, overloaded).</summary>
    public sealed class FitSystem : ISystem, IHasStores, ISaves, ITallies
    {
        readonly FitRules rules;
        readonly StartKit start;
        readonly DataSet data;
        readonly Dictionary<string, int> places = new Dictionary<string, int>();   // each class's place in the data
        Store<Fitted> fitted;
        Store<Hold> holds;
        Store<Battery> batteries;

        public FitSystem(DataSet data)
        {
            this.data = data;
            rules = new FitRules(data);
            start = StartKit.Of(data);
            foreach (var s in data.Get(Ships.Topic())) places[s.Id] = places.Count;
            var ship = rules.Ship(start.Ship);
            var test = new List<Placed>();
            var stock = new ModuleStock();
            foreach (var m in start.Modules) stock.Add(m.module, m.mark, m.count);
            foreach (var p in start.Fitting)
            {
                var no = rules.Put(ship.Shape, stock, test, p);
                if (no != null) throw new DataException(new[] { $"start.json: the fitting puts {p.Module} in cell {p.Cell} of the {start.Ship}: {no}" });
            }
        }

        /// <summary>1 while no place of the ship flown is empty; the start kit's ship comes full, so it does not count.</summary>
        public void Tally(Simulation sim, int player, ITallyBook book)
        {
            if (!fitted.Has(player) || !sim.World.Ships.Has(player) || sim.World.Ships.Get(player).Class is not { } cls || cls == start.Ship || FitFeature.Of(fitted.Get(player), cls) is not { } fitting) return;
            var shape = rules.Ship(cls).Shape;
            for (int cell = 0; cell < shape.Inner + shape.Engines + shape.Outer; cell++) if (rules.At(shape, fitting, cell) < 0) return;
            book.Number("fullship", 1);
        }

        public void AddStores(World world)
        {
            if (fitted != null) throw new InvalidOperationException("this FitSystem already belongs to a Simulation: make one per Simulation (FitFeature.Systems)");
            fitted = world.AddStore<Fitted>(Fitted.Hash, Fitted.State);
            batteries = world.AddStore<Battery>(Battery.Hash, Battery.State);
        }

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            holds = world.Find<Hold>();   // Mining's (null when there is no Mining: nothing to overload)
            for (int id = 1; id < world.NextId; id++)
                if (world.Ships.Has(id) && !fitted.Has(id)) Begin(world, id);
            foreach (var c in sim.Commands)
                if (c.Type.StartsWith("fit.", StringComparison.Ordinal) && world.Alive(c.Entity) && fitted.Has(c.Entity)) Run(sim, c);
            for (int id = 1; id < world.NextId; id++)
            {
                if (!fitted.Has(id) || !world.Ships.Has(id)) continue;
                var cls = world.Ships.Get(id).Class;
                var fitting = Setup(ref fitted.Get(id), cls).Fitting;
                var report = rules.Report(cls, fitting);
                world.Stats.Set(id, Power(sim, id, report));
                Spares(world, id, cls, fitting);
            }
        }

        /// <summary>Power (docs/design/01-ship.md → Power): modules draw power only in a fight (a hit in the last combatSeconds, or the guns firing: Core's <see cref="Ship.CombatUntil"/>); the battery makes up what the generators
        /// cannot (supply − use per second) and charges with what they make outside a fight. While it is empty in a fight the modules run at power made ÷ needed (<see cref="FitReport.Low"/>, never under minPower), which
        /// slows the lasers' damage and the whole speed (it is all thrust); the shield recharges at <see cref="FitTuning.EmptyShield"/>. Nothing else changes (not the shield's points, HP or cargo). Returns the ship's stats with that applied.</summary>
        ShipStats Power(Simulation sim, int id, in FitReport report)
        {
            if (!batteries.Has(id)) batteries.Set(id, new Battery { Charge = report.Energy, Max = report.Energy, Power = 1f });
            ref var b = ref batteries.Get(id);
            b.Max = report.Energy;
            var fight = sim.Tick < sim.World.Ships.Get(id).CombatUntil;
            var draw = fight ? report.Use : 0f;
            b.Charge = Math.Max(0f, Math.Min(b.Max, b.Charge + (report.Supply - draw) * Simulation.Dt));
            b.Power = fight && b.Charge <= 0f && draw > report.Supply ? report.Low : 1f;
            var s = Perks.On(sim.World, id, report.Stats);
            if (b.Power >= 1f) return s;
            s.Dps *= b.Power; s.Regen *= Math.Min(b.Power, rules.Tuning.EmptyShield);
            s.Speed *= b.Power;
            return s;
        }

        /// <summary>Writes Core's <see cref="Spare"/> (what is not fitted, for the bot, and what the shop marks as of use) when the modules owned or the fitting changed.</summary>
        void Spares(World world, int id, string cls, List<Placed> fitting)
        {
            var stock = Locker.Of(world, id).Items;
            var key = ((long)fitted.Get(id).Version * 1000003L ^ (long)stock.Hash(5)) * 31L + places[cls];   // another ship flown changes what is of use
            if (!world.Spares.Has(id)) world.Spares.Set(id, new Spare { Free = new ModuleStock(), Useful = new ModuleStock(), Key = -1 });
            ref var spare = ref world.Spares.Get(id);
            if (spare.Key == key) return;
            spare.Key = key;
            foreach (var s in fitted.Get(id).Setups) if (s.Ship != cls) s.Fitting = Owned(s, stock);   // a module no longer owned leaves the ships that stand in the garage
            spare.Rooms = new List<(string, int)>();
            foreach (var s in fitted.Get(id).Setups) spare.Rooms.Add((s.Ship, (int)rules.Report(s.Ship, s.Fitting).Stats.Cargo));
            spare.Free = new ModuleStock();
            for (int i = 0; i < stock.Entries; i++)
            {
                var item = stock.At(i);
                var free = FitRules.Free(stock, fitting, item.Module, item.Mark);
                if (free > 0) spare.Free.Add(item.Module, item.Mark, free);
            }
            spare.Useful = rules.Useful(rules.Ship(cls).Shape, stock, fitting);
        }

        void Begin(World world, int id)
        {
            var setups = new List<ShipSetup>();
            ref var locker = ref Locker.Of(world, id);
            foreach (var m in start.Modules) locker.Items.Add(m.module, m.mark, m.count);
            setups.Add(new ShipSetup { Ship = start.Ship, Fitting = new List<Placed>(start.Fitting) });
            fitted.Set(id, new Fitted { Setups = setups });
        }

        /// <summary>The save's setups are the ship's (an empty one is no setup); the module copies owned are Core's <see cref="Locker"/>, which Core saves.</summary>
        public void Save(Simulation sim, int player, SaveData into, long unixNow)
        {
            if (!fitted.Has(player)) return;
            into.Setups = new List<ShipSetup>();
            var stock = Locker.Of(sim.World, player).Items;
            foreach (var s in fitted.Get(player).Setups)
            {
                var kept = Owned(s, stock);   // a module sold in this very tick is gone here too: the save refuses one that is not owned
                if (kept.Count > 0) into.Setups.Add(new ShipSetup { Ship = s.Ship, Fitting = kept });
            }
        }

        /// <summary>That setup without the modules nobody owns any more (every setup may use all copies owned: only one ship flies).</summary>
        List<Placed> Owned(ShipSetup s, ModuleStock stock)
        {
            var kept = new List<Placed>();
            if (rules.Ship(s.Ship) is { } ship) foreach (var p in s.Fitting) rules.Keep(ship.Shape, stock, kept, p);
            return kept;
        }

        /// <summary>The saved setups, made to fit today's data and the copies owned (Core loads the <see cref="Locker"/> first): a class the data lost, or a module that no longer fits as placed, is dropped.</summary>
        public void Load(Simulation sim, int player, SaveData from, long unixNow)
        {
            var stock = Locker.Of(sim.World, player).Items;
            GiveEngine(stock);
            var setups = new List<ShipSetup>();
            foreach (var s in from.Setups)
            {
                if (rules.Ship(s.Ship) != null) setups.Add(new ShipSetup { Ship = s.Ship, Fitting = Owned(s, stock) });
            }
            fitted.Set(player, new Fitted { Setups = setups });
        }

        /// <summary>An old save may own no engine (it could sell its last one when a ship still flew with no engine): a ship with none could never leave, so it gets one standard engine at M1 (docs/design/01-ship.md → Engines).</summary>
        void GiveEngine(ModuleStock stock)
        {
            for (int i = 0; i < stock.Entries; i++) if (rules.Module(stock.At(i).Module) is { IsEngine: true }) return;
            var engine = ShipSpeeds.Engine(data);
            if (engine != null) stock.Add(engine.Id, 1, 1);
        }

        static ShipSetup Setup(ref Fitted f, string shipClass)
        {
            foreach (var s in f.Setups) if (s.Ship == shipClass) return s;
            var made = new ShipSetup { Ship = shipClass };
            f.Setups.Add(made);
            return made;
        }

        void Run(Simulation sim, in Command c)
        {
            var world = sim.World;
            ref var f = ref fitted.Get(c.Entity);
            var ship = world.Ships.Get(c.Entity);
            var shape = rules.Ship(ship.Class).Shape;
            var setup = Setup(ref f, ship.Class);
            string no = null;
            List<Placed> next = null;
            if (sim.Tick < ship.CombatUntil) no = "Not during combat.";
            else
            {
                next = new List<Placed>(setup.Fitting);
                var stock = Locker.Of(world, c.Entity).Items;
                if (c.Type.StartsWith(FitFeature.Place + ":", StringComparison.Ordinal)) no = Place(shape, stock, next, c);
                else if (c.Type == FitFeature.Take) no = rules.Take(shape, next, (int)c.Point.X);
                else if (c.Type == FitFeature.Move) no = rules.Move(shape, next, (int)c.Point.X, (int)c.Point.Y);
                else return;
                if (no == null) no = Overloaded(world, c.Entity, ship.Class, setup.Fitting, next);
            }
            if (no != null) { f.Message = no; f.Refused++; return; }
            setup.Fitting = next;
            f.Message = null;
            f.Version++;
            sim.Emit(new Event(FitFeature.Changed, c.Entity));
        }

        string Place(in ShipShape shape, ModuleStock stock, List<Placed> next, in Command c)
        {
            var parts = c.Type.Split(':');
            if (parts.Length != 3 || !int.TryParse(parts[2], out var mark)) return "That is not a module.";
            var no = rules.PutAround(shape, stock, next, new Placed(parts[1], mark, (int)c.Point.X, c.Point.Y != 0f));
            return no;
        }

        /// <summary>A hold that is already too full (cargo a vault kept, in a smaller ship) refuses only a change that makes it smaller: the free ship must get its engine back whatever lies in it.</summary>
        string Overloaded(World world, int ship, string shipClass, List<Placed> now, List<Placed> next)
        {
            if (holds == null || !holds.Has(ship)) return null;
            int Room(List<Placed> fitting) => Perks.Whole(world, ship, Perk.Cargo, (int)rules.Report(shipClass, fitting).Stats.Cargo);
            var room = Room(next);
            return holds.Get(ship).Load > room && room < Room(now) ? holds.Get(ship).Goods > 0 ? "The cargo of a contract would not fit any more." : "Your cargo would not fit any more." : null;
        }
    }
}
