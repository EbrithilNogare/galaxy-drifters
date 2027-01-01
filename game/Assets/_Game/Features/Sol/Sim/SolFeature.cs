using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Sol.Sim
{
    /// <summary>The system feature (task slice-sol, system-recipe; docs/design/03-universe-zones.md): the star system the player is in, laid out on the play plane from its entry of data/systems.json (any system: Sol is the first entry),
    /// its station at true size, and its cast (pilots, traffic, crews) living over the whole system (Pilots). The planets and the sun behind are only pictures (its View draws them from the same data).
    /// The system is the save's (<see cref="SaveData.System"/>) or the start kit's (<see cref="StartKit.SystemId"/>): only that one is simulated (decisions 2026-12-15). The feature keeps its name, it assumes no system.
    /// Its lines in App/Sim/FeatureList.cs are <see cref="Topics"/>, <see cref="Systems"/> and <see cref="Begin"/>; its View is SolView.</summary>
    public static class SolFeature
    {
        public static Topic[] Topics() => new Topic[] { StarSystem.Topic(), PilotTuning.Topic(), HatchTuning.Topic(), Zone.Topic(), SunLook.Topic(), Crew.Topic(), Callsigns.Topic() };

        /// <summary>The system a game plays in: the save's when this data lays it out, else the one a new game starts in (data/start.json). A save of a system that is gone starts at the start system's start point (<see cref="Pilots"/>).</summary>
        public static string SystemFor(DataSet data, SaveData save)
        {
            var id = save?.System;
            return !string.IsNullOrEmpty(id) && StarSystem.Find(data, id) != null ? id : StartKit.Of(data).SystemId;
        }

        /// <param name="scenery">False: no station and no pilots (NewGame.Bare).</param>
        /// <param name="system">The id of the system to lay out (<see cref="SystemFor"/>).</param>
        public static ISystem[] Systems(DataSet data, string system, bool scenery = true) => new ISystem[] { new Pilots(data, Entry(data, system), scenery) };

        /// <summary>The start system's data (the one a new game starts in).</summary>
        public static StarSystem Home(DataSet data) => Entry(data, StartKit.Of(data).SystemId);

        /// <summary>The data of the system of that id.</summary>
        public static StarSystem Entry(DataSet data, string id) =>
            StarSystem.Find(data, id) ?? throw new DataException(new[] { $"systems.json: no system \"{id}\"" });

        /// <summary>The system a Sim lays out (the one its <see cref="Pilots"/> was made for), or null when the Sim has none of this feature.</summary>
        public static StarSystem Of(Simulation sim)
        {
            foreach (var s in sim.Systems) if (s is Pilots p) return p.Current;
            return null;
        }

        /// <summary>The system a ship lost in this Sim wakes in when it is not this one (the last station docked at is elsewhere), else null.</summary>
        public static string FarWake(Simulation sim)
        {
            foreach (var s in sim.Systems) if (s is Pilots p) return p.FarWake;
            return null;
        }

        /// <summary>The respawn trip gave up (no save came of it): the ship stays where it woke.</summary>
        public static void StayHere(Simulation sim)
        {
            foreach (var s in sim.Systems) if (s is Pilots p) p.StayHere();
        }

        /// <summary>A new game: the player stands at the system's start point, in the zone of the system and inside its circle (Core's <see cref="Place"/>: the rim is a soft border, Features/Rim drops asteroids on a ship beyond it). The station and the cast are made in the first two ticks (see <see cref="Pilots"/>).
        /// The system is the one this Sim was made for.</summary>
        public static void Begin(Simulation sim, DataSet data, int player)
        {
            var home = Of(sim) ?? Home(data);
            sim.World.Bodies.Set(player, Body.At(home.Start));
            var place = new Place { Zone = home.Zone, Middle = home.Middle, Radius = Chart.Radius(data, home) };
            sim.World.Find<Place>()?.Set(player, Zone.Find(data, home.Zone)?.Apply(place) ?? place);   // the zone's rule with it: whether enemies attack on sight, whether weapons are locked
        }
    }
}
