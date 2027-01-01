using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Jump.Sim;
using GD.Features.Map.Sim;
using GD.Features.Mining.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>Crossing the Drain into Ember Reach (task black-hole-crossing; docs/design/05-energy-flight.md, 03-universe-zones.md → The Drain, The Kilns): the hole of data/systems.json, the crossing "A pulse in the Fence" gives, the Kilns, with its two stations (KilnsTests), as the arrival.
    /// The tunnel's look is another task; the save a crossing leads to is built here as the game does it (Travel.After).</summary>
    public class CrossingTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();

        static SaveData Pilot(bool pulse)
        {
            var save = new SaveData { System = "drain", X = 260, Y = 40, Level = 14, Missions = new MissionsSave { Done = { "night-shift", "past-mars", "copper", "impossible-star", "sieve" } } };
            if (pulse) save.Missions.Done.Add("pulse");
            return save;
        }

        static Simulation Game(bool pulse, out int player, int cells = 2)
        {
            var sim = NewGame.Create(1, Data, out player, Pilot(pulse), 0);
            sim.Step(3);
            sim.World.Find<Cells>().Get(player).Count = cells;
            return sim;
        }

        static void Put(Simulation sim, int id, Vec2 at) => sim.World.Bodies.Get(id) = Body.At(at);

        [Test]
        public void TheDrainsHoleIsDataTheMiddleOfTheCircleAsWideAsItsPictureAndLeadsToTheSwallow()
        {
            Assert.That(DataSet.Check(AppSimTests.RepoFiles(), FeatureList.Topics()), Is.Empty);
            var drain = StarSystem.Find(Data, "drain");
            Assert.That((drain.Hole.To, drain.Hole.Radius), Is.EqualTo(("swallow", 52.5f)));
            Assert.That(drain.Hole.Radius * 2f, Is.EqualTo(drain.Backdrop.Single(b => b.Model == "hole_black").Size), "as wide as the hole model's picture");
            var hole = Travel.Hole(Data, "drain");
            Assert.That((hole.Middle, hole.Radius, hole.Target, hole.Name), Is.EqualTo((drain.Middle, 52.5f, "swallow", "The Swallow")));
            foreach (var s in Data.Get(StarSystem.Topic()).Where(s => s.Id != "drain" && s.Id != "swallow" && s.Id != "leaving")) Assert.That(s.Hole, Is.Null, s.Id + " has no hole");
            Assert.That(Travel.Hole(Data, "sol").Exists, Is.False);
            Assert.That(Travel.Hole(Data, "nowhere").Exists, Is.False);
        }

        [Test]
        public void WithTheCrossingAShipInTheHoleArrivesInTheSwallowWithAValidSaveAndOneCellLess()
        {
            var sim = Game(true, out var p);
            Assert.That(JumpFeature.StateOf(sim.World, p).Value.Crosses, Is.True, "the mission gave it (the loaded game says so in its first tick)");
            Put(sim, p, Vec2.Zero);
            sim.Send(new Command(JumpFeature.Confirm, p));
            Event done = default;
            for (int i = 0; i < 400 && done.Type == null; i++)
            {
                sim.Step();
                foreach (var e in sim.Events.Items) if (e.Type == JumpFeature.Done) done = e;
            }
            Assert.That(done.Type, Is.EqualTo(JumpFeature.Done), "a crossing of about ten seconds");
            Assert.That(sim.World.Find<Cells>().Get(p).Count, Is.EqualTo(1));
            var save = Travel.After(Data, sim, p, null, done, 0);
            var swallow = StarSystem.Find(Data, "swallow");
            Assert.That((save.System, save.X, save.Y), Is.EqualTo(("swallow", swallow.Start.X, swallow.Start.Y)));
            Assert.That(save.Achievements.Counts.Single(c => c.Id == "jumps").N, Is.EqualTo(1), "it counts as a jump");
            Assert.That(save.Missions.Done, Does.Contain("pulse"), "the missions go with the pilot");
            var text = Save.Write(save, GameSave.Rules(Data));
            var next = NewGame.Create(1, Data, out var q, Save.Read(text, GameSave.Rules(Data)), 0);
            next.Step(3);
            Assert.That(SolFeature.Of(next).Id, Is.EqualTo("swallow"), "the next system is built");
            Assert.That((next.World.Bodies.Get(q).Pos - swallow.Start).Length, Is.LessThan(0.5f));
            Assert.That(next.World.Find<Cells>().Get(q).Count, Is.EqualTo(1));
            Assert.That(JumpFeature.StateOf(next.World, q).Value.Crosses, Is.True, "the crossing is still the pilot's");
            Assert.That(JumpFeature.Of(next).Hole.Target, Is.EqualTo("drain"), "and the way back is there");
        }

        [Test]
        public void WithoutTheCrossingTheHoleNeverLetsAShipThrough()
        {
            var sim = Game(false, out var p);
            Assert.That((JumpFeature.StateOf(sim.World, p).Value.Owned, JumpFeature.StateOf(sim.World, p).Value.Crosses), Is.EqualTo((true, false)), "the drive from Past Mars, no pulse found yet");
            Put(sim, p, new Vec2(3f, -2f));
            for (int i = 0; i < 300; i++)
            {
                sim.Step();
                foreach (var e in sim.Events.Items) Assert.That(e.Type, Is.Not.EqualTo(JumpFeature.Done));
            }
            var d = JumpFeature.StateOf(sim.World, p).Value;
            Assert.That((d.Charging, d.Notices, d.Notice), Is.EqualTo((false, 1, JumpFeature.NoCrossing)));
            Assert.That(sim.World.Find<Cells>().Get(p).Count, Is.EqualTo(2));
            Assert.That(SolFeature.Of(sim).Id, Is.EqualTo("drain"));
        }

        [Test]
        public void APilotInTheHoleIsNotCarriedOnlyTheShipOfThePlayerCrosses()
        {
            var sim = Game(true, out var p);
            var npcs = Enumerable.Range(1, sim.World.NextId - 1).Where(id => id != p && sim.World.Npcs.Has(id) && sim.World.Bodies.Has(id)).ToList();
            Assert.That(npcs, Is.Not.Empty);
            foreach (var id in npcs) Put(sim, id, Vec2.Zero);
            Put(sim, p, new Vec2(100f, 100f));
            for (int i = 0; i < 300; i++)
            {
                sim.Step();
                foreach (var e in sim.Events.Items) Assert.That(e.Type, Is.Not.EqualTo(JumpFeature.Done));
            }
            foreach (var id in npcs) if (sim.World.Alive(id)) Assert.That(JumpFeature.StateOf(sim.World, id), Is.Null, "no drive, no crossing for a pilot");
            Assert.That(JumpFeature.StateOf(sim.World, p).Value.Notices, Is.EqualTo(0), "and the player's ship was not in it");
        }

        [Test]
        public void ALoadedGameWithTheShipAlreadyInTheHoleStillCrossesAfterItsFirstTicks()
        {
            var save = Pilot(true);
            save.X = 0; save.Y = 0;
            var sim = NewGame.Create(1, Data, out var p, save, 0);
            sim.World.Find<Cells>().Get(p).Count = 2;
            sim.Step(2);
            var first = JumpFeature.StateOf(sim.World, p).Value;
            Assert.That((first.Notice, first.Asking), Is.EqualTo((JumpFeature.NoConfirm, true)), "no refusal for a missing crossing before the missions have said what they gave: the hole asks");
            sim.Send(new Command(JumpFeature.Confirm, p));
            var done = false;
            for (int i = 0; i < 300 && !done; i++) { sim.Step(); foreach (var e in sim.Events.Items) done |= e.Type == JumpFeature.Done; }
            Assert.That(done, Is.True);
        }

        [Test]
        public void TheKilnsIsASystemOfABlueGiantTwoOresTwoStationsAndNoCastAndTheMapKnowsIt()
        {
            var k = StarSystem.Find(Data, "kilns");
            Assert.That((k.Name, k.Star, k.Zone, k.Stationless, k.Stations.Length), Is.EqualTo(("The Kilns", "blue giant", "frontier", false, 2)));
            Assert.That(k.Backdrop.Single(b => b.Sun != null).Sun, Is.EqualTo("blue-giant"));
            Assert.That(Data.Get(SunLook.Topic()).Select(l => l.Id), Does.Contain("blue-giant"));
            Assert.That((k.Cast.Length, k.LoneCount, k.Hole == null), Is.EqualTo((17, 0, true)), "the Wenna at their two webs and four groups farther out");
            var field = Data.Get(OreField.Topic()).Single(o => o.System == "kilns");
            Assert.That(field.Ores, Is.EqualTo(new[] { "aurelite", "cryonite" }));
            var star = new MapPlan(Data).Systems.Single(s => s.Id == "kilns");
            Assert.That((star.Galaxy, star.Name), Is.EqualTo(("ember", "The Kilns")));
            Assert.That(Travel.Gates(Data, "kilns").Select(g => g.Target), Is.EquivalentTo(new[] { "swallow", "trikk" }));
            Assert.That((k.Start - k.Middle).Length, Is.LessThan(Chart.Radius(Data, k)), "the arrival is inside the circle");
            var sim = NewGame.Create(1, Data, out _, new SaveData { System = "kilns", X = k.Start.X, Y = k.Start.Y }, 0);
            sim.Step(600);
            Assert.That(SolFeature.Of(sim).Id, Is.EqualTo("kilns"));
            Assert.That(Enumerable.Range(1, sim.World.NextId - 1).Count(id => sim.World.Find<Rock>().Has(id)), Is.EqualTo(60), "the field of 60, its two fixed rocks among them");
        }
    }
}
