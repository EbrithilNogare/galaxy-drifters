using GD.Data;

namespace GD.Features.Lab.Sim
{
    /// <summary>How the Lab screen looks at its room (the model lab.glb, art/specs/lab.md), data/labview.json (one entry, "default"): a perspective camera from the south (the room's open side), <see cref="Tilt"/> degrees from
    /// straight down (at most <see cref="MostTilt"/>), <see cref="Fov"/> degrees of vertical field of view, framed so the room fills the picture except <see cref="Top"/> of its height at the top (the dark band where the plates hang),
    /// <see cref="Bottom"/> at the bottom and <see cref="Side"/> of its width on each side (below 0: the room runs that far off the picture). <see cref="SlotMetres"/> is how far apart two collector slots are in the model (art/specs/lab.md), so the View knows a
    /// metre of it. The game tints the white liquids and lamps with each gas's colour: the liquid's glow (<see cref="LiquidGlow"/>) and lit colour (<see cref="LiquidBase"/>) at most that share of it, so the grade's tone mapping keeps
    /// helium yellow and neon orange; the lamps' glow (<see cref="LampGlow"/>). The View reads it; no rule of the Sim does.</summary>
    public sealed class LabLook : IEntry
    {
        public const string Default = "default";
        public const int MostTilt = 60;

        public string Id { get; }
        public float Tilt { get; }
        public float Fov { get; }
        public float Top { get; }
        public float Bottom { get; }
        public float Side { get; }
        public float SlotMetres { get; }
        public float LiquidGlow { get; }
        public float LiquidBase { get; }
        public float LampGlow { get; }

        public LabLook(Fields f)
        {
            Id = f.String("id"); Tilt = f.Float("tilt"); Fov = f.Float("fov"); Top = f.Float("top"); Bottom = f.Float("bottom"); Side = f.Float("side");
            SlotMetres = f.Float("slotMetres"); LiquidGlow = f.Float("liquidGlow"); LiquidBase = f.Float("liquidBase"); LampGlow = f.Float("lampGlow");
            if (!(SlotMetres > 0f && SlotMetres <= 20f)) throw f.Bad("slotMetres", $"is {SlotMetres}, must be above 0 and at most 20");
            foreach (var (name, v) in new[] { ("liquidGlow", LiquidGlow), ("liquidBase", LiquidBase), ("lampGlow", LampGlow) })
                if (!(v >= 0f && v <= 4f)) throw f.Bad(name, $"is {v}, must be 0 to 4");
            if (!(Tilt >= 0f && Tilt <= MostTilt)) throw f.Bad("tilt", $"is {Tilt}, must be 0 to {MostTilt} degrees");
            if (!(Fov >= 10f && Fov <= 90f)) throw f.Bad("fov", $"is {Fov}, must be 10 to 90 degrees");
            if (!(Top >= 0f && Top <= 0.5f)) throw f.Bad("top", $"is {Top}, must be 0 to 0.5");
            if (!(Bottom >= -0.5f && Bottom <= 0.3f)) throw f.Bad("bottom", $"is {Bottom}, must be -0.5 to 0.3");
            if (!(Side >= -0.5f && Side <= 0.3f)) throw f.Bad("side", $"is {Side}, must be -0.5 to 0.3");
        }

        public static Topic<LabLook> Topic() => new Topic<LabLook>("labview", f => new LabLook(f));

        public static LabLook Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { "labview.json: no entry \"default\"" });
        }
    }
}
