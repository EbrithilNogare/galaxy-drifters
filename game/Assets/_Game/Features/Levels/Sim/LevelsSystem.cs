using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Levels.Sim
{
    /// <summary>Gives every ship an <see cref="Experience"/> on its first tick, then adds the XP of the events of the last tick (they are the earlier systems' of this tick, and the commands' results of the
    /// one before). Emits <see cref="LevelsFeature.Up"/> when a level is reached.</summary>
    public sealed class LevelsSystem : ISystem, IHasStores
    {
        readonly int perLevel;
        readonly List<XpGain> gains = new List<XpGain>();
        Store<Experience> experience;
        Store<Rank> ranks;

        public LevelsSystem(DataSet data)
        {
            perLevel = LevelTuning.Of(data).PerLevel;
            foreach (var g in data.Get(XpGain.Topic())) if (g.Event != null) gains.Add(g);
        }

        public void AddStores(World world)
        {
            if (experience != null) throw new InvalidOperationException("this LevelsSystem already belongs to a Simulation: make one per Simulation (LevelsFeature.Systems)");
            experience = world.AddStore<Experience>(Experience.Hash, Experience.State);
            ranks = world.AddStore<Rank>(Rank.Hash);   // Core's Rank: the level, for the features that only read it (the lab)
        }

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Ships.Has(id) || experience.Has(id)) continue;
                var x = new Experience();
                Update(ref x);
                experience.Set(id, x);
                ranks.Set(id, new Rank { Level = x.Level });
            }
            var count = sim.Events.Count;   // XP's own event is added below: do not read it back
            for (int i = 0; i < count; i++)
            {
                var e = sim.Events.Items[i];
                if (!experience.Has(e.Entity)) continue;
                foreach (var g in gains)
                {
                    if (g.Event != e.Type) continue;
                    Give(sim, e.Entity, g.Xp);
                }
            }
            foreach (var c in sim.Commands)   // a tool for the Debug menu and for scenarios (a level-up in one step); nothing in the game sends it
                if (c.Type == LevelsFeature.Grant && experience.Has(c.Entity) && c.Point.X > 0f) Give(sim, c.Entity, (int)c.Point.X);
        }

        void Give(Simulation sim, int id, int xp)
        {
            ref var x = ref experience.Get(id);
            var before = x.Level;
            x.Xp += xp;
            Update(ref x);
            ranks.Get(id).Level = x.Level;
            if (x.Level > before) sim.Emit(new Event(LevelsFeature.Up, id, value: x.Level));
        }

        void Update(ref Experience x) => x.Level = LevelsFeature.LevelOf(x.Xp, perLevel, out x.Have, out x.Need);
    }
}
