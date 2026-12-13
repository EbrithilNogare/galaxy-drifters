using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Sol.Sim
{
    /// <summary>A star system and how the game lays it out on the play plane, one entry of data/systems.json (docs/design/03-universe-zones.md).
    /// Today only Sol, the start. <see cref="Bodies"/> is the design's list of planets (the design document draws it, au = real distance from
    /// the star); the rest is what the game needs: where the player starts, the stations (true size, on the plane), the background bodies
    /// (not to scale: planets and suns are pictures, layer "planets" of data/layers.json) and the Earth pilots (neutral ships that fly round the station).
    /// Distances are grid cells, the Sim's unit (1 cell = 7.27 m); the play plane's origin is where the player starts.</summary>
    public sealed class StarSystem : IEntry, ILinks
    {
        public const string TopicName = "systems";
        /// <summary>How far from the centre (cells, each way) anything of a system may be: the data has no size of a system, so this is the bound of every point in it.</summary>
        public const float Far = 100000f;

        public string Id { get; }
        public string Name { get; }
        public string Star { get; }
        /// <summary>The zone it lies in, an id of data/zones.json: its colour is the border of the HUD's map.</summary>
        public string Zone { get; }
        public SystemBody[] Bodies { get; }
        public Vec2 Start { get; }
        public SystemStation[] Stations { get; }
        public Backdrop[] Backdrop { get; }
        /// <summary>The ship class of each pilot (ids of data/ships.json), one entry per pilot: the same class twice is two pilots.</summary>
        public string[] Pilots { get; }
        /// <summary>Pilots fly between points inside this radius round <see cref="PilotAt"/> (a point over and beside the station, so they are seen from the start).</summary>
        public float PilotArea { get; }
        public Vec2 PilotAt { get; }

        public StarSystem(Fields f)
        {
            Id = f.String("id"); Name = f.String("name"); Star = f.String("star"); Zone = f.String("zone");
            Bodies = f.Records("bodies", b => new SystemBody(b));
            Start = Point(f, "startX", "startY");
            Stations = f.Records("stations", s => new SystemStation(s));
            Backdrop = f.Records("backdrop", b => new Backdrop(b));
            Pilots = f.Strings("pilots");
            PilotArea = f.Float("pilotArea");
            PilotAt = Point(f, "pilotX", "pilotY");
            if (Bodies.Length == 0) throw f.Bad("bodies", $"is empty");
            if (Stations.Length > 1) throw f.Bad("stations", $"has {Stations.Length}: at most one per star system");
            if (Pilots.Length > 8) throw f.Bad("pilots", $"has {Pilots.Length}: at most 8 pilots");
            if (!(PilotArea >= 10 && PilotArea <= 500)) throw f.Bad("pilotArea", $"is {PilotArea}, must be 10 to 500 cells");
            foreach (var s in Stations) Needs(f, "stations", s.Body);
            foreach (var b in Backdrop) if (b.Body != null) Needs(f, "backdrop", b.Body);
        }

        void Needs(Fields f, string field, string body)
        {
            foreach (var b in Bodies) if (b.Name == body) return;
            throw f.Bad(field, $"names the body \"{body}\", which is not in bodies");
        }

        internal static Vec2 Point(Fields f, string x, string y)
        {
            var px = f.Float(x); var py = f.Float(y);
            if (!(px >= -Far && px <= Far)) throw f.Bad(x, $"is {px}, must be within {Far} cells of the start");
            if (!(py >= -Far && py <= Far)) throw f.Bad(y, $"is {py}, must be within {Far} cells of the start");
            return new Vec2(px, py);
        }

        public IEnumerable<(string Topic, string Id)> Links()
        {
            yield return ("zones", Zone);
            foreach (var p in Pilots) yield return (Ships.Name, p);
            foreach (var b in Backdrop) yield return ("layers", b.Layer);
            foreach (var b in Backdrop) if (b.Sun != null) yield return ("sun", b.Sun);
        }

        public static Topic<StarSystem> Topic() => new Topic<StarSystem>(TopicName, f => new StarSystem(f));

        /// <summary>The system of that id, or null.</summary>
        public static StarSystem Find(DataSet data, string id)
        {
            foreach (var s in data.Get(Topic())) if (s.Id == id) return s;
            return null;
        }
    }

    /// <summary>A planet of the design's list (name, type of its model, au from the star, the look of its station when it has one).</summary>
    public sealed class SystemBody
    {
        public string Name { get; }
        public string Type { get; }
        public float Au { get; }
        public string Station { get; }

        internal SystemBody(Fields f)
        {
            Name = f.String("name"); Type = f.String("type"); Au = f.Float("au");
            Station = f.Has("station") ? f.String("station") : null;
            if (!(Au > 0 && Au < 100)) throw f.Bad("au", $"is {Au}, must be above 0 and below 100");
        }
    }

    /// <summary>A station on the play plane: its model (an id under Art/Models), where its middle is, and how many cells across it is (docs/design/11-models.md: 150).</summary>
    public sealed class SystemStation
    {
        public string Name { get; }
        public string Body { get; }
        public string Model { get; }
        public Vec2 At { get; }
        public float Cells { get; }

        internal SystemStation(Fields f)
        {
            Name = f.String("name"); Body = f.String("body"); Model = f.String("model"); At = StarSystem.Point(f, "x", "y"); Cells = f.Float("cells");
            if (Model.Length == 0) throw f.Bad("model", $"is empty");
            if (!(Cells >= 10 && Cells <= 500)) throw f.Bad("cells", $"is {Cells}, must be 10 to 500");
        }
    }

    /// <summary>A planet or sun drawn behind the play plane, not to scale: its model (a planet) or its look of data/sun.json (a sun, drawn by a shader), the layer of data/layers.json it drifts with (its parallax),
    /// where it sits when the camera looks at the start (x, y on the plane's grid), how far below the play plane (the camera is 68 cells above)
    /// and how many cells across it is drawn at that depth.</summary>
    public sealed class Backdrop
    {
        public string Id { get; }
        /// <summary>The planet of the design's list this is, or null (a sun).</summary>
        public string Body { get; }
        /// <summary>The planet's model, or null (a sun).</summary>
        public string Model { get; }
        /// <summary>A sun's look (an id of data/sun.json), or null (a planet).</summary>
        public string Sun { get; }
        public string Layer { get; }
        public Vec2 At { get; }
        public float Depth { get; }
        public float Size { get; }
        /// <summary>The colours of a planet's model are multiplied by this (#rrggbb) after <see cref="Mute"/> took that share of their colour away (0 = as made, 1 = grey): planets stay dull so ships stand out. A sun has neither.</summary>
        public string Tint { get; }
        public float Mute { get; }

        internal Backdrop(Fields f)
        {
            Id = f.String("id"); Layer = f.String("layer"); At = StarSystem.Point(f, "x", "y");
            Body = f.Has("body") ? f.String("body") : null;
            Depth = f.Float("depth"); Size = f.Float("size");
            if (!(Depth >= 20 && Depth <= 600)) throw f.Bad("depth", $"is {Depth}, must be 20 to 600 cells below the play plane");
            if (!(Size >= 1 && Size <= 400)) throw f.Bad("size", $"is {Size}, must be 1 to 400 cells across");
            if (f.Has("sun")) { Sun = f.String("sun"); return; }   // a sun: its look says how it is drawn
            Model = f.String("model"); Tint = f.String("tint"); Mute = f.Float("mute");
            if (Tint.Length != 7 || Tint[0] != '#' || !IsHex(Tint)) throw f.Bad("tint", $"is \"{Tint}\", must be #rrggbb");
            if (!(Mute >= 0 && Mute <= 1)) throw f.Bad("mute", $"is {Mute}, must be 0 to 1");
            if (Model.Length == 0) throw f.Bad("model", $"is empty");
        }

        static bool IsHex(string s)
        {
            for (int i = 1; i < s.Length; i++) if (!System.Uri.IsHexDigit(s[i])) return false;
            return true;
        }
    }
}
