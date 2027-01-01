using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Combat.Sim
{
    /// <summary>The counted shots of a foe (the key "salvo" of data/foes.json; docs/design/04-combat-death.md → The Count): every <see cref="Every"/> seconds of a fight <see cref="Count"/> circles lie down, <see cref="Gap"/> seconds apart:
    /// the first where its target is, the others where it will be if it flies on as it does. Each bursts <see cref="Fuse"/> seconds later and hits a ship within <see cref="Near"/> of its middle. Together they carry what
    /// <see cref="Steady"/> takes from the foe's beam, so a ship that stands loses what the foe's dps says, one that flies straight on is hit by all but the first, and one that keeps turning by none.</summary>
    public sealed class Salvo
    {
        /// <summary>The most circles one foe has out at once (<see cref="Fighter"/> holds that many places).</summary>
        public const int Places = 3;
        public readonly float Every, Gap, Fuse, Near, Steady, Most;
        public readonly int Count;
        internal readonly int EveryTicks, GapTicks, FuseTicks, First;

        public Salvo(Fields f)
        {
            Every = f.Float("every"); Count = f.Int("count"); Gap = f.Float("gap"); Fuse = f.Float("fuse"); Near = f.Float("near"); Steady = f.Float("steady"); Most = f.Float("most");
            if (!(Every >= 2f && Every <= 60f)) throw f.Bad("every", $"is {Every}, must be 2 to 60 seconds");
            if (Count < 1 || Count > Places) throw f.Bad("count", $"is {Count}, must be 1 to {Places}");
            if (!(Gap >= 0.3f && Fuse >= 0.8f && Fuse + Gap * (Count - 1) < Every)) throw f.Bad("fuse", $"is {Fuse} with a gap of {Gap}: gap must be at least 0.3, fuse at least 0.8 (a player has to see it), all of them together under {Every}");
            if (!(Near >= 0.5f && Near <= 30f)) throw f.Bad("near", $"is {Near}, must be 0.5 to 30 cells");
            if (!(Steady >= 0f && Steady <= 1f)) throw f.Bad("steady", $"is {Steady}, must be 0 to 1, the share of its beam that is left");
            if (!(Most > 0f && Most < 1f)) throw f.Bad("most", $"is {Most}, must be between 0 and 1: all of them together never take a whole ship");
            EveryTicks = Simulation.Ticks(Every); GapTicks = Simulation.Ticks(Gap); FuseTicks = Simulation.Ticks(Fuse); First = EveryTicks - FuseTicks - GapTicks * (Count - 1);
        }

        /// <summary>What one burst does for a foe of that dps.</summary>
        public float Damage(float dps) => dps * (1f - Steady) * Every / Count;

        /// <summary>What is left of the fuse of circle <paramref name="i"/> at that tick of the cycle: 1 as it lies down to 0 as it bursts, below 0: it is not there.</summary>
        public float Left(int i, int tick)
        {
            var since = tick - First - i * GapTicks;
            return since < 0 || since >= FuseTicks ? -1f : 1f - since / (float)FuseTicks;
        }
    }
}
