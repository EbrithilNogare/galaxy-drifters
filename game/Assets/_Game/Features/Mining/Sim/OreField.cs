using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Mining.Sim
{
    /// <summary>How ore is scattered over a whole system, one entry of data/orefield.json (docs/design/02-resources.md → The ore field). The field covers the whole circle of the system (Core's <see cref="Place"/>, written by the feature that lays the system out; decisions 2026-12-15),
    /// <see cref="RimGap"/> cells in from its rim, but it is densest round the home station (decisions 2026-12-19: a starter belt keeps the first minutes quick in a system that is 5 times wider): <see cref="Count"/> rocks in all (the fixed rocks of data/rocks.json count),
    /// <see cref="BeltShare"/> of them within <see cref="BeltRadius"/> cells of the first dock, the rest anywhere else in the disc. A new game puts the rocks at random spots; whenever a rock is taken a new one appears <see cref="RespawnSeconds"/> later
    /// in the same part (belt or far), so the number of rocks and the way they are spread never change (fresh game or two hours of taking every rock). A field may keep some of its rocks at work sites (<see cref="Sites"/>). Nothing appears within <see cref="ClearStation"/> cells of a dock's edge (or a landmark's, Core's IFootprints), within
    /// <see cref="ClearShip"/> of a ship, or within <see cref="RockGap"/> of another rock. Rich rocks (x1 to x2, <see cref="RichMin"/> to <see cref="RichMax"/>) are picked at random.</summary>
    public sealed class OreField : IEntry, ILinks
    {
        public string Id { get; }
        public string System { get; }
        /// <summary>How big the system's rocks are, against their full size (1): it grows from galaxy to galaxy, so a rock looks more the further you go. How much ore is in one comes from its richness alone.</summary>
        public float Size { get; }
        /// <summary>How far in from the system's rim the field ends (cells): rocks never sit on the edge the ship cannot pass.</summary>
        public float RimGap { get; }
        /// <summary>The rocks of the system, fixed ones included.</summary>
        public int Count { get; }
        /// <summary>The starter belt: its radius round the home station (cells) and the share of <see cref="Count"/> that lies in it.</summary>
        public float BeltRadius { get; }
        public float BeltShare { get; }
        public string[] Ores { get; }
        public int[] Weights { get; }
        public float RichMin { get; }
        public float RichMax { get; }
        public float RespawnSeconds { get; }
        public float ClearStation { get; }
        public float ClearShip { get; }
        public float RockGap { get; }
        /// <summary>The work sites the field keeps rocks at, or null (the key "sites" may be left out).</summary>
        public WorkSites Sites { get; }

        /// <summary>The field's disc in a system whose circle is <paramref name="place"/> (none: a system with no circle has no field, only its fixed rocks).</summary>
        public Disc DiscIn(in Place place) => new Disc(place.Middle, place.Radius > RimGap ? place.Radius - RimGap : 0f);

        public OreField(Fields f)
        {
            Id = f.String("id"); System = f.String("system"); Size = Range(f, "size", 0.5f, 1); RimGap = Range(f, "rimGap", 0, 200); Count = (int)Range(f, "count", 1, 1000);
            BeltRadius = Range(f, "beltRadius", 20, 2000); BeltShare = Range(f, "beltShare", 0.05f, 1);   // above 0: a belt with no rocks would leave a hole round the station
            Ores = f.Strings("ores"); Weights = f.Ints("weights");
            RichMin = Range(f, "richMin", 1, 2); RichMax = Range(f, "richMax", 1, 2);
            RespawnSeconds = Range(f, "respawnSeconds", 0, 3600); ClearStation = Range(f, "clearStation", 0, 500); ClearShip = Range(f, "clearShip", 0, 500); RockGap = Range(f, "rockGap", 0, 200);
            if (f.Has("sites")) Sites = f.Object("sites", s => new WorkSites(s));
            if (Count * BeltShare * RockGap * RockGap > 0.5f * BeltRadius * BeltRadius) throw f.Bad("beltRadius", $"is {BeltRadius}: {Math.Round(Count * BeltShare)} rocks of the belt cannot keep {RockGap} cells apart in it (they need {Count * BeltShare * RockGap * RockGap / 0.5f:0} cells² of radius², it has {BeltRadius * BeltRadius:0})");
            if (RichMax < RichMin) throw f.Bad("richMax", $"is {RichMax}, less than richMin {RichMin}");
            if (Ores.Length == 0 || Ores.Length != Weights.Length) throw f.Bad("weights", $"has {Weights.Length} entries for {Ores.Length} ores");
            var total = 0;
            foreach (var w in Weights) { if (w < 1 || w > 1000) throw f.Bad("weights", $"has {w}, must be 1 to 1000"); total += w; }
        }

        static float Range(Fields f, string name, float min, float max)
        {
            var v = f.Float(name);
            return v >= min && v <= max ? v : throw f.Bad(name, $"is {v}, must be {min} to {max}");
        }

        public IEnumerable<(string Topic, string Id)> Links()
        {
            foreach (var o in Ores) yield return ("resources", o);
            if (Sites?.Ore != null) yield return ("resources", Sites.Ore);
        }

        public static Topic<OreField> Topic() => new Topic<OreField>("orefield", f => new OreField(f));
    }

    /// <summary>Work sites of an ore field: another feature names each site in the first tick by the event <see cref="Event"/> (point: its middle, value: its radius in cells; Sol sends the homes of its crews).
    /// The field keeps <see cref="Rocks"/> rocks, of the field's own count, within <see cref="Reach"/> times that radius. A site's rocks lie outside the starter belt where the site reaches out of it.</summary>
    public sealed class WorkSites
    {
        public string Event { get; }
        public int Rocks { get; }
        public float Reach { get; }
        /// <summary>What the site's rocks hold and how rich they are, when it is not what the field scatters (the keys "ore" and "rich", both or none; <see cref="Ore"/> null: as the field).</summary>
        public string Ore { get; }
        public float Rich { get; }

        public WorkSites(Fields f)
        {
            Event = f.String("event"); Rocks = f.Int("rocks"); Reach = f.Float("reach");
            if (Event.Length == 0) throw f.Bad("event", $"is empty");
            if (Rocks < 0 || Rocks > 20) throw f.Bad("rocks", $"is {Rocks}, must be 0 to 20");
            if (!(Reach >= 0.1f && Reach <= 1f)) throw f.Bad("reach", $"is {Reach}, must be 0.1 to 1");
            if (f.Has("ore")) { Ore = f.String("ore"); Rich = f.Float("rich"); }
            if (Ore != null && !(Rich >= 1f && Rich <= 2f)) throw f.Bad("rich", $"is {Rich}, must be 1 to 2");
        }
    }

    /// <summary>The disc an ore field fills: <see cref="Radius"/> cells round <see cref="Middle"/>.</summary>
    public readonly struct Disc
    {
        public readonly Vec2 Middle;
        public readonly float Radius;

        public Disc(Vec2 middle, float radius) { Middle = middle; Radius = radius; }

        /// <summary>Whether a point lies in the disc.</summary>
        public bool Holds(Vec2 p) { var d = p - Middle; return d.X * d.X + d.Y * d.Y <= Radius * Radius; }
    }
}
