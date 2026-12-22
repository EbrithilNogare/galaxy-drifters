using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>How far the player may zoom the game camera, data/camera.json (one entry, "default"). Zoom is the camera's distance from the play plane as a share of its
    /// normal distance: 1 = the camera's normal height, below 1 closer, above 1 further. The game starts at <see cref="ZoomMax"/>; the closest zoom is no fixed number but follows the
    /// flown ship (<see cref="ZoomMin"/>). The Sim never reads it; the camera does (docs/design/07-ui-controls.md → GUI).</summary>
    public sealed class CameraTuning : IEntry
    {
        public const string Default = "default";

        public string Id { get; }
        /// <summary>The furthest zoom, above 1: where the game starts.</summary>
        public float ZoomMax { get; }
        /// <summary>The share of the screen's height the flown ship's length fills at the closest zoom.</summary>
        public float Fill { get; }
        /// <summary>How many wheel notches lead from the furthest zoom to the closest (<see cref="ZoomWheel"/>).</summary>
        public float Notches { get; }
        /// <summary>Seconds until a notch's glide has done 95 % of its way.</summary>
        public float Settle { get; }
        /// <summary>The most notches taken at once, and how many more a second after that: a trackpad that reports one notch an event stays in hand.</summary>
        public float WheelBurst { get; }
        public float WheelRate { get; }

        public CameraTuning(Fields f)
        {
            Id = f.String("id"); Fill = f.Float("fill"); ZoomMax = f.Float("zoomMax");
            Notches = f.Float("notches"); Settle = f.Float("settle"); WheelBurst = f.Float("wheelBurst"); WheelRate = f.Float("wheelRate");
            if (!(Fill >= 0.3f && Fill <= 1f)) throw f.Bad("fill", $"is {Fill}, must be 0.3 to 1");
            if (!(ZoomMax >= 1f && ZoomMax <= 4f)) throw f.Bad("zoomMax", $"is {ZoomMax}, must be 1 to 4");
            if (!(Notches >= 1f && Notches <= 30f)) throw f.Bad("notches", $"is {Notches}, must be 1 to 30");
            if (!(Settle >= 0.02f && Settle <= 1f)) throw f.Bad("settle", $"is {Settle}, must be 0.02 to 1 second");
            if (!(WheelBurst >= 1f && WheelBurst <= 20f)) throw f.Bad("wheelBurst", $"is {WheelBurst}, must be 1 to 20 notches");
            if (!(WheelRate >= 1f && WheelRate <= 100f)) throw f.Bad("wheelRate", $"is {WheelRate}, must be 1 to 100 notches a second");
        }

        /// <summary>The closest zoom for a ship <paramref name="length"/> cells long drawn <paramref name="drawnHeight"/> cells above the play plane (data/heights.json player), seen
        /// by a camera with this vertical field of view (degrees) that sits <paramref name="height"/> up and <paramref name="back"/> behind its focus at zoom 1: the zoom at which the
        /// ship's length, taken square to the view, is <see cref="Fill"/> of the screen's height where the ship is. The camera is moved north by drawnHeight·back/height so the
        /// ship is on the middle of the screen (GameCamera in Core.View); the ship's depth along the view axis is then n·(zoom − drawnHeight/height), n = the
        /// normal distance √(height² + back²) (a ship drawn above the plane is nearer than the plane). Set that to length / (2·tan(fov/2)·fill) and solve for the zoom.</summary>
        public float ZoomMinFor(float length, float drawnHeight, float fov, float height, float back)
        {
            var n = (float)System.Math.Sqrt(height * height + back * back);
            var depth = length / (2f * (float)System.Math.Tan(fov * System.Math.PI / 360.0) * Fill);
            return depth / n + drawnHeight / height;
        }

        public static Topic<CameraTuning> Topic() => new Topic<CameraTuning>("camera", f => new CameraTuning(f));

        /// <summary>The "default" entry.</summary>
        public static CameraTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { "camera.json: no entry \"default\"" });
        }
    }
}
