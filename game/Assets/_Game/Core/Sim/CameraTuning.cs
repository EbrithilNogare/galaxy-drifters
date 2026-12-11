using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>How far the player may zoom the game camera, data/camera.json (one entry, "default"). Zoom is the camera's distance from the play plane as a share of its
    /// normal distance: 1 = how the game starts, below 1 closer, above 1 further. The Sim never reads it; the camera does (docs/design/07-ui-controls.md → GUI).</summary>
    public sealed class CameraTuning : IEntry
    {
        public const string Default = "default";

        public string Id { get; }
        /// <summary>Closest and furthest zoom, around 1.</summary>
        public float ZoomMin { get; }
        public float ZoomMax { get; }
        /// <summary>How much one wheel notch changes the zoom: the factor is e to this power (0.12: 12% per notch).</summary>
        public float WheelStep { get; }

        public CameraTuning(Fields f)
        {
            Id = f.String("id"); ZoomMin = f.Float("zoomMin"); ZoomMax = f.Float("zoomMax"); WheelStep = f.Float("wheelStep");
            if (!(ZoomMin >= 0.2f && ZoomMin <= 1f)) throw f.Bad("zoomMin", $"is {ZoomMin}, must be 0.2 to 1");
            if (!(ZoomMax >= 1f && ZoomMax <= 4f)) throw f.Bad("zoomMax", $"is {ZoomMax}, must be 1 to 4");
            if (!(WheelStep > 0f && WheelStep <= 1f)) throw f.Bad("wheelStep", $"is {WheelStep}, must be above 0 and at most 1");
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
