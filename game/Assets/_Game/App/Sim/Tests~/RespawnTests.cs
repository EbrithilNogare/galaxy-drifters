using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>A lost ship wakes at the last station docked at (docs/design/04-combat-death.md): the system is remembered in the save (<see cref="SaveData.Home"/>), docking sets it, the loss wakes there, here or in another system
    /// (<see cref="Travel.Respawn"/>); never docked or a station that is gone: the start system's.</summary>
    public class RespawnTests
    {
        static DataSet Repo() => AppSimTests.RepoData();

        static Simulation Game(string system, string home, out int player, bool atStation = false)
        {
            var data = Repo();
            var save = new SaveData { System = system, Home = home };
            if (atStation) { var at = StarSystem.Find(data, system).Stations[0].At; save.X = at.X; save.Y = at.Y; }
            var sim = NewGame.Create(1, data, out player, save, 0);
            sim.Step(3);
            return sim;
        }

        static void Lose(Simulation sim, int player)
        {
            sim.Emit(new Event(ShipEvents.Lost, player, point: sim.World.Bodies.Get(player).Pos));
            foreach (var s in sim.Systems) if (s is Pilots p) p.Tick(sim);   // the loss in a tick of its own (a Step clears the events first)
        }

        static Vec2 StationOf(string system) => StarSystem.Find(Repo(), system).Stations[0].At;

        [TestCase("sol")]
        [TestCase("narrows")]
        [TestCase("kilns")]
        public void DockingAtAStationRemembersItsSystem(string system)
        {
            var sim = Game(system, "", out var player, atStation: true);
            Assert.That(GameSave.Capture(sim, player, null, 0).Home, Is.EqualTo(system));
        }

        [Test]
        public void FlyingWithoutDockingKeepsTheOldHome()
        {
            var sim = Game("narrows", "sol", out var player);
            Assert.That(GameSave.Capture(sim, player, null, 0).Home, Is.EqualTo("sol"));
        }

        [Test]
        public void ALostShipWakesAtTheStationOfTheSystemItIsIn()
        {
            var sim = Game("narrows", "narrows", out var player);
            Lose(sim, player);
            Assert.That(SolFeature.FarWake(sim), Is.Null);
            Assert.That((sim.World.Bodies.Get(player).Pos - StationOf("narrows")).Length, Is.LessThan(1f));
            Assert.That(Travel.Respawn(Repo(), sim, player, null, 0), Is.Null, "nothing to rebuild");
        }

        [Test]
        public void ALostShipInTheDrainWakesAtTheNarrowsStationItDockedAt()
        {
            var sim = Game("drain", "narrows", out var player);
            Lose(sim, player);
            Assert.That(SolFeature.FarWake(sim), Is.EqualTo("narrows"));
            var save = Travel.Respawn(Repo(), sim, player, null, 0);
            Assert.That((save.System, save.Home), Is.EqualTo(("narrows", "narrows")));
            Assert.That((new Vec2(save.X, save.Y) - StationOf("narrows")).Length, Is.LessThan(1f));
            var next = NewGame.Create(1, Repo(), out var p2, save, 0);
            next.Step(3);
            Assert.That(SolFeature.Of(next).Id, Is.EqualTo("narrows"));
            Assert.That(Dock.At(next.World, next.World.Bodies.Get(p2).Pos, out var dock) ? dock.Name : "", Is.Not.Empty, "docked there");
        }

        [Test]
        public void ARealLossFarFromTheLastStationKeepsTheCargoLossAndTheFreeShip()
        {
            var data = Repo();
            var save = new SaveData { System = "drain", Home = "narrows", Flying = "mili", Cargo = new System.Collections.Generic.List<int> { 12, 0, 340 } };
            save.Ships.Add(new OwnedShip { Id = "mili", Hp = 300 });
            var sim = NewGame.Create(1, data, out var player, save, 0);
            sim.Step(3);
            Assert.That(sim.World.Ships.Get(player).Class, Is.EqualTo("mili"));
            var circle = sim.World.Find<Place>().Get(player);
            sim.World.Bodies.Set(player, Body.At(circle.Middle + new Vec2(circle.Radius * 1.3f, 0)));
            bool lost = false;
            for (int t = 0; t < 60 * 60 && !lost; t++)
            {
                sim.Step();
                foreach (var e in sim.Events.Items) lost |= e.Type == ShipEvents.Lost && e.Entity == player;
            }
            Assert.That(lost, Is.True, "the rim killed it");
            sim.Step(2);
            var next = Travel.Respawn(data, sim, player, save, 0);
            Assert.That((next.System, next.Flying), Is.EqualTo(("narrows", "nano")), "the free ship, at the Narrows");
            Assert.That(next.Cargo.Sum(), Is.EqualTo(0), "the cargo is lost");
        }

        [Test]
        public void ATripThatGivesUpLetsTheShipStayAndDockingCountsAgain()
        {
            var sim = Game("sol", "narrows", out var player);   // the ship wakes docked at Earth Station while the trip to the Narrows is pending
            Lose(sim, player);
            sim.Step(3);
            Assert.That((SolFeature.FarWake(sim), GameSave.Capture(sim, player, null, 0).Home), Is.EqualTo(("narrows", "narrows")), "no docking counted while the trip is pending");
            SolFeature.StayHere(sim);
            sim.Step(3);
            Assert.That((SolFeature.FarWake(sim), GameSave.Capture(sim, player, null, 0).Home), Is.EqualTo(((string)null, "sol")), "the trip gave up: docking counts again");
        }

        [TestCase("")]
        [TestCase("breakers")] // a system with no station
        [TestCase("nowhere")]  // a system the data no longer has
        public void NoStationToWakeAtFallsBackToEarthStation(string home)
        {
            var sim = Game("drain", home, out var player);
            Lose(sim, player);
            Assert.That(SolFeature.FarWake(sim), Is.EqualTo("sol"));
            Assert.That(Travel.Respawn(Repo(), sim, player, null, 0).System, Is.EqualTo("sol"));
            var here = Game("sol", home, out var p2);
            Lose(here, p2);
            Assert.That(SolFeature.FarWake(here), Is.Null);
        }

        [Test]
        public void TheHomeIsSavedAndAnOldSaveWithoutItLoadsEmpty()
        {
            var rules = GameSave.Rules(Repo());
            var save = new SaveData { System = "narrows", Home = "narrows" };
            Assert.That(Save.Read(Save.Write(save, rules), rules).Home, Is.EqualTo("narrows"));
            var old = Save.Write(new SaveData { System = "sol" }, rules);
            Assert.That(old, Does.Not.Contain("home"), "no key when never docked");
            Assert.That(Save.Read(old, rules).Home, Is.EqualTo(""));
        }
    }
}
