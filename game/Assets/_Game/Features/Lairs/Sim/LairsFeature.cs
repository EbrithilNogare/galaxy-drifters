using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Lairs.Sim
{
    /// <summary>The lairs of the named bosses (docs/design/03-universe-zones.md → Lairs; data/lairs.json, one entry each, keyed by the system it lies in): a boss with its escort or drones in a place with a hazard, mines or a storm. It makes and flies
    /// its ships itself; whoever fights (Combat) fights them like any <see cref="Npc"/> of data/foes.json, and the two meet only in Core: <see cref="Npc.Guard"/> and <see cref="Npc.Silent"/>, <see cref="ShipEvents.Alarm"/> (one of the lair hunts:
    /// so do the others), <see cref="ShipEvents.Struck"/> (a mine), <see cref="ShipStats.Regen"/> (the storm). A named bounty is a lair too, brought only while the player has it (Core's <see cref="BountyLog"/>); the features that offer and show it read it through Core's <see cref="IBounties"/>.
    /// Its lines in App/Sim/FeatureList.cs are <see cref="Topics"/>, <see cref="Hazards"/> and <see cref="Systems"/>.</summary>
    public static class LairsFeature
    {
        /// <summary>A boss was destroyed: entity = the player's ship that did it (0: nobody's), other = the boss (gone now), point = where, value = the lode paid.</summary>
        public const string Fell = "lair.fell";
        /// <summary>A spire called: entity = the spire, other = the first of the ships that came, point = where it stands, value = how many.</summary>
        public const string Called = "lair.called";
        /// <summary>The silk round a boss tore, it can be hurt now: entity = the boss, point = where.</summary>
        public const string Torn = "lair.torn";
        /// <summary>A piece came off the boss (Other: the piece), or swam home and is part of it again (Value: the hull it brought back).</summary>
        public const string TornOff = "lair.piece", Rejoined = "lair.rejoined";
        /// <summary>The boss starts to listen (Entity: the boss); it shouted (Value: how many ships it heard, Other: the first of them, Point: where from).</summary>
        public const string Listens = "lair.listens", Shouted = "lair.shouted";
        /// <summary>The mouth of a boss opens (Entity: the boss, Point: where); it breathes in; it bit (Value: how many ships, Other: the first of them).</summary>
        public const string Opens = "lair.opens", Inhales = "lair.inhales", Bit = "lair.bit";
        /// <summary>It spun new silk: entity = the boss, other = the first of the new spinners, point = where, value = how many.</summary>
        public const string Spun = "lair.spun";
        /// <summary>The player beat this lair's boss: entity = the player (data/skilltuning.json waits for it by name).</summary>
        public static string BeatenOf(string lair) => "lair.beaten:" + lair;
        /// <summary>A mine went off: entity = the lair, other = the mine's place in <see cref="Lair.Mines"/>, point = where it lay.</summary>
        public const string Blast = "lair.blast";

        public static Topic[] Topics() => new Topic[] { LairPlan.Topic(), LairTuning.Topic() };

        /// <summary>The mines, the storm and the alarm: after the fitting feature (it writes the stats the storm takes from), before whoever fights (it takes the mine's hit and hears the alarm in the same tick).</summary>
        public static ISystem[] Hazards(DataSet data, string system, bool scenery = true) => new ISystem[] { new LairHazards(data, scenery ? system : null) };

        /// <summary>The ships, the deaths and the returns: after whoever fights and after Sol (whose ships keep their numbers), before whoever keeps the lode.</summary>
        public static ISystem[] Systems(DataSet data, string system, bool scenery = true) => new ISystem[] { new LairShips(data, scenery ? system : null) };

        /// <summary>The lairs of a system, in file order.</summary>
        public static List<LairPlan> LairsOf(DataSet data, string system)
        {
            var found = new List<LairPlan>();
            foreach (var l in data.Get(LairPlan.Topic())) if (l.System == system) found.Add(l);
            return found;
        }

        /// <summary>What the save must hold: the bosses that are away, each with the second it died, in every system until its time is over.</summary>
        public static List<LairDeath> Export(Simulation sim)
        {
            foreach (var s in sim.Systems) if (s is LairShips ships) return ships.Export(sim);
            return new List<LairDeath>();
        }

        /// <summary>Before the first tick of a loaded game: the bosses that are still away stay away for what is left of their time, counted by the wall clock (Core's <see cref="WallClock"/>, loaded before), so the hour passes while the game is closed.
        /// A death in the future (a clock set back) counts as one just now.</summary>
        public static void Import(Simulation sim, int player, IReadOnlyList<LairDeath> saved)
        {
            foreach (var s in sim.Systems) if (s is LairShips ships) ships.Import(sim, player, saved);
        }
    }
}
