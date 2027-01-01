using GD.Data;

namespace GD.Features.Fit.Sim
{
    /// <summary>The numbers of fitting, data/fit.json (one entry, "default"; design/gdd-data.js → shipRules): the built-in power is
    /// <see cref="PowerBase"/> + <see cref="PowerPerSlot"/> for every engine and laser slot, the built-in battery <see cref="Energy"/>, and with an empty battery modules never run slower than <see cref="MinPower"/>.
    /// <see cref="ViewAngle"/> is only for the Fit screen's 3D camera (its View reads it).</summary>
    public sealed class FitTuning : IEntry
    {
        public const string Default = "default";

        public string Id { get; }
        public float PowerBase { get; }
        public float PowerPerSlot { get; }
        public float Energy { get; }
        public float MinPower { get; }
        /// <summary>With an empty battery in a fight the shield recharges at this share, whatever the generators still make: the guns and engines take it first.</summary>
        public float EmptyShield { get; }
        /// <summary>How high the Fit screen's camera looks from, in degrees above the horizon (90 = straight down; 80 = nearly top-down, the ship's shape still reads).</summary>
        public float ViewAngle { get; }
        /// <summary>What Fit's picture leaves of the ship's own light and colour where the player cannot put anything (0 to 1).</summary>
        public float RestLight { get; }
        public float RestColour { get; }

        public FitTuning(Fields f)
        {
            Id = f.String("id"); PowerBase = f.Float("powerBase"); PowerPerSlot = f.Float("powerPerSlot"); Energy = f.Float("energy"); MinPower = f.Float("minPower"); EmptyShield = f.Float("emptyShield"); ViewAngle = f.Float("viewAngle"); RestLight = f.Float("restLight"); RestColour = f.Float("restColour");
            if (!(PowerBase >= 0 && PowerBase <= 50)) throw f.Bad("powerBase", $"is {PowerBase}, must be 0 to 50");
            if (!(PowerPerSlot >= 0 && PowerPerSlot <= 50)) throw f.Bad("powerPerSlot", $"is {PowerPerSlot}, must be 0 to 50");
            if (!(Energy >= 0 && Energy <= 1000)) throw f.Bad("energy", $"is {Energy}, must be 0 to 1000");
            if (!(EmptyShield >= 0 && EmptyShield <= 1)) throw f.Bad("emptyShield", $"is {EmptyShield}, must be 0 to 1");
            if (!(MinPower > 0 && MinPower <= 1)) throw f.Bad("minPower", $"is {MinPower}, must be above 0 and at most 1");
            if (!(RestLight > 0 && RestLight <= 1)) throw f.Bad("restLight", $"is {RestLight}, must be above 0 and at most 1");
            if (!(RestColour >= 0 && RestColour <= 1)) throw f.Bad("restColour", $"is {RestColour}, must be 0 to 1");
            if (!(ViewAngle >= 30 && ViewAngle <= 90)) throw f.Bad("viewAngle", $"is {ViewAngle}, must be 30 to 90 degrees above the horizon");
        }

        public static Topic<FitTuning> Topic() => new Topic<FitTuning>("fit", f => new FitTuning(f));
    }
}
