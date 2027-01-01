using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Levels.Sim
{
    /// <summary>The levels feature (task slice-level; docs/design/08-progress.md → Levels): what the player does earns XP, XP makes levels. Which event pays how much is data (data/xp.json: an event's type and the XP
    /// it gives), so this feature knows no other: Mining's <c>ore.taken</c> and Trade's <c>cargo.sold</c> are only names in the data. Level n needs n × <see cref="LevelTuning.PerLevel"/> XP to reach the next one.
    /// Its lines in App/Sim/FeatureList.cs are <see cref="Topics"/> and <see cref="Systems"/>; its View is LevelsView.</summary>
    public static class LevelsFeature
    {
        /// <summary>The ship reached a level: entity = the ship, value = the new level.</summary>
        public const string Up = "level.up";
        /// <summary>Give XP at once: type <c>levels.grant</c>, entity = the ship, point.x = the XP. A tool for scenarios and the Debug menu; no rule of the game sends it.</summary>
        public const string Grant = "levels.grant";
        /// <summary>Debug tool: puts the ship's XP at 99% of what its level needs for the next (one point short at least); there already it levels up first and then does the same. Entity = the ship.</summary>
        public const string Nearly = "levels.nearly";

        public static Topic[] Topics() => new Topic[] { LevelTuning.Topic(), XpGain.Topic(), StarRank.Topic() };

        public static ISystem[] Systems(DataSet data) => new ISystem[] { new LevelsSystem(data) };

        /// <summary>All the XP a pilot has earned when <paramref name="level"/> begins.</summary>
        public static long TotalAt(int level, int perLevel) => (long)perLevel * level * (level - 1) / 2;

        /// <summary>Level from all the XP ever earned; <paramref name="have"/> of <paramref name="need"/> is the progress to the next level (tools/ship-rules.js levelOf).</summary>
        public static int LevelOf(int xp, int perLevel, out int have, out int need)
        {
            var level = 1;
            while (xp >= level * perLevel) xp -= level++ * perLevel;
            have = xp; need = level * perLevel;
            return level;
        }
    }

    /// <summary>The player's XP and the level it makes, on the ship that flies.</summary>
    public struct Experience
    {
        public int Xp, Level, Have, Need;

        internal static ulong Hash(ulong h, in Experience x) => SimHash.Mix(SimHash.Mix(h, (ulong)(uint)x.Xp), (ulong)(uint)x.Level);

        internal static void State(in Experience x, Json e) => e.Add("xp", Json.Of(x.Xp)).Add("level", Json.Of(x.Level));
    }

    /// <summary>data/levels.json (one entry, "default"): how much XP level 1 needs for the next one, and the level the year plan ends at (<see cref="Last"/>: only the level window reads it, levels go on past it).</summary>
    public sealed class LevelTuning : IEntry
    {
        public const string Default = "default";

        public string Id { get; }
        public int PerLevel { get; }
        public int Last { get; }

        public LevelTuning(Fields f)
        {
            Id = f.String("id"); PerLevel = f.Int("perLevel"); Last = f.Int("last");
            if (Last < 2 || Last > GD.Core.Sim.Save.MaxLevel) throw f.Bad("last", $"is {Last}, must be 2 to {GD.Core.Sim.Save.MaxLevel}");
            if (PerLevel < 1 || PerLevel > 100000) throw f.Bad("perLevel", $"is {PerLevel}, must be 1 to 100000");
        }

        public static Topic<LevelTuning> Topic() => new Topic<LevelTuning>("levels", f => new LevelTuning(f));

        public static LevelTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { "levels.json: no entry \"default\"" });
        }
    }

    /// <summary>One entry of data/xp.json: <see cref="Xp"/> points each time an event of type <see cref="Event"/> happens to the player's ship (null: the thing that would pay it is not built yet, the entry only keeps the design's number).</summary>
    public sealed class XpGain : IEntry
    {
        public string Id { get; }
        public int Xp { get; }
        /// <summary>More XP for each point of the event's value (a kill's is the enemy's hull and shield), rounded; 0: the same for all.</summary>
        public float PerPoint { get; }
        public string Event { get; }

        /// <summary>What one such event pays.</summary>
        public int Of(in Event e) => Xp + (int)Math.Round(Math.Max(0f, e.Value) * PerPoint);

        public XpGain(Fields f)
        {
            Id = f.String("id"); Xp = f.Int("xp");
            Event = f.Has("event") ? f.String("event") : null;
            PerPoint = f.Has("perPoint") ? f.Float("perPoint") : 0f;
            if (!(PerPoint >= 0f && PerPoint <= 10f)) throw f.Bad("perPoint", $"is {PerPoint}, must be 0 to 10");
            if (Xp < 0 || Xp > 100000) throw f.Bad("xp", $"is {Xp}, must be 0 to 100000");
        }

        public static Topic<XpGain> Topic() => new Topic<XpGain>("xp", f => new XpGain(f));
    }
}
