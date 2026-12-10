using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.App.Sim
{
    /// <summary>The Sim features that are on: their data topics and their systems, one line each per list (docs/architecture.md →
    /// Features). Deleting a feature's folder and its lines here and in App/View/FeatureList.cs removes it; the core still runs.</summary>
    public static class FeatureList
    {
        /// <summary>The data/ files the game reads (the bake checks them, the game loads them, the build keeps their records).</summary>
        public static Topic[] Topics()
        {
            var topics = new List<Topic>();
            // One line per feature, e.g. topics.AddRange(GD.Features.Flight.Sim.Flight.Topics()); (the first one: task m1-fly)
            return topics.ToArray();
        }

        /// <summary>Every feature's systems, in tick order.</summary>
        public static ISystem[] Systems(DataSet data)
        {
            var systems = new List<ISystem>();
            // One line per feature, e.g. systems.AddRange(GD.Features.Flight.Sim.Flight.Systems(data)); (the first one: task m1-fly)
            _ = data;
            systems.Add(new Motion()); // Core: moves every body by its velocity, after the systems that steer
            return systems.ToArray();
        }
    }

    /// <summary>A new run: the Sim with every feature on, and the player's ship (a body at the centre; its data arrives with flight).</summary>
    public static class NewGame
    {
        /// <param name="last">Systems that run after every feature's: the dev build's command recorder (DevTools), tests. The game passes none.</param>
        public static Simulation Create(ulong seed, DataSet data, out int player, params ISystem[] last)
        {
            var systems = new List<ISystem>(FeatureList.Systems(data));
            systems.AddRange(last);
            var sim = new Simulation(seed, systems.ToArray());
            player = sim.World.Create();
            sim.World.Bodies.Set(player, Body.At(Vec2.Zero));
            return sim;
        }
    }
}
