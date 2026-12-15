using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Mining.Sim
{
    /// <summary>How ore is scattered over a whole system, one entry of data/orefield.json (docs/design/02-resources.md → The ore field). The field covers the whole circle of the system (Core's <see cref="Place"/>, written by the feature that lays the system out; decisions 2026-12-15),
    /// <see cref="RimGap"/> cells in from its rim, cut into sectors <see cref="Sector"/> cells wide (the squares of a grid round the star whose middle lies in that disc: <see cref="Disc"/>). A new game puts <see cref="PerSector"/> rocks at random spots in every sector (the fixed rocks of data/rocks.json count), and whenever a rock is
    /// taken a new one appears <see cref="RespawnSeconds"/> later at a random spot of a random sector that has fewer than <see cref="MaxPerSector"/>, so the number of rocks in the system
    /// never changes (fresh game or two hours of taking every rock) and it is never emptied where nobody mines. Nothing appears within <see cref="ClearStation"/> cells of a dock's edge, within
    /// <see cref="ClearShip"/> of a ship, or within <see cref="RockGap"/> of another rock. Rich rocks (x1 to x2, <see cref="RichMin"/> to <see cref="RichMax"/>) are picked at random.</summary>
    public sealed class OreField : IEntry, ILinks
    {
        public string Id { get; }
        public string System { get; }
        /// <summary>How far in from the system's rim the field ends (cells): rocks never sit on the edge the ship cannot pass.</summary>
        public float RimGap { get; }
        public float Sector { get; }
        public int PerSector { get; }
        public int MaxPerSector { get; }
        public string[] Ores { get; }
        public int[] Weights { get; }
        public float RichMin { get; }
        public float RichMax { get; }
        public float RespawnSeconds { get; }
        public float ClearStation { get; }
        public float ClearShip { get; }
        public float RockGap { get; }

        /// <summary>The field's disc in a system whose circle is <paramref name="place"/> (none: a system with no circle has no field, only its fixed rocks).</summary>
        public Disc DiscIn(in Place place) => new Disc(place.Middle, place.Radius > RimGap ? place.Radius - RimGap : 0f, Sector);

        public OreField(Fields f)
        {
            Id = f.String("id"); System = f.String("system"); RimGap = Range(f, "rimGap", 0, 200); Sector = Range(f, "sector", 20, 1000);
            PerSector = (int)Range(f, "perSector", 0, 20); MaxPerSector = (int)Range(f, "maxPerSector", 1, 20);
            Ores = f.Strings("ores"); Weights = f.Ints("weights");
            RichMin = Range(f, "richMin", 1, 2); RichMax = Range(f, "richMax", 1, 2);
            RespawnSeconds = Range(f, "respawnSeconds", 0, 3600); ClearStation = Range(f, "clearStation", 0, 500); ClearShip = Range(f, "clearShip", 0, 500); RockGap = Range(f, "rockGap", 0, 200);
            if (MaxPerSector <= PerSector) throw f.Bad("maxPerSector", $"is {MaxPerSector}, must be above perSector {PerSector}: a sector at its cap would be the only place a new rock can appear, always where one was taken");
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
        }

        public static Topic<OreField> Topic() => new Topic<OreField>("orefield", f => new OreField(f));
    }

    /// <summary>The disc an ore field fills and its grid of sectors: <see cref="Across"/> × <see cref="Across"/> squares round <see cref="Middle"/>, of which those whose middle lies in the disc are used.</summary>
    public readonly struct Disc
    {
        public readonly Vec2 Middle;
        public readonly float Radius, Sector;
        public readonly int Across;

        public Disc(Vec2 middle, float radius, float sector) { Middle = middle; Radius = radius; Sector = sector; Across = radius <= 0f ? 0 : (int)System.Math.Ceiling(2 * radius / sector); }

        /// <summary>Half the grid's width (cells).</summary>
        public float Half => Across * Sector / 2f;

        /// <summary>Whether the sector at (column, row) is part of the field: its middle lies in the disc.</summary>
        public bool Uses(int column, int row)
        {
            float x = -Half + (column + 0.5f) * Sector, y = -Half + (row + 0.5f) * Sector;
            return x * x + y * y <= Radius * Radius;
        }

        /// <summary>Whether a point lies in the disc.</summary>
        public bool Holds(Vec2 p) { var d = p - Middle; return d.X * d.X + d.Y * d.Y <= Radius * Radius; }

        /// <summary>The sector a point is in, or -1 outside the grid.</summary>
        public int SectorOf(Vec2 p)
        {
            int ix = (int)System.Math.Floor((p.X - Middle.X + Half) / Sector), iy = (int)System.Math.Floor((p.Y - Middle.Y + Half) / Sector);
            return ix < 0 || iy < 0 || ix >= Across || iy >= Across ? -1 : iy * Across + ix;
        }

        /// <summary>The corner of sector <paramref name="s"/> with the least x and y.</summary>
        public Vec2 Corner(int s) => new Vec2(Middle.X - Half + (s % Across) * Sector, Middle.Y - Half + (s / Across) * Sector);
    }
}
