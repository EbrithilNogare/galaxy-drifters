using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Features.Combat.Sim
{
    /// <summary>What hurt the player's ship: a beam, a heavy shot, a ram, a circle, a mine, or something that is no ship.</summary>
    public enum Harm { Beam, Lance, Ram, Circle, Mine, Rock }

    /// <summary>Counts who hurt the player's ship since its last rest, and how, so a loss can be explained (docs/design/04-combat-death.md → Ship loss). Only a report: nothing in the fight reads it, so it is not hashed and not saved.</summary>
    public sealed partial class CombatSystem
    {
        /// <summary>From this share of all the damage on, an attack one could have dodged is what destroyed the ship.</summary>
        const float DownfallShare = 0.35f;

        readonly float[] hurtBy = new float[(int)Harm.Rock + 1];
        readonly Dictionary<int, (int foe, float hurt)> hurters = new Dictionary<int, (int foe, float hurt)>();
        /// <summary>Each foe's place in data/foes.json, from 1: an event carries numbers only.</summary>
        readonly Dictionary<string, int> foeNumbers = new Dictionary<string, int>();
        Harm harm;

        /// <summary>A hit that is no beam.</summary>
        void Hit(Simulation sim, Harm by, int target, int shooter, float damage, Vec2 towardShooter)
        {
            harm = by;
            Hit(sim, target, shooter, damage, towardShooter);
            harm = Harm.Beam;
        }

        void Note(World world, in Fighter f, int shooter, float damage)
        {
            if (f.Quiet >= quietTicks) Forget();   // a new fight
            hurtBy[(int)harm] += damage;
            if (shooter == 0 || !world.Npcs.Has(shooter)) return;
            hurters.TryGetValue(shooter, out var h);
            hurters[shooter] = (foeNumbers.TryGetValue(world.Npcs.Get(shooter).FoeId ?? "", out var n) ? n : 0, h.hurt + damage);
        }

        void Forget() { Array.Clear(hurtBy, 0, hurtBy.Length); hurters.Clear(); }

        /// <summary>Tells how the ship was lost: <see cref="Combat.Downfall"/>.</summary>
        void Explain(Simulation sim, int id)
        {
            float all = 0f, most = 0f;
            var how = Harm.Beam;
            for (int i = 0; i < hurtBy.Length; i++) { all += hurtBy[i]; if (i != (int)Harm.Beam && hurtBy[i] > most) { most = hurtBy[i]; how = (Harm)i; } }
            if (most < all * DownfallShare) how = Harm.Beam;
            var worst = (foe: 0, hurt: 0f);
            foreach (var h in hurters.Values) if (h.hurt > worst.hurt) worst = h;
            sim.Emit(new Event(Combat.Downfall, id, worst.foe, new Vec2(hurters.Count, 0f), (int)how));
            Forget();
        }
    }
}
