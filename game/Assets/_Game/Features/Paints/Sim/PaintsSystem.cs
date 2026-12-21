using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Paints.Sim
{
    /// <summary>Carries out the tick's paint commands (<see cref="PaintsFeature.Buy"/>, <see cref="PaintsFeature.Set"/>) and keeps the save's <c>paints</c> and each ship's <c>paint</c>. Buying needs the ship over a <see cref="Dock"/> and pays
    /// through Core's <see cref="Wallet"/>; putting a paint on needs the dock too, the paint owned and no fight (<see cref="Ship.CombatUntil"/>, as the fitting). It runs after Garage (a ship bought this tick is in the save's list when this writes its paint) and before Trade.</summary>
    public sealed class PaintsSystem : ISystem, IHasStores, ISaves
    {
        readonly DataSet data;
        readonly string free;
        Store<Wardrobe> wardrobes;

        public PaintsSystem(DataSet data)
        {
            this.data = data;
            free = Paint.FreeId(data);
        }

        public void AddStores(World world)
        {
            if (wardrobes != null) throw new InvalidOperationException("this PaintsSystem already belongs to a Simulation: make one per Simulation (PaintsFeature.Systems)");
            wardrobes = world.AddStore<Wardrobe>(Wardrobe.Hash, Wardrobe.State);
        }

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            foreach (var c in sim.Commands)
            {
                var colon = c.Type.IndexOf(':');
                var verb = colon > 0 ? c.Type.Substring(0, colon) : c.Type;
                if (verb != PaintsFeature.Buy && verb != PaintsFeature.Set) continue;
                if (!world.Alive(c.Entity) || !world.Bodies.Has(c.Entity) || !world.Ships.Has(c.Entity)) continue;
                if (!wardrobes.Has(c.Entity)) wardrobes.Set(c.Entity, New());
                ref var w = ref wardrobes.Get(c.Entity);
                w.Message = colon < 0 ? "There is no such paint." : Deal(sim, c, verb, c.Type.Substring(colon + 1), ref w);
                w.Version++;
            }
        }

        Wardrobe New() => new Wardrobe { Owned = new List<string> { free }, Worn = new List<Wear>() };

        string Deal(Simulation sim, in Command c, string verb, string id, ref Wardrobe w)
        {
            var world = sim.World;
            var paint = Paint.Find(data, id);
            if (!Dock.At(world, world.Bodies.Get(c.Entity).Pos, out _)) return "Only at a station.";   // buying and painting both need the dock
            if (paint == null) return "There is no such paint.";
            if (verb == PaintsFeature.Buy) return Buy(sim, c.Entity, paint, ref w);
            var ship = world.Ships.Get(c.Entity);
            if (sim.Tick < ship.CombatUntil) return "Not during combat.";
            if (!w.Owns(paint.Id)) return paint.From.Length > 0 ? "You earn this paint with a side mission." : "Buy this paint first.";
            Wear(ref w, ship.Class, paint.Id);
            sim.Emit(new Event(PaintsFeature.Worn, c.Entity));
            return null;
        }

        string Buy(Simulation sim, int player, Paint paint, ref Wardrobe w)
        {
            if (w.Owns(paint.Id)) return "You own this paint already.";
            if (paint.Price <= 0) return "This paint is not for sale.";
            var wallets = sim.World.Find<Wallet>();   // Trade keeps the lode; without it nobody here takes money
            if (wallets == null || !wallets.Has(player)) return "Nobody here takes lode.";
            if (!wallets.Get(player).TryPay(paint.Price)) return "Not enough lode.";
            w.Owned.Add(paint.Id);
            sim.Emit(new Event(PaintsFeature.Bought, player, paint.Price));
            return null;
        }

        /// <summary>The class wears the paint; the free paint is the absence of an entry (a new game has none).</summary>
        void Wear(ref Wardrobe w, string ship, string paint)
        {
            w.Worn.RemoveAll(x => x.Ship == ship);
            if (paint != free) w.Worn.Add(new Wear(ship, paint));
        }

        /// <summary>Writes the paints owned and the paint of each ship the save lists (Garage, which runs before, has put in every ship owned); a ship the save does not list (or one this game has no entry for) is left as it was.</summary>
        public void Save(Simulation sim, int player, SaveData into, long unixNow)
        {
            if (!wardrobes.Has(player)) return;
            var w = wardrobes.Get(player);
            into.Paints = new List<string>(w.Owned);
            foreach (var s in into.Ships) s.Paint = w.WornBy(s.Id, free);
        }

        /// <summary>What today's data and the rules let the save keep: the paints owned that the data knows (the free one always, first), and on each ship a paint that is owned, else the free one.</summary>
        public void Load(Simulation sim, int player, SaveData from, long unixNow)
        {
            var w = New();
            foreach (var id in from.Paints)
                if (Paint.Find(data, id) != null && !w.Owned.Contains(id)) w.Owned.Add(id);
            foreach (var s in from.Ships)
                if (w.Owns(s.Paint) && s.Paint != free && Ships.Find(data, s.Id) != null) w.Worn.Add(new Wear(s.Id, s.Paint));
            wardrobes.Set(player, w);
        }
    }
}
