using System.Collections.Generic;
using System.Linq;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Books.Sim;
using NUnit.Framework;

namespace GD.Features.Books.Tests
{
    /// <summary>The pieces of alien books (docs/design/09-world.md → Languages): wrecks that come back, the archive that does not, ships of the race, the whole book in the lab, the save.</summary>
    public class BooksTests
    {
        const long Now = 1_765_432_100;
        static readonly DataSet Data = AppSimTests.RepoData();
        static BookRace Krett => Data.Get(BookRace.Topic()).Single(r => r.Id == "krett");

        static Simulation Game(out int player, SaveData save = null, long now = Now)
        {
            save ??= new SaveData { System = "swallow", X = 70, Y = 0, Level = 14 };
            var sim = NewGame.Create(1, Data, out player, save, now);
            sim.Step(6);
            return sim;
        }

        static int[] Wrecks(Simulation sim) => Enumerable.Range(1, sim.World.NextId - 1).Where(id => sim.World.Alive(id) && sim.World.Find<BookWreck>().Has(id)).ToArray();
        static int Have(Simulation sim, int player) => BookPieces.Of(sim.World, player, "krett").Have;
        static bool IsArchive(Simulation sim, int id) => Krett.Places[sim.World.Find<BookWreck>().Get(id).Place].Archive;

        static void Take(Simulation sim, int player, int wreck)
        {
            sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(wreck).Pos);
            sim.Send(new Command(Pickups.Take, wreck));
            sim.Step(3);
        }

        [Test]
        public void TheSwallowHasFourWrecksAndAnArchiveFarFromTheArrivalAndSolHasNone()
        {
            var sim = Game(out _);
            Assert.That((Wrecks(sim).Length, Wrecks(sim).Count(id => IsArchive(sim, id))), Is.EqualTo((5, 1)));
            foreach (var id in Wrecks(sim)) Assert.That((sim.World.Bodies.Get(id).Pos - new Vec2(70, 0)).Length, Is.GreaterThan(BooksSystem.Unseen));
            Assert.That(Wrecks(Game(out _, new SaveData { System = "sol" })), Is.Empty);
            Assert.That(Data.Get(BookRace.Topic()).SelectMany(r => r.Places).Select(p => p.Id), Is.Unique);
            Assert.That(Data.Get(BookRace.Topic()).SelectMany(r => r.Foes), Is.SubsetOf(Data.Ids("foes").ToArray()));
        }

        [Test]
        public void AWreckGivesFiveOnceAndTheArchiveTen()
        {
            var sim = Game(out var player);
            var wreck = Wrecks(sim).First(id => !IsArchive(sim, id));
            Take(sim, player, wreck);
            Assert.That(Have(sim, player), Is.EqualTo(5));
            sim.Step(90);
            Assert.That((Have(sim, player), sim.World.Alive(wreck)), Is.EqualTo((5, false)), "taken once, then gone");
            Take(sim, player, Wrecks(sim).Single(id => IsArchive(sim, id)));
            Assert.That(Have(sim, player), Is.EqualTo(15));
        }

        [Test]
        public void AnEmptiedWreckIsBackAfterAnHourWhenNobodyLooksAndTheArchiveNever()
        {
            var sim = Game(out var player);
            foreach (var id in Wrecks(sim).ToArray()) Take(sim, player, id);
            sim.Step(120);
            Assert.That(Wrecks(sim), Is.Empty);
            var save = GameSave.Capture(sim, player, null, Now + 100);
            Assert.That((save.Pieces.Single().N, save.Finds.Count), Is.EqualTo((30L, 5)));
            save = Core.Sim.Save.Read(Core.Sim.Save.Write(save, GameSave.Rules(Data)), GameSave.Rules(Data));
            save.X = 70; save.Y = 0;
            Assert.That(Wrecks(Game(out _, save, Now + 1800)), Is.Empty, "half an hour: still empty, also after leaving and coming back");
            var later = Game(out var q, save, Now + 3700);
            Assert.That((Wrecks(later).Length, Wrecks(later).Any(id => IsArchive(later, id))), Is.EqualTo((4, false)));
            Assert.That(Have(later, q), Is.EqualTo(30));
            var after = GameSave.Capture(later, q, save, Now + 3700);
            Assert.That(after.Finds.Select(f => f.Id), Is.EqualTo(new[] { "swallow-archive" }), "only the archive is still worth a word");
        }

        [Test]
        public void NoWreckComesBackBeforeThePlayersEyes()
        {
            var place = Krett.Places[0];
            var save = new SaveData { System = "swallow", X = place.At.X + 20, Y = place.At.Y, Level = 14, Finds = { new SavedFind(place.Id, Now - 3595) } };
            var sim = Game(out var player, save);
            void Hold(Vec2 at, int ticks) { for (int i = 0; i < ticks; i++) { sim.World.Bodies.Get(player) = Body.At(at); sim.Step(); } }
            Hold(place.At + new Vec2(20, 0), 600);
            Assert.That(Wrecks(sim), Has.Length.EqualTo(4));
            Hold(new Vec2(-20, -60), 60);
            Assert.That(Wrecks(sim), Has.Length.EqualTo(5));
        }

        [Test]
        public void TheHundredthPieceIsTheWholeBookInTheLabAndNothingMoreLiesAbout()
        {
            var sim = Game(out var player, new SaveData { System = "swallow", X = 70, Y = 0, Level = 14, Pieces = { new SavedFind("krett", 97) } });
            Assert.That(BookPieces.Of(sim.World, player, "krett"), Is.EqualTo((97, 100)));
            Take(sim, player, Wrecks(sim).First(id => !IsArchive(sim, id)));
            Assert.That(Have(sim, player), Is.EqualTo(100), "never more");
            var save = GameSave.Capture(sim, player, null, Now);
            Assert.That(save.Lab.Books, Is.EqualTo(new[] { "krett" }));
            save.X = 70; save.Y = 0;
            Assert.That(Wrecks(Game(out _, save, Now + 99999)), Is.Empty);
        }

        [Test]
        public void AWholeBookTheLabMissedIsHandedOverAfterALoadAndAKnownLanguageIsNot()
        {
            var save = new SaveData { System = "swallow", X = 70, Y = 0, Level = 14, Pieces = { new SavedFind("krett", 100) } };
            var sim = Game(out var player, save);
            Assert.That(GameSave.Capture(sim, player, null, Now).Lab.Books, Is.EqualTo(new[] { "krett" }));
            save.Lab.Done.Add("krett");
            sim = Game(out player, save);
            Assert.That(GameSave.Capture(sim, player, null, Now).Lab.Books, Is.Empty);
        }

        [Test]
        public void ASaveWithWhatTheDataDoesNotKnowStillLoads()
        {
            var save = new SaveData { System = "swallow", X = 70, Y = 0, Pieces = { new SavedFind("martian", 5), new SavedFind("krett", 5000) }, Finds = { new SavedFind("atlantis-1", 5), new SavedFind("swallow-1", Now * 2) } };
            var sim = Game(out var player, save);
            Assert.That(Have(sim, player), Is.EqualTo(100));
            var again = GameSave.Capture(sim, player, null, Now);
            Assert.That((again.Pieces.Single().Id, again.Finds.Single().Id, again.Finds.Single().N), Is.EqualTo(("krett", "swallow-1", Now)), "a time in the future counts as now");
        }
    }
}
