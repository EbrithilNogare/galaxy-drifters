using System;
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
            var topics = new List<Topic> { Ships.Topic(), SpaceLayer.Topic() }; // Core's: the ship classes, the space view's depth layers
            topics.AddRange(GD.Features.Flight.Sim.Flight.Topics());
            return topics.ToArray();
        }

        /// <summary>Every feature's systems, in tick order.</summary>
        public static ISystem[] Systems(DataSet data)
        {
            var systems = new List<ISystem>();
            systems.AddRange(GD.Features.Flight.Sim.Flight.Systems(data));
            systems.Add(new Motion()); // Core: moves every body by its velocity, after the systems that steer
            return systems.ToArray();
        }
    }

    /// <summary>A new run: the Sim with every feature on, and the player's ship (the class a new save flies, standing still at the centre).</summary>
    public static class NewGame
    {
        /// <param name="last">Systems that run after every feature's: the dev build's command recorder (DevTools), tests. The game passes none.</param>
        public static Simulation Create(ulong seed, DataSet data, out int player, params ISystem[] last)
        {
            var systems = new List<ISystem>(FeatureList.Systems(data));
            systems.AddRange(last);
            var sim = new Simulation(seed, systems.ToArray());
            var flown = new SaveData().Flying;
            if (Ships.Find(data, flown) == null) throw new InvalidOperationException($"the first ship \"{flown}\" is not in data/ships.json");
            player = sim.World.Create();
            sim.World.Bodies.Set(player, Body.At(Vec2.Zero));
            sim.World.Ships.Set(player, new Ship { Class = flown });
            return sim;
        }
    }
}
