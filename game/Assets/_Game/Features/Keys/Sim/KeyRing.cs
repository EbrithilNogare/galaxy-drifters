using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Keys.Sim
{
    /// <summary>The fight keys of a pilot, on the ship flown: every list has a place for each key of data/keys.json (<see cref="FightKey.Number"/>). Made by the first order or a save that has some; until then the pilot has only normal shots.
    /// The charges are the pilot's: a lost ship takes none. What rests or works is not saved: a loaded game starts rested. Ask it through <see cref="KeysFeature"/>.</summary>
    public struct KeyRing
    {
        /// <summary>Charges; ticks until it can be used again; ticks it still works.</summary>
        internal int[] Count, Rest, Left;
        /// <summary>The keys in the player's own order, all of them, also those with no charge.</summary>
        internal int[] Order;
        internal string[] Ids;
        /// <summary>The shot chosen, and the one the guns were told.</summary>
        internal int Chosen, Told;
        /// <summary>The keys pressed in the last tick, which wait for their answer in this one.</summary>
        internal bool[] Asked;

        /// <summary>Why the last order was refused (null: it was not); <see cref="Refused"/> counts them, <see cref="Version"/> grows with every change (the View redraws by it).</summary>
        public string Message;
        public int Refused, Version;

        internal static KeyRing New(FightKey[] keys)
        {
            var n = keys.Length;
            var r = new KeyRing { Count = new int[n], Rest = new int[n], Left = new int[n], Order = new int[n], Ids = new string[n], Asked = new bool[n] };
            for (var i = 0; i < n; i++) { r.Order[i] = i; r.Ids[i] = keys[i].Id; if (keys[i].Free) r.Chosen = r.Told = i; }
            return r;
        }

        internal static ulong Hash(ulong h, in KeyRing r)
        {
            for (var i = 0; i < r.Count.Length; i++)
                h = SimHash.Mix(SimHash.Mix(h, ((ulong)(uint)r.Count[i] << 32) | (uint)r.Order[i]), ((ulong)(uint)r.Rest[i] << 32) | (uint)r.Left[i] ^ (r.Asked[i] ? 1UL << 63 : 0UL));
            return SimHash.Mix(SimHash.Text(SimHash.Mix(h, (ulong)(uint)r.Chosen), r.Message), ((ulong)(uint)r.Refused << 32) | (uint)r.Version);
        }

        internal static void State(in KeyRing r, Json e)
        {
            var charges = Json.Obj();
            for (var i = 0; i < r.Count.Length; i++) if (r.Count[i] > 0) charges.Add(r.Ids[i], Json.Of(r.Count[i]));
            e.Add("keys", charges).Add("shot", Json.Of(r.Ids[r.Chosen])).Add("keysRefused", Json.Of(r.Refused));
        }
    }
}
