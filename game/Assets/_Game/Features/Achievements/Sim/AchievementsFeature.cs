using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Achievements.Sim
{
    /// <summary>The achievements feature (docs/design/09-world.md → Achievements): pictures for the player, like on Steam, that change nothing in the game. A counter is a number the game counts from events
    /// (data/achcounts.json names the event types, so this feature knows no other feature), an achievement is a counter reaching a goal (data/achievements.json), in one of six kinds (data/achkinds.json).
    /// Its lines in App/Sim/FeatureList.cs are <see cref="Topics"/> and <see cref="Systems"/>; its View is AchievementsView (the screen in Settings and the popup).</summary>
    public static class AchievementsFeature
    {
        /// <summary>An achievement was earned: entity = the ship, other = its place in data/achievements.json, value = how many are earned now.</summary>
        public const string Unlocked = "achievement.unlocked";
        /// <summary>The same by its id, for whoever gives something for it (a paint): type <c>achievement:&lt;id&gt;</c>, entity = the ship.</summary>
        public static string Of(string id) => "achievement:" + id;
        /// <summary>The id under which a whole kind counts as earned (every achievement of it is), for whoever gives something for it.</summary>
        public static string All(string kind) => "all-" + kind;

        public static Topic[] Topics() => new Topic[] { AchievementKind.Topic(), Counter.Topic(), Achievement.Topic() };

        public static ISystem[] Systems(DataSet data) => new ISystem[] { new Logbook(), new AchievementsSystem(data) };
    }

    /// <summary>What the player has counted and earned, on the ship that flies: one number per counter and one flag per achievement, both in the order of the data.</summary>
    public struct Achieved
    {
        public int[] Counts;
        /// <summary>For a counter that is a set (<see cref="Counter.Set"/>): which things of it were seen, a bit each. Its number is how many.</summary>
        public int[] Sets;
        public bool[] Got;
        /// <summary>The kinds whose every achievement is earned, in the order of data/achkinds.json; once full, a kind stays full.</summary>
        public bool[] Full;
        public int Total, Last;
        /// <summary>What the <see cref="Logbook"/> has not said yet: ticks of the running minute, cells of the running stretch.</summary>
        public int Ticks;
        public float Way;
        /// <summary>The counter that was added to last (its place in data/achcounts.json), or -1: the screen opens on the kind it belongs to. Not saved and not in the hash: it only says where the player was last busy in this run. Only a counter that some achievement asks for: time and distance run on by themselves.</summary>
        public int Touched;
        /// <summary>The counters' ids, kept for the state document (the same array as the system's).</summary>
        public string[] Ids;

        internal static ulong Hash(ulong h, in Achieved a)
        {
            for (int i = 0; i < a.Counts.Length; i++) h = SimHash.Mix(h, (ulong)(uint)a.Counts[i]);
            for (int i = 0; i < a.Got.Length; i++) if (a.Got[i]) h = SimHash.Mix(h, (ulong)(uint)(i + 1));
            for (int i = 0; i < a.Sets.Length; i++) if (a.Sets[i] != 0) h = SimHash.Mix(h, ((ulong)(uint)i << 32) | (uint)a.Sets[i]);
            for (int i = 0; i < a.Full.Length; i++) if (a.Full[i]) h = SimHash.Mix(h, 0x100UL + (ulong)(uint)i);
            h = SimHash.Mix(SimHash.Mix(h, (ulong)(uint)a.Ticks), SimHash.Bits(a.Way));
            return SimHash.Mix(h, (ulong)(uint)a.Last);
        }

        internal static void State(in Achieved a, Json e)
        {
            var counts = Json.Obj();
            for (int i = 0; i < a.Counts.Length; i++) if (a.Counts[i] != 0) counts.Add(a.Ids[i], Json.Of(a.Counts[i]));
            e.Add("ach", Json.Obj().Add("total", Json.Of(a.Total)).Add("counts", counts));
        }
    }

    /// <summary>One of the six kinds, an entry of data/achkinds.json: its name and colour (a dial of the Achievements screen).</summary>
    public sealed class AchievementKind : IEntry
    {
        public string Id { get; }
        public string Name { get; }
        public string Color { get; }

        public AchievementKind(Fields f)
        {
            Id = f.String("id"); Name = f.String("name"); Color = f.String("color");
            if (Color.Length != 7 || Color[0] != '#') throw f.Bad("color", $"is \"{Color}\", must be #rrggbb");
        }

        public static Topic<AchievementKind> Topic() => new Topic<AchievementKind>("achkinds", f => new AchievementKind(f));
    }

    /// <summary>A number the game counts, an entry of data/achcounts.json. It adds up the events of the types in <see cref="Events"/> (none: a system says it as <see cref="ITallies"/>, or the thing that would count it is not built yet).
    /// <see cref="Amount"/>: "one" a count of events, "value" the event's value, "other" its other number (lode of a sale or a contract). <see cref="Who"/>: "self" the event is about the player's ship (its entity),
    /// "other" it is about something else (a victim) and counts for the player. A <see cref="Set"/> counts how many different things of a list were seen: the event types in their order, or the places a system says; it keeps
    /// which ones, so the same one never counts twice. <see cref="Sum"/>: the counters this one adds up, instead of counting itself.</summary>
    public sealed class Counter : IEntry, ILinks
    {
        public const string One = "one", Value = "value", Other = "other", Self = "self";

        public string Id { get; }
        public string[] Events { get; }
        public string Amount { get; }
        public string Who { get; }
        public bool Set { get; }
        public string[] Sum { get; }
        /// <summary>The most things a set holds: a bit each of a number the save keeps (at most 1 000 000 000).</summary>
        public const int MostOfSet = 29;

        public Counter(Fields f)
        {
            Id = f.String("id"); Events = f.Strings("events"); Amount = f.String("amount"); Who = f.String("who"); Set = f.Has("set") && f.Bool("set"); Sum = f.Has("sum") ? f.Strings("sum") : Array.Empty<string>();
            if (Set && Events.Length > MostOfSet) throw f.Bad("events", $"has {Events.Length} types, a set holds at most {MostOfSet}");
            if (Sum.Length > 0 && (Set || Events.Length > 0)) throw f.Bad("sum", $"is set, so the counter \"{Id}\" adds up others: it has no events and is no set");
            if (Amount != One && Amount != Value && Amount != Other) throw f.Bad("amount", $"is \"{Amount}\", must be \"{One}\", \"{Value}\" or \"{Other}\"");
            if (Who != Self && Who != Other) throw f.Bad("who", $"is \"{Who}\", must be \"{Self}\" or \"{Other}\"");
        }

        public IEnumerable<(string Topic, string Id)> Links() { foreach (var s in Sum) yield return ("achcounts", s); }

        public static Topic<Counter> Topic() => new Topic<Counter>("achcounts", f => new Counter(f));
    }

    /// <summary>One achievement, an entry of data/achievements.json: a name and a line, its kind, the counter and the goal it needs, and its picture (a ship, module or resource in a hexagon).</summary>
    public sealed class Achievement : IEntry, ILinks
    {
        public string Id { get; }
        public string Kind { get; }
        public string Name { get; }
        public string Text { get; }
        public string Counter { get; }
        public int Goal { get; }
        /// <summary>"ship", "module" or "resource", then an id of that topic.</summary>
        public string PicKind { get; }
        public string Pic { get; }

        public Achievement(Fields f)
        {
            Id = f.String("id"); Kind = f.String("kind"); Name = f.String("name"); Text = f.String("text"); Counter = f.String("counter"); Goal = f.Int("goal");
            var pic = f.Strings("pic");
            if (pic.Length != 2) throw f.Bad("pic", $"has {pic.Length} items, must be two: ship, module or resource, then an id");
            PicKind = pic[0]; Pic = pic[1];
            if (PicKind != "ship" && PicKind != "module" && PicKind != "resource") throw f.Bad("pic", $"starts with \"{PicKind}\", must be ship, module or resource");
            if (Goal < 1 || Goal > 100_000_000) throw f.Bad("goal", $"is {Goal}, must be 1 to 100000000");
        }

        public IEnumerable<(string Topic, string Id)> Links()
        {
            yield return ("achkinds", Kind);
            yield return ("achcounts", Counter);
            yield return (PicKind == "ship" ? Ships.Name : PicKind == "module" ? "modules" : "resources", Pic);
        }

        public static Topic<Achievement> Topic() => new Topic<Achievement>("achievements", f => new Achievement(f));
    }
}
