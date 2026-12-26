using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Sol.Sim
{
    /// <summary>A star system and how the game lays it out on the play plane, one entry of data/systems.json (docs/design/03-universe-zones.md).
    /// Today Sol (the start) and the Narrows. <see cref="Bodies"/> is the design's list of planets (the design document draws it, au = real distance from
    /// the star); the rest is what the game needs: where the player starts, the stations (true size, on the plane), the background bodies
    /// (not to scale: planets and suns are pictures, layer "planets" of data/layers.json; the planets sit where they are today on their orbits: <see cref="Sky"/>), and the cast:
    /// every ship that flies in the system, with its home (<see cref="CastMember"/>).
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
        /// <summary>Bodies only the backdrop draws (decisions 2026-12-14: the Moon and the planets past Saturn): the same records as <see cref="Bodies"/>, left out of the design's list and the Map screen.</summary>
        public SystemBody[] BackdropBodies { get; }
        /// <summary>No station on purpose (a black hole, the Halo: decisions 2026-12-16): every other has one or more (a lost ship wakes at its first).</summary>
        public bool Stationless { get; }
        /// <summary>The Lode every jump into this system and every jump out of it costs (the key "toll"; 0: none). A pilot with less pays what is there (Features/Jump).</summary>
        public int Toll { get; }
        public Vec2 Start { get; }
        /// <summary>Where the star is on the play plane: the middle of the system's circle (decisions 2026-12-15: the whole system is a flat circle, its radius from <see cref="CrossSeconds"/>, <see cref="Chart.Radius"/>).</summary>
        public Vec2 Middle { get; }
        /// <summary>How long the slowest ship class of data/ships.json takes to cross the system's circle from rim to rim at its top speed (decisions 2026-12-15: the Max Transporter, 120 s): the size of the system.</summary>
        public float CrossSeconds { get; }
        /// <summary>The Map's chart of the system draws the outermost orbit at this share of the radius (<see cref="Chart"/>).</summary>
        public float OrbitsTo { get; }
        /// <summary>The stations in data order (the Kilns have two side by side); the first is the system's home: the respawn point, the belt's middle and the Map chart's frame.</summary>
        public SystemStation[] Stations { get; }
        public Backdrop[] Backdrop { get; }
        /// <summary>The black hole in the middle of the circle (the key "hole"), or null: the system leads to another galaxy.</summary>
        public BlackHole Hole { get; }
        /// <summary>Things that only stand in this system and are drawn on the play plane (the key "landmarks", none when absent).</summary>
        public Landmark[] Landmarks { get; }
        /// <summary>The places the cast lives round (sectors, the belt, dens): a circle each, named.</summary>
        public Home[] Homes { get; }
        /// <summary>Everybody who flies in the system (decisions 2026-12-18, a living system): one entry per ship, the same class twice is two ships; each has a kind and a home.</summary>
        public CastMember[] Cast { get; }
        /// <summary>Lone enemies the game places at seeded spots (the key "encounters", none when absent).</summary>
        public Encounter[] Encounters { get; }
        /// <summary>How far from the station (cells) traffic appears and vanishes: beyond what the camera sees.</summary>
        public float TrafficFrom { get; }
        /// <summary>How the backdrop squeezes the distances: a planet <c>d</c> au from the station's planet is drawn <see cref="SkyReach"/> × <c>d^Squeeze</c> cells from that planet's picture, as the screen shows it (0 to 1; 1: true to scale).</summary>
        public float Squeeze { get; }
        /// <summary>How far from the station's planet (cells, as seen on the screen) a planet 1 au away is drawn.</summary>
        public float SkyReach { get; }

        public StarSystem(Fields f)
        {
            Id = f.String("id"); Name = f.String("name"); Star = f.String("star"); Zone = f.String("zone");
            Bodies = f.Records("bodies", b => new SystemBody(b));
            BackdropBodies = f.Has("backdropBodies") ? f.Records("backdropBodies", b => new SystemBody(b)) : new SystemBody[0];
            Start = Point(f, "startX", "startY");
            Middle = Point(f, "starX", "starY");
            CrossSeconds = f.Float("crossSeconds"); OrbitsTo = f.Float("orbitsTo");
            if (!(CrossSeconds >= 20 && CrossSeconds <= 1200)) throw f.Bad("crossSeconds", $"is {CrossSeconds}, must be 20 to 1200 seconds");
            if (!(OrbitsTo >= 0.3f && OrbitsTo <= 1f)) throw f.Bad("orbitsTo", $"is {OrbitsTo}, must be 0.3 to 1 of the radius");
            Stations = f.Records("stations", s => new SystemStation(s));
            Stationless = f.Has("stationless") && f.Bool("stationless");
            Backdrop = f.Records("backdrop", b => new Backdrop(b));
            Hole = f.Has("hole") ? f.Object("hole", h => new BlackHole(h)) : null;
            if (f.Has("toll"))
            {
                Toll = f.Int("toll");
                if (Toll < 1 || Toll > 100000) throw f.Bad("toll", $"is {Toll}, must be 1 to 100000 Lode (leave it out for none)");
                if (Hole != null) throw f.Bad("toll", $"is set in a system with a black hole: a toll is asked at the arcs only");
            }
            Landmarks = f.Has("landmarks") ? f.Records("landmarks", l => new Landmark(l)) : new Landmark[0];
            Homes = f.Records("homes", h => new Home(h));
            Cast = f.Records("cast", c => new CastMember(c));
            Encounters = f.Has("encounters") ? f.Records("encounters", c => new Encounter(c)) : new Encounter[0];
            TrafficFrom = f.Has("trafficFrom") ? f.Float("trafficFrom") : 0f;
            Squeeze = f.Has("squeeze") ? f.Float("squeeze") : 0.5f;
            SkyReach = f.Has("skyReach") ? f.Float("skyReach") : 30f;
            if (!(SkyReach >= 1 && SkyReach <= 500)) throw f.Bad("skyReach", $"is {SkyReach}, must be 1 to 500 cells");
            if (Bodies.Length == 0) throw f.Bad("bodies", $"is empty");
            for (int i = 0; i < Stations.Length; i++)
                for (int j = 0; j < i; j++)
                {
                    if (Stations[i].Name == Stations[j].Name) throw f.Bad("stations", $"names \"{Stations[i].Name}\" twice: a station's name says which shop and which dock it is");
                    if ((Stations[i].At - Stations[j].At).Length < (Stations[i].Cells + Stations[j].Cells) / 2f) throw f.Bad("stations", $"\"{Stations[i].Name}\" and \"{Stations[j].Name}\" overlap: their dock circles must be apart");
                }
            if (Stations.Length == 0 && !Stationless) throw f.Bad("stations", $"is empty: every system has a station unless it says \"stationless\": true (black holes and the Halo)");
            if (Stations.Length > 0 && Stationless) throw f.Bad("stationless", $"is true, but the system has a station");
            if (Stationless && TrafficCount > 0) throw f.Bad("cast", $"has traffic, which docks at a station, in a stationless system");
            foreach (var s in Stations) if (Array.Find(Bodies, b => b.Name == s.Body) == null) throw f.Bad("stations", $"names the body \"{s.Body}\", which is not in bodies");
            CastMember.Check(f, this);
            if (TrafficCount > 0 && !(TrafficFrom >= 100 && TrafficFrom <= 2000)) throw f.Bad("trafficFrom", $"is {TrafficFrom}, must be 100 to 2000 cells");
            if (!(Squeeze > 0 && Squeeze <= 1)) throw f.Bad("squeeze", $"is {Squeeze}, must be above 0 and at most 1");
            foreach (var b in Bodies) if (b.Around != null) Needs(f, "bodies", b.Around);
            foreach (var b in BackdropBodies) if (b.Around != null) Needs(f, "backdropBodies", b.Around);
            foreach (var b in Backdrop) if (b.Orbits && (b.Body == null || IsHome(b.Body))) throw f.Bad("backdrop", $"{b.Id} has no x and y, so it is placed on its orbit: it must name a body that is not the station's");
            if (Array.Exists(Backdrop, b => b.Orbits) && (!Array.Exists(Backdrop, b => b.Sun != null && !b.Orbits) || !Array.Exists(Backdrop, b => b.Body != null && IsHome(b.Body) && !b.Orbits)))
                throw f.Bad("backdrop", $"places planets on their orbits, so it needs a sun and the station's planet at fixed points (the frame of the picture)");
            foreach (var b in Backdrop) if (b.Body != null) Needs(f, "backdrop", b.Body);
        }

        /// <summary>The cast and then the lone enemies of the encounters (each its own member, its home made when the game starts: <see cref="Pilots"/>).</summary>
        public CastMember[] AllCast()
        {
            var all = new CastMember[Cast.Length + LoneCount];
            Array.Copy(Cast, all, Cast.Length);
            var n = Cast.Length;
            foreach (var e in Encounters)
                for (int k = 0; k < e.Count; k++) all[n] = new CastMember(e.Class, e.Foe, n++ - Cast.Length);
            return all;
        }

        /// <summary>How many lone enemies the encounters make in all.</summary>
        public int LoneCount { get { var n = 0; foreach (var e in Encounters) n += e.Count; return n; } }

        /// <summary>How many of the cast are traffic.</summary>
        public int TrafficCount { get { var n = 0; foreach (var c in Cast) if (c.Kind == CastKind.Traffic) n++; return n; } }

        /// <summary>The home of that id, or null.</summary>
        public Home HomeNamed(string id) => Array.Find(Homes, h => h.Id == id);

        /// <summary>Whether the body is the one a station of this system circles (Earth): the frame the backdrop follows.</summary>
        public bool IsHome(string body) => Array.Exists(Stations, s => s.Body == body);

        /// <summary>The body of that name, or null.</summary>
        public SystemBody BodyNamed(string name) => Array.Find(Bodies, b => b.Name == name) ?? Array.Find(BackdropBodies, b => b.Name == name);

        void Needs(Fields f, string field, string body)
        {
            if (BodyNamed(body) != null) return;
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
            if (Hole != null) yield return (TopicName, Hole.To);
            if (Hole?.On != null) { yield return (TopicName, Hole.On.To); yield return ("technologies", Hole.On.Technology); }
            foreach (var c in Cast) yield return (Ships.Name, c.Class);
            foreach (var e in Encounters) yield return (Ships.Name, e.Class);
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

    /// <summary>A planet of the design's list (name, type of its model, au from the star, the look of its station when it has one) and its orbit (decisions 2026-12-14): the days of one turn, its eccentricity and longitude of perihelion
    /// and its mean longitude at J2000 (degrees; the real elements for Sol's planets. A body without them gets its period by Kepler's third law and a start angle from its name: made up, the same every time).
    /// A body that circles another (<see cref="Around"/>: the Moon) has its angle round that body, and its <see cref="Au"/> is its distance from it.</summary>
    public sealed class SystemBody
    {
        public string Name { get; }
        public string Type { get; }
        public float Au { get; }
        public string Station { get; }
        /// <summary>Days of one turn round what it circles.</summary>
        public double Period { get; }
        /// <summary>Its mean longitude at J2000 (2000-01-01 12:00 UT), degrees.</summary>
        public double L0 { get; }
        /// <summary>The body it circles, or null (the star).</summary>
        public string Around { get; }
        /// <summary>The orbit's eccentricity (0: a circle) and its longitude of perihelion (degrees): with them <see cref="Sky"/> solves Kepler's equation for where the body really is.</summary>
        public double E { get; }
        public double Peri { get; }

        internal SystemBody(Fields f)
        {
            Name = f.String("name"); Type = f.String("type"); Au = f.Float("au");
            Station = f.Has("station") ? f.String("station") : null;
            Around = f.Has("around") ? f.String("around") : null;
            Period = f.Has("period") ? f.Float("period") : 365.256 * Math.Pow(Au, 1.5);
            L0 = f.Has("l0") ? f.Float("l0") : SimHash.Text(0, Name) % 360;
            if (!(Period >= 1 && Period <= 1e6)) throw f.Bad("period", $"is {Period}, must be 1 to 1000000 days");
            if (!(L0 >= 0 && L0 < 360)) throw f.Bad("l0", $"is {L0}, must be 0 to 360 degrees");
            E = f.Has("e") ? f.Float("e") : 0.0;
            Peri = f.Has("peri") ? f.Float("peri") : 0.0;
            if (!(E >= 0 && E <= 0.9)) throw f.Bad("e", $"is {E}, must be 0 to 0.9");
            if (!(Peri >= 0 && Peri < 360)) throw f.Bad("peri", $"is {Peri}, must be 0 to 360 degrees");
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
        /// <summary>The race that trades here only with who speaks its language (an id of data/books.json), or null.</summary>
        public string Race { get; }

        /// <summary>The technology that opens it (an id of data/technologies.json: a mission gives it), or null: open.</summary>
        public string Opens { get; }

        internal SystemStation(Fields f)
        {
            Name = f.String("name"); Body = f.String("body"); Model = f.String("model"); At = StarSystem.Point(f, "x", "y"); Cells = f.Float("cells"); Race = f.Has("race") ? f.String("race") : null;
            if (f.Has("opens")) { Opens = f.String("opens"); if (Opens.Length == 0 || Race == null) throw f.Bad("opens", $"is \"{Opens}\": must be a technology, on a station of a race"); }
            if (Race == "") throw f.Bad("race", $"is empty: leave it out for a human station");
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
        /// <summary>No x and y in the data: it is drawn where its body is today on its orbit (<see cref="Sky"/>), worked out once when the world is first drawn.</summary>
        public bool Orbits { get; }
        /// <summary>For a body that circles a planet (the Moon): how far from that planet's picture it is drawn (cells); 0 otherwise.</summary>
        public float Reach { get; }
        public float Depth { get; }
        public float Size { get; }
        /// <summary>The colours of a planet's model are multiplied by this (#rrggbb) after <see cref="Mute"/> took that share of their colour away (0 = as made, 1 = grey): planets stay dull so ships stand out. A sun has neither.</summary>
        public string Tint { get; }
        public float Mute { get; }
        /// <summary>Optional: how a wreck in the sky lies, degrees: turned on the plane, and heeled over to one side (0: as the model stands).</summary>
        public float Turn { get; }
        public float Tilt { get; }

        internal Backdrop(Fields f)
        {
            Id = f.String("id"); Layer = f.String("layer");
            Orbits = !f.Has("x") && !f.Has("y");
            At = Orbits ? Vec2.Zero : StarSystem.Point(f, "x", "y");
            Reach = f.Has("reach") ? f.Float("reach") : 0f;
            if (!(Reach >= 0 && Reach <= 200)) throw f.Bad("reach", $"is {Reach}, must be 0 to 200 cells");
            Body = f.Has("body") ? f.String("body") : null;
            Depth = f.Float("depth"); Size = f.Float("size");
            if (!(Depth >= 5 && Depth <= 600)) throw f.Bad("depth", $"is {Depth}, must be 5 to 600 cells below the play plane");
            if (!(Size >= 1 && Size <= 400)) throw f.Bad("size", $"is {Size}, must be 1 to 400 cells across");
            if (f.Has("sun")) { Sun = f.String("sun"); return; }   // a sun: its look says how it is drawn
            Model = f.String("model"); Tint = f.String("tint"); Mute = f.Float("mute");
            Turn = f.Has("turn") ? f.Float("turn") : 0f; Tilt = f.Has("tilt") ? f.Float("tilt") : 0f;
            if (!(Turn >= 0f && Turn <= 360f)) throw f.Bad("turn", $"is {Turn}, must be 0 to 360");
            if (!(Tilt >= 0f && Tilt <= 90f)) throw f.Bad("tilt", $"is {Tilt}, must be 0 to 90");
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
