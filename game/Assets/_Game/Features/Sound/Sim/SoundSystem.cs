using System;
using GD.Core.Sim;

namespace GD.Features.Sound.Sim
{
    /// <summary>The volumes a player chose, two bits per group (<see cref="SoundFeature.Groups"/>).</summary>
    public struct SoundChoice
    {
        public int Bits;
        public int Of(int group) => (Bits >> (2 * group)) & 3;
        public void Put(int group, int level) => Bits = (Bits & ~(3 << (2 * group))) | (level << (2 * group));
        public static ulong Hash(ulong h, in SoundChoice c) => SimHash.Mix(h, (ulong)c.Bits);
        public static void State(in SoundChoice c, GD.Data.Json e) => e.Add("sound", GD.Data.Json.Of(c.Bits));
    }

    /// <summary>Takes the orders of the Sound settings and keeps them in the save (<c>snd</c>). It changes nothing else in the game.</summary>
    public sealed class SoundSystem : ISystem, IHasStores, ISaves
    {
        readonly SoundTuning tuning;
        Store<SoundChoice> chosen;

        public SoundSystem(SoundTuning tuning) { this.tuning = tuning; }

        public void AddStores(World world) => chosen = world.AddStore<SoundChoice>(SoundChoice.Hash, SoundChoice.State);

        public void Tick(Simulation sim)
        {
            foreach (var c in sim.Commands)
            {
                if (!c.Type.StartsWith(SoundFeature.Set + ":", StringComparison.Ordinal) || !sim.World.Alive(c.Entity)) continue;
                var words = c.Type.Split(':');
                var group = words.Length == 3 ? Array.IndexOf(SoundFeature.Groups(), words[1]) : -1;
                if (group < 0 || !int.TryParse(words[2], out var level) || level < 0 || level > (group == 0 ? 1 : 3)) continue;
                var now = new SoundChoice();
                for (var g = 0; g < SoundFeature.Groups().Length; g++) now.Put(g, SoundFeature.Level(tuning, sim.World, c.Entity, g));
                now.Put(group, level);
                chosen.Set(c.Entity, now);
            }
        }

        public void Save(Simulation sim, int player, SaveData into, long unixNow)
        {
            if (!chosen.Has(player)) return;
            var text = "";
            for (var g = 0; g < SoundFeature.Groups().Length; g++) text += chosen.Get(player).Of(g);
            into.Sound = text;
        }

        public void Load(Simulation sim, int player, SaveData from, long unixNow)
        {
            if (string.IsNullOrEmpty(from.Sound)) return;
            var c = new SoundChoice();
            for (var g = 0; g < SoundFeature.Groups().Length; g++) c.Put(g, g == 0 ? Math.Min(1, from.Sound[g] - '0') : from.Sound[g] - '0');
            chosen.Set(player, c);
        }
    }
}
