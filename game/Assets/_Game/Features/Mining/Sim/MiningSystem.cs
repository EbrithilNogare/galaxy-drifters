using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Mining.Sim
{
    /// <summary>Makes the system's rocks in the first tick (so nothing made before it is renumbered): the fixed ones of data/rocks.json, then the ore field scattered over the whole system
    /// (<see cref="OreField"/>, kept full by <see cref="Scatter"/>), and empties a rock into the cargo when the ship reaches it
    /// (<see cref="Pickups.Reached"/>). What does not fit stays in the rock; a full hold takes nothing. A ship lost loses its cargo, but for what its vaults hold.</summary>
    public sealed class MiningSystem : ISystem, IHasStores, ISaves
    {
        readonly MiningTuning tuning;
        readonly List<RockSpot> spots = new List<RockSpot>();
        readonly Dictionary<string, int> standard = new Dictionary<string, int>();   // the hold of a class when no feature fits ships
        readonly string[] oreIds;
        readonly int[] oreTiers;
        readonly int[] cargoPlaces;   // where each ore sits in the save's cargo list
        readonly OreField field;
        Store<Rock> rocks;
        Store<Hold> holds;
        Scatter scatter;

        public MiningSystem(DataSet data, string system, bool scenery = true)
        {
            tuning = MiningTuning.Of(data);
            foreach (var s in data.Get(Ships.Topic())) standard[s.Id] = Hold.Standard(data, s);
            var ids = new List<string>();
            var looks = new Dictionary<string, string>();
            foreach (var r in data.Get(Resource.Topic())) if (r.Src == Resource.Asteroid) { ids.Add(r.Id); looks[r.Id] = r.Look; }
            oreIds = ids.ToArray();
            oreTiers = Array.ConvertAll(oreIds, id => Resource.Find(data, id).Tier);
            cargoPlaces = GameSave.CargoPlaces(data, oreIds);
            foreach (var s in data.Get(RockSpot.Topic()))
            {
                if (!scenery || s.System != system) continue;
                if (Array.IndexOf(oreIds, s.Ore) < 0) throw new DataException(new[] { $"rocks.json: {s.Id} holds \"{s.Ore}\", which is not a mineral in resources.json" });
                if (looks[s.Ore] == null) throw new DataException(new[] { $"rocks.json: {s.Id} holds \"{s.Ore}\", which has no \"look\" (a rock model) in resources.json, so the rock would be invisible" });
                spots.Add(s);
            }
            foreach (var o in data.Get(OreField.Topic()))
            {
                if (!scenery || o.System != system) continue;
                foreach (var ore in o.Ores)
                    if (Array.IndexOf(oreIds, ore) < 0 || looks[ore] == null) throw new DataException(new[] { $"orefield.json: {o.Id} scatters \"{ore}\", which is not a mineral with a rock model (\"look\") in resources.json" });
                if (o.Sites?.Ore is { } own && Array.IndexOf(o.Ores, own) < 0) throw new DataException(new[] { $"orefield.json: {o.Id} has sites of \"{own}\", which is not one of its ores" });
                field = o;
            }
        }

        /// <summary>The rocks the Debug menu's load test added (they are not the field's: see <see cref="Scatter"/>).</summary>
        public int ExtraRocks => scatter?.Extras ?? 0;

        public void AddStores(World world)
        {
            if (rocks != null) throw new InvalidOperationException("this MiningSystem already belongs to a Simulation: make one per Simulation (Mining.Systems)");
            rocks = world.AddStore<Rock>(Rock.Hash, Rock.State);
            holds = world.AddStore<Hold>(Hold.Hash, Hold.State);
            if (field != null) scatter = new Scatter(field, tuning, rocks);
        }

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            if (sim.Tick == 1) { Populate(world); scatter?.Populate(sim); }
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Ships.Has(id)) continue;
                if (!holds.Has(id)) holds.Set(id, new Hold { Items = new Stock(oreIds) });
                holds.Get(id).Capacity = world.Stats.Has(id) ? (int)world.Stats.Get(id).Cargo : standard[world.Ships.Get(id).Class];   // the fitted modules' cargo when ships are fitted
            }
            foreach (var c in sim.Commands)
                if (c.Type == Mining.Fill && holds.Has(c.Entity) && spots.Count > 0)
                {
                    var hold = holds.Get(c.Entity);
                    if (hold.Capacity > hold.Items.Total) hold.Items.Add(spots[0].Ore, hold.Capacity - hold.Items.Total);
                }
            foreach (var c in sim.Commands)
                if (c.Type == OneOfAll.Name) foreach (var ore in oreIds) Hold.Put(world, c.Entity, ore, 1);
                else if (c.Type == WorldLoad.Name) scatter?.SetLoad(WorldLoad.Factor(c));
            scatter?.Tick(sim);
            foreach (var e in sim.Events.Items)
            {
                if (e.Type == ShipEvents.Lost && holds.Has(e.Entity)) Rescue(world, e.Entity);
                else if (e.Type == Pickups.Reached && rocks.Has(e.Other) && holds.Has(e.Entity) && !(scatter?.IsExtra(e.Other) ?? false)) Take(sim, e.Entity, e.Other);   // the load test's rocks are for the picture only
            }
        }

        /// <summary>The ship is lost and its cargo with it, but for what lay in its vaults (<see cref="ShipStats.Safe"/>, still the lost ship's: the fitting writes the stats before the fight ends a ship): the dearest pieces first. It is in the hold of
        /// the ship the player wakes in, however small that is.</summary>
        void Rescue(World world, int ship)
        {
            var items = holds.Get(ship).Items;
            var room = world.Stats.Has(ship) ? (int)world.Stats.Get(ship).Safe : 0;
            var markets = world.Find<Market>();
            float Worth(int ore) => markets != null && markets.Has(ship) ? markets.Get(ship).Value(oreTiers[ore]) : oreTiers[ore];
            var dearest = new List<int>();
            for (int i = 0; i < items.Count; i++) dearest.Add(i);
            dearest.Sort((a, b) => Worth(a) != Worth(b) ? Worth(b).CompareTo(Worth(a)) : a.CompareTo(b));
            foreach (var i in dearest)
            {
                var kept = Math.Min(items.AmountAt(i), room);
                items.Add(items.IdAt(i), kept - items.AmountAt(i));
                room -= kept;
            }
        }

        /// <summary>The ores of the save's cargo are the hold's (the other resources are not Mining's: they stay as they were).</summary>
        public void Save(Simulation sim, int player, SaveData into, long unixNow)
        {
            if (holds.Has(player)) GameSave.PutCargo(holds.Get(player).Items, cargoPlaces, into);
        }

        /// <summary>The hold gets its ores back, even more than the ship can carry now (it then takes nothing until it sells).</summary>
        public void Load(Simulation sim, int player, SaveData from, long unixNow) =>
            holds.Set(player, new Hold { Items = GameSave.TakeCargo(oreIds, cargoPlaces, from) });

        void Populate(World world)
        {
            foreach (var s in spots)
            {
                var id = world.Create();
                float full = tuning.CellsAtX1 * s.Rich, cells = full * (field?.Size ?? 1f);
                world.Bodies.Set(id, Body.At(s.At));
                rocks.Set(id, new Rock { Ore = s.Ore, Left = (int)(tuning.PerRock * s.Rich + 0.5f), Cells = cells, Full = full });
                world.Pickups.Set(id, new Pickup { Radius = cells / 2f });
            }
        }

        void Take(Simulation sim, int ship, int rock)
        {
            ref var hold = ref holds.Get(ship);
            ref var r = ref rocks.Get(rock);
            var room = hold.Capacity - hold.Items.Total;
            if (!r.Opened) { r.Opened = true; r.Left = Perks.Pieces(sim.World, ship, Perk.Ore, r.Left, sim.Rng); }   // once per rock, also when it is taken in two goes
            var n = Math.Min(r.Left, Math.Max(0, room));
            if (n < r.Left) sim.Emit(new Event(Mining.Full, ship, rock));
            if (n <= 0) return;
            hold.Items.Add(r.Ore, n);
            r.Left -= n;
            if (r.Left == 0) sim.World.Pickups.Get(rock).Taken = sim.Tick;
            sim.Emit(new Event(Mining.Taken, ship, rock, sim.World.Bodies.Get(rock).Pos, n));
        }
    }
}
