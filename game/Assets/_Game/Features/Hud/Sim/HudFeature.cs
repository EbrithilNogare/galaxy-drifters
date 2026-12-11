using GD.Data;

namespace GD.Features.Hud.Sim
{
    /// <summary>The HUD feature (task hud + zoom; docs/design/07-ui-controls.md → GUI): the in-flight GUI, drawn by its View only. It has no rules, so its Sim folder holds only the
    /// data it reads, data/hud.json. Its line in App/Sim/FeatureList.cs is <see cref="Topics"/>; its View is HudView. Other features put their numbers on it through
    /// Core's <c>HudSlots</c>, so removing any of them just removes its part of the HUD.</summary>
    public static class HudFeature
    {
        public static Topic[] Topics() => new Topic[] { HudTuning.Topic() };
    }

    /// <summary>The HUD's numbers, data/hud.json (one entry, "default").</summary>
    public sealed class HudTuning : IEntry
    {
        public const string Default = "default";

        public string Id { get; }
        /// <summary>How far from the ship the map reaches, in cells (the map's edge is this far from its middle).</summary>
        public float MapRange { get; }
        /// <summary>A button a phone's finger taps is at least this high, in art pixels (docs/decisions.md 2026-12-11).</summary>
        public int PhoneTapMin { get; }

        public HudTuning(Fields f)
        {
            Id = f.String("id"); MapRange = f.Float("mapRange"); PhoneTapMin = f.Int("phoneTapMin");
            if (!(MapRange >= 20 && MapRange <= 5000)) throw f.Bad("mapRange", $"is {MapRange}, must be 20 to 5000 cells");
            if (PhoneTapMin < 24 || PhoneTapMin > 120) throw f.Bad("phoneTapMin", $"is {PhoneTapMin}, must be 24 to 120 art pixels");
        }

        public static Topic<HudTuning> Topic() => new Topic<HudTuning>("hud", f => new HudTuning(f));

        /// <summary>The "default" entry.</summary>
        public static HudTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { "hud.json: no entry \"default\"" });
        }
    }
}
