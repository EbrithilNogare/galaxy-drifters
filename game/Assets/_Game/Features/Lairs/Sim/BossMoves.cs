using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Lairs.Sim
{
    /// <summary>What comes off a boss (Ullo): a piece for every <see cref="Per"/> points of hull it loses, flung <see cref="Fling"/> cells out; it swims back at <see cref="Pace"/> cells a second and gives <see cref="Heal"/> points when it arrives.</summary>
    public sealed class TornPieces
    {
        public float Per { get; }
        public float Heal { get; }
        public float Fling { get; }
        public float Pace { get; }

        internal TornPieces(Fields f)
        {
            Per = LairPlan.Range(f, "per", 1f, 100000f); Heal = LairPlan.Range(f, "heal", 0f, 100000f); Fling = LairPlan.Range(f, "fling", 5f, 100f); Pace = LairPlan.Range(f, "pace", 0.5f, 50f);
            if (Heal >= Per) throw f.Bad("heal", $"is {Heal}, must be less than per, {Per}: else the fight never ends");
        }
    }

    /// <summary>A boss that listens and shouts (the Listener): while it fights, every <see cref="EverySeconds"/> it holds its fire and listens for <see cref="ListenSeconds"/>, then shouts. Whoever is within <see cref="Reach"/> cells takes up to <see cref="Damage"/>, by how loud
    /// the ship is at that moment (Core's <see cref="Noise"/>); at <see cref="Quiet"/> or less it hears nobody. When it heard nobody it stays <see cref="LostSeconds"/> without firing.</summary>
    public sealed class Shout
    {
        public float EverySeconds { get; }
        public float ListenSeconds { get; }
        public float LostSeconds { get; }
        public float Reach { get; }
        public float Damage { get; }
        public float Quiet { get; }

        internal Shout(Fields f)
        {
            EverySeconds = LairPlan.Range(f, "everySeconds", 1f, 600f); ListenSeconds = LairPlan.Range(f, "listenSeconds", 0.5f, 30f); LostSeconds = LairPlan.Range(f, "lostSeconds", 0f, 30f);
            Reach = LairPlan.Range(f, "reach", 5f, 300f); Damage = LairPlan.Range(f, "damage", 0f, 100000f); Quiet = LairPlan.Range(f, "quiet", Noise.Idle, 0.95f);
        }

        /// <summary>What a ship that loud takes.</summary>
        public float Hurt(float loud) => loud <= Quiet ? 0f : Damage * (loud - Quiet) / (1f - Quiet);
    }

    /// <summary>A boss that breathes in (the Hive). In a fight its mouth is shut for <see cref="ShutSeconds"/>: nothing hurts it and it shoots. Then it opens for <see cref="OpenSeconds"/>, the warning, and breathes in for <see cref="BreathSeconds"/>: every player's ship within
    /// <see cref="Reach"/> cells is drawn to it, at <see cref="Pull"/> cells a second right at the mouth and less and less with the distance. At the end it bites: <see cref="Damage"/> to every one within <see cref="Bite"/> cells. While the mouth is open it can be hurt, holds its fire and stays where it is.</summary>
    public sealed class Maw
    {
        public float ShutSeconds { get; }
        public float OpenSeconds { get; }
        public float BreathSeconds { get; }
        public float Reach { get; }
        public float Pull { get; }
        public float Bite { get; }
        public float Damage { get; }

        internal Maw(Fields f)
        {
            ShutSeconds = LairPlan.Range(f, "shutSeconds", 1f, 120f); OpenSeconds = LairPlan.Range(f, "openSeconds", 1f, 30f); BreathSeconds = LairPlan.Range(f, "breathSeconds", 1f, 30f);
            Reach = LairPlan.Range(f, "reach", 10f, 200f); Pull = LairPlan.Range(f, "pull", 0.5f, 50f); Bite = LairPlan.Range(f, "bite", 5f, 100f); Damage = LairPlan.Range(f, "damage", 0f, 100000f);
            if (Bite >= Reach) throw f.Bad("bite", $"is {Bite}, must be less than the reach, {Reach}: else it bites who was never drawn in");
        }

        /// <summary>It draws nobody nearer than this: a ship hangs before the mouth, not in it (cells).</summary>
        public float Lips => Bite * 0.6f;

        /// <summary>How fast it draws a ship that far from the mouth, cells a second.</summary>
        public float PullAt(float distance) => distance >= Reach ? 0f : Pull * (1f - distance / Reach);
    }
}
