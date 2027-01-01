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
            var topics = new List<Topic> { Ships.Topic(), SpaceLayer.Topic(), Resource.Topic(), ModuleKind.Topic(), PickupTuning.Topic(), CameraTuning.Topic(), HeightTuning.Topic(), LightTuning.Topic(), NebulaTuning.Topic(), LampTuning.Topic(), Mark.Topic(), Category.Topic(), StartKit.Topic(), LoadTuning.Topic() }; // Core's: the ship classes, the depth layers, the resources and modules (their levels, kinds), how picking up works, how far the camera zooms, how high each kind of thing is drawn, how the world is lit, the sky of each system, the lamps of the models, what a new game starts with, the Debug menu's load test
            topics.AddRange(GD.Features.Flight.Sim.Flight.Topics());
            topics.AddRange(GD.Features.Rim.Sim.RimFeature.Topics());
            topics.AddRange(GD.Features.Intro.Sim.IntroFeature.Topics());
            topics.AddRange(GD.Features.Sol.Sim.SolFeature.Topics());
            topics.AddRange(GD.Features.Combat.Sim.Combat.Topics());
            topics.AddRange(GD.Features.Mining.Sim.Mining.Topics());
            topics.AddRange(GD.Features.Hud.Sim.HudFeature.Topics());
            topics.AddRange(GD.Features.Fit.Sim.FitFeature.Topics());
            topics.AddRange(GD.Features.Trade.Sim.TradeFeature.Topics());
            topics.AddRange(GD.Features.Garage.Sim.GarageFeature.Topics());
            topics.AddRange(GD.Features.Paints.Sim.PaintsFeature.Topics());
            topics.AddRange(GD.Features.Missions.Sim.MissionsFeature.Topics());
            topics.AddRange(GD.Features.Daily.Sim.DailyFeature.Topics());
            topics.AddRange(GD.Features.Levels.Sim.LevelsFeature.Topics());
            topics.AddRange(GD.Features.Skills.Sim.SkillsFeature.Topics());
            topics.AddRange(GD.Features.Cloak.Sim.CloakFeature.Topics());
            topics.AddRange(GD.Features.Bell.Sim.BellFeature.Topics());
            topics.AddRange(GD.Features.Keys.Sim.KeysFeature.Topics());
            topics.AddRange(GD.Features.Robot.Sim.RobotFeature.Topics());
            topics.AddRange(GD.Features.Books.Sim.BooksFeature.Topics());
            topics.AddRange(GD.Features.Lab.Sim.LabFeature.Topics());
            topics.AddRange(GD.Features.Achievements.Sim.AchievementsFeature.Topics());
            topics.AddRange(GD.Features.Settings.Sim.SettingsFeature.Topics());
            topics.AddRange(GD.Features.Sound.Sim.SoundFeature.Topics());
            topics.AddRange(GD.Features.CloudSave.Sim.CloudSaveFeature.Topics());
            topics.AddRange(GD.Features.Map.Sim.MapFeature.Topics());
            topics.AddRange(GD.Features.Jump.Sim.JumpFeature.Topics());
            topics.AddRange(GD.Features.IceField.Sim.IceFieldFeature.Topics());
            topics.AddRange(GD.Features.Webs.Sim.WebsFeature.Topics());
            topics.AddRange(GD.Features.Lairs.Sim.LairsFeature.Topics());
            topics.AddRange(GD.Features.Hush.Sim.HushFeature.Topics());
            topics.AddRange(GD.Features.SystemRules.Sim.SystemRulesFeature.Topics());
            topics.AddRange(GD.Features.Guide.Sim.GuideFeature.Topics());
            return topics.ToArray();
        }

        /// <summary>Every feature's systems, in tick order.</summary>
        /// <param name="scenery">False: features add no world of their own (Sol's station and pilots): a bare world for tests of the core.</param>
        /// <param name="system">The star system to play in (none: the one a new game starts in, data/start.json): the features that lay a system out build that one.</param>
        public static ISystem[] Systems(DataSet data, bool scenery = true, string system = null)
        {
            system = system ?? StartKit.Of(data).SystemId;
            var crossed = CastChecks.Problems(data);   // what takes two features to check (the cast against the foes, the paints of the crews)
            if (crossed.Count > 0) throw new DataException(crossed.ToArray());
            var systems = new List<ISystem>();
            systems.Add(new WallClock()); // Core: the real time, first: the systems after it read it, in a tick and at a load
            systems.Add(new Treasury()); // Core: the premium currency and its debug grant
            systems.Add(new Errands(data)); // Core: walks the ship up to what it was told to pick up, first, so the features that take it react in the same tick
            systems.AddRange(GD.Features.Skills.Sim.SkillsFeature.Systems(data));   // before every feature that reads Core's Perks, and first to load: the saved shield, gas and hull are measured with them
            systems.AddRange(GD.Features.Fit.Sim.FitFeature.Systems(data));   // before Combat, Flight and Mining: they read this tick's ship stats
            systems.AddRange(GD.Features.Cloak.Sim.CloakFeature.Systems(data));   // after Fit (its module), before Combat: who is hidden this tick
            systems.AddRange(GD.Features.Robot.Sim.RobotFeature.Systems(data));   // after Fit (its module), before Mining: a rock it reaches is emptied in the same tick
            systems.AddRange(GD.Features.Rim.Sim.RimFeature.Systems(data));   // before Combat: a rock lands as a ShipEvents.Struck that Combat takes off the shield and hull in the same tick
            systems.AddRange(GD.Features.Lairs.Sim.LairsFeature.Hazards(data, system, scenery));   // after Fit (the storm takes the shield's recharge from the stats it wrote), before Combat: a mine's hit and a lair's alarm are taken in the same tick
            systems.AddRange(GD.Features.SystemRules.Sim.SystemRulesFeature.Systems(data, Travel.Rule(data, system)));   // before Combat and Flight: they obey the system's rule
            systems.AddRange(GD.Features.Combat.Sim.Combat.Systems(data));   // before Sol and Flight: a lost ship is put home and stops flying in the same tick
            systems.AddRange(GD.Features.Sol.Sim.SolFeature.Systems(data, system, scenery));
            systems.AddRange(GD.Features.Lairs.Sim.LairsFeature.Systems(data, system, scenery));   // after Combat (it sees a boss die in that tick) and Sol (whose ships keep their numbers), before Trade: it pays through the Wallet
            systems.AddRange(GD.Features.Hush.Sim.HushFeature.Systems(data, system, scenery));   // after Combat (a lost ship sends the swarm home in the same tick) and Sol (whose ships keep their numbers), before Mining, which lays the good ore round the stars it names in the first tick
            systems.AddRange(GD.Features.Jump.Sim.JumpFeature.Systems(data, Travel.Gates(data, system), Travel.Uncharted(data, system), Travel.Hole(data, system), Travel.Far(data, system)));   // after Rim, Combat (a hit this tick cancels a charge) and Sol (the circle), before the lab: it takes back the cell a jump spent in the same tick
            systems.AddRange(GD.Features.Books.Sim.BooksFeature.Systems(data, system, scenery));   // after Combat (it sees the kill), before Lab, which takes its whole books
            systems.AddRange(GD.Features.Lab.Sim.LabFeature.Systems(data, Travel.Rule(data, system)));   // after Sol, before Trade: Trade reads the cells and parts it writes; it reads the level Levels wrote the tick before
            systems.AddRange(GD.Features.Flight.Sim.Flight.Systems(data));
            systems.AddRange(GD.Features.Mining.Sim.Mining.Systems(data, system, scenery));
            systems.AddRange(GD.Features.Garage.Sim.GarageFeature.Systems(data));   // before Trade: it pays through the Wallet that Trade settles; after Combat: it sees a ship lost this tick
            systems.AddRange(GD.Features.Paints.Sim.PaintsFeature.Systems(data, Travel.Galaxy(data, system)));   // after Garage (a ship bought this tick is in the save's list), before Trade: it pays through the Wallet like Garage
            systems.AddRange(GD.Features.Keys.Sim.KeysFeature.Systems(data));   // after Combat (its answers live one tick), before Trade: it pays through the Wallet
            systems.AddRange(GD.Features.Trade.Sim.TradeFeature.Systems(data));   // after Mining: the cargo it sells is this tick's
            systems.AddRange(GD.Features.Missions.Sim.MissionsFeature.Systems(data, system));   // after Trade (the market it wrote, the cargo left after a sale), before Levels: it reads the contract and mission events
            systems.AddRange(GD.Features.Jump.Sim.JumpFeature.Gift(data));   // after Missions: it reads the "mission.gave:..." event of data/jump.json giveEvents, which lives one tick, and Jump itself runs before Missions; a save made right after that tick holds the drive
            systems.Add(GD.Features.Books.Sim.BooksFeature.Gifts(data));   // after Missions: the pieces of books a mission gives
            systems.AddRange(GD.Features.Skills.Sim.SkillsFeature.Points(data));   // after Lairs and Missions: their events give points
            systems.AddRange(GD.Features.Levels.Sim.LevelsFeature.Systems(data)); // it reads the events of Mining, Trade and Missions
            systems.AddRange(GD.Features.Daily.Sim.DailyFeature.Systems(data)); // after Missions (it reads the event of the first main mission done), before Achievements (which counts its event)
            systems.Add(new Charted(data, system));   // it only says where the player is, when Achievements asks
            systems.AddRange(GD.Features.Achievements.Sim.AchievementsFeature.Systems(data)); // last of the features: it counts the events of every feature before it
            systems.AddRange(GD.Features.Paints.Sim.PaintsFeature.Gifts(data));   // after Achievements: a paint for an achievement
            systems.AddRange(GD.Features.Sound.Sim.SoundFeature.Systems(data));   // anywhere: it only keeps the volumes the player chose
            systems.AddRange(GD.Features.IceField.Sim.IceFieldFeature.Systems(data, system));   // after Flight and Sol's pilots (they set the velocity), before Motion: a ship touching ice is slowed in the tick it moves
            systems.AddRange(GD.Features.Webs.Sim.WebsFeature.Systems(data, system));   // like the ice: after everybody who steers, before Motion
            systems.AddRange(GD.Features.Bell.Sim.BellFeature.Systems(data));   // like the webs: it stops who has no engines
            systems.Add(new Motion()); // Core: moves every body by its velocity, after the systems that steer
            return systems.ToArray();
        }

        /// <summary>What features do to a new game once the player exists (entity 1): Sol puts the player at the start point of the system the Sim was made for. What features add to the
        /// world (Sol's station and pilots) they add in the first tick, so nothing made before it is renumbered.</summary>
        public static void Begin(Simulation sim, DataSet data, int player) => GD.Features.Sol.Sim.SolFeature.Begin(sim, data, player);
    }

    /// <summary>A new run: the Sim with every feature on, and the player's ship (the class a new save flies, standing still at the centre), or the game a save left off.</summary>
    public static class NewGame
    {
        /// <param name="last">Systems that run after every feature's: the dev build's command recorder (DevTools), tests. The game passes none.</param>
        public static Simulation Create(ulong seed, DataSet data, out int player, params ISystem[] last) => Create(seed, data, out player, null, 0, last);

        /// <summary>A new game in another system than the start kit's (scenarios and pictures): the player flies the start kit's ship with its modules, fitting and Lode, and stands at that system's start point. A save would not fit it out (no setup: no engine).</summary>
        public static Simulation In(string system, ulong seed, DataSet data, out int player, params ISystem[] last)
        {
            var kit = StartKit.Of(data);
            var save = new SaveData { System = system, Flying = kit.Ship, Lode = kit.Lode, X = GD.Features.Sol.Sim.SolFeature.Entry(data, system).Start.X, Y = GD.Features.Sol.Sim.SolFeature.Entry(data, system).Start.Y };
            save.Ships[0].Id = kit.Ship;
            foreach (var (module, mark, count) in kit.Modules) save.Stock.Add(new Stocked(module, mark, count));
            save.Setups.Add(new ShipSetup { Ship = kit.Ship, Fitting = new List<Placed>(kit.Fitting) });
            return Create(seed, data, out player, save, 0, last);
        }

        /// <summary>The game started from a save (none: a new game with the start kit). <paramref name="unixNow"/> is the time now in unix seconds (the caller's clock: the Sim reads none),
        /// so the lab runs the time the game was closed (at most the data's offline hours; docs/design/12-save.md).</summary>
        public static Simulation Create(ulong seed, DataSet data, out int player, SaveData save, long unixNow, params ISystem[] last)
        {
            var systems = new List<ISystem>(FeatureList.Systems(data, true, GD.Features.Sol.Sim.SolFeature.SystemFor(data, save)));   // the save's system, else the start kit's
            systems.AddRange(last);
            var sim = new Simulation(seed, systems.ToArray());
            player = Start(sim, data, save, unixNow);
            return sim;
        }

        /// <summary>The same game with the player alone: no station, no pilots (the features' own scenery), the player at the origin (tests of the scenario interpreter count entities and need a bare world).</summary>
        public static Simulation Bare(ulong seed, DataSet data, out int player)
        {
            var sim = new Simulation(seed, FeatureList.Systems(data, false));
            player = Start(sim, data, null, 0, false);
            return sim;
        }

        /// <summary>Puts the player's ship into a Sim that has not stepped, made of any systems (a test leaves a feature out): the class of the save (a new save's without one), the features' <see cref="FeatureList.Begin"/>
        /// when <paramref name="populate"/>, then the save over it (<see cref="GameSave.Apply"/>), a saved position outside the system's circle moved to its rim. Returns the player's entity.</summary>
        public static int Start(Simulation sim, DataSet data, SaveData save, long unixNow, bool populate = true)
        {
            var flown = (save ?? new SaveData()).Flying;
            if (Ships.Find(data, flown) == null) throw new InvalidOperationException($"the ship \"{flown}\" is not in data/ships.json");
            var player = sim.World.Create();
            sim.World.Bodies.Set(player, Body.At(Vec2.Zero));
            sim.World.Ships.Set(player, new Ship { Class = flown });
            if (populate) FeatureList.Begin(sim, data, player);
            if (save != null) GameSave.Apply(sim, player, save, unixNow);
            var places = sim.World.Find<Place>();   // a save from before the system had a rim (decisions 2026-12-15) may stand outside it: back to the rim
            if (save != null && places != null && places.Has(player)) sim.World.Bodies.Set(player, Body.At(places.Get(player).Inside(sim.World.Bodies.Get(player).Pos)));
            return player;
        }
    }
}
