using System;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Books.Sim
{
    /// <summary>The pieces of alien books (docs/design/09-world.md → Languages, data/books.json): they lie in old wrecks of a race that come back after a while and in one archive a system, and in the race's own ships. They take no room in
    /// the hold. With <see cref="BookRace.Need"/> of them the lab has the book of that language (its command <see cref="LabBook"/>), and no more drop.</summary>
    public static class BooksFeature
    {
        /// <summary>Pieces found: entity = the player's ship, other = the wreck they lay in (0: a ship destroyed), point = where, value = how many; the type is "books.found:&lt;race&gt;".</summary>
        public const string Found = "books.found";
        /// <summary>All pieces of a race are there: entity = the player's ship; the type is "books.whole:&lt;race&gt;".</summary>
        public const string Whole = "books.whole";
        /// <summary>The lab's command for a whole book ("lab.book:&lt;race&gt;"), by its name: no feature refers to another.</summary>
        public const string LabBook = "lab.book";
        public static string FoundOf(string race) => Found + ":" + race;
        public static string WholeOf(string race) => Whole + ":" + race;
        public static string BookOf(string race) => LabBook + ":" + race;
        /// <summary>Combat's event of a ship the player destroyed (other = its old number), by its name.</summary>
        public const string Killed = "enemy.killed";

        public static Topic[] Topics() => new Topic[] { BookRace.Topic() };

        /// <param name="system">The star system this game lays out: only its places are made.</param>
        /// <param name="scenery">False: a bare world without places.</param>
        public static ISystem[] Systems(DataSet data, string system, bool scenery) => new ISystem[] { new BooksSystem(data.Get(BookRace.Topic()), system, scenery) };

        /// <summary>Gives the pieces of a mission. It must run AFTER Missions: its event lives one tick.</summary>
        public static ISystem Gifts(DataSet data) => new BookGifts(data.Get(BookRace.Topic()));
    }

    /// <summary>One race's books, an entry of data/books.json: how many pieces its language needs and how many each source gives.</summary>
    public sealed class BookRace : IEntry
    {
        public string Id { get; }
        public string Name { get; }
        /// <summary>The race's light (#rrggbb), and the models of its old wrecks and its archive (ids under Art/Models).</summary>
        public string Color { get; }
        public string WreckModel { get; }
        public string ArchiveModel { get; }
        public int Need { get; }
        public int Wreck { get; }
        public int Ship { get; }
        public int Archive { get; }
        /// <summary>An emptied wreck is replaced by another after this many minutes of real time.</summary>
        public float BackMinutes { get; }
        /// <summary>The race's ships (ids of data/foes.json).</summary>
        public string[] Foes { get; }
        public BookPlace[] Places { get; }
        /// <summary>Optional: the event that gives <see cref="Gift"/> pieces at once (a mission done), by its name; null: none.</summary>
        public string GiftEvent { get; }
        public int Gift { get; }

        public BookRace(Fields f)
        {
            Id = f.String("id"); Name = f.String("name"); Color = f.String("color"); WreckModel = f.String("wreckModel"); ArchiveModel = f.String("archiveModel"); Need = Pieces(f, "need", 1); Wreck = Pieces(f, "wreck", 1); Ship = Pieces(f, "ship", 0); Archive = Pieces(f, "archive", 0);
            BackMinutes = f.Float("backMinutes"); Foes = f.Strings("foes");
            if (Color.Length != 7 || Color[0] != '#') throw f.Bad("color", $"is \"{Color}\", must be #rrggbb");
            if (WreckModel.Length == 0 || ArchiveModel.Length == 0) throw f.Bad("wreckModel", $"or archiveModel is empty");
            if (Name.Length == 0 || Name.Length > 24) throw f.Bad("name", $"is \"{Name}\", must be 1 to 24 characters");
            if (!(BackMinutes >= 1 && BackMinutes <= 10080)) throw f.Bad("backMinutes", $"is {BackMinutes}, must be 1 to 10080");
            Places = f.Records("places", p => new BookPlace(p));
            if (f.Has("giftEvent")) { GiftEvent = f.String("giftEvent"); Gift = Pieces(f, "gift", 1); }
        }

        static int Pieces(Fields f, string name, int least)
        {
            var n = f.Int(name);
            return n >= least && n <= 1000 ? n : throw f.Bad(name, $"is {n}, must be {least} to 1000");
        }

        public static Topic<BookRace> Topic() => new Topic<BookRace>("books", f => new BookRace(f));
    }

    /// <summary>A place where pieces lie: an old wreck, or the system's archive (<see cref="Archive"/>: emptied once, for ever). Its id is in the save, so it is never reused.</summary>
    public sealed class BookPlace
    {
        public string Id { get; }
        public string System { get; }
        public Vec2 At { get; }
        public bool Archive { get; }

        const float Far = 5000f;   // no system is wider

        internal BookPlace(Fields f)
        {
            Id = f.String("id"); System = f.String("system"); At = new Vec2(f.Float("x"), f.Float("y")); Archive = f.Has("archive") && f.Bool("archive");
            if (!(Math.Abs(At.X) <= Far)) throw f.Bad("x", $"is {At.X}, must be -{Far} to {Far}");
            if (!(Math.Abs(At.Y) <= Far)) throw f.Bad("y", $"is {At.Y}, must be -{Far} to {Far}");
            if (Id.Length == 0 || Id.Length > 32) throw f.Bad("id", $"is \"{Id}\", must be 1 to 32 characters");
        }
    }
}
