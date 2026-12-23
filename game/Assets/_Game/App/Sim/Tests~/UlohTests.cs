using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Missions.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>Uloh and the Umbra (docs/design/04-combat-death.md → The Umbra): they hear ships instead of seeing them, and their harbour opens to a ship that comes slowly.</summary>
    public class UlohTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static StarSystem Uloh => StarSystem.Find(Data, "uloh");
        static MainMission Of(string id) => Data.Get(MainMission.Topic()).Single(m => m.Id == id);
        static readonly Vec2 Empty = new Vec2(300f, -500f);   // nobody lives there
        Simulation sim;
        int player;

        void Game(Vec2 at, string next)
        {
            var kit = StartKit.Of(Data);
            var save = new SaveData { System = "uloh", X = at.X, Y = at.Y, Level = 40, Xp = 220000, Flying = kit.Ship };
            save.Ships[0].Id = kit.Ship;
            foreach (var (module, mark, count) in kit.Modules) save.Stock.Add(new Stocked(module, mark, count));
            save.Setups.Add(new ShipSetup { Ship = kit.Ship, Fitting = new System.Collections.Generic.List<Placed>(kit.Fitting) });
            save.Missions = new MissionsSave { Done = Data.Get(MainMission.Topic()).Select(m => m.Id).TakeWhile(id => id != next).ToList(), Track = MissionsFeature.Main };
            sim = NewGame.Create(1, Data, out player, save, 0);
            sim.Step(3);
            Assert.That(Top, Is.GreaterThan(1f), "the ship has an engine");
        }

        ref Orders Now => ref sim.World.Find<Orders>().Get(player);
        float Top => Ships.Cells(sim.World.Stats.Get(player).Speed) * Conditions.SpeedOf(sim.World, player);

        /// <summary>One Umbra beside the player for <paramref name="seconds"/>, both held where they are, the ship at that share of its top speed: does it attack?</summary>
        bool Heard(float away, float throttle, System.Action each = null, float seconds = 3f)
        {
            var umbra = Enumerable.Range(1, sim.World.NextId - 1).Where(id => sim.World.Npcs.Has(id)).ToArray();
            var one = umbra.First(id => sim.World.Npcs.Get(id).FoeId == "umbra_scout");
            for (var i = 0; i < umbra.Length; i++) if (umbra[i] != one) sim.World.Bodies.Get(umbra[i]) = Body.At(new Vec2(5000f + 200f * i, 5000f));
            for (var i = 0; i < seconds * Simulation.TickRate; i++)
            {
                sim.World.Bodies.Get(player) = new Body { Pos = Empty, Vel = new Vec2(0f, Top * throttle) };
                sim.World.Bodies.Get(one) = Body.At(Empty + new Vec2(away, 0f));
                each?.Invoke();
                sim.Step();
            }
            return sim.World.Find<Fighter>().Get(one).Angry;
        }

        [Test]
        public void ItIsDarkAndLeadsToLohunAndTheLeaving()
        {
            Assert.That(Travel.Gates(Data, "uloh").Select(g => g.Target), Is.EquivalentTo(new[] { "lohun", "leaving" }));
            Game(Uloh.Start, "voice-dark");
            Assert.That(sim.World.Conditions.Get(player).View, Is.GreaterThan(0f));
        }

        [TestCase(50f, 1f, true)]
        [TestCase(50f, .5f, false)]
        [TestCase(30f, .5f, true)]
        [TestCase(16f, 0f, false)]
        [TestCase(10f, 0f, true)]
        public void TheyHearAFastShipFromFarAndADriftingOneOnlyFromNear(float away, float throttle, bool heard)
        {
            Game(Empty, "voice-dark");
            Assert.That(Heard(away, throttle), Is.EqualTo(heard));
        }

        [Test]
        public void ACloakAndLightsOffDoNotHideTheShip()
        {
            Game(Empty, "voice-dark");
            Assert.That(Heard(50f, 1f, () =>
            {
                sim.World.Cloaks.Set(player, new Cloaked { Left = 1000 });
                sim.World.Find<LightsOut>().Set(player, new LightsOut { Seen = .1f });
            }), Is.True);
        }

        [Test]
        public void GunsAreAsLoudAsFullSpeed()
        {
            Game(Empty, "voice-dark");
            Assert.That(CombatSystem.Loudness(sim.World, player), Is.LessThan(.3f));
            sim.World.Find<Fighter>().Get(player).Firing = true;
            Assert.That(CombatSystem.Loudness(sim.World, player), Is.EqualTo(1f));
        }

        [Test]
        public void TheHarbourTradesWithNobodyUntilTheirMissionIsDone()
        {
            Game(Uloh.Stations[0].At, "their-harbour");
            sim.World.Bodies.Get(player) = Body.At(Uloh.Start);
            Assert.That(Dock.At(sim.World, Uloh.Stations[0].At, out var dock), Is.True);
            sim.Step(2);
            if (!Now.MainDone.Contains("their-harbour")) Assert.That((Speech.Locked(sim.World, player, dock), Speech.WhyNot(sim.World, player, dock), Speech.Hint(sim.World, player, dock)), Is.EqualTo((true, "The harbour is shut.", "The Umbra open it to a ship they trust.")));
            Game(Uloh.Start, "nothing");
            Assert.That(Speech.Locked(sim.World, player, dock), Is.False);
        }

        /// <summary>Flies from <paramref name="from"/> cells out to the harbour at that share of the top speed; true once the mission is done.</summary>
        bool ComeIn(float from, float throttle)
        {
            var goal = Of("their-harbour").Goal.At;
            var step = Top * throttle * Simulation.Dt;
            for (var away = from; away > 0f; away -= step)
            {
                sim.World.Bodies.Get(player) = new Body { Pos = goal + new Vec2(away, 0f), Vel = new Vec2(-Top * throttle, 0f) };
                sim.Step();
                foreach (var e in sim.Events.Items) if (e.Type == MissionsFeature.TooLoud) told++;
                if (Now.MainDone.Contains("their-harbour")) return true;
            }
            return false;
        }

        int told;

        [Test]
        public void ASlowShipIsLetInAndAFastOneIsNotUntilItComesAgain()
        {
            told = 0;
            Game(Uloh.Start, "their-harbour");
            Assert.That(ComeIn(160f, 1f), Is.False, "too loud");
            Assert.That(told, Is.EqualTo(1), "told once");
            Assert.That(ComeIn(100f, .4f), Is.False, "turned away: slow now is too late");
            Assert.That(ComeIn(140f, .4f), Is.True, "it was outside and came in slowly");
            Assert.That(Techs.Has(sim.World, player, "umbra-harbour"), Is.True);
        }

        [Test]
        public void AShipThatBrakesAtTheCircleIsLetIn()
        {
            Game(Uloh.Start, "their-harbour");
            var goal = Of("their-harbour").Goal.At;
            sim.World.Bodies.Get(player) = new Body { Pos = goal + new Vec2(140f, 0f), Vel = new Vec2(-Top, 0f) };
            for (var i = 0; i < 60 * Simulation.TickRate && !Now.MainDone.Contains("their-harbour"); i++)
            {
                var me = sim.World.Bodies.Get(player).Pos;
                var near = (me - goal).Length < 130f;
                var way = goal - me;
                sim.Send(new Command(Commands.MoveTo, player, near ? me + way * (System.Math.Min(way.Length, Top * .4f / .55f) / way.Length) : goal));   // the pointer held close to the ship
                sim.Step();
            }
            Assert.That(Now.MainDone.Contains("their-harbour"), Is.True);
        }

        [Test]
        public void TheVoiceIsFoundWhereItSounds()
        {
            Game(Uloh.Start, "voice-dark");
            sim.World.Bodies.Get(player) = Body.At(Of("voice-dark").Goal.At);
            sim.Step(3);
            Assert.That(Now.MainDone.Contains("voice-dark"), Is.True);
        }
    }
}
