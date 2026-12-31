using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Paints.Sim
{
    /// <summary>The paints (task paints-garage; docs/design/01-ship.md → Paints, 06-art-style.md → Paint channels): paints are bought at a station for lode, owned for all the player's ships, and put on the ship flown;
    /// a paint recolours the outside channels 1 and 2 of the model and darkens its roof. The data is data/paints.json (<see cref="Paint"/>): one is free from the start (id steel), the others are bought, won in side threads
    /// (their <c>from</c> names the story: whoever says <see cref="ThreadDone"/> for it gives it) or given by an achievement. Paying goes through Core's <see cref="Wallet"/> (Trade keeps the lode), so it runs before Trade in the tick. Commands (entity = the ship):
    /// <see cref="Buy"/>, <see cref="Set"/>. Its lines in App/Sim/FeatureList.cs are <see cref="Topics"/> and <see cref="Systems"/>; its View is PaintsView (the paint on the ship, a row on the Garage screen).</summary>
    public static class PaintsFeature
    {
        /// <summary>Buy a paint: type <c>paint.buy:&lt;paint id&gt;</c> (use <see cref="BuyOf"/>). Only over a dock; only a paint with a price, not owned yet.</summary>
        public const string Buy = "paint.buy";
        /// <summary>Put an owned paint on the ship flown: type <c>paint.set:&lt;paint id&gt;</c> (use <see cref="SetOf"/>). Over a dock like buying, and not in a fight.</summary>
        public const string Set = "paint.set";
        /// <summary>A paint was bought: entity = the player's ship, other = the lode it cost.</summary>
        public const string Bought = "paint.bought";
        /// <summary>A paint was put on the ship flown: entity = the player's ship.</summary>
        public const string Worn = "paint.worn";
        /// <summary>A paint was won with an achievement: entity = the player's ship.</summary>
        public const string Earned = "paint.earned";

        /// <summary>A side story is finished (the event of whoever tells the stories, named here so Paints knows none of them), with the story's id after it: a paint whose <c>from</c> is that id is won.</summary>
        public const string ThreadDone = "thread.done:";

        public static string BuyOf(string paint) => Buy + ":" + paint;
        public static string SetOf(string paint) => Set + ":" + paint;

        public static Topic[] Topics() => new Topic[] { Paint.Topic() };

        /// <param name="galaxy">The id of the galaxy of the system the Sim is made for, or "": the composition root reads it off the map, which this feature does not know.</param>
        public static ISystem[] Systems(DataSet data, string galaxy) => new ISystem[] { new PaintsSystem(data, galaxy) };

        /// <summary>Sees the achievement of a paint; runs after Achievements.</summary>
        public static ISystem[] Gifts(DataSet data) => new ISystem[] { new PaintGifts(data) };

        /// <summary>The paint a ship class of the entity wears: the one it was given, else the free one (an entity with no <see cref="Wardrobe"/> wears the free paint).</summary>
        public static string WornBy(DataSet data, World world, int entity, string shipClass) => WornBy(world, entity, shipClass, Paint.FreeId(data));

        /// <summary>The same with the free paint's id at hand (a View asks every frame and keeps it).</summary>
        public static string WornBy(World world, int entity, string shipClass, string free)
        {
            var wardrobes = world.Find<Wardrobe>();
            return wardrobes != null && wardrobes.Has(entity) ? wardrobes.Get(entity).WornBy(shipClass, free) : free;
        }

        /// <summary>Whether the entity owns the paint (the free one always).</summary>
        public static bool Owns(DataSet data, World world, int entity, string paint)
        {
            var wardrobes = world.Find<Wardrobe>();
            return paint == Paint.FreeId(data) || (wardrobes != null && wardrobes.Has(entity) && wardrobes.Get(entity).Owns(paint));
        }

        /// <summary>The paint is not for sale and not earned yet: what the Garage shows locked.</summary>
        public static bool IsEarned(Paint paint) => paint.From.Length > 0;
    }

    /// <summary>A paint of data/paints.json: its name, its colour (the big outside panels, channel 1) and accent (the small ones, channel 2) as #rrggbb, its price in lode (0: not for sale) and, for a paint a side thread gives,
    /// that thread's id (<c>from</c>, empty for the others; tools/check/data.js checks it names a thread). Exactly one paint is free from the start (<see cref="FreeId"/>). A paint with <c>only</c> is sold at that one station, or at every station of that one galaxy (<see cref="NotHere"/>).</summary>
    public sealed class Paint : IEntry
    {
        public string Id { get; }
        public string Name { get; }
        public string Color { get; }
        public string Accent { get; }
        public int Price { get; }
        public string From { get; }
        /// <summary>The one station that sells it (data "only": "station", its name); null: it is not tied to one station.</summary>
        public string Station { get; }
        /// <summary>The one galaxy whose stations sell it (data "only": "galaxy", an id of data/galaxies.json); null: it is not tied to a galaxy.</summary>
        public string Galaxy { get; }
        /// <summary>That place as the player reads it (data "only": "where"): the station's system, or the galaxy's name. Null without "only".</summary>
        public string Where { get; }

        public Paint(Fields f)
        {
            Id = f.String("id"); Name = f.String("name"); Color = f.String("color"); Accent = f.String("accent"); Price = f.Int("price"); From = f.String("from");
            if (Name.Length == 0) throw f.Bad("name", $"is empty");
            if (!IsHex(Color)) throw f.Bad("color", $"is \"{Color}\", must be #rrggbb");
            if (!IsHex(Accent)) throw f.Bad("accent", $"is \"{Accent}\", must be #rrggbb");
            if (Price < 0 || Price > Save.MaxSingle) throw f.Bad("price", $"is {Price}, must be 0 to {Save.MaxSingle}");
            if (Price > 0 && From.Length > 0) throw f.Bad("from", $"is \"{From}\" but the paint has a price: it is bought or earned, not both");
            if (!f.Has("only")) return;
            (Station, Galaxy, Where) = f.Object("only", g => (g.Has("station") ? g.String("station") : null, g.Has("galaxy") ? g.String("galaxy") : null, g.String("where")));
            if ((Station == null) == (Galaxy == null) || Station == "" || Galaxy == "" || Where.Length == 0) throw f.Bad("only", $"needs a station or a galaxy (one of the two) and where it is");
            if (Price == 0) throw f.Bad("only", $"is set but the paint has no price: no station sells it");
        }

        /// <summary>Why the station of that name in that galaxy does not sell this paint, or null when it does.</summary>
        public string NotHere(string station, string galaxy)
        {
            if (Station != null) return Station == station ? null : "Only at " + Station + ", " + Where + ".";
            return Galaxy == null || Galaxy == galaxy ? null : "Only in " + Where + ".";
        }

        /// <summary>The achievement that gives this paint, or null (<see cref="From"/> is "achievement:" and its id: also the event that says it is earned).</summary>
        public string Achievement => From.StartsWith(Deed, System.StringComparison.Ordinal) ? From.Substring(Deed.Length) : null;
        const string Deed = "achievement:";

        public static Topic<Paint> Topic() => new Topic<Paint>("paints", f => new Paint(f));

        public static IReadOnlyList<Paint> All(DataSet data) => data.Get(Topic());

        public static Paint Find(DataSet data, string id)
        {
            foreach (var p in All(data)) if (p.Id == id) return p;
            return null;
        }

        /// <summary>The id of the one paint every player owns from the start (no price, no thread). Throws <see cref="DataException"/> unless exactly one paint is free, or when the list is longer than a save holds.</summary>
        public static string FreeId(DataSet data)
        {
            string free = null;
            foreach (var p in All(data))
            {
                if (p.Price != 0 || p.From.Length != 0) continue;
                if (free != null) throw new DataException(new[] { $"paints.json: two paints are free from the start (\"{free}\" and \"{p.Id}\"): exactly one is" });
                free = p.Id;
            }
            if (free == null) throw new DataException(new[] { "paints.json: no paint is free from the start: exactly one is" });
            if (All(data).Count > Save.MaxPaints) throw new DataException(new[] { $"paints.json: {All(data).Count} paints, a save holds at most {Save.MaxPaints}" });
            return free;
        }

        static bool IsHex(string s)
        {
            if (s.Length != 7 || s[0] != '#') return false;
            for (int i = 1; i < 7; i++) if (!((s[i] >= '0' && s[i] <= '9') || (s[i] >= 'a' && s[i] <= 'f'))) return false;
            return true;
        }
    }

    /// <summary>The paint a ship class wears.</summary>
    public readonly struct Wear
    {
        public readonly string Ship, Paint;

        public Wear(string ship, string paint) { Ship = ship; Paint = paint; }
    }

    /// <summary>What the player's paints are: the ids owned (the free one first, then in the order bought), the paint each ship class wears (a class that is not listed wears the free one), and why the last deal was refused
    /// (<see cref="Message"/>; <see cref="Version"/> grows with every deal, the View redraws by it). Made when the first paint command comes or a save is loaded; a game with no <see cref="Wardrobe"/> owns and wears the free paint.</summary>
    public struct Wardrobe
    {
        public List<string> Owned;
        public List<Wear> Worn;
        public string Message;
        public int Version;
        /// <summary>Paints won, owned from the next tick on (so Achievements counts them too). Not saved: a load finds them again by the achievements.</summary>
        public List<string> Due;

        public readonly bool Owns(string id) => Owned != null && Owned.Contains(id);

        public readonly string WornBy(string ship, string free)
        {
            if (Worn != null) foreach (var w in Worn) if (w.Ship == ship) return w.Paint;
            return free;
        }

        /// <summary>The state of a new game (nothing bought, nothing painted, no deal yet) adds nothing to the hash, so a game that never touches paints keeps the hashes of replays recorded without the feature.</summary>
        internal static ulong Hash(ulong h, in Wardrobe w)
        {
            if (w.Due != null) foreach (var s in w.Due) h = SimHash.Text(h, s);
            if (w.Version == 0 && w.Message == null && (w.Owned == null || w.Owned.Count <= 1) && (w.Worn == null || w.Worn.Count == 0)) return h;
            h = SimHash.Mix(h, 0x5041494E54ul);
            if (w.Owned != null) foreach (var s in w.Owned) h = SimHash.Text(h, s);
            if (w.Worn != null) foreach (var x in w.Worn) h = SimHash.Text(SimHash.Text(SimHash.Mix(h, 3), x.Ship), x.Paint);
            return SimHash.Mix(SimHash.Text(h, w.Message), (ulong)(uint)w.Version);
        }

        internal static void State(in Wardrobe w, Json e)
        {
            var owned = Json.Arr();
            if (w.Owned != null) foreach (var s in w.Owned) owned.Add(Json.Of(s));
            var worn = Json.Obj();
            if (w.Worn != null) foreach (var x in w.Worn) worn.Add(x.Ship, Json.Of(x.Paint));
            e.Add("paints", owned).Add("paintsWorn", worn).Add("paintsWornN", Json.Of(w.Worn == null ? 0 : w.Worn.Count));   // the count lets a scenario see an entry gone
            if (w.Message != null) e.Add("paintRefused", Json.Of(w.Message));
        }
    }
}
