using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Books.Sim;
using GD.Features.Combat.Sim;
using GD.Features.Missions.Sim;
using GD.Features.Sol.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>Lohun, the Oolm home (docs/design/03-universe-zones.md → The Leaving): dark, one arc from the Leaving, a station that speaks Oolm, their books, and its two missions: Out of the dark, and Lights off, a trail through their middle that must be flown unseen.</summary>
    public class LohunTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static StarSystem Lohun => StarSystem.Find(Data, "lohun");
        static MainMission Trail => Data.Get(MainMission.Topic()).Single(m => m.Id == "lights-off");
        Simulation sim;
        int player;

        void Game(Vec2 at, string next, string system = "lohun", int progress = 0, int steps = 3)
        {
            var save = new SaveData { System = system, X = at.X, Y = at.Y, Level = 40, Xp = 220000 };
            save.Missions = new MissionsSave { Done = Data.Get(MainMission.Topic()).Select(m => m.Id).TakeWhile(id => id != next).ToList(), Track = MissionsFeature.Main, Progress = progress };
            sim = NewGame.Create(1, Data, out player, save, 0);
            if (steps > 0) sim.Step(steps);
        }

        ref Orders Now => ref sim.World.Find<Orders>().Get(player);
        void Put(Vec2 at) => sim.World.Bodies.Get(player) = Body.At(at);

        /// <summary>One Oolm brought beside the player, everyone else far away.</summary>
        int Alone(float away)
        {
            var oolm = Enumerable.Range(1, sim.World.NextId - 1).Where(id => sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).FoeId == "oolm_scout").ToArray();
            for (var i = 1; i < oolm.Length; i++) sim.World.Bodies.Get(oolm[i]) = Body.At(new Vec2(5000f + 200f * i, 5000f));
            sim.World.Bodies.Get(oolm[0]) = Body.At(sim.World.Bodies.Get(player).Pos + new Vec2(0f, away));
            return oolm[0];
        }

        [Test]
        public void ItIsTheDarkOolmHomeOnTheWayFromTheLeavingToUlohAndItsStationSpeaksOolm()
        {
            Assert.That(DataSet.Check(AppSimTests.RepoFiles(), FeatureList.Topics()), Is.Empty);
            Assert.That((Lohun.Zone, Travel.Rule(Data, "lohun"), Lohun.Stations.Single().Race), Is.EqualTo(("badlands", "dark", "oolm")));
            Assert.That(Travel.Gates(Data, "lohun").Select(g => g.Target), Is.EquivalentTo(new[] { "leaving", "uloh", "scar" }));
            Assert.That(Travel.Gates(Data, "leaving").Select(g => g.Target), Is.EquivalentTo(new[] { "lohun", "uloh", "tessar", "scar", "setik", "hollow" }));
            Assert.That(TradeFeature.ShopAt(Data, Lohun.Stations[0].Name), Is.Not.Null);
            Assert.That((Lohun.Stations[0].At - Lohun.Start).Length - Lohun.Stations[0].Cells / 2f, Is.InRange(0f, 40f));
            Assert.That(Lohun.Backdrop.Count(b => b.Sun != null), Is.EqualTo(2), "two brown dwarfs");
        }

        [Test]
        public void ThePacksAreFarFromTheArrivalAndFromEachOther()
        {
            var t = CombatTuning.Of(Data);
            foreach (var h in Lohun.Homes)
            {
                Assert.That((h.At - Lohun.Start).Length, Is.GreaterThan(230f), h.Id);
                foreach (var o in Lohun.Homes.Where(o => o != h)) Assert.That((h.At - o.At).Length, Is.GreaterThan(t.PackReach / Ships.PixelsPerCell + h.Radius + o.Radius), "two packs, not one");
            }
        }

        [Test]
        public void TheLastOfTheLightGivesTwentyOolmPieces()
        {
            Game(Lohun.Start, "out-dark");
            Put(Data.Get(MainMission.Topic()).Single(m => m.Id == "out-dark").Goal.At);
            sim.Step(3);
            Assert.That((Now.MainDone.Contains("out-dark"), BookPieces.Of(sim.World, player, "oolm").Have), Is.EqualTo((true, 20)));
        }

        [Test]
        public void TheFirstMarkPutsTheLightsOutAndTheLastOneGivesTheDrive()
        {
            Game(Lohun.Start, "lights-off");
            Assert.That(LightsOut.Is(sim.World, player), Is.False);
            for (var i = 0; i < Trail.N; i++)
            {
                Alone(200f);
                Put(Trail.Marks[i].At);
                sim.Step(2);
                if (i < Trail.N - 1) Assert.That((Now.Progress, LightsOut.Of(sim.World, player)), Is.EqualTo((i + 1, Trail.Unseen)), "mark " + i);
            }
            Assert.That((Now.MainDone.Contains("lights-off"), Techs.Has(sim.World, player, "lightless-drive")), Is.EqualTo((true, true)));
            Assert.That(LightsOut.Is(sim.World, player), Is.False, "the trail is flown: the lights are on again");
        }

        [TestCase(15f, false)]
        [TestCase(9f, true)]
        public void WithTheLightsOffAnOolmFindsTheShipOnlyFromVeryNearAndThatStartsItOver(float away, bool found)
        {
            Game(Trail.Marks[0].At, "lights-off");
            Assert.That(Now.Progress, Is.EqualTo(1));
            Put(new Vec2(-125f, -150f));
            var one = Alone(away);
            for (var i = 0; i < Simulation.Ticks(CombatTuning.Of(Data).AlertSeconds + 1.5f); i++) { Put(new Vec2(-125f, -150f)); sim.World.Bodies.Get(one) = Body.At(new Vec2(-125f, -150f + away)); sim.Step(); }
            Assert.That((Now.Progress, LightsOut.Is(sim.World, player)), Is.EqualTo(found ? (0, false) : (1, true)));
        }

        [Test]
        public void WithTheLightsOnTheSameOolmWouldHaveSeenIt()
        {
            Game(new Vec2(-125f, -150f), "out-dark");
            var one = Alone(15f);
            for (var i = 0; i < Simulation.Ticks(CombatTuning.Of(Data).AlertSeconds + 1.5f); i++) { Put(new Vec2(-125f, -150f)); sim.World.Bodies.Get(one) = Body.At(new Vec2(-125f, -135f)); sim.Step(); }
            Assert.That(sim.World.Find<Fighter>().Get(one).Angry, Is.True);
        }

        [Test]
        public void AFightOrAnotherSystemStartsItOver()
        {
            Game(Trail.Marks[0].At, "lights-off");
            sim.World.Ships.Get(player).CombatUntil = sim.Tick + 30;
            Assert.That(Told(10), Is.EqualTo(1), "said once, not in every tick of the fight");
            Assert.That((Now.Progress, LightsOut.Is(sim.World, player)), Is.EqualTo((0, false)), "also at the first mark itself, while the fight lasts");
            sim.Step(40);
            Assert.That(Now.Progress, Is.EqualTo(1), "over: the lights go off again");
            Game(StarSystem.Find(Data, "leaving").Start, "lights-off", "leaving", 3);
            Assert.That((Now.Progress, LightsOut.Is(sim.World, player)), Is.EqualTo((0, false)));
            Game(StarSystem.Find(Data, "leaving").Start, "lights-off", "leaving", 3, 0);
            Assert.That(Told(5), Is.EqualTo(0), "who flies away was not seen");
        }

        /// <summary>How often the pilot is told in the next ticks that somebody saw the ship.</summary>
        int Told(int ticks)
        {
            var n = 0;
            for (var i = 0; i < ticks; i++) { sim.Step(); foreach (var e in sim.Events.Items) if (e.Type == MissionsFeature.Spotted && e.Entity == player) n++; }
            return n;
        }

        [Test]
        public void ItsOwnGunsGiveTheShipAway()
        {
            Game(Trail.Marks[0].At, "lights-off");
            Put(new Vec2(-125f, -150f));
            var one = Alone(20f);
            sim.World.Cloaks.Set(one, default);
            sim.World.Find<Fighter>().Get(one).Shown = 100000;
            sim.Send(new Command(Combat.Fire, one));
            for (var i = 0; i < 3 * Simulation.TickRate && Now.Progress > 0; i++) sim.Step();
            Assert.That((Now.Progress, LightsOut.Is(sim.World, player)), Is.EqualTo((0, false)));
        }

        [Test]
        public void ASavedGameGoesOnInTheDark()
        {
            Game(new Vec2(-125f, 40f), "lights-off", progress: 1);
            Alone(200f);
            sim.Step(2);
            Assert.That((Now.Progress, LightsOut.Is(sim.World, player)), Is.EqualTo((1, true)));
        }
    }
}
