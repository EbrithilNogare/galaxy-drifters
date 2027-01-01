using System;
using System.Collections.Generic;
using System.Globalization;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Keys.Sim
{
    /// <summary>Keeps the charges: it hears the answers to what it ordered (after Combat, in the same tick), then does the tick's orders, then tells the guns which shot is chosen. It pays through Core's <see cref="Wallet"/>, so it runs before Trade.</summary>
    public sealed class KeysSystem : ISystem, IHasStores, ISaves
    {
        readonly FightKey[] keys;
        readonly FightKey free;
        Store<KeyRing> rings;

        public KeysSystem(DataSet data)
        {
            keys = FightKey.All(data);
            free = Array.Find(keys, k => k.Free);
        }

        public void AddStores(World world)
        {
            if (rings != null) throw new InvalidOperationException("this KeysSystem already belongs to a Simulation: make one per Simulation (KeysFeature.Systems)");
            rings = world.AddStore<KeyRing>(KeyRing.Hash, KeyRing.State);
        }

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            for (int id = 1; rings.Count > 0 && id < world.NextId; id++)
            {
                if (!rings.Has(id)) continue;
                ref var r = ref rings.Get(id);
                for (var i = 0; i < keys.Length; i++) { if (r.Rest[i] > 0) r.Rest[i]--; if (r.Left[i] > 0) r.Left[i]--; }
                Hear(sim, id, ref r);
            }
            foreach (var c in sim.Commands)
            {
                if (c.Type == OneOfAll.Name && world.Ships.Has(c.Entity)) { Everything(ref Ring(c.Entity)); continue; }
                if (!c.Type.StartsWith("keys.", StringComparison.Ordinal) || !world.Ships.Has(c.Entity) || !world.Bodies.Has(c.Entity)) continue;
                ref var r = ref Ring(c.Entity);
                r.Message = Do(sim, c, ref r);
                if (r.Message == null) r.Version++; else r.Refused++;
            }
            for (int id = 1; rings.Count > 0 && id < world.NextId; id++)
            {
                if (!rings.Has(id)) continue;
                ref var r = ref rings.Get(id);
                if (r.Told == r.Chosen) continue;
                r.Told = r.Chosen;
                sim.Send(new Command(keys[r.Told].Command, id, new Vec2(keys[r.Told].Power, 0f)));
            }
        }

        ref KeyRing Ring(int ship)
        {
            if (!rings.Has(ship)) rings.Set(ship, KeyRing.New(keys));
            return ref rings.Get(ship);
        }

        /// <summary>The Debug tool <see cref="OneOfAll"/>: one more pack of every key.</summary>
        void Everything(ref KeyRing r)
        {
            foreach (var k in keys) if (!k.Free) r.Count[k.Number] = Math.Min(k.Most, r.Count[k.Number] + k.Pack);
            r.Version++;
        }

        // ---- what was used

        void Hear(Simulation sim, int ship, ref KeyRing r)
        {
            foreach (var e in sim.Events.Items)
            {
                if (e.Entity != ship) continue;
                if (e.Type == ShipEvents.Lost)   // what worked is gone with the ship; the charges are the pilot's, and the next ship starts with normal shots
                {
                    Array.Clear(r.Left, 0, r.Left.Length); Array.Clear(r.Rest, 0, r.Rest.Length);
                    Array.Clear(r.Asked, 0, r.Asked.Length);
                    r.Chosen = r.Told = free.Number; r.Version++;
                    continue;
                }
                if (!keys[r.Told].Free && e.Type == keys[r.Told].Event) { Spend(sim, ship, ref r, keys[r.Told]); continue; }
                foreach (var key in keys)
                {
                    if (!r.Asked[key.Number]) continue;
                    if (e.Type == key.Event)
                    {
                        r.Left[key.Number] = Simulation.Ticks(key.Seconds); r.Rest[key.Number] = Simulation.Ticks(key.Rest);
                        Spend(sim, ship, ref r, key);
                    }
                    else if (e.Type == key.RefusedEvent) { r.Message = key.Refused; r.Refused++; }
                }
            }
            Array.Clear(r.Asked, 0, r.Asked.Length);   // no answer (the feature that does it is not in the game): nothing is taken
        }

        void Spend(Simulation sim, int ship, ref KeyRing r, FightKey key)
        {
            var left = --r.Count[key.Number];
            sim.Emit(new Event(KeysFeature.Used, ship, key.Number, value: left));
            r.Version++;
            if (left > 0) return;
            r.Count[key.Number] = 0;
            if (r.Chosen == key.Number) r.Chosen = free.Number;
            sim.Emit(new Event(KeysFeature.Empty, ship, key.Number));
        }

        // ---- the orders; each says why it was refused, or null

        string Do(Simulation sim, in Command c, ref KeyRing r)
        {
            var words = c.Type.Split(':');
            var key = words.Length > 1 ? Array.Find(keys, k => k.Id == words[1]) : null;
            if (key == null) return "There is no such key.";
            if (words[0] == KeysFeature.Press && words.Length == 2) return Press(sim, c.Entity, key, ref r);
            if (words[0] == KeysFeature.Buy && words.Length == 2) return Buy(sim, c.Entity, key, ref r);
            if (words[0] == KeysFeature.Move && words.Length == 3 && int.TryParse(words[2], NumberStyles.None, CultureInfo.InvariantCulture, out var place)) return Move(key, place, ref r);
            return "There is no such key.";
        }

        string Press(Simulation sim, int ship, FightKey key, ref KeyRing r)
        {
            if (!key.IsShot && Dock.At(sim.World, sim.World.Bodies.Get(ship).Pos, out _)) return "Not at a station.";   // a shot is only chosen: it may be made ready there
            if (!key.Free && r.Count[key.Number] <= 0) return "No charges left.";
            if (key.IsShot)
            {
                if (r.Chosen == key.Number) return null;
                r.Chosen = key.Number;
                sim.Emit(new Event(KeysFeature.Picked, ship, key.Number));
                return null;
            }
            if (r.Rest[key.Number] > 0 || r.Asked[key.Number]) return "Not ready yet.";
            r.Asked[key.Number] = true;
            sim.Send(new Command(key.Command, ship, new Vec2(key.Power, key.Seconds)));
            return null;
        }

        string Buy(Simulation sim, int ship, FightKey key, ref KeyRing r)
        {
            var offer = KeysFeature.OfferOf(sim.World, ship, key);
            if (offer.No != null) return offer.No;
            if (offer.Lode > 0 && !sim.World.Find<Wallet>().Get(ship).TryPay(offer.Lode)) return "Not enough lode.";
            if (offer.Antimatter > 0) sim.World.Find<Antimatter>().Get(ship).Amount -= offer.Antimatter;
            r.Count[key.Number] += offer.Charges;
            sim.Emit(new Event(KeysFeature.Bought, ship, key.Number, value: offer.Charges));
            return null;
        }

        /// <summary>Puts the key before the one that shows at that place now, or behind the last one; the keys that do not show keep their places between them.</summary>
        string Move(FightKey key, int place, ref KeyRing r)
        {
            if (!KeysFeature.Shown(r, keys, key)) return "No charges left.";
            var order = new List<int>(r.Order);
            order.Remove(key.Number);
            int at = order.Count, seen = 0, last = -1;
            for (var i = 0; i < order.Count; i++)
            {
                if (!KeysFeature.Shown(r, keys, keys[order[i]])) continue;
                if (seen++ == place) { at = i; last = -1; break; }
                last = i;
            }
            order.Insert(last >= 0 ? last + 1 : at, key.Number);
            order.CopyTo(r.Order);
            return null;
        }

        // ---- the save

        public void Save(Simulation sim, int player, SaveData into, long unixNow)
        {
            if (!rings.Has(player)) return;
            var r = rings.Get(player);
            var held = new List<SavedCount>();
            foreach (var n in r.Order) held.Add(new SavedCount(keys[n].Id, r.Count[n]));
            foreach (var k in into.Keys.Held) if (held.Count < KeysSave.MaxKeys && !Array.Exists(keys, x => x.Id == k.Id)) held.Add(k);   // a key this version does not know: a newer one finds it again
            into.Keys = new KeysSave { Shot = keys[r.Chosen].Id, Held = held };
        }

        /// <summary>The save's keys as far as the data knows them, a new one at the end, never more charges than the data allows; a chosen shot without a charge is the normal one.</summary>
        public void Load(Simulation sim, int player, SaveData from, long unixNow)
        {
            if (from.Keys.IsEmpty) return;
            var r = KeyRing.New(keys);
            var order = new List<int>();
            foreach (var k in from.Keys.Held)
                if (Array.Find(keys, x => x.Id == k.Id) is { } key && !order.Contains(key.Number)) { order.Add(key.Number); r.Count[key.Number] = Math.Min(key.Most, k.N); }
            foreach (var k in keys) if (!order.Contains(k.Number)) order.Add(k.Number);
            order.CopyTo(r.Order);
            if (Array.Find(keys, x => x.Id == from.Keys.Shot) is { IsShot: true } shot && r.Count[shot.Number] > 0) r.Chosen = shot.Number;
            rings.Set(player, r);
        }
    }
}
