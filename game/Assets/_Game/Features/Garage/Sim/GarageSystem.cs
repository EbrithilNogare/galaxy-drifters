using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Garage.Sim
{
    /// <summary>Gives the player's ship a <see cref="Hangar"/> on its first tick (it owns the class it flies), notes a ship lost in a fight (Core's <see cref="ShipEvents.Lost"/>), then carries out the
    /// tick's garage commands. A deal needs the ship over a <see cref="Dock"/>. Boarding changes Core's <see cref="Ship"/> class: the features that read the class follow (the fitting keeps a setup
    /// per class, the fight gives a ship its own whole hull: a ship that waited in the garage was repaired there).</summary>
    public sealed class GarageSystem : ISystem, IHasStores, ISaves, ITallies
    {
        readonly DataSet data;
        readonly GarageTuning tuning;
        readonly string freeShip = new SaveData().Flying;
        Store<Hangar> hangars;

        public GarageSystem(DataSet data)
        {
            this.data = data;
            tuning = GarageTuning.Of(data);
        }

        public void AddStores(World world)
        {
            if (hangars != null) throw new InvalidOperationException("this GarageSystem already belongs to a Simulation: make one per Simulation (GarageFeature.Systems)");
            hangars = world.AddStore<Hangar>(Hangar.Hash, Hangar.State);
        }

        public void Tally(Simulation sim, int player, ITallyBook book) { if (hangars.Has(player)) book.Number("ships", hangars.Get(player).Owned.Count + hangars.Get(player).Lost.Count); }   // a lost one is still theirs

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            for (int id = 1; id < world.NextId; id++)
                if (world.Ships.Has(id) && !hangars.Has(id))
                {
                    var cls = world.Ships.Get(id).Class;
                    hangars.Set(id, new Hangar { Owned = new List<string> { cls }, Lost = new List<string>(), Back = new Dictionary<string, long>(), Flown = cls });
                }
            foreach (var e in sim.Events.Items)
                if (e.Type == ShipEvents.Lost && hangars.Has(e.Entity)) Lose(ref hangars.Get(e.Entity), world.Ships.Get(e.Entity).Class, WallClock.Second(sim));
            for (int id = 1; id < world.NextId; id++)
                if (hangars.Has(id) && hangars.Get(id).Lost.Count > 0) MendThose(sim, id, ref hangars.Get(id));
            foreach (var c in sim.Commands)
            {
                if (c.Type == OneOfAll.Name && hangars.Has(c.Entity))
                {
                    ref var all = ref hangars.Get(c.Entity);
                    foreach (var s in data.Get(Ships.Topic())) if (!all.Owned.Contains(s.Id)) { all.Owned.Add(s.Id); all.Lost.Remove(s.Id); all.Back.Remove(s.Id); }
                    all.Version++;
                    continue;
                }
                if (!c.Type.StartsWith("garage.", StringComparison.Ordinal) || !world.Alive(c.Entity) || !hangars.Has(c.Entity) || !world.Bodies.Has(c.Entity)) continue;
                ref var hangar = ref hangars.Get(c.Entity);
                var no = Dock.At(world, world.Bodies.Get(c.Entity).Pos, out _) ? Deal(sim, c, ref hangar) : "Only at a station.";
                hangar.Message = no;
                hangar.Version++;
            }
            for (int id = 1; id < world.NextId; id++)
                if (hangars.Has(id) && world.Ships.Has(id)) hangars.Get(id).Flown = world.Ships.Get(id).Class;
        }

        /// <summary>The ship flown until now is lost (the fight put the player in the free ship): it stays the player's, to repair; the free ship is always owned.</summary>
        void Lose(ref Hangar g, string now, long second)
        {
            if (g.Flown != null && g.Flown != freeShip && g.Owned.Remove(g.Flown) && !g.Lost.Contains(g.Flown)) { g.Lost.Add(g.Flown); g.Back[g.Flown] = second + tuning.FreeSeconds; }
            if (!g.Owned.Contains(now)) g.Owned.Add(now);
            g.Version++;
        }

        /// <summary>A lost ship whose time is over is the player's again, wherever they are.</summary>
        void MendThose(Simulation sim, int player, ref Hangar g)
        {
            var now = WallClock.Second(sim);
            for (int i = g.Lost.Count - 1; i >= 0; i--)
            {
                var ship = g.Lost[i];
                if (g.BackAt(ship) > now) continue;
                Return(ref g, ship);
                g.Version++;
                var classes = data.Get(Ships.Topic());
                for (int k = 0; k < classes.Count; k++) if (classes[k].Id == ship) sim.Emit(new Event(GarageFeature.Mended, player, k));
            }
        }

        static void Return(ref Hangar g, string ship) { g.Lost.Remove(ship); g.Back.Remove(ship); if (!g.Owned.Contains(ship)) g.Owned.Add(ship); }

        string Deal(Simulation sim, in Command c, ref Hangar g)
        {
            var colon = c.Type.IndexOf(':');
            var ship = colon > 0 ? Ships.Find(data, c.Type.Substring(colon + 1)) : null;
            if (ship == null) return "There is no such ship.";
            var verb = c.Type.Substring(0, colon);
            if (verb == GarageFeature.Board) return BoardShip(sim, c.Entity, ship, ref g);
            if (verb == GarageFeature.Buy) return BuyShip(sim, c.Entity, ship, ref g);
            if (verb == GarageFeature.Mend) return MendShip(sim, c.Entity, ship, ref g);
            return null;
        }

        string BuyShip(Simulation sim, int player, ShipClass ship, ref Hangar g)
        {
            if (g.Owns(ship.Id)) return "You own this ship already.";
            var lost = g.HasLost(ship.Id);
            var level = Rank.LevelOf(sim.World, player);
            if (!GarageFeature.Meets(ship, lost, level)) return "Needs level " + ship.Level + ".";
            var price = GarageFeature.PriceFor(sim.World, player, ship, lost, tuning);
            var wallets = sim.World.Find<Wallet>();   // Trade keeps the lode; without it nobody here takes money
            if (wallets == null || !wallets.Has(player)) return "Nobody here takes lode.";
            if (!wallets.Get(player).TryPay(price)) return "Not enough lode.";
            Return(ref g, ship.Id);
            sim.Emit(new Event(GarageFeature.Bought, player, price));
            return null;
        }

        string MendShip(Simulation sim, int player, ShipClass ship, ref Hangar g)
        {
            if (!g.HasLost(ship.Id)) return "That ship is not lost.";
            if (!GarageFeature.CanMend(sim, g, ship.Id, tuning)) return "It is almost repaired.";
            var price = GarageFeature.SlowPriceFor(sim.World, player, ship, tuning);
            var wallets = sim.World.Find<Wallet>();
            if (wallets == null || !wallets.Has(player)) return "Nobody here takes lode.";
            if (!wallets.Get(player).TryPay(price)) return "Not enough lode.";
            g.Back[ship.Id] = WallClock.Second(sim) + tuning.SlowSeconds;
            sim.Emit(new Event(GarageFeature.Mending, player, price));
            return null;
        }

        string BoardShip(Simulation sim, int player, ShipClass ship, ref Hangar g)
        {
            var world = sim.World;
            if (!g.Owns(ship.Id)) return g.HasLost(ship.Id) ? "That ship was lost. Repair it first, or wait." : "You do not own this ship.";
            if (world.Ships.Get(player).Class == ship.Id) return "You are flying it.";
            var holds = world.Find<Hold>();   // Mining's
            if (holds != null && holds.Has(player))
            {
                ref var hold = ref holds.Get(player);
                var fitted = world.Spares.Has(player) && world.Spares.Get(player).Rooms != null ? world.Spares.Get(player).RoomOf(ship.Id) : Hold.Standard(data, ship);
                var room = Perks.Whole(world, player, Perk.Cargo, Math.Max(0, fitted));
                var wants = fitted < 0 ? hold.Goods : hold.Load;   // a ship just bought has no Cargo module yet and can only be fitted when it is flown: the pilot's own ore comes along
                if (room < Math.Min(wants, hold.Capacity))   // too full already (cargo a vault kept, an old save): any ship with no smaller a hold will do
                    return hold.Goods > 0 ? "The cargo of a contract is aboard and its hold is too small for it. Hand it over first." : "Its hold is too small for your cargo. Sell first.";
                hold.Capacity = room;   // from now on, not from the next tick: nothing is loaded with the room of the ship left behind
            }
            world.Ships.Get(player).Class = ship.Id;
            g.Flown = ship.Id;
            sim.Emit(new Event(GarageFeature.Boarded, player));
            return null;
        }

        /// <summary>The save's list of ships is the hangar: every owned one is there (a ship that waited in the garage with a whole hull, the one flown with the HP the fight wrote), a lost one with HP 0.</summary>
        public void Save(Simulation sim, int player, SaveData into, long unixNow)
        {
            if (!hangars.Has(player)) return;
            var g = hangars.Get(player);
            into.Ships.RemoveAll(s => !g.Owns(s.Id) && !g.HasLost(s.Id) && s.Id != into.Flying);
            foreach (var id in g.Owned) { var s = Entry(into, id); s.Back = 0; if (id != into.Flying) s.Hp = Hull(id); }   // the one flown: the fight wrote its HP
            foreach (var id in g.Lost) { var s = Entry(into, id); s.Hp = 0; s.Back = g.BackAt(id) == long.MaxValue ? 0 : g.BackAt(id); }
        }

        /// <summary>A ship of the save with HP 0 that is not flown was lost (the free ship never is); the others are owned.</summary>
        public void Load(Simulation sim, int player, SaveData from, long unixNow)
        {
            var g = new Hangar { Owned = new List<string>(), Lost = new List<string>(), Back = new Dictionary<string, long>(), Flown = from.Flying };
            var longest = WallClock.Second(sim) + tuning.FreeSeconds;
            foreach (var s in from.Ships)
            {
                if (Ships.Find(data, s.Id) == null) continue;   // a class today's data has not: left out
                if (s.Hp == 0 && s.Id != from.Flying && s.Id != freeShip) { g.Lost.Add(s.Id); g.Back[s.Id] = s.Back > 0 ? Math.Min(s.Back, longest) : longest; }   // no time (an old save), or one too far ahead (the clock was set back): its whole wait; the free ship is never lost (as Lose)
                else g.Owned.Add(s.Id);
            }
            if (!g.Owned.Contains(from.Flying)) g.Owned.Add(from.Flying);
            hangars.Set(player, g);
        }

        int Hull(string id) => Ships.Find(data, id).Hull;

        static OwnedShip Entry(SaveData d, string id)
        {
            var s = d.Ships.Find(x => x.Id == id);
            if (s == null) d.Ships.Add(s = new OwnedShip { Id = id });
            return s;
        }
    }
}
