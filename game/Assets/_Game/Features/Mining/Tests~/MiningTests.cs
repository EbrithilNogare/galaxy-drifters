using System.Collections.Generic;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.Mining.Sim;
using NUnit.Framework;

namespace GD.Features.Mining.Tests
{
    /// <summary>Mining: rocks from data, the cargo's cap, the click queue. The fixed rocks are entities 8 to 15, in the order of data/rocks.json (Sol makes the station, 2, and 5 pilots, 3 to 7, first); the ore field comes after them.</summary>
    public class MiningTests
    {
        /// <summary>A text replace in a data file that fails loudly when the key it hunts is not there (a renamed field must not turn a test into a pass about nothing).</summary>
        static string Replaced(string text, string from, string to)
        {
            Assert.That(text, Does.Contain(from), "the data file no longer holds the text this test changes");
            return text.Replace(from, to);
        }

        /// <summary>What the fixed rocks (all rich 1.5) hold: data/mining.json perRock x 1.5, rounded as the Sim does.</summary>
        static int RockLeft() => (int)(MiningTuning.Of(AppSimTests.RepoData()).PerRock * 1.5f + 0.5f);

        /// <summary>smallHold: the cargo module of the fitted Nano gives nothing and the Nano's own hold is cut to one rock and a half (a cap test must not depend on the fitting feature's start gear).</summary>
        static Simulation Game(out int player, bool smallHold = false)
        {
            var data = AppSimTests.RepoData();
            if (smallHold)
            {
                var files = AppSimTests.RepoFiles();
                files["modules"] = Replaced(files["modules"], "\"cargo\":500", "\"cargo\":0");
                files["ships"] = Replaced(files["ships"], "\"cargo\": 200", "\"cargo\": " + (RockLeft() + RockLeft() / 2));
                data = GD.Data.DataSet.Load(files, FeatureList.Topics());
            }
            var sim = NewGame.Create(1, data, out player);
            sim.Step();
            return sim;
        }

        [Test]
        public void RocksFloatWhereTheDataSaysAndGiveTheRichnessTimesPerRock()
        {
            var sim = Game(out _);
            var rocks = sim.World.Find<Rock>();
            Assert.That(rocks.Count, Is.GreaterThan(8 + 30), "the 8 fixed rocks and the ore field over the whole system");
            ref var r = ref rocks.Get(8);
            Assert.That((r.Ore, r.Left, r.Full), Is.EqualTo(("iron", RockLeft(), 3f)), "perRock x 1.5, 3 cells across at full size (docs/design/02-resources.md)");
            Assert.That(r.Cells, Is.EqualTo(3f * .7f).Within(.001f), "the first galaxy's rocks are the smallest");
            Assert.That(sim.World.Pickups.Get(8).Radius, Is.EqualTo(r.Cells / 2f), "the ship reaches the rock as it is drawn");
            Assert.That(sim.World.Bodies.Get(8).Pos, Is.EqualTo(new Vec2(-30, 11)));
        }

        [Test]
        public void ARockOfAMineralWithoutALookIsRefusedNotLeftInvisible()
        {
            var files = AppSimTests.RepoFiles();
            files["resources"] = Replaced(files["resources"], ",\"look\":\"boulder\"", "");
            var data = GD.Data.DataSet.Load(files, FeatureList.Topics());
            var e = Assert.Throws<GD.Data.DataException>(() => NewGame.Create(1, data, out _));
            Assert.That(e.Message, Does.Contain("rocks.json").And.Contain("iron").And.Contain("look"));
        }

        [Test]
        public void ANewClickReplacesTheOldOneAndTheCargoCapStopsTheTake()
        {
            var sim = Game(out var player, smallHold: true);
            var events = new List<(string Type, int Other, float Value)>();
            var rock = RockLeft();
            sim.Send(new Command(Pickups.Take, 8));    // (-30, 11)
            sim.Step();
            sim.Send(new Command(Pickups.Take, 9));    // (4, -21): replaces the first click
            for (int i = 0; i < 90 * 30; i++)
            {
                sim.Step();
                foreach (var e in sim.Events.Items) if (e.Type == Mining.Sim.Mining.Taken || e.Type == Mining.Sim.Mining.Full) events.Add((e.Type, e.Other, e.Value));
            }
            Assert.That(events.Count, Is.EqualTo(1));
            Assert.That(events[0], Is.EqualTo((Mining.Sim.Mining.Taken, 9, (float)rock)), "only the last click is taken");
            Assert.That(sim.World.Alive(8), Is.True, "the first rock stays");
            Assert.That(sim.World.Find<Hold>().Get(player).Items.Of("iron"), Is.EqualTo(rock));
        }

        [Test]
        public void TheShipTakesARockFromOneShipLengthAwayNotFromOnTopOfIt()
        {
            var sim = Game(out var player);
            var length = Ships.Find(AppSimTests.RepoData(), "nano").Length;
            var radius = sim.World.Pickups.Get(8).Radius;
            Assert.That(length, Is.GreaterThan(5f), "data/ships.json: the Nano's length, measured from its model");
            sim.Send(new Command(Pickups.Take, 8));
            var distance = -1f;
            for (int i = 0; i < 40 * 30 && distance < 0; i++)
            {
                sim.Step();
                foreach (var e in sim.Events.Items)
                    if (e.Type == Mining.Sim.Mining.Taken && e.Other == 8) distance = (sim.World.Bodies.Get(8).Pos - sim.World.Bodies.Get(player).Pos).Length;
            }
            Assert.That(distance, Is.GreaterThan(0f), "the rock was taken");
            Assert.That(distance, Is.InRange(radius + length - 0.5f, radius + length + 0.01f), "from the rock's edge plus one ship length (data/pickup.json reachShips)");
        }

        [Test]
        public void SteeringYourselfCancelsTheQueue()
        {
            var sim = Game(out var player);
            sim.Send(new Command(Pickups.Take, 8));
            sim.Step(30);
            sim.Send(new Command(Commands.MoveTo, player, new Vec2(40, 0)));
            sim.Step(60 * 30);
            Assert.That(sim.World.Find<Hold>().Get(player).Items.Total, Is.EqualTo(0));
            Assert.That(sim.World.Bodies.Get(player).Pos.X, Is.GreaterThan(30f), "it went where the player said");
        }
    }
}
