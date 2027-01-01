using System;
using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Books.Sim;
using GD.Features.Combat.Sim;
using GD.Features.Jump.Sim;
using GD.Features.Lairs.Sim;
using GD.Features.Mining.Sim;
using GD.Features.Missions.Sim;
using GD.Features.Paints.Sim;
using GD.Features.Sol.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>Setik, the Tesk home (docs/design/03-universe-zones.md → Setik): a Frontier under a star inside their finished ring, a station that speaks only Tesk and then sells the best human modules and the Sand paint, and the mission A book for the lab (08-progress.md → Missions).</summary>
    public class SetikTests
    {
        const string Id = "setik", Ledger = "tesk-ledger";
        static readonly DataSet Data = AppSimTests.RepoData();
        static StarSystem Setik => StarSystem.Find(Data, Id);
        static SystemStation Folio => Setik.Stations.Single();
        static string[] Order => Data.Get(MainMission.Topic()).Where(m => !m.Side).Select(m => m.Id).ToArray();   // the main story's list
        static string[] OldOrder => ShroudThreadsTests.OldOrder;
        static MainMission Book => Data.Get(MainMission.Topic()).Single(m => m.Id == Ledger);
        Simulation sim;
        int player;

        void Game(Vec2 at, IEnumerable<string> done = null, Action<SaveData> more = null)
        {
            var save = new SaveData { System = Id, X = at.X, Y = at.Y, Level = 40, Xp = 220000 };
            save.Missions = new MissionsSave { Done = (done ?? Array.Empty<string>()).ToList(), Track = MissionsFeature.Main };
            more?.Invoke(save);
            sim = NewGame.Create(1, Data, out player, save, 0);
            sim.Step(3);
        }

        Orders Now => sim.World.Find<Orders>().Get(player);
        string Next => MissionsFeature.Current(Data, Now)?.Id;
        bool IsOpen(string mission) => MissionsFeature.Side(Data.Get(MainMission.Topic()), Now, mission) != null;
        int Pieces => BookPieces.Of(sim.World, player, "tesk").Have;
        /// <summary>The Tesk of the packs: nobody of the Auditor's lair.</summary>
        int[] Tesk() => Enumerable.Range(1, sim.World.NextId - 1).Where(id => sim.World.Npcs.Has(id) && !sim.World.Find<LairShip>().Has(id)).ToArray();

        string Say(string command)
        {
            sim.Send(new Command(command, player));
            sim.Step(2);
            return sim.World.Find<Purse>().Get(player).Message;
        }

        [Test]
        public void ArcsLeadHereFromTheLeavingAndFromTessarAndOnlyTessarAsksItsToll()
        {
            Assert.That(DataSet.Check(AppSimTests.RepoFiles(), FeatureList.Topics()), Is.Empty);
            Assert.That((Setik.Name, Setik.Star, Setik.Zone, Setik.Stationless, Setik.Toll, Travel.Rule(Data, Id)), Is.EqualTo(("Setik", "yellow", "frontier", false, 0, "")));
            var toll = StarSystem.Find(Data, "tessar").Toll;
            Assert.That(Travel.Gates(Data, Id).ToDictionary(g => g.Target, g => g.Toll), Is.EquivalentTo(new Dictionary<string, int> { ["leaving"] = 0, ["hollow"] = 0, ["tessar"] = toll }));
            Assert.That(Travel.Gates(Data, "leaving").Single(g => g.Target == Id).Toll, Is.Zero);
            Assert.That(Travel.Gates(Data, "tessar").Single(g => g.Target == Id).Toll, Is.EqualTo(toll));
            Assert.That(Data.Get(OreField.Topic()).Single(o => o.System == Id).Ores, Is.EqualTo(new[] { "aurelite", "cryonite" }));
        }

        [Test]
        public void TheStarStandsClearInsideTheInnerSquareOfTheWholeRing()
        {
            var star = Setik.Backdrop.Single(b => b.Sun != null);
            var ring = Setik.Backdrop.Single(b => b.Model == "ringwork_whole");
            Assert.That((ring.At, ring.Depth), Is.EqualTo((star.At, star.Depth)), "the ring stands round the star");
            var half = StarSystem.Find(Data, "tessar").Backdrop.Single(b => b.Model == "ringwork_half");
            Assert.That((ring.Size, ring.Depth), Is.EqualTo((half.Size, half.Depth)), "as big as the one they are still building");
            Assert.That(star.Size, Is.LessThan(0.8f * ring.Size * 23.8f / 89.1f), "the inner square is open for 23.8 of the model's 89.1 cells (art/specs/ringwork_whole.md)");
        }

        [Test]
        public void ThePacksAreFarFromEveryArrivalAndStrongerThanTessarsAndLeaveYouAlone()
        {
            var t = CombatTuning.Of(Data);
            float sight = t.SensorRange / Ships.PixelsPerCell, call = t.PackReach / Ships.PixelsPerCell;
            var arrivals = Travel.Gates(Data, Id).Select(g => Setik.Middle + JumpFeature.Direction(g.Degrees) * (0.9f * Chart.Radius(Data, Setik))).Append(Setik.Start).Append(Folio.At).Append(Book.Goal.At);
            foreach (var h in Setik.Homes)
            {
                foreach (var from in arrivals) Assert.That((h.At - from).Length, Is.GreaterThan(sight + h.Radius), h.Id);
                foreach (var o in Setik.Homes.Where(o => o != h)) Assert.That((h.At - o.At).Length, Is.GreaterThan(call + h.Radius + o.Radius), "two packs, not one");
            }
            float Strength(string system) => StarSystem.Find(Data, system).Cast.Sum(c => Data.Get(Foe.Topic()).Single(f => f.Id == c.Foe).Dps);
            Assert.That(Strength(Id), Is.GreaterThan(1.3f * Strength("tessar")));
            Game(Setik.Start);
            var tesk = Tesk();
            Assert.That((tesk.Length, tesk.Count(id => sim.World.Npcs.Get(id).FoeId == "tesk_warship")), Is.EqualTo((44, 17)));
            Assert.That(tesk.All(id => sim.World.Npcs.Get(id).FoeId.StartsWith("tesk", StringComparison.Ordinal)), Is.True);
            for (var i = 0; i < 20 * Simulation.TickRate; i++)
            {
                sim.World.Bodies.Get(player) = Body.At(new Vec2(0f, -600f));
                sim.World.Bodies.Get(tesk[0]) = Body.At(new Vec2(12f, -600f));
                sim.Step();
            }
            foreach (var id in tesk) Assert.That((sim.World.Find<Fighter>().Get(id).Angry, sim.World.Find<Fighter>().Get(id).Alert), Is.EqualTo((false, 0)), "calm until shot");
        }

        [Test]
        public void FourWrecksAndAnArchiveHoldPiecesOfTheirBooks()
        {
            var here = Data.Get(BookRace.Topic()).Single(b => b.Id == "tesk").Places.Where(p => p.System == Id).ToArray();
            Assert.That((here.Count(p => !p.Archive), here.Count(p => p.Archive)), Is.EqualTo((4, 1)));
        }

        [Test]
        public void TheStationBesideTheArrivalTradesOnlyWithWhoSpeaksTesk()
        {
            Assert.That((Folio.Race, Folio.Model), Is.EqualTo(("tesk", "astation_tesk")));
            Assert.That((Folio.At - Setik.Start).Length - Folio.Cells / 2f, Is.InRange(0f, 40f));
            Game(Folio.At, null, s => s.Lode = 9000000);
            sim.World.Find<Hold>().Get(player).Items.Add("iron", 50);
            Assert.That(Say(TradeFeature.Sell), Is.EqualTo("They speak only Tesk."));
            Assert.That(Say(TradeFeature.BuyOf("cargo", 3)), Is.EqualTo("They speak only Tesk."));
            Assert.That(Say(TradeFeature.Cell), Is.Null, "fuel cells need no words");
        }

        /// <summary>What the player gets for a hold of ore at a station whose language is known.</summary>
        int Sold(string system, SystemStation station, string race)
        {
            Game(station.At, null, s => { s.System = system; s.Lode = 0; s.Lab.Done.Add(race); });
            sim.World.Find<Hold>().Get(player).Items.Add("aurelite", 100);
            Assert.That(Say(TradeFeature.Sell), Is.Null);
            return sim.World.Find<Purse>().Get(player).Lode;
        }

        [Test]
        public void ItsMarketPaysAsEveryOther() =>
            Assert.That(Sold(Id, Folio, "tesk"), Is.EqualTo(Sold("trikk", StarSystem.Find(Data, "trikk").Stations[0], "krett")).And.GreaterThan(0));

        [Test]
        public void ItSellsItsOwnTwoAndSixHumanModulesAtLeastAsGoodAsHarkAndBloom()
        {
            var shop = TradeFeature.ShopAt(Data, Folio.Name).Items.ToDictionary(i => i.Module, i => i.Mark);
            Assert.That(shop.Keys, Is.EquivalentTo(new[] { "vault", "ledger", "thruster", "cargo", "shield", "generator", "laser", "heavy" }));
            foreach (var other in new[] { "Hark Station", "Bloom Station" })
                foreach (var i in TradeFeature.ShopAt(Data, other).Items) if (shop.TryGetValue(i.Module, out var mark)) Assert.That(mark, Is.GreaterThanOrEqualTo(i.Mark), i.Module);
        }

        [Test]
        public void OnlyThisStationSellsTheSandPaintAndOnlyToWhoSpeaksTesk()
        {
            foreach (var p in Paint.All(Data).Where(p => p.Station != null))
                Assert.That(Data.Get(StarSystem.Topic()).Single(s => s.Name == p.Where).Stations.Select(s => s.Name), Does.Contain(p.Station), p.Id);
            string Buy()
            {
                sim.Send(new Command(PaintsFeature.BuyOf("sand"), player));
                sim.Step(2);
                return sim.World.Find<Wardrobe>().Get(player).Message;
            }
            Game(Folio.At, null, s => s.Lode = 100000);
            Assert.That(Buy(), Is.EqualTo("They speak only Tesk."));
            Game(Folio.At, null, s => { s.Lode = 100000; s.Lab.Done.Add("tesk"); });
            Assert.That((Buy(), PaintsFeature.Owns(Data, sim.World, player, "sand")), Is.EqualTo(((string)null, true)));
            Game(StarSystem.Find(Data, "sol").Stations[0].At, null, s => { s.System = "sol"; s.Lode = 100000; });
            Assert.That((Buy(), PaintsFeature.Owns(Data, sim.World, player, "sand")), Is.EqualTo(("Only at Folio Station, Setik.", false)));
        }

        [Test]
        public void TheLostShipHoldsTwentyPiecesOnce()
        {
            var at = Array.IndexOf(Order, Ledger);
            Assert.That((Order[at - 1], Order[at + 1]), Is.EqualTo(("lights-off", "to-keep-the-relay")), "the year plan's order");
            Assert.That(Setik.Backdrop.Any(b => b.Model == "tesk_warship" && (b.At - Book.Goal.At).Length < 10f), Is.True, "a ship lies there");
            Game(Setik.Start, Order.Take(at));
            Assert.That((Next, Pieces), Is.EqualTo((Ledger, 0)));
            sim.World.Bodies.Get(player) = Body.At(Book.Goal.At);
            sim.Step(2);
            Assert.That((Next, Pieces, IsOpen("voice-dark")), Is.EqualTo(("to-keep-the-relay", 20, true)), "and the voice opens beside the story");
            var save = GameSave.Capture(sim, player, new SaveData(), 0);
            sim = NewGame.Create(1, Data, out player, save, 0);
            sim.Step(5);
            Assert.That((Next, Pieces), Is.EqualTo(("to-keep-the-relay", 20)), "a loaded game gives no second gift");
        }

        [TestCase(90, false, 100)]
        [TestCase(100, false, 100)]
        [TestCase(100, true, 100)]
        public void WhoHasMostOfTheBookOrSpeaksTeskLosesNothingByTheGift(int had, bool speaks, int has)
        {
            Game(Setik.Start, Order.Take(Array.IndexOf(Order, Ledger)), s => { s.Pieces.Add(new SavedFind("tesk", had)); if (speaks) s.Lab.Done.Add("tesk"); });
            Assert.That((Next, Pieces), Is.EqualTo((Ledger, had)));
            sim.World.Bodies.Get(player) = Body.At(Book.Goal.At);
            sim.Step(2);
            Assert.That((Next, Pieces), Is.EqualTo(("to-keep-the-relay", has)));
        }

        [Test]
        public void NoJumpIsOfferedAtTheLostShipNorAtAnyPlaceWithBooks()
        {
            Game(Setik.Start);
            var places = Data.Get(BookRace.Topic()).Single(b => b.Id == "tesk").Places.Where(p => p.System == Id).Select(p => p.At).Append(Book.Goal.At);
            foreach (var at in places)
            {
                sim.World.Bodies.Get(player) = Body.At(at);
                Assert.That(JumpFeature.Of(sim).GateOf(sim.World, player), Is.EqualTo(-1), $"{at}");
            }
        }

        /// <summary>Saves made before this mission was in the game: what is done stays done, with everything it gave; the new mission is the one missing, and after it the story goes on where it was.</summary>
        [TestCase("voice-dark")]
        [TestCase("their-harbour")]
        [TestCase("the-listener")]
        [TestCase(null)]
        public void AnOldSaveThatIsPastThisMissionKeepsItsProgressAndGoesOnWhereItWas(string was)
        {
            var done = OldOrder.TakeWhile(id => id != was).Where(id => id != Ledger).ToArray();
            var old = new SaveData { System = Id, X = Setik.Start.X, Y = Setik.Start.Y, Level = 40, Xp = 220000, Lode = 777, Missions = new MissionsSave { Done = done.ToList(), Track = was == null ? "" : MissionsFeature.Main } };
            var rules = GameSave.Rules(Data);
            sim = NewGame.Create(1, Data, out player, Save.Read(Save.Write(old, rules), rules), 0);
            sim.Step(3);
            Assert.That(Now.MainDone.Concat(Now.SideDone), Is.EquivalentTo(done));
            Assert.That(Techs.Has(sim.World, player, "umbra-harbour"), Is.EqualTo(done.Contains("their-harbour")), "an opened harbour stays open");
            Assert.That((Next, sim.World.Find<Purse>().Get(player).Lode), Is.EqualTo((Ledger, 777)), "nothing is paid again");
            sim.World.Bodies.Get(player) = Body.At(Book.Goal.At);
            sim.Step(2);
            var next = Order.FirstOrDefault(id => id != Ledger && !done.Contains(id));
            Assert.That((Next, Pieces, Now.MainDone.Count + Now.SideDone.Count), Is.EqualTo((next, 20, done.Length + 1)));
            if (was != null) Assert.That(IsOpen(was), Is.True, "what was current then is open beside the story");
        }
    }
}
