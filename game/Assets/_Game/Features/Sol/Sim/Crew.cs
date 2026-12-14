using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Sol.Sim
{
    /// <summary>The ship model a pilot of another company flies, data/crews.json: the id is a ship class of data/ships.json (the class a pilot of data/systems.json flies:
    /// its speed and size), the model an id under Art/Models (decisions 2026-12-13: humans outside the player's company fly the Crew family, never the player's ship set).
    /// A class with no entry is drawn as the class's own model and is not friendly. The pilots read whether it is friendly; the View and Editor/SolSetup the model.</summary>
    public sealed class Crew : IEntry, ILinks
    {
        public string Id { get; }
        public string Model { get; }
        /// <summary>A human of your own side (decisions 2026-12-14): green, named, never fought (Core's <see cref="Npc.Friendly"/>). The Mining crew is not.</summary>
        public bool Friendly { get; }

        public Crew(Fields f)
        {
            Id = f.String("id");
            Model = f.String("model");
            if (Model.Length == 0) throw f.Bad("model", $"is empty");
            Friendly = f.Has("friendly") && f.Bool("friendly");
        }

        public IEnumerable<(string Topic, string Id)> Links() { yield return (Ships.Name, Id); }

        public static Topic<Crew> Topic() => new Topic<Crew>("crews", f => new Crew(f));

        /// <summary>Whether pilots of that ship class are friendly (a class with no entry is not).</summary>
        public static bool FriendlyOf(DataSet data, string shipClass)
        {
            foreach (var c in data.Get(Topic())) if (c.Id == shipClass) return c.Friendly;
            return false;
        }

        /// <summary>The model a pilot of that ship class is drawn as: its crew model, else the class itself.</summary>
        public static string ModelOf(DataSet data, string shipClass)
        {
            foreach (var c in data.Get(Topic())) if (c.Id == shipClass) return c.Model;
            return shipClass;
        }
    }
}
