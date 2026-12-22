using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Skills.Sim
{
    /// <summary>A pilot's skills: which cells are learned (by their place in data/skills.json), what gave a point once, how often the points were taken back, and why the last order was refused.</summary>
    public struct SkillTree
    {
        public bool[] Known;
        public List<string> Givers;
        public int Count, Resets, Refused, Version;
        public string Message;

        public readonly bool Has(int skill) => Known[skill];

        internal static ulong Hash(ulong h, in SkillTree t)
        {
            if (t.Count == 0 && t.Givers.Count == 0 && t.Resets == 0 && t.Refused == 0) return h;   // a game that never used them hashes as before
            for (int i = 0; i < t.Known.Length; i++) if (t.Known[i]) h = SimHash.Mix(h, (ulong)i + 1);
            foreach (var g in t.Givers) h = SimHash.Text(h, g);
            return SimHash.Text(SimHash.Mix(h, ((ulong)(uint)t.Resets << 32) | (uint)t.Refused), t.Message);
        }

        internal static void State(in SkillTree t, Json e) => e.Add("skills", Json.Obj().Add("learned", Json.Of(t.Count)).Add("givers", Json.Of(t.Givers.Count)).Add("resets", Json.Of(t.Resets))
            .Add("refused", Json.Of(t.Refused)).Add("message", Json.Of(t.Message ?? "")));
    }

    /// <summary>Gives every ship its <see cref="SkillTree"/> and Core's <see cref="Perks"/> on its first tick, carries out the orders, keeps the save's skills. Runs before every feature that reads the perks.</summary>
    public sealed class SkillsSystem : ISystem, IHasStores, ISaves
    {
        readonly SkillPlan plan;
        Store<SkillTree> trees;

        public SkillsSystem(SkillPlan plan) { this.plan = plan; }

        public void AddStores(World world)
        {
            if (trees != null) throw new InvalidOperationException("this SkillsSystem already belongs to a Simulation: make one per Simulation (SkillsFeature.Systems)");
            trees = world.AddStore<SkillTree>(SkillTree.Hash, SkillTree.State);
        }

        SkillTree Fresh() => new SkillTree { Known = new bool[plan.Skills.Count], Givers = new List<string>() };

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            for (int id = 1; id < world.NextId; id++)
                if (world.Ships.Has(id) && !trees.Has(id)) trees.Set(id, Fresh());
            foreach (var c in sim.Commands)
            {
                if (!c.Type.StartsWith("skills.", StringComparison.Ordinal) || !world.Alive(c.Entity) || !trees.Has(c.Entity)) continue;
                ref var tree = ref trees.Get(c.Entity);
                string no;
                if (sim.Tick < world.Ships.Get(c.Entity).CombatUntil) no = "Not during a fight.";
                else if (c.Type.StartsWith(SkillsFeature.Learn + ":", StringComparison.Ordinal)) no = Learn(sim, c.Entity, ref tree, c.Type.Substring(SkillsFeature.Learn.Length + 1));
                else if (c.Type == SkillsFeature.Reset) no = Reset(world, c.Entity, ref tree);
                else continue;
                tree.Message = no;
                if (no != null) { tree.Refused++; continue; }
                tree.Version++;
                world.Perks.Set(c.Entity, plan.PerksOf(tree));
            }
        }

        string Learn(Simulation sim, int ship, ref SkillTree tree, string id)
        {
            var skill = plan.IndexOf(id);
            if (skill < 0) return "There is no such skill.";
            var no = plan.WhyNot(sim.World, ship, tree, skill);
            if (no != null) return no;
            plan.Pay(sim.World, ship, skill);
            tree.Known[skill] = true;
            tree.Count++;
            var gives = plan.Skills[skill].Gives;
            if (gives != null && Locker.Of(sim.World, ship).Items.Count(gives, 1) == 0) Locker.Of(sim.World, ship).Items.Add(gives, 1, 1);
            sim.Emit(new Event(SkillsFeature.Learned, ship, value: tree.Count));
            return null;
        }

        string Reset(World world, int ship, ref SkillTree tree)
        {
            if (tree.Count == 0) return "No points to take back.";
            if (!Dock.At(world, world.Bodies.Get(ship).Pos, out _)) return "Only at a station.";
            var cost = plan.Tuning.CostOfReset(tree.Resets);
            var antimatter = world.Find<Antimatter>();
            if (cost > 0 && (antimatter == null || !antimatter.Has(ship) || antimatter.Get(ship).Amount < cost)) return "Not enough Antimatter.";
            if (cost > 0) antimatter.Get(ship).Amount -= cost;
            Array.Clear(tree.Known, 0, tree.Known.Length);
            tree.Count = 0;
            tree.Resets = Math.Min(SkillsSave.MaxResets, tree.Resets + 1);
            return null;
        }

        public void Save(Simulation sim, int player, SaveData into, long unixNow)
        {
            if (!trees.Has(player)) return;
            var t = trees.Get(player);
            into.Skills = new SkillsSave { Givers = new List<string>(t.Givers), Resets = t.Resets };
            for (int i = 0; i < t.Known.Length; i++) if (t.Known[i]) into.Skills.Learned.Add(plan.Skills[i].Id);
        }

        /// <summary>The saved skills that still exist; a boss that is away or a mission that is done counts as a giver too (an old save says no more of them).</summary>
        public void Load(Simulation sim, int player, SaveData from, long unixNow)
        {
            var t = Fresh();
            foreach (var id in from.Lab.Done)   // the lab's old gather research became the gas skills
            {
                var i = plan.IndexOf(id == "faster1" ? "build-1" : id == "faster2" ? "build-2" : id == "faster3" ? "build-5" : null);
                if (i >= 0 && !t.Known[i]) { t.Known[i] = true; t.Count++; }
            }
            foreach (var id in from.Skills.Learned)
            {
                var i = plan.IndexOf(id);
                if (i >= 0 && !t.Known[i]) { t.Known[i] = true; t.Count++; }
            }
            foreach (var g in plan.Tuning.Givers)
                if (from.Skills.Givers.Contains(g.Id) || from.Missions.Done.Contains(g.Id) || from.Lairs.Exists(l => l.Lair == g.Id)) t.Givers.Add(g.Id);
            t.Resets = from.Skills.Resets;
            trees.Set(player, t);
            if (t.Count > 0) sim.World.Perks.Set(player, plan.PerksOf(t));
        }
    }

    /// <summary>Gives the points that come once: reads this tick's events, so it runs after the features that send them.</summary>
    public sealed class SkillGivers : ISystem
    {
        readonly SkillTuning tuning;

        public SkillGivers(SkillTuning tuning) { this.tuning = tuning; }

        public void Tick(Simulation sim)
        {
            Store<SkillTree> trees = null;
            for (int i = 0; i < sim.Events.Count; i++)
            {
                var e = sim.Events.Items[i];
                foreach (var g in tuning.Givers)
                {
                    if (g.Event != e.Type) continue;
                    trees ??= sim.World.Find<SkillTree>();
                    if (trees == null || !trees.Has(e.Entity)) continue;
                    ref var t = ref trees.Get(e.Entity);
                    if (t.Givers.Contains(g.Id)) continue;
                    t.Givers.Add(g.Id);
                    t.Version++;
                }
            }
        }
    }
}
