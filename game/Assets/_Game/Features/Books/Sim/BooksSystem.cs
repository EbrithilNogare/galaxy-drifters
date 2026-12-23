using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Features.Books.Sim
{
    /// <summary>A wreck or an archive with pieces of a race's books: the index of its race and of its place in data/books.json. It is picked up like any wreck (Core's <see cref="Pickup"/>).</summary>
    public struct BookWreck
    {
        public int Race, Place;

        internal static ulong Hash(ulong h, in BookWreck w) => SimHash.Mix(h, ((ulong)(uint)w.Race << 32) | (uint)w.Place);
    }

    /// <summary>Lays the places of its system out, gives their pieces and the ones of the race's ships to the player, and tells the lab when a language has them all. After Combat (it sees the kill), before the lab.</summary>
    public sealed class BooksSystem : ISystem, IHasStores, ISaves
    {
        /// <summary>The size of an old wreck and of the archive, cells (the model is drawn as wide), and how near no wreck comes back, so none appears before the player's eyes.</summary>
        public const float WreckCells = 9f, ArchiveCells = 14f, Unseen = 130f;
        const int FirstTick = 4;   // after the cast of the system (Sol makes it in the first two), so nothing made before it is renumbered

        readonly IReadOnlyList<BookRace> races;
        readonly string system;
        readonly bool scenery;
        readonly int[][] made;           // by race and place: the entity that lies there, 0: none
        readonly long[][] emptied;       // by race and place: the unix second it was emptied, -1: never
        readonly List<int> owed = new List<int>();   // whole books a loaded save does not have in its lab yet (it was written in the tick between)
        readonly Dictionary<int, int> ships = new Dictionary<int, int>();   // the race's ships alive a tick ago: a destroyed one is gone when its kill is told
        Store<BookPieces> pieces;
        Store<BookWreck> wrecks;

        public BooksSystem(IReadOnlyList<BookRace> races, string system, bool scenery)
        {
            this.races = races; this.system = system; this.scenery = scenery;
            made = new int[races.Count][]; emptied = new long[races.Count][];
            for (int r = 0; r < races.Count; r++)
            {
                made[r] = new int[races[r].Places.Length]; emptied[r] = new long[races[r].Places.Length];
                Array.Fill(emptied[r], -1L);
            }
        }

        public void AddStores(World world)
        {
            if (pieces != null) throw new InvalidOperationException("this BooksSystem already belongs to a Simulation: make one per Simulation");
            pieces = world.AddStore<BookPieces>(BookPieces.Hash);
            wrecks = world.AddStore<BookWreck>(BookWreck.Hash);
        }

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            for (int id = 1; id < world.NextId; id++) if (world.Ships.Has(id)) Of(id);   // from the start: the count is shown as 0 too
            for (int id = 1; owed.Count > 0 && id < world.NextId; id++)
                if (pieces.Has(id)) { foreach (var r in owed) sim.Send(new Command(BooksFeature.BookOf(races[r].Id), id)); owed.Clear(); }
            foreach (var e in sim.Events.Items)
            {
                if (e.Type == BooksFeature.Killed && ships.TryGetValue(e.Other, out var race)) Give(sim, e.Entity, race, races[race].Ship, 0, e.Point);
                else if (e.Type == Pickups.Reached && wrecks.Has(e.Other) && world.Pickups.Get(e.Other).Taken == 0) Empty(sim, e.Entity, e.Other);
            }
            Remember(world);
            if (scenery && sim.Tick >= FirstTick && (sim.Tick == FirstTick || sim.Tick % Simulation.TickRate == 0)) LayOut(sim);
        }

        void Remember(World world)
        {
            ships.Clear();
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Npcs.Has(id)) continue;
                var foe = world.Npcs.Get(id).FoeId;
                for (int r = 0; r < races.Count; r++) if (Array.IndexOf(races[r].Foes, foe) >= 0) ships[id] = r;
            }
        }

        void Empty(Simulation sim, int ship, int wreck)
        {
            var w = wrecks.Get(wreck);
            var place = races[w.Race].Places[w.Place];
            sim.World.Pickups.Get(wreck).Taken = sim.Tick;
            emptied[w.Race][w.Place] = place.Archive ? 0L : Math.Max(1L, WallClock.Second(sim));
            Give(sim, ship, w.Race, place.Archive ? races[w.Race].Archive : races[w.Race].Wreck, wreck, sim.World.Bodies.Get(wreck).Pos);
        }

        void Give(Simulation sim, int ship, int race, int n, int from, Vec2 at)
        {
            if (n <= 0 || !sim.World.Ships.Has(ship)) return;
            Add(sim, Of(ship), races[race], race, ship, n, from, at);
        }

        /// <summary>Puts pieces into the ship's count, at most what the language still needs, says so, and hands a whole book to the lab.</summary>
        internal static void Add(Simulation sim, in BookPieces b, BookRace race, int index, int ship, int n, int from, Vec2 at)
        {
            n = Math.Min(n, race.Need - b.Count[index]);
            if (n <= 0) return;
            b.Count[index] += n;
            sim.Emit(new Event(BooksFeature.FoundOf(race.Id), ship, from, at, n));
            if (b.Count[index] < race.Need) return;
            sim.Emit(new Event(BooksFeature.WholeOf(race.Id), ship, value: race.Need));
            sim.Send(new Command(BooksFeature.BookOf(race.Id), ship));   // the lab takes it next tick
        }

        BookPieces Of(int ship)
        {
            if (!pieces.Has(ship))
            {
                var ids = new string[races.Count]; var need = new int[races.Count];
                for (int r = 0; r < races.Count; r++) { ids[r] = races[r].Id; need[r] = races[r].Need; }
                pieces.Set(ship, new BookPieces { Races = ids, Count = new int[races.Count], Need = need });
            }
            return pieces.Get(ship);
        }

        /// <summary>Once a second: every place of this system that has something and no wreck gets one, unless the language is complete, or the player would see it appear.</summary>
        void LayOut(Simulation sim)
        {
            var world = sim.World;
            for (int r = 0; r < races.Count; r++)
                for (int p = 0; p < races[r].Places.Length; p++)
                {
                    var place = races[r].Places[p];
                    if (place.System != system) continue;
                    if (made[r][p] != 0 && !world.Alive(made[r][p])) made[r][p] = 0;
                    if (made[r][p] != 0 || !Full(sim, r, p) || Complete(world, r) || sim.Tick > FirstTick && Seen(world, place.At)) continue;
                    var id = world.Create();
                    world.Bodies.Set(id, Body.At(place.At));
                    world.Pickups.Set(id, new Pickup { Radius = (place.Archive ? ArchiveCells : WreckCells) / 2f, IsWreck = true });
                    wrecks.Set(id, new BookWreck { Race = r, Place = p });
                    made[r][p] = id;
                }
        }

        bool Full(Simulation sim, int race, int place)
        {
            var at = emptied[race][place];
            return at < 0 || at > 0 && WallClock.Second(sim) - at >= (long)(races[race].BackMinutes * 60f);
        }

        /// <summary>Every player here has all of that race's pieces (one player today): nothing more of it lies about.</summary>
        bool Complete(World world, int race)
        {
            var any = false;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Ships.Has(id)) continue;
                if (!pieces.Has(id) || pieces.Get(id).Count[race] < races[race].Need) return false;
                any = true;
            }
            return any;
        }

        static bool Seen(World world, Vec2 at)
        {
            for (int id = 1; id < world.NextId; id++)
                if (world.Ships.Has(id) && world.Bodies.Has(id) && (world.Bodies.Get(id).Pos - at).Length < Unseen) return true;
            return false;
        }

        // ---- the save: the pieces, and which places are empty until when

        public void Save(Simulation sim, int player, SaveData into, long unixNow)
        {
            into.Pieces = new List<SavedFind>(); into.Finds = new List<SavedFind>();
            if (pieces.Has(player))
            {
                var b = pieces.Get(player);
                for (int r = 0; r < b.Races.Length; r++) if (b.Count[r] > 0) into.Pieces.Add(new SavedFind(b.Races[r], b.Count[r]));
            }
            for (int r = 0; r < races.Count; r++)
                for (int p = 0; p < races[r].Places.Length; p++)
                    if (emptied[r][p] >= 0 && !Full(sim, r, p)) into.Finds.Add(new SavedFind(races[r].Places[p].Id, emptied[r][p]));   // one that is full again is not worth a word
        }

        /// <summary>More pieces than the language takes count as all, a race or a place the data does not know is dropped, a time in the future counts as now.</summary>
        public void Load(Simulation sim, int player, SaveData from, long unixNow)
        {
            foreach (var f in from.Pieces)
                for (int r = 0; r < races.Count; r++) if (races[r].Id == f.Id && f.N > 0) 
                    {
                        Of(player).Count[r] = (int)Math.Min(f.N, races[r].Need);
                        if (f.N >= races[r].Need && !from.Lab.Books.Contains(f.Id) && !from.Lab.Done.Contains(f.Id) && from.Lab.Research != f.Id) owed.Add(r);
                    }
            foreach (var f in from.Finds)
                for (int r = 0; r < races.Count; r++)
                    for (int p = 0; p < races[r].Places.Length; p++)
                        if (races[r].Places[p].Id == f.Id) emptied[r][p] = races[r].Places[p].Archive ? 0L : Math.Min(f.N, Math.Max(1L, unixNow));
        }
    }
}
