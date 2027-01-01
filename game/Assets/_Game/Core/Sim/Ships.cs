using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>A ship class, one entry of data/ships.json (docs/design/01-ship.md): its grid (floors × w × h cells), engine and laser slots,
    /// base HP, cargo and mass, and what it costs. A class has no speed of its own (decisions 2026-12-19): the speed comes only from the engines fitted, thrust ÷ <see cref="Mass"/>
    /// (<see cref="ShipSpeeds"/>, in pixels per second on a Full HD screen; <see cref="Ships.PixelsPerCell"/> turns it into the Sim's units, one grid cell).</summary>
    public sealed class ShipClass : IEntry
    {
        public string Id { get; }
        public string Name { get; }
        public string Size { get; }
        public string Role { get; }
        public int Level { get; }
        public int Price { get; }
        public ShipShape Shape { get; }
        public int Hull { get; }
        /// <summary>What the engines have to move: the speed of a ship is its fitted thrust over this.</summary>
        public float Mass { get; }
        /// <summary>The same when nobody has fitted the ship: what a pilot or an enemy of this class flies at, and the size of the systems, come from it (<see cref="ShipSpeeds"/>), so the player's speeds can change without them. Not in the data: <see cref="Mass"/>.</summary>
        public float NpcMass { get; }
        /// <summary>How long the ship is, nose to tail, in cells (measured from its model; a test keeps it true): pickups are taken from a ship length away.</summary>
        public float Length { get; }

        public ShipClass(Fields f)
        {
            Id = f.String("id"); Name = f.String("name"); Size = f.String("size"); Role = f.String("role");
            Level = AtLeastOne(f, "level", MostLevel); Price = Whole(f, "price", MostPrice);
            Shape = new ShipShape(AtLeastOne(f, "floors", MostFloors), AtLeastOne(f, "w", MostSide), AtLeastOne(f, "h", MostSide), Whole(f, "engines", MostEngines), Whole(f, "outer", MostOuter));
            Hull = Whole(f, "hull", MostHull); Mass = Positive(f, "mass", 1000f); NpcMass = f.Has("npcMass") ? Positive(f, "npcMass", 1000f) : Mass; Length = Positive(f, "length", 150f);
        }

        // Generous caps, ten times the largest ship of data/ships.json: data (a number from the server too) can never make a ship the Sim cannot hold, or a number that overflows.
        const int MostPrice = 77_300_000, MostFloors = 30, MostSide = 90, MostEngines = 80, MostOuter = 160, MostHull = 35_000, MostLevel = 400;

        static int AtLeastOne(Fields f, string name, int most)
        {
            var v = f.Int(name);
            return v >= 1 && v <= most ? v : throw f.Bad(name, $"is {v}, must be from 1 to {most}");
        }

        static int Whole(Fields f, string name, int most)
        {
            var v = f.Int(name);
            return v >= 0 && v <= most ? v : throw f.Bad(name, $"is {v}, must be from 0 to {most}");
        }

        static float Positive(Fields f, string name, float most)
        {
            var v = f.Float(name);
            return v > 0 && v <= most ? v : throw f.Bad(name, $"is {v}, must be above 0 and at most {most}");
        }
    }

    /// <summary>The ship classes: a Core topic, because many features read it (flight, fitting, the garage, the save's rules).</summary>
    public static class Ships
    {
        public const string Name = "ships";

        /// <summary>Pixels of a Full HD screen per grid cell, the Sim's unit (docs/design/11-models.md: the camera shows about 54 cells top
        /// to bottom). The design data counts speeds and distances in these pixels.</summary>
        public const float PixelsPerCell = 20f;

        /// <summary>A length or speed of the design's Full HD pixels in the Sim's cells.</summary>
        public static float Cells(float pixels) => pixels / PixelsPerCell;

        public static Topic<ShipClass> Topic() => new Topic<ShipClass>(Name, f => new ShipClass(f));

        /// <summary>The class of that id, or null.</summary>
        public static ShipClass Find(DataSet data, string id)
        {
            foreach (var s in data.Get(Topic())) if (s.Id == id) return s;
            return null;
        }
    }
}
