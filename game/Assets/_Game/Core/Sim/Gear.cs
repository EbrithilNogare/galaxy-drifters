using System.Collections.Generic;
using GD.Data;

namespace GD.Core.Sim
{
    /// <summary>What a ship can do now, from its class and the modules fitted in it (docs/design/01-ship.md). The fitting feature writes it every tick; flight, mining and combat read it
    /// when it is there and fall back to the class and to data/combat.json when no feature fits ships, so none of them needs the fitting feature.
    /// <see cref="Speed"/> is in Full HD pixels per second like the data, <see cref="RepairBoost"/> multiplies the hull's own repair.</summary>
    public struct ShipStats
    {
        public float Speed, Cargo, Shield, Regen, Dps, RepairBoost;
        /// <summary>How much faster the ship picks things up, as a share (0.5 = 50% faster: it takes a rock or wreck from 1.5 times as far away, and the break-up takes 1 / 1.5 of its time; 0 = no Pickup Booster). Pickups reads it.</summary>
        public float PickupBoost;
        /// <summary>The level (mark) of the guns fitted, weighted by their damage (an M1 and an M4 laser of the same dps: 2.5); 0 with no gun. Combat reads it for the beam's reach (decisions 2026-12-14).</summary>
        public float GunLevel;
        /// <summary>The seconds a fitted cloak hides the ship; 0 with none.</summary>
        public float Cloak;
        /// <summary>Above 0: a mining robot is fitted.</summary>
        public float Robot;
        /// <summary>The damage a second its split beams (Shard Laser) do to each of two more enemies, and the share of laser damage taken that goes back to who shot (Prism Plate, 0.2 = a fifth); 0 with none.</summary>
        public float Shard, Prism;
        /// <summary>How far round the ship the web of a Web Spinner reaches, cells: enemy ships in it fly at half their speed; 0 with none.</summary>
        public float Web;
        /// <summary>By how much nearer enemies must be to see the ship (Lightless Drive, 0.5 = from half as far), and the share of the hull's own repair that goes on even in a fight (Budding Bot, 0.18 = 18% of it); 0 with none.</summary>
        public float Dim, Bud;
        /// <summary>How many pieces of the cargo are still the player's when the ship is lost (the room of its Vault Cargo; it is part of <see cref="Cargo"/>), and the share of a station's price cargo sells for away from one (Ledger, 0.7 = 70%); 0 with none.</summary>
        public float Safe, Remote;
        /// <summary>By how much farther the ship sees in a dark system (Echo Dish, 1 = twice as far): <see cref="Conditions.Sight"/>; 0 with none.</summary>
        public float Echo;
        /// <summary>A Drift Sac: 1 / this is how many seconds the ship must lie still, its guns off and unhurt, until nobody sees it (<see cref="Cloaked.Adrift"/>); 0 with none.</summary>
        public float Drift;
        /// <summary>The share a Muffler takes off the sound of the engines (<see cref="Noise.Of"/>), 0 to 1; 0 with none.</summary>
        public float Muffle;
        /// <summary>How far the Bell stops engines, in cells; 0 with none.</summary>
        public float Bell;

        public static ulong Hash(ulong h, in ShipStats s)
        {
            h = SimHash.Mix(SimHash.Mix(h, (SimHash.Bits(s.Speed) << 32) | SimHash.Bits(s.Cargo)), (SimHash.Bits(s.Shield) << 32) | SimHash.Bits(s.Regen));
            h = SimHash.Mix(SimHash.Mix(h, (SimHash.Bits(s.Dps) << 32) | SimHash.Bits(s.RepairBoost)), SimHash.Bits(s.GunLevel));
            if (s.Cloak != 0f) h = SimHash.Mix(h, SimHash.Bits(s.Cloak));
            if (s.Robot != 0f) h = SimHash.Mix(h, ~(ulong)SimHash.Bits(s.Robot));
            if (s.Shard != 0f) h = SimHash.Mix(h, SimHash.Bits(s.Shard) * 31UL);
            if (s.Prism != 0f) h = SimHash.Mix(h, SimHash.Bits(s.Prism) * 131UL);
            if (s.Web != 0f) h = SimHash.Mix(h, SimHash.Bits(s.Web) * 257UL);
            if (s.Dim != 0f) h = SimHash.Mix(h, SimHash.Bits(s.Dim) * 521UL);
            if (s.Bud != 0f) h = SimHash.Mix(h, SimHash.Bits(s.Bud) * 1031UL);
            if (s.Safe != 0f) h = SimHash.Mix(h, SimHash.Bits(s.Safe) * 2053UL);
            if (s.Remote != 0f) h = SimHash.Mix(h, SimHash.Bits(s.Remote) * 4099UL);
            if (s.Echo != 0f) h = SimHash.Mix(h, SimHash.Bits(s.Echo) * 8209UL);
            if (s.Drift != 0f) h = SimHash.Mix(h, SimHash.Bits(s.Drift) * 16411UL);
            if (s.Muffle != 0f) h = SimHash.Mix(h, SimHash.Bits(s.Muffle) * 32771UL);
            if (s.Bell != 0f) h = SimHash.Mix(h, SimHash.Bits(s.Bell) * 65537UL);
            return s.PickupBoost == 0f ? h : SimHash.Mix(h, SimHash.Bits(s.PickupBoost));   // 0 adds nothing, so replays of ships without a booster keep their hashes
        }

        public static void State(in ShipStats s, Json e) =>
            e.Add("stats", Json.Obj().Add("speed", SimHash.ToJson(s.Speed)).Add("cargo", SimHash.ToJson(s.Cargo)).Add("shield", SimHash.ToJson(s.Shield))
                .Add("regen", SimHash.ToJson(s.Regen)).Add("dps", SimHash.ToJson(s.Dps)).Add("repair", SimHash.ToJson(s.RepairBoost)).Add("gun", SimHash.ToJson(s.GunLevel)).Add("pickup", SimHash.ToJson(s.PickupBoost)));
    }

    /// <summary>The module copies the player owns, placed or not (docs/design/01-ship.md → Garage and shared modules): a count for each module kind and mark. Trade adds to it,
    /// the fitting feature reads it. Kept in the order they were first owned, so the hash is the same on every run.</summary>
    public sealed class ModuleStock
    {
        readonly List<string> modules = new List<string>();
        readonly List<int> marks = new List<int>(), counts = new List<int>();

        public int Entries => modules.Count;
        public Stocked At(int i) => new Stocked(modules[i], marks[i], counts[i]);

        public int Count(string module, int mark)
        {
            var i = Find(module, mark);
            return i < 0 ? 0 : counts[i];
        }

        /// <summary>Adds copies (a negative number takes them away; an entry that reaches 0 is gone).</summary>
        public void Add(string module, int mark, int n)
        {
            var i = Find(module, mark);
            if (i < 0)
            {
                if (n <= 0) return;
                modules.Add(module); marks.Add(mark); counts.Add(n);
                return;
            }
            counts[i] += n;
            if (counts[i] > 0) return;
            modules.RemoveAt(i); marks.RemoveAt(i); counts.RemoveAt(i);
        }

        int Find(string module, int mark)
        {
            for (int i = 0; i < modules.Count; i++) if (marks[i] == mark && modules[i] == module) return i;
            return -1;
        }

        public ulong Hash(ulong h)
        {
            for (int i = 0; i < modules.Count; i++) h = SimHash.Mix(SimHash.Mix(SimHash.Text(h, modules[i]), (ulong)marks[i]), (ulong)counts[i]);
            return h;
        }

        public Json Describe()
        {
            var o = Json.Obj();
            for (int i = 0; i < modules.Count; i++) o.Add(modules[i] + ":" + marks[i], Json.Of(counts[i]));
            return o;
        }
    }

    /// <summary>The player's modules, as a component of the ship that flies. Made by <see cref="Of"/> the first time something needs it.</summary>
    public struct Locker
    {
        public ModuleStock Items;

        public static ref Locker Of(World world, int id)
        {
            if (!world.Lockers.Has(id)) world.Lockers.Set(id, new Locker { Items = new ModuleStock() });
            return ref world.Lockers.Get(id);
        }

        public static ulong Hash(ulong h, in Locker l) => l.Items.Hash(h);
        public static void State(in Locker l, Json e) => e.Add("modules", l.Items.Describe());
    }

    /// <summary>What the player's modules could do next, written by the fitting feature and read by Trade (which must not know the fitting rules): <see cref="Free"/> counts the copies of
    /// each module and mark that are owned but not fitted; <see cref="Useful"/> holds a 1 for each module and mark that would go in a free place, or replace a fitted one it improves on.
    /// <see cref="Rooms"/> is the hold of every ship as it is fitted, for who changes ships (Garage).
    /// <see cref="Key"/> is what the fitting feature computed it from, so it only works it out again when that changes (it is not part of the state).</summary>
    public struct Spare
    {
        public ModuleStock Free, Useful;
        public System.Collections.Generic.List<(string ship, int room)> Rooms;
        public long Key;

        /// <summary>The hold a class has with the modules that wait in it, before the pilot's skills; -1 for one that was never flown.</summary>
        public readonly int RoomOf(string ship)
        {
            if (Rooms != null) foreach (var r in Rooms) if (r.ship == ship) return r.room;
            return -1;
        }

        public static ulong Hash(ulong h, in Spare s) => s.Useful.Hash(s.Free.Hash(h));

        public static void State(in Spare s, Json e) => e.Add("spare", Json.Obj().Add("free", s.Free.Describe()).Add("useful", s.Useful.Describe()));
    }

    /// <summary>A place where the player can trade: a station's landing area. Inside <see cref="Radius"/> cells of its body a ship is docked (the HUD shows the Trade and Garage buttons);
    /// <see cref="Name"/> says which shop is there. Whoever makes a station (Sol) sets it; whoever trades (Trade) reads it, and neither knows the other.</summary>
    public struct Dock
    {
        public float Radius;
        public string Name;
        /// <summary>The race whose station it is (its language is <see cref="Speech"/>'s), or null: a human one.</summary>
        public string Race;
        /// <summary>The technology (<see cref="Techs"/>) without which it trades with nobody (the Umbra harbour), or null.</summary>
        public string Opens;

        public static ulong Hash(ulong h, in Dock d)
        {
            h = SimHash.Text(SimHash.Mix(h, SimHash.Bits(d.Radius)), d.Name);
            if (d.Opens != null) h = SimHash.Text(h, d.Opens);
            return d.Race == null ? h : SimHash.Text(h, d.Race);
        }

        public static void State(in Dock d, Json e) => e.Add("dock", Json.Of(d.Name ?? ""));

        /// <summary>The dock the position is inside of, or false.</summary>
        public static bool At(World world, Vec2 pos, out Dock dock)
        {
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Docks.Has(id) || !world.Bodies.Has(id)) continue;
                dock = world.Docks.Get(id);
                if ((world.Bodies.Get(id).Pos - pos).Length <= dock.Radius) return true;
            }
            dock = default;
            return false;
        }
    }
}
