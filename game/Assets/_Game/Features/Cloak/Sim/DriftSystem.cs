using GD.Core.Sim;

namespace GD.Features.Cloak.Sim
{
    /// <summary>How long a ship with a Drift Sac has lain still, and its Core <see cref="Ship.CombatUntil"/> when it was last looked at (a hit and its own firing guns both move it).</summary>
    public struct Stillness
    {
        public int Ticks, Fight;
        /// <summary>It was hidden so when last looked at: whoever ends that (Combat does, when it fires), the pilot hears of it.</summary>
        public bool Adrift;

        public static ulong Hash(ulong h, in Stillness s) => s.Ticks == 0 ? h : SimHash.Mix(h, (ulong)(uint)s.Ticks * 7UL);
    }

    /// <summary>The Oolm's Drift Sac (docs/design/04-combat-death.md): a ship that lies still, away from a dock, with its guns off and unhurt for a moment (<see cref="ShipStats.Drift"/>) is hidden like one with a cloak
    /// (<see cref="Cloaked.Adrift"/>), for as long as it stays so. It costs nothing. Whoever hears engines still hears a ship that lies near. Runs after the cloak, which a press puts on over it, and before Combat.</summary>
    public sealed class DriftSystem : ISystem, IHasStores
    {
        /// <summary>Below this share of its top speed a ship lies still.</summary>
        const float Slow = .03f;

        Store<Stillness> stills;

        public void AddStores(World world) => stills = world.AddStore<Stillness>(Stillness.Hash);

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            var guns = world.Find<Gunfire>();
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Ships.Has(id) || !world.Stats.Has(id)) continue;
                var hidden = Cloaked.Is(world, id);
                var adrift = hidden && world.Cloaks.Get(id).Adrift;
                var sac = world.Stats.Get(id).Drift;
                if (sac <= 0f)
                {
                    if (adrift) CloakSystem.End(sim, id);
                    if (stills.Has(id)) stills.Set(id, default);
                    continue;
                }
                var s = stills.Has(id) ? stills.Get(id) : default;
                if (s.Adrift && !hidden) sim.Emit(new Event(CloakFeature.Off, id));
                var fight = world.Ships.Get(id).CombatUntil;
                var still = fight == s.Fight && !(guns != null && guns.Has(id) && guns.Get(id).On) && Noise.Throttle(world, id) <= Slow && !(world.Bodies.Has(id) && Dock.At(world, world.Bodies.Get(id).Pos, out _));
                s.Fight = fight;
                s.Ticks = still ? System.Math.Min(s.Ticks + 1, int.MaxValue - 1) : 0;
                s.Adrift = adrift && still;
                if (!still) { if (adrift) CloakSystem.End(sim, id); }
                else if (!hidden && s.Ticks >= Simulation.Ticks(1f / sac))
                {
                    world.Cloaks.Set(id, new Cloaked { Left = int.MaxValue, Fresh = true, Adrift = true });
                    s.Adrift = true;
                    sim.Emit(new Event(CloakFeature.Adrift, id));
                }
                stills.Set(id, s);
            }
        }
    }
}
