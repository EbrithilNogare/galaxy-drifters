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
        readonly string free, galaxy;
        Store<Wardrobe> wardrobes;

        public PaintsSystem(DataSet data, string galaxy)
        {
            this.data = data;
            this.galaxy = galaxy;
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
            for (int id = 1; id < world.NextId; id++)
                if (wardrobes.Has(id) && wardrobes.Get(id).Due is { Count: > 0 }) Hand(sim, id, ref wardrobes.Get(id));
            foreach (var c in sim.Commands)
            {
                if (c.Type == OneOfAll.Name && world.Ships.Has(c.Entity)) foreach (var p in Paint.All(data)) Win(world, c.Entity, free, p.Id);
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

        static void Hand(Simulation sim, int player, ref Wardrobe w)
        {
            foreach (var id in w.Due)
            {
                if (w.Owns(id)) continue;
                w.Owned.Add(id);
                sim.Emit(new Event(PaintsFeature.Earned, player));
            }
            w.Due.Clear();
            w.Version++;
        }

        /// <summary>The player has won this paint: it is theirs in the next tick.</summary>
        internal static void Win(World world, int player, string free, string paint)
        {
            var store = world.Find<Wardrobe>();
            if (!store.Has(player)) store.Set(player, New(free));
            ref var w = ref store.Get(player);
            if (!w.Owns(paint)) (w.Due ??= new List<string>()).Add(paint);
        }

        Wardrobe New() => New(free);

        static Wardrobe New(string free) => new Wardrobe { Owned = new List<string> { free }, Worn = new List<Wear>() };

        string Deal(Simulation sim, in Command c, string verb, string id, ref Wardrobe w)
        {
            var world = sim.World;
            var paint = Paint.Find(data, id);
            if (!Dock.At(world, world.Bodies.Get(c.Entity).Pos, out var dock)) return "Only at a station.";   // buying and painting both need the dock
            if (paint == null) return "There is no such paint.";
            if (verb == PaintsFeature.Buy) return Speech.WhyNot(world, c.Entity, dock) ?? Buy(sim, c.Entity, paint, dock.Name, ref w);
            var ship = world.Ships.Get(c.Entity);
            if (sim.Tick < ship.CombatUntil) return "Not during combat.";
            if (!w.Owns(paint.Id)) return paint.Achievement != null ? "You earn this paint with an achievement." : paint.From.Length > 0 ? "You earn this paint with a side mission." : "Buy this paint first.";
            Wear(ref w, ship.Class, paint.Id);
            sim.Emit(new Event(PaintsFeature.Worn, c.Entity));
            return null;
        }

        string Buy(Simulation sim, int player, Paint paint, string station, ref Wardrobe w)
        {
            if (w.Owns(paint.Id)) return "You own this paint already.";
            if (paint.Price <= 0) return "This paint is not for sale.";
            if (paint.NotHere(station, galaxy) is { } where) return where;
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
            var paints = new List<string>(w.Owned);
            GameSave.KeepUnknown(paints, into.Paints, id => Paint.Find(data, id) != null, GD.Core.Sim.Save.MaxPaints);
            into.Paints = paints;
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
            if (from.Achievements is { } done)   // an achievement earned before its paint was in the game
                foreach (var p in Paint.All(data)) if (p.Achievement != null && done.Got.Contains(p.Achievement)) Win(sim.World, player, free, p.Id);
        }
    }

    /// <summary>Gives a paint for its achievement or its side story (data/paints.json <c>from</c>): by the event's name, so no feature knows the other.</summary>
    public sealed class PaintGifts : ISystem
    {
        readonly DataSet data;
        readonly string free;

        public PaintGifts(DataSet data) { this.data = data; free = Paint.FreeId(data); }

        static bool Told(string type, string story) => type.StartsWith(PaintsFeature.ThreadDone, StringComparison.Ordinal) && string.CompareOrdinal(type, PaintsFeature.ThreadDone.Length, story, 0, int.MaxValue) == 0;

        public void Tick(Simulation sim)
        {
            foreach (var e in sim.Events.Items)
                foreach (var p in Paint.All(data))
                    if ((p.Achievement != null ? e.Type == p.From : p.From.Length > 0 && Told(e.Type, p.From)) && sim.World.Ships.Has(e.Entity)) PaintsSystem.Win(sim.World, e.Entity, free, p.Id);
        }
    }
}
