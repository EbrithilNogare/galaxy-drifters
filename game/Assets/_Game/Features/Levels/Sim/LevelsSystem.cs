using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Levels.Sim
{
    /// <summary>Gives every ship an <see cref="Experience"/> on its first tick, then adds the XP of the events of the last tick (they are the earlier systems' of this tick, and the commands' results of the
    /// one before). Emits <see cref="LevelsFeature.Up"/> when a level is reached.</summary>
    public sealed class LevelsSystem : ISystem, IHasStores, ISaves
    {
        readonly int perLevel;
        /// <summary>The most XP there is: a point short of level <see cref="GD.Core.Sim.Save.MaxLevel"/> + 1 (or the save's limit), so the level never passes what a save holds.</summary>
        readonly int maxXp;
        readonly List<XpGain> gains = new List<XpGain>();
        Store<Experience> experience;
        Store<Rank> ranks;

        public LevelsSystem(DataSet data)
        {
            perLevel = LevelTuning.Of(data).PerLevel;
            maxXp = (int)Math.Min(GD.Core.Sim.Save.MaxSingle, (long)perLevel * GD.Core.Sim.Save.MaxLevel * (GD.Core.Sim.Save.MaxLevel + 1) / 2 - 1);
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
                    Give(sim, e.Entity, g.Of(e));
                }
            }
            foreach (var c in sim.Commands)   // a tool for the Debug menu and for scenarios (a level-up in one step); nothing in the game sends it
                if (c.Type == LevelsFeature.Grant && experience.Has(c.Entity) && c.Point.X > 0f) Give(sim, c.Entity, (int)c.Point.X);
                else if (c.Type == LevelsFeature.Nearly && experience.Has(c.Entity)) Nearly(sim, c.Entity);
        }

        /// <summary>The save's XP and level are the player's <see cref="Experience"/>.</summary>
        public void Save(Simulation sim, int player, SaveData into, long unixNow)
        {
            if (!experience.Has(player)) return;
            into.Xp = experience.Get(player).Xp;
            into.Level = experience.Get(player).Level;
        }

        /// <summary>The level comes from the XP by today's data (the saved level follows from it).</summary>
        public void Load(Simulation sim, int player, SaveData from, long unixNow)
        {
            var x = new Experience { Xp = Math.Min(maxXp, Math.Max(0, from.Xp)) };
            Update(ref x);
            experience.Set(player, x);
            ranks.Set(player, new Rank { Level = x.Level });
        }

        /// <summary>Where the bar is nearly full: 99% of <paramref name="need"/>, but at least one point short of it.</summary>
        static int Almost(int need) => need - Math.Max(1, need / 100);

        /// <summary>99% of the way to the next level; a ship that is there already goes up one level first (so pressing again always climbs).</summary>
        void Nearly(Simulation sim, int id)
        {
            var x = experience.Get(id);
            if (x.Have >= Almost(x.Need)) { Give(sim, id, x.Need - x.Have); x = experience.Get(id); }
            Give(sim, id, Almost(x.Need) - x.Have);
        }

        void Give(Simulation sim, int id, int xp)
        {
            ref var x = ref experience.Get(id);
            var before = x.Level;
            x.Xp = (int)Math.Min(maxXp, (long)x.Xp + xp);
            Update(ref x);
            ranks.Get(id).Level = x.Level;
            if (x.Level > before) sim.Emit(new Event(LevelsFeature.Up, id, value: x.Level));
        }

        void Update(ref Experience x) => x.Level = LevelsFeature.LevelOf(x.Xp, perLevel, out x.Have, out x.Need);
    }
}
