using System;
using GD.Data;

namespace GD.Features.Intro.Sim
{
    /// <summary>One shot of data/intro.json: its line, how long it stays, what stands where and moves how, the camera's move. Places are in cells: x across, y up, z away from a viewer standing at minus z
    /// (the game's world axes). A time is in seconds from the start of the shot. A thing with no <c>to</c> stands; one with no <c>move</c> moves over the whole shot.</summary>
    public sealed class FilmShot : IEntry
    {
        public const string File = "intro";
        /// <summary>The longest line: it must stand on a phone in two rows at most.</summary>
        public const int MaxLine = 64;
        public const float MaxSeconds = 8f, MaxPlace = 500f;

        public string Id { get; }
        /// <summary>The subtitle: one sentence.</summary>
        public string Line { get; }
        public float Seconds { get; }
        public FilmCamera Camera { get; }
        public FilmLight[] Lights { get; }
        public FilmThing[] Things { get; }
        public FilmBeam[] Beams { get; }
        public FilmBlast[] Blasts { get; }
        /// <summary>A rubber stamp over the picture at <see cref="StampAt"/>; null: none.</summary>
        public string Stamp { get; }
        public float StampAt { get; }

        public static Topic<FilmShot> Topic() => new Topic<FilmShot>(File, f => new FilmShot(f));

        public FilmShot(Fields f)
        {
            Id = f.String("id");
            f.Skip("shows");   // what the shot shows, in words: for the design pages (design/story-data.js), not the game
            Line = f.String("line");
            if (Line.Length < 1 || Line.Length > MaxLine) throw f.Bad("line", $"is {Line.Length} characters, 1 to {MaxLine}");
            Seconds = Check.Number(f, "seconds", 1f, MaxSeconds);
            Camera = f.Object("camera", c => new FilmCamera(c));
            Lights = f.Has("lights") ? f.Records("lights", l => new FilmLight(l)) : Array.Empty<FilmLight>();
            Things = f.Records("things", t => new FilmThing(t));
            if (Things.Length == 0) throw f.Bad("things", $"is empty: a shot shows something");
            Beams = f.Has("beams") ? f.Records("beams", b => new FilmBeam(b)) : Array.Empty<FilmBeam>();
            Blasts = f.Has("blasts") ? f.Records("blasts", b => new FilmBlast(b)) : Array.Empty<FilmBlast>();
            Stamp = f.Has("stamp") ? f.String("stamp") : null;
            if (Stamp != null && (Stamp.Length < 1 || Stamp.Length > 16)) throw f.Bad("stamp", $"is {Stamp.Length} characters, 1 to 16");
            StampAt = Stamp != null ? Check.Number(f, "stampAt", 0f, MaxSeconds) : 0f;
        }
    }

    /// <summary>The camera's move: from where to where it stands, what it looks at at each end, its field of view (degrees, up and down, on a 16:9 picture).</summary>
    public sealed class FilmCamera
    {
        public float[] From { get; }
        public float[] To { get; }
        public float[] LookFrom { get; }
        public float[] LookTo { get; }
        public float Fov { get; }

        public FilmCamera(Fields f)
        {
            From = Check.Place(f, "from"); To = Check.Place(f, "to");
            LookFrom = Check.Place(f, "lookFrom"); LookTo = Check.Place(f, "lookTo");
            Fov = Check.Number(f, "fov", 10f, 90f);
        }
    }

    /// <summary>A lamp of the shot: a point light (the sun of data/light.json lights every shot too).</summary>
    public sealed class FilmLight
    {
        public float[] At { get; }
        public string Color { get; }
        public float Intensity { get; }
        public float Range { get; }

        public FilmLight(Fields f)
        {
            At = Check.Place(f, "at");
            Color = Check.Colour(f, "color");
            Intensity = Check.Number(f, "intensity", 0.1f, 500f);
            Range = Check.Number(f, "range", 0.5f, 200f);
        }
    }

    /// <summary>A thing on the stage: a game model (the file name under Art/Models without .glb) or a prop (<see cref="IntroFeature.Props"/>).</summary>
    public sealed class FilmThing
    {
        public string Model { get; }
        public float[] At { get; }
        /// <summary>Where it moves to (null: it stands).</summary>
        public float[] To { get; }
        /// <summary>When it moves: start and end (null: the whole shot).</summary>
        public float[] Move { get; }
        /// <summary>The turn about the up axis, degrees: at 0 a ship's nose points at minus z (the viewer's side).</summary>
        public float Yaw { get; }
        public float YawTo { get; }
        /// <summary>How far it leans over, in degrees (180: upside down).</summary>
        public float Tilt { get; }
        /// <summary>When it turns: start and end (null: the whole shot).</summary>
        public float[] Turn { get; }
        /// <summary>Degrees a second it goes on turning.</summary>
        public float Spin { get; }
        /// <summary>The longest side of it in cells (0: as built).</summary>
        public float Size { get; }
        /// <summary>True: <see cref="At"/> is where the model's own origin goes (a ship's grid, a station's dock); false: where the middle of its box goes.</summary>
        public bool Origin { get; }
        /// <summary>A ship cut open: its decks, not its hull.</summary>
        public bool Inside { get; }
        /// <summary>How hard its engines burn, 0 to 1, from <see cref="ThrustAt"/>.</summary>
        public float Thrust { get; }
        public float ThrustAt { get; }
        /// <summary>A gun model on its laser slot (null: none).</summary>
        public string Gun { get; }
        /// <summary>A colour its own are multiplied by (null: as built): the dark hulls of the raiders.</summary>
        public string Tint { get; }
        /// <summary>When it is on the stage: from and until (null: always).</summary>
        public float[] Shown { get; }
        /// <summary>How many copies go the same way, one after another (a stream of ore).</summary>
        public int Count { get; }
        /// <summary>Seconds between the copies.</summary>
        public float Stagger { get; }
        /// <summary>How far the copies start apart, cells.</summary>
        public float Scatter { get; }

        public FilmThing(Fields f)
        {
            Model = f.String("model");
            if (Model.Length < 1 || Model.Length > 40) throw f.Bad("model", $"is {Model.Length} characters, 1 to 40");
            if (Model.StartsWith(IntroFeature.PropPrefix, StringComparison.Ordinal) && Array.IndexOf(IntroFeature.Props.Split(' '), Model) < 0)
                throw f.Bad("model", $"is \"{Model}\": the props are {IntroFeature.Props}");
            At = Check.Place(f, "at");
            To = f.Has("to") ? Check.Place(f, "to") : null;
            Move = f.Has("move") ? Check.Span(f, "move") : null;
            Yaw = f.Has("yaw") ? Check.Number(f, "yaw", 0f, 360f) : 0f;
            Tilt = f.Has("tilt") ? Check.Number(f, "tilt", 0f, 360f) : 0f;
            YawTo = f.Has("yawTo") ? Check.Number(f, "yawTo", 0f, 360f) : Yaw;
            Turn = f.Has("turn") ? Check.Span(f, "turn") : null;
            Spin = f.Has("spin") ? Check.Number(f, "spin", 0f, 360f) : 0f;
            Size = f.Has("size") ? Check.Number(f, "size", 0.05f, 400f) : 0f;
            if (f.Has("pin"))
            {
                var pin = f.String("pin");
                if (pin != "origin" && pin != "centre") throw f.Bad("pin", $"is \"{pin}\": origin or centre");
                Origin = pin == "origin";
            }
            if (f.Has("side"))
            {
                var side = f.String("side");
                if (side != "inside") throw f.Bad("side", $"is \"{side}\": inside, or leave it out");
                Inside = true;
            }
            Thrust = f.Has("thrust") ? Check.Number(f, "thrust", 0f, 1f) : 0f;
            ThrustAt = f.Has("thrustAt") ? Check.Number(f, "thrustAt", 0f, FilmShot.MaxSeconds) : 0f;
            Gun = f.Has("gun") ? f.String("gun") : null;
            if (Gun != null && (Gun.Length < 1 || Gun.Length > 40)) throw f.Bad("gun", $"is {Gun.Length} characters, 1 to 40");
            Tint = f.Has("tint") ? Check.Colour(f, "tint") : null;
            Shown = f.Has("shown") ? Check.Span(f, "shown") : null;
            Count = f.Has("count") ? f.Int("count") : 1;
            if (Count < 1 || Count > 40) throw f.Bad("count", $"is {Count}, 1 to 40");
            Stagger = f.Has("stagger") ? Check.Number(f, "stagger", 0f, 4f) : 0f;
            Scatter = f.Has("scatter") ? Check.Number(f, "scatter", 0f, 20f) : 0f;
        }
    }

    /// <summary>A laser beam from a ship's gun to a point, while <see cref="Shown"/>.</summary>
    public sealed class FilmBeam
    {
        /// <summary>The model name of the thing that fires (the first of that name in the shot).</summary>
        public string Gun { get; }
        public float[] To { get; }
        public float[] Shown { get; }
        public string Color { get; }

        public FilmBeam(Fields f)
        {
            Gun = f.String("gun");
            if (Gun.Length < 1 || Gun.Length > 40) throw f.Bad("gun", $"is {Gun.Length} characters, 1 to 40");
            To = Check.Place(f, "to");
            Shown = Check.Span(f, "shown");
            Color = Check.Colour(f, "color");
        }
    }

    /// <summary>Sparks, a ring and a flash at a point: a hit, or a small one where a module clicks in.</summary>
    public sealed class FilmBlast
    {
        public float[] At { get; }
        public float Time { get; }
        public float Size { get; }
        public string Color { get; }

        public FilmBlast(Fields f)
        {
            At = Check.Place(f, "at");
            Time = Check.Number(f, "time", 0f, FilmShot.MaxSeconds);
            Size = Check.Number(f, "size", 0.1f, 20f);
            Color = Check.Colour(f, "color");
        }
    }

    /// <summary>The ranges every number of the file must be in (docs/architecture.md → Data).</summary>
    static class Check
    {
        public static float Number(Fields f, string name, float least, float most)
        {
            var v = f.Float(name);
            if (!(v >= least && v <= most)) throw f.Bad(name, $"is {v}, {least} to {most}");
            return v;
        }

        public static float[] Place(Fields f, string name)
        {
            var v = f.Floats(name);
            if (v.Length != 3) throw f.Bad(name, $"has {v.Length} numbers, a place is x, y, z");
            foreach (var n in v)
                if (!(n >= -FilmShot.MaxPlace && n <= FilmShot.MaxPlace)) throw f.Bad(name, $"has {n}, {-FilmShot.MaxPlace} to {FilmShot.MaxPlace}");
            return v;
        }

        public static float[] Span(Fields f, string name)
        {
            var v = f.Floats(name);
            if (v.Length != 2 || !(v[0] >= 0f && v[1] > v[0] && v[1] <= FilmShot.MaxSeconds)) throw f.Bad(name, $"must be two seconds, a start and a later end, 0 to {FilmShot.MaxSeconds}");
            return v;
        }

        public static string Colour(Fields f, string name)
        {
            var v = f.String(name);
            var ok = v.Length == 7 && v[0] == '#';
            for (var i = 1; ok && i < 7; i++) ok = Uri.IsHexDigit(v[i]);
            if (!ok) throw f.Bad(name, $"is \"{v}\", a colour is #rrggbb");
            return v;
        }
    }
}
