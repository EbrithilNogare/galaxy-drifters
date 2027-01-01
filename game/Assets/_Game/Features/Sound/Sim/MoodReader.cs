using GD.Core.Sim;

namespace GD.Features.Sound.Sim
{
    /// <summary>What goes on round the player, as the music hears it (docs/design/14-sound.md).</summary>
    public enum Mood { Calm, Seen, Fight, Hard, Station, Dark }

    /// <summary>Works out the <see cref="Mood"/> from Core's world alone: who hunts the ship, whether shots fall, where it is. A fight lasts a little longer than its last shot, so the music does not flicker.</summary>
    public sealed class MoodReader
    {
        readonly SoundTuning tuning;
        int fightUntil = -1, hardUntil = -1;

        public MoodReader(SoundTuning tuning) { this.tuning = tuning; }

        public Mood Read(World world, int player, int tick)
        {
            if (world == null || !world.Ships.Has(player) || !world.Bodies.Has(player)) return Mood.Calm;
            if (tick < fightUntil - Hold || tick < hardUntil - Hold) fightUntil = hardUntil = -1;   // another game: its clock began again
            var hunters = 0;
            for (int id = 1; id < world.NextId; id++) if (world.Npcs.Has(id) && world.Npcs.Get(id) is { Friendly: false } n && n.Follow == player && world.Bodies.Has(id)) hunters++;
            if (hunters > 0 && world.Ships.Get(player).CombatUntil > tick)
            {
                fightUntil = tick + Hold;
                if (hunters >= tuning.HardFrom) hardUntil = tick + Hold;
            }
            if (tick < hardUntil) return Mood.Hard;
            if (tick < fightUntil) return Mood.Fight;
            if (hunters > 0) return Mood.Seen;
            if (Dock.At(world, world.Bodies.Get(player).Pos, out _)) return Mood.Station;
            return world.Conditions.Has(player) && world.Conditions.Get(player).View > 0f ? Mood.Dark : Mood.Calm;
        }

        int Hold => Simulation.Ticks(tuning.FightHolds);
    }
}
