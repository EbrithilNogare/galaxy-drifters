using GD.Data;

namespace GD.Features.Lab.Sim
{
    /// <summary>How the Lab screen looks at the lab, data/labview.json (one entry, "default"): the screen opens on the whole ship, as the Fit screen does, and zooms in <see cref="ZoomSeconds"/> seconds onto the lab while the camera
    /// tilts from straight down to <see cref="Tilt"/> degrees from vertical (at most <see cref="MostTilt"/>); the lab then fills <see cref="Fill"/> of the picture. <see cref="LabCells"/> is the size of the lab room across, along and high
    /// in the model's own unit (a cell; art/specs/lab.md: 16 x 9 m = 2.2 x 1.24 cells, the machines up to 4 m = 0.6), which the lab anchor's scale multiplies on a ship. The View reads it; no rule of the Sim does.</summary>
    public sealed class LabLook : IEntry
    {
        public const string Default = "default";
        public const int MostTilt = 60;

        public string Id { get; }
        public float ZoomSeconds { get; }
        public float Tilt { get; }
        public float Fill { get; }
        public float[] LabCells { get; }

        public LabLook(Fields f)
        {
            Id = f.String("id"); ZoomSeconds = f.Float("zoomSeconds"); Tilt = f.Float("tilt"); Fill = f.Float("fill"); LabCells = f.Floats("labCells");
            if (!(ZoomSeconds >= 0f && ZoomSeconds <= 5f)) throw f.Bad("zoomSeconds", $"is {ZoomSeconds}, must be 0 to 5");
            if (!(Tilt >= 0f && Tilt <= MostTilt)) throw f.Bad("tilt", $"is {Tilt}, must be 0 to {MostTilt} degrees");
            if (!(Fill >= 0.2f && Fill <= 1f)) throw f.Bad("fill", $"is {Fill}, must be 0.2 to 1");
            if (LabCells.Length != 3 || !(LabCells[0] > 0f && LabCells[1] > 0f && LabCells[2] > 0f && LabCells[0] <= 10f && LabCells[1] <= 10f && LabCells[2] <= 10f)) throw f.Bad("labCells", $"must be three numbers above 0 and at most 10 (across, along, high)");
        }

        public static Topic<LabLook> Topic() => new Topic<LabLook>("labview", f => new LabLook(f));

        public static LabLook Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { "labview.json: no entry \"default\"" });
        }
    }
}
