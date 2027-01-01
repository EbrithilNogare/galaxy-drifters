using System;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Lab.Sim
{
    /// <summary>Gives every ship its lab on its first tick, then each tick: takes the cells and parts back from Core (Trade may have changed them), reads the player's level, place, lode and Antimatter when something writes them, opens the collectors
    /// the level reaches, carries out the lab's commands, moves the lab one tick forward and writes the cells and parts to Core. Runs after Sol and before Trade (Trade reads what it writes) and Levels.</summary>
    public sealed class LabSystem : ISystem, IHasStores, ISaves
    {
        readonly DataSet data;
        readonly LabPlan plan;
        readonly string[] races;   // the languages, by the id of their topic
        Store<Laboratory> labs;
        Store<Tongues> tongues;

        readonly string rule;   // of the system the game is in

        public LabSystem(DataSet data, string rule = "") { this.data = data; this.rule = rule ?? ""; plan = new LabPlan(data); races = Array.FindAll(plan.TopicId, id => plan.TopicFrom[plan.TopicOf(id)] == LabPlan.FromBook); }

        /// <summary>The save's lab is this ship's, saved at <paramref name="unixNow"/>.</summary>
        public void Save(Simulation sim, int player, SaveData into, long unixNow)
        {
            if (labs.Has(player)) into.Lab = LabFeature.Export(sim.World, player, WorkedTo(sim, labs.Get(player).Room, unixNow));
        }

        /// <summary>The second the saved lab is true for: the time it has worked to. Behind now by more than a moment (a tab that just came back, a slow machine), the next start runs the rest, so a jump loses nothing;
        /// ahead by a minute or more (the clock was set back), it does not run the same time again. In between it is simply now, so that a game that stands still writes the same save.</summary>
        static long WorkedTo(Simulation sim, LabRoom room, long unixNow)
        {
            if (room.ClockAhead == LabRoom.NoClock) return unixNow;
            var worked = (room.ClockAhead + sim.Tick) / Simulation.TickRate;
            return worked < unixNow - 2 || worked >= unixNow + LabPlan.MinuteTicks / Simulation.TickRate ? worked : unixNow;
        }

        /// <summary>The saved lab, then the time since it was saved (none when it never was, or the clock says earlier) run through it: at most the data's offline hours (<see cref="LabFeature.Import"/>).</summary>
        public void Load(Simulation sim, int player, SaveData from, long unixNow)
        {
            var away = from.Lab.Saved > 0 && unixNow > from.Lab.Saved ? unixNow - from.Lab.Saved : 0;
            LabFeature.Import(data, sim, player, from.Lab, away, rule);
            if (labs.Has(player) && WallClock.Told(sim, out var ahead)) labs.Get(player).Room.KeepUp(ahead);   // from here on the lab follows the clock
        }

        public void AddStores(World world)
        {
            if (labs != null) throw new InvalidOperationException("this LabSystem already belongs to a Simulation: make one per Simulation (LabFeature.Systems)");
            labs = world.AddStore<Laboratory>(Laboratory.Hash, Laboratory.State);
            tongues = world.AddStore<Tongues>(Tongues.Hash);
            world.AddStore<Cells>(Cells.Hash, Cells.State);
            world.AddStore<Xenon>(Xenon.Hash, Xenon.State);
            world.AddStore<ModuleParts>(ModuleParts.Hash, ModuleParts.State);
        }

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            var ranks = world.Find<Rank>();
            var places = world.Find<Place>();
            var wallets = world.Find<Wallet>();
            var antimatter = world.Find<Antimatter>();   // Core's Treasury keeps it
            var told = WallClock.Told(sim, out var ahead);
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Ships.Has(id)) continue;
                if (!labs.Has(id)) labs.Set(id, new Laboratory { Room = new LabRoom(plan) { Rule = rule } });
                var room = labs.Get(id).Room;
                LabFeature.Pull(world, id, room);
                LabFeature.Skills(world, id, room);
                var level = Rank.LevelOf(ranks, id);
                room.Place = plan.PlaceOf(places != null && places.Has(id) ? places.Get(id).Zone : null);
                var finished = room.DoneCount;
                if (told) room.KeepUp(ahead);   // the game got no frames for a while: only the lab catches up
                room.Open(level);
                var fighting = sim.Tick < world.Ships.Get(id).CombatUntil;   // Core's: Combat sets it when the ship is hit
                Wallet none = default;
                ref var wallet = ref (wallets != null && wallets.Has(id) ? ref wallets.Get(id) : ref none);
                Antimatter nothing = default;
                ref var premium = ref (antimatter != null && antimatter.Has(id) ? ref antimatter.Get(id) : ref nothing);
                Drops(world, id, room);
                var before = room.ResTopic;
                foreach (var c in sim.Commands)
                    if (c.Entity == id && c.Type.StartsWith("lab.", StringComparison.Ordinal)) room.Run(c.Type, level, ref wallet, ref premium, fighting);
                if (room.ResTopic >= 0 && room.ResTopic != before && plan.TopicFrom[room.ResTopic] == LabPlan.FromDrop && world.Find<Salvage>() is { } salvage && salvage.Has(id) && salvage.Get(id).Items.Of(plan.TopicId[room.ResTopic]) > 0)
                    salvage.Get(id).Items.Add(plan.TopicId[room.ResTopic], -1);   // the one that is studied is used up
                room.Advance(1);
                LabFeature.Push(world, id, room);
                Speak(id, room);
                if (room.DoneCount != finished) sim.Emit(new Event(LabFeature.Finished, id, value: room.DoneCount));
            }
        }

        /// <summary>Tells Core how far each language is: the alien stations trade by it.</summary>
        void Speak(int id, LabRoom room)
        {
            if (!tongues.Has(id)) tongues.Set(id, new Tongues { Races = races, How = new Tongue[races.Length] });
            var how = tongues.Get(id).How;
            for (int i = 0; i < races.Length; i++)
            {
                var t = plan.TopicOf(races[i]);
                how[i] = room.Finished[t] ? Tongue.Known : room.ResTopic == t ? Tongue.Studied : room.Owned[t] ? Tongue.HasBook : Tongue.Unknown;
            }
        }

        /// <summary>An alien drop that lies with the player's salvage lets its topic start.</summary>
        void Drops(World world, int id, LabRoom room)
        {
            var salvage = world.Find<Salvage>();
            if (salvage == null || !salvage.Has(id)) return;
            for (int t = 0; t < plan.Topics; t++)
                if (plan.TopicFrom[t] == LabPlan.FromDrop && !room.Owned[t] && !room.Finished[t] && room.ResTopic != t && salvage.Get(id).Items.Of(plan.TopicId[t]) > 0) { room.Owned[t] = true; room.Version++; }
        }
    }
}
