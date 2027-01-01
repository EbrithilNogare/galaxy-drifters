using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Combat.Sim
{
    /// <summary>The heavy shot of a foe (the key "lance" of data/foes.json; docs/design/04-combat-death.md → The Lance): every <see cref="Every"/> seconds of a fight a thin line follows its target for <see cref="Aim"/> seconds,
    /// stands still for <see cref="Lock"/>, while its guns are silent, then burns along it. Whoever is within <see cref="Near"/> of the line then is hit. It carries exactly what <see cref="Steady"/> takes from the foe's beam, so a ship that stands
    /// loses what the foe's dps says, and one that steps aside loses only the steady share.</summary>
    public sealed class Lance
    {
        public readonly float Every, Aim, Lock, Near, Steady;
        /// <summary>The most one burn takes, as a share of what the ship hit has when it is whole (hull and shield): nobody is lost to a single shot.</summary>
        public readonly float Most;
        /// <summary>It rams (the key "ram"; the Krett): instead of a beam the ship itself flies along the lane at this speed, cells a second, <see cref="Length"/> cells far, and hits who is within <see cref="Near"/> of it. 0: a beam.</summary>
        public readonly float Ram, Length;
        /// <summary>The ticks the flight along the lane takes (0: a beam).</summary>
        internal readonly int Flight;
        /// <summary>The seconds of a whole cycle, and of it those its guns are silent: the lane stands still, the ship rams.</summary>
        public float Cycle => Every + Flight * Simulation.Dt;
        public float Silent => Lock + Flight * Simulation.Dt;

        /// <summary>The ticks of the cycle: the line appears, it stands still, it burns.</summary>
        internal readonly int Aims, Locks, Burns;

        /// <summary>It runs along a thread of her silk (the key "onSilk"; the Wenna): with the silk torn the line snaps, and there is no other until the silk is spun again.</summary>
        public readonly bool OnSilk;

        public Lance(Fields f)
        {
            Every = f.Float("every"); Aim = f.Float("aim"); Lock = f.Float("lock"); Near = f.Float("near"); Steady = f.Float("steady"); Most = f.Float("most"); if (f.Has("onSilk")) OnSilk = f.Bool("onSilk");
            if (!(Every >= 2f && Every <= 60f)) throw f.Bad("every", $"is {Every}, must be 2 to 60 seconds");
            if (!(Aim >= 0.2f && Lock >= 0.5f && Aim + Lock < Every)) throw f.Bad("lock", $"is {Lock} after an aim of {Aim}: aim must be at least 0.2, lock at least 0.5 (a player has to see it), both together under {Every}");
            if (!(Near >= 0.5f && Near <= 30f)) throw f.Bad("near", $"is {Near}, must be 0.5 to 30 cells");
            if (!(Steady >= 0f && Steady <= 1f)) throw f.Bad("steady", $"is {Steady}, must be 0 to 1, the share of its beam that is left");
            if (!(Most > 0f && Most < 1f)) throw f.Bad("most", $"is {Most}, must be between 0 and 1, so that one burn never takes a whole ship");
            if (f.Has("ram"))
            {
                Ram = f.Float("ram"); Length = f.Float("length");
                if (!(Ram >= 10f && Ram <= 80f)) throw f.Bad("ram", $"is {Ram}, must be 10 to 80 cells a second");
                if (!(Length >= 8f && Length <= 60f)) throw f.Bad("length", $"is {Length}, must be 8 to 60 cells");
                Flight = Simulation.Ticks(Length / Ram);
            }
            Burns = Simulation.Ticks(Every); Locks = Burns - Simulation.Ticks(Lock); Aims = Locks - Simulation.Ticks(Aim);
        }

        /// <summary>A hunt begins this long before the first heavy shot shows itself, seconds, and three that attack together show theirs this far apart: never all at once.</summary>
        internal const float FirstAfter = 1f, Apart = 1.7f;
        /// <summary>Where in its cycle a ship begins a hunt whose heavy shot shows itself at tick <paramref name="shows"/> of it; <paramref name="before"/>: how many already hunt the same ship.</summary>
        internal static int StartOf(int shows, int before) => System.Math.Max(0, shows - Simulation.Ticks(FirstAfter + before % 3 * Apart));
        internal int Start(int before) => StartOf(Aims, before);

        /// <summary>What one burn does for a foe of that dps: what its beam gave up over a whole cycle, its silence while the line stands still included.</summary>
        public float Damage(float dps) => dps * (Cycle - Steady * (Cycle - Silent));
    }
}
