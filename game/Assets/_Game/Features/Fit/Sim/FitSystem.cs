using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Fit.Sim
{
    /// <summary>Runs before Combat, Flight and Mining (so they read this tick's <see cref="ShipStats"/>). On the first tick a ship exists it gets its <see cref="Fitted"/> and, for the class a new game
    /// flies, the start kit (data/start.json: the module copies owned and where they sit). Then it carries out the fitting commands and writes the ship's stats.
    /// Fitting changes anywhere, but not in combat, and never when the cargo would no longer fit (design/ship-rules.js canFit, overloaded).</summary>
    public sealed class FitSystem : ISystem, IHasStores, ISaves
    {
        readonly FitRules rules;
        readonly StartKit start;
        Store<Fitted> fitted;
        Store<Hold> holds;

        public FitSystem(DataSet data)
        {
            rules = new FitRules(data);
            start = StartKit.Of(data);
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

        public void AddStores(World world)
        {
            if (fitted != null) throw new InvalidOperationException("this FitSystem already belongs to a Simulation: make one per Simulation (FitFeature.Systems)");
            fitted = world.AddStore<Fitted>(Fitted.Hash, Fitted.State);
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
                world.Stats.Set(id, rules.Report(cls, fitting).Stats);
                Spares(world, id, cls, fitting);
            }
        }

        /// <summary>Writes Core's <see cref="Spare"/> (what Trade may sell and list) when the modules owned or the fitting changed.</summary>
        void Spares(World world, int id, string cls, List<Placed> fitting)
        {
            var stock = Locker.Of(world, id).Items;
            var key = (long)fitted.Get(id).Version * 1000003L ^ (long)stock.Hash(5);
            if (!world.Spares.Has(id)) world.Spares.Set(id, new Spare { Free = new ModuleStock(), Useful = new ModuleStock(), Key = -1 });
            ref var spare = ref world.Spares.Get(id);
            if (spare.Key == key) return;
            spare.Key = key;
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
            foreach (var s in fitted.Get(player).Setups)
                if (s.Fitting.Count > 0) into.Setups.Add(new ShipSetup { Ship = s.Ship, Fitting = new List<Placed>(s.Fitting) });
        }

        /// <summary>The saved setups, made to fit today's data and the copies owned (Core loads the <see cref="Locker"/> first): a class the data lost, or a module that no longer fits as placed, is dropped.</summary>
        public void Load(Simulation sim, int player, SaveData from, long unixNow)
        {
            var stock = Locker.Of(sim.World, player).Items;
            var setups = new List<ShipSetup>();
            foreach (var s in from.Setups)
            {
                var ship = rules.Ship(s.Ship);
                if (ship == null) continue;
                var kept = new List<Placed>();
                foreach (var p in s.Fitting) rules.Keep(ship.Shape, stock, kept, p);
                setups.Add(new ShipSetup { Ship = s.Ship, Fitting = kept });
            }
            fitted.Set(player, new Fitted { Setups = setups });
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
                if (no == null) no = Overloaded(c.Entity, ship.Class, next);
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

        string Overloaded(int ship, string shipClass, List<Placed> next)
        {
            if (holds == null || !holds.Has(ship)) return null;
            return holds.Get(ship).Items.Total > rules.Report(shipClass, next).Stats.Cargo ? "Your cargo would not fit any more." : null;
        }
    }
}
