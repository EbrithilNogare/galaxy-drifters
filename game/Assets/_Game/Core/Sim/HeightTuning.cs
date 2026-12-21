using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>How high each kind of thing is drawn above the play plane (cells), data/heights.json (one entry, "default"), so that nothing visually collides:
    /// the player's ship highest, the pilots' ships a little below, then rocks, wrecks and the station, and the dust and scrap of the background lowest (below the
    /// station's underside). The Sim never reads it: the rules stay flat; the View lifts what it draws and the camera's picking asks the plane at the same height.</summary>
    public sealed class HeightTuning : IEntry
    {
        public const string Default = "default";

        public string Id { get; }
        public float Player { get; }
        public float Npc { get; }
        public float Rock { get; }
        public float Wreck { get; }
        public float Station { get; }
        /// <summary>Negative: below the plane (the specks and scrap of the background).</summary>
        public float Dust { get; }

        public HeightTuning(Fields f)
        {
            Id = f.String("id");
            Player = Read(f, "player", 0f, 50f); Npc = Read(f, "npc", 0f, 50f); Rock = Read(f, "rock", -50f, 50f);
            Wreck = Read(f, "wreck", -50f, 50f); Station = Read(f, "station", -50f, 50f); Dust = Read(f, "dust", -100f, 0f);
            if (!(Player > Npc && Npc > Station && Npc > Rock && Npc > Wreck)) throw f.Bad("player", $"must be higher than npc, and npc higher than the station, rocks and wrecks");
            if (!(Dust < Station && Dust < Rock && Dust < Wreck)) throw f.Bad("dust", $"must be lower than the station, rocks and wrecks");
        }

        static float Read(Fields f, string name, float min, float max)
        {
            var v = f.Float(name);
            return v >= min && v <= max ? v : throw f.Bad(name, $"is {v}, must be {min} to {max} cells");
        }

        public static Topic<HeightTuning> Topic() => new Topic<HeightTuning>("heights", f => new HeightTuning(f));

        public static HeightTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { "heights.json: no entry \"default\"" });
        }
    }
}
