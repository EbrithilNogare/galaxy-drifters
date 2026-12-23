using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Webs.Sim
{
    /// <summary>The webs the Wenna spin round rich rocks (docs/design/03-universe-zones.md → The Kilns, data/webs.json): a ship inside one is held back, their own ships are not. Nothing of it is stored or saved: the data says where they are.
    /// Its lines in App/Sim/FeatureList.cs are <see cref="Topics"/> and <see cref="Systems"/>; its View is WebsView.</summary>
    public static class WebsFeature
    {
        public static Topic[] Topics() => new Topic[] { Web.Topic() };

        /// <param name="system">The star system this Sim lays out.</param>
        public static ISystem[] Systems(DataSet data, string system) => new ISystem[] { new WebsSystem(data, system) };

        public static List<Web> Of(DataSet data, string system)
        {
            var webs = new List<Web>();
            foreach (var w in data.Get(Web.Topic())) if (w.System == system) webs.Add(w);
            return webs;
        }
    }

    /// <summary>One web, an entry of data/webs.json: a round net of <see cref="Radius"/> cells. In it a ship flies at most at <see cref="Slow"/> of its top speed; <see cref="Grip"/> says how fast it is held. <see cref="Free"/>: the foes it lets pass.</summary>
    public sealed class Web : IEntry
    {
        public string Id { get; }
        public string System { get; }
        public Vec2 At { get; }
        public float Radius { get; }
        public float Slow { get; }
        public float Grip { get; }
        public string Color { get; }
        /// <summary>The seed of its threads (the picture only).</summary>
        public int Seed { get; }
        public string[] Free { get; }

        public Web(Fields f)
        {
            Id = f.String("id"); System = f.String("system"); At = new Vec2(Range(f, "x", -100000f, 100000f), Range(f, "y", -100000f, 100000f));
            Radius = Range(f, "radius", 4f, 200f); Slow = Range(f, "slow", 0.05f, 1f); Grip = Range(f, "grip", 0.1f, 100f);
            Color = f.String("color"); Seed = f.Int("seed"); Free = f.Strings("free");
            if (Color.Length != 7 || Color[0] != '#') throw f.Bad("color", $"is \"{Color}\", must be #rrggbb");
            if (Seed < 0 || Seed > 1000000) throw f.Bad("seed", $"is {Seed}, must be 0 to 1000000");
        }

        static float Range(Fields f, string name, float min, float max)
        {
            var v = f.Float(name);
            return v >= min && v <= max ? v : throw f.Bad(name, $"is {v}, must be {min} to {max}");
        }

        public bool Holds(Vec2 pos) => (pos - At).Length <= Radius;

        public static Topic<Web> Topic() => new Topic<Web>("webs", f => new Web(f));
    }

    /// <summary>Holds back every ship in a web of this system. After whoever steers (Flight, the pilots, the lairs' ships) and before Core's Motion, like the ice: it only takes speed that is over the web's limit. The web a Web Spinner spins round a player's ship (<see cref="ShipStats.Web"/>) goes with the ship.</summary>
    public sealed class WebsSystem : ISystem
    {
        readonly Web[] webs;
        readonly ShipSpeeds speeds;

        public WebsSystem(DataSet data, string system)
        {
            webs = WebsFeature.Of(data, system).ToArray();
            speeds = new ShipSpeeds(data);
        }

        /// <summary>The webs of the system this Sim was made for.</summary>
        public IReadOnlyList<Web> Webs => webs;

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            for (int p = 1; p < world.NextId; p++)
                if (world.Ships.Has(p) && world.Stats.Has(p) && world.Stats.Get(p).Web > 0f && world.Bodies.Has(p)) Spun(world, world.Bodies.Get(p).Pos, world.Stats.Get(p).Web);
            for (int id = 1; webs.Length > 0 && id < world.NextId; id++)
            {
                if (!world.Bodies.Has(id) || !(world.Ships.Has(id) || world.Npcs.Has(id))) continue;
                ref var b = ref world.Bodies.Get(id);
                foreach (var w in webs)
                {
                    if (!w.Holds(b.Pos) || world.Npcs.Has(id) && Array.IndexOf(w.Free, world.Npcs.Get(id).FoeId) >= 0) continue;
                    float cap = Top(world, id) * w.Slow, speed = b.Vel.Length;
                    if (speed > cap) b.Vel = b.Vel * ((cap + (speed - cap) / (1f + w.Grip * Simulation.Dt)) / speed);
                    break;
                }
            }
        }

        /// <summary>The share of its top speed an enemy keeps in the web a Web Spinner spins round a player's ship, and how fast it is held.</summary>
        public const float SpunSlow = .5f, SpunGrip = 6f;

        /// <summary>Everybody in reach that is no friend is held, the Wenna too: it is not their web.</summary>
        void Spun(World world, Vec2 at, float reach)
        {
            for (int id = 1; id < world.NextId; id++)
            {
                if (!Caught(world, id, at, reach)) continue;
                ref var b = ref world.Bodies.Get(id);
                float cap = Top(world, id) * SpunSlow, speed = b.Vel.Length;
                if (speed > cap) b.Vel = b.Vel * ((cap + (speed - cap) / (1f + SpunGrip * Simulation.Dt)) / speed);
            }
        }

        /// <summary>Is that ship an enemy in the web of a ship at <paramref name="at"/>?</summary>
        public static bool Caught(World world, int id, Vec2 at, float reach) =>
            world.Npcs.Has(id) && !world.Npcs.Get(id).Friendly && world.Bodies.Has(id) && (world.Bodies.Get(id).Pos - at).Length <= reach;

        float Top(World world, int id)
        {
            if (world.Ships.Has(id) && world.Stats.Has(id)) return Math.Max(0f, Ships.Cells(world.Stats.Get(id).Speed));
            var cls = world.Ships.Has(id) ? world.Ships.Get(id).Class : world.Npcs.Get(id).Class;
            return speeds.Knows(cls) ? speeds.Cells(cls) : 0f;
        }
    }
}
