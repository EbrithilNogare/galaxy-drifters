using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Books.Sim;
using GD.Features.Sol.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>An alien station trades only with who speaks its language (docs/design/09-world.md → Languages; the user, 2026-12-22): no modules, no paints, no cargo; fuel cells, repair and one's own things as everywhere.</summary>
    public class LanguageDoorsTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();

        static Simulation Game(string station, out int player, params string[] known)
        {
            var at = StarSystem.Find(Data, "kilns").Stations.Single(s => s.Name == station).At;
            var save = new SaveData { System = "kilns", X = at.X, Y = at.Y, Level = 40, Lode = 1000000 };
            save.Lab.Done.AddRange(known);
            var sim = NewGame.Create(1, Data, out player, save, 0);
            sim.Step(3);
            sim.World.Find<Hold>().Get(player).Items.Add("iron", 50);
            return sim;
        }

        static string Say(Simulation sim, int player, string command)
        {
            sim.Send(new Command(command, player));
            sim.Step(2);
            return sim.World.Find<Purse>().Get(player).Message;
        }

        static string AnItem(string station) { var i = TradeFeature.ShopAt(Data, station).Items.First(x => x.Mark == 1); return TradeFeature.BuyOf(i.Module, i.Mark); }

        [Test]
        public void WithoutKrettFlintStationSellsOnlyFuelCells()
        {
            var sim = Game("Flint Station", out var p);
            Assert.That(Say(sim, p, TradeFeature.Sell), Is.EqualTo("They speak only Krett."));
            Assert.That(Say(sim, p, AnItem("Flint Station")), Is.EqualTo("They speak only Krett."));
            Assert.That(Say(sim, p, TradeFeature.Resell + ":laser:1"), Is.EqualTo("They speak only Krett."));
            Assert.That((sim.World.Find<Hold>().Get(p).Items.Of("iron"), sim.World.Find<Purse>().Get(p).Lode), Is.EqualTo((50, 1000000)));
            Assert.That(Say(sim, p, TradeFeature.Cell), Is.Null);
        }

        [Test]
        public void NoPaintIsSoldEither()
        {
            foreach (var known in new[] { false, true })
            {
                var sim = Game("Flint Station", out var p, known ? new[] { "krett" } : new string[0]);
                var paint = Data.Get(GD.Features.Paints.Sim.Paint.Topic()).First(x => x.Price > 0).Id;
                sim.Send(new Command(GD.Features.Paints.Sim.PaintsFeature.BuyOf(paint), p));
                sim.Step(2);
                Assert.That(GD.Features.Paints.Sim.PaintsFeature.Owns(Data, sim.World, p, paint), Is.EqualTo(known));
            }
        }

        [Test]
        public void EachLanguageOpensItsOwnStationsOnly()
        {
            var sim = Game("Flint Station", out var p, "krett");
            Assert.That(Say(sim, p, TradeFeature.Sell), Is.Null);
            Assert.That(Say(sim, p, AnItem("Flint Station")), Is.Null);
            sim = Game("Loom Station", out p);
            Assert.That(Say(sim, p, TradeFeature.Sell), Is.EqualTo("They speak only Wenna."));
            sim = Game("Loom Station", out p, "wenna");
            Assert.That(Say(sim, p, TradeFeature.Sell), Is.Null);
        }

        [Test]
        public void TheDoorOpensWhenTheLabIsDone()
        {
            var sim = Game("Flint Station", out var p);
            Dock.At(sim.World, sim.World.Bodies.Get(p).Pos, out var dock);
            Assert.That(Speech.Of(sim.World, p, "krett"), Is.EqualTo(Tongue.Unknown));
            sim.Send(new Command("lab.book:krett", p)); sim.Step(2);
            Assert.That(Speech.Of(sim.World, p, "krett"), Is.EqualTo(Tongue.HasBook));
            sim.Send(new Command("lab.study:krett", p)); sim.Step(2);
            Assert.That((Speech.Of(sim.World, p, "krett"), Speech.Hint(sim.World, p, dock)), Is.EqualTo((Tongue.Studied, "The lab is studying their book.")));
            sim.Send(new Command("lab.away:601", p)); sim.Step(2);
            Assert.That((Speech.Locked(sim.World, p, dock), Speech.WhyNot(sim.World, p, dock)), Is.EqualTo((false, (string)null)));
        }

        /// <summary>The user's rule for this story: never a lock whose key cannot be found.</summary>
        [Test]
        public void EveryRaceWhoseStationIsLockedHasEnoughPiecesToFind()
        {
            var races = Data.Get(BookRace.Topic());
            var locked = Data.Get(StarSystem.Topic()).SelectMany(s => s.Stations).Where(s => s.Race != null).ToArray();
            Assert.That(locked.Select(s => s.Name), Is.EqualTo(new[] { "Flint Station", "Loom Station", "Splinter Station", "Skein Station", "Bloom Station", "Hark Station", "Folio Station" }));
            foreach (var s in locked)
            {
                if (s.Opens != null)   // no language: a mission opens it (the Umbra)
                {
                    Assert.That(Data.Get(GD.Features.Missions.Sim.MainMission.Topic()).Any(m => m.Gives == s.Opens), Is.True, s.Name + " opens with a mission");
                    continue;
                }
                var race = races.Single(r => r.Id == s.Race);
                Assert.That(race.Name, Is.EqualTo(Speech.NameOf(s.Race)));
                Assert.That(race.Places.Count(x => !x.Archive), Is.GreaterThan(0), "wrecks that come back: the pieces never run out");
                Assert.That(Data.Get(GD.Features.Lab.Sim.Research.Topic()).Any(t => t.Id == s.Race), Is.True);
            }
        }
    }
}
