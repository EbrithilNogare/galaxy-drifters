using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Combat.Sim
{
    /// <summary>The mines a foe lays while it hunts (the key "mines" of data/foes.json; docs/design/04-combat-death.md → The surveyor): one every <see cref="Every"/> seconds, <see cref="Count"/> at most, each on a point of a
    /// grid <see cref="Apart"/> cells wide that lies over the whole system, <see cref="From"/> cells from the ship. Every <see cref="Step"/> seconds all of them move one field towards the ship, on one beat. A ship within
    /// <see cref="Near"/> of one sets it off; it bursts <see cref="Fuse"/> seconds later and hits whoever is still there. They are all gone when the foe dies or calms.</summary>
    public sealed class MineGrid
    {
        public readonly float Every, Step, Apart, From, Near, Fuse, Damage, Most;
        public readonly int Count;
        public readonly int StepTicks;
        internal readonly int EveryTicks, FuseTicks;

        public MineGrid(Fields f)
        {
            Every = f.Float("every"); Step = f.Float("step"); From = f.Float("from"); Count = f.Int("count"); Apart = f.Float("apart"); Near = f.Float("near"); Fuse = f.Float("fuse"); Damage = f.Float("damage"); Most = f.Float("most");
            if (!(Every >= 0.5f && Every <= 60f)) throw f.Bad("every", $"is {Every}, must be 0.5 to 60 seconds");
            if (Count < 1 || Count > 24) throw f.Bad("count", $"is {Count}, must be 1 to 24");
            if (!(Near >= 1f && Near <= 20f)) throw f.Bad("near", $"is {Near}, must be 1 to 20 cells");
            if (!(Apart >= 2f && Apart <= Near * 1.7f)) throw f.Bad("apart", $"is {Apart}, must be 2 to {Near * 1.7f:0.0} cells: a mine on the field of a ship reaches it");
            if (!(From >= Near + Apart && From <= 60f)) throw f.Bad("from", $"is {From}, must be {Near + Apart} to 60 cells: it has to step to the ship");
            if (!(Step >= 0.5f && Step <= 10f)) throw f.Bad("step", $"is {Step}, must be 0.5 to 10 seconds");
            if (!(Fuse >= 0.2f && Fuse <= 5f)) throw f.Bad("fuse", $"is {Fuse}, must be 0.2 to 5 seconds");
            if (!(Damage > 0f && Damage <= 100000f)) throw f.Bad("damage", $"is {Damage}, must be above 0 and at most 100000");
            if (!(Most > 0f && Most <= 0.5f)) throw f.Bad("most", $"is {Most}, must be above 0 and at most 0.5 of the ship's hull and shield");
            EveryTicks = Simulation.Ticks(Every); FuseTicks = Simulation.Ticks(Fuse); StepTicks = Simulation.Ticks(Step);
        }
    }

    /// <summary>One place of a <see cref="MineGrid"/>.</summary>
    public struct Mine
    {
        /// <summary><see cref="Fuse"/> of a place without a mine, and of a mine that lies and waits; above 0: the ticks until it bursts.</summary>
        public const int None = 0, Waits = -1;
        public Vec2 At;
        /// <summary>The field it stood on before its last step (the view lets it slide).</summary>
        public Vec2 Before;
        public int Fuse;
    }
}
