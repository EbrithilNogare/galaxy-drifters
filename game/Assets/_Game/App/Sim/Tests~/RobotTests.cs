using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Fit.Sim;
using GD.Features.Mining.Sim;
using GD.Features.Robot.Sim;
using GD.Features.Skills.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The mining robot in the whole game: it empties the rocks round a ship that stands still, comes home when it is switched off, the hold is full or nothing is near, and leaves wrecks alone.</summary>
    public class RobotTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        const int Rate = Simulation.TickRate;

        /// <summary>A pilot with the skill and the module, standing among the rocks of the belt.</summary>
        static Simulation Game(out int p, bool fit = true)
        {
            var save = AppSimTests.WithCargo(new SaveData { System = "sieve" });
            save.Skills.Learned.Add("robot");
            var sim = NewGame.Create(1, Data, out p, save, 0);
            sim.Step(2);
            Locker.Of(sim.World, p).Items.Add("robot", 1, 1);
            if (fit) { sim.Send(new Command(FitFeature.PlaceOf("robot", 1), p, new Vec2(1, 0))); sim.Step(1); }
            var w = sim.World;
            var rock = Enumerable.Range(1, w.NextId - 1).First(i => w.Pickups.Has(i) && !w.Pickups.Get(i).IsWreck && w.Pickups.Get(i).Taken == 0);
            w.Bodies.Set(p, Body.At(w.Bodies.Get(rock).Pos + new Vec2(20f, 0f)));
            return sim;
        }

        static MiningBot Bot(Simulation sim, int p) => sim.World.Find<MiningBot>().Get(p);
        static int Ore(Simulation sim, int p) => sim.World.Find<Hold>().Get(p).Items.Total;

        static bool Until(Simulation sim, int seconds, System.Func<bool> done)
        {
            for (int i = 0; i < seconds * Rate; i++) { if (done()) return true; sim.Step(1); }
            return done();
        }

        [Test]
        public void ItFetchesOreWhileTheShipStandsStill()
        {
            var sim = Game(out var p);
            var at = sim.World.Bodies.Get(p).Pos;
            Assert.That(Until(sim, 10, () => Ore(sim, p) > 0), Is.True);
            Assert.That(Bot(sim, p).Does, Is.EqualTo(RobotDoes.Grabs));
            Assert.That((sim.World.Bodies.Get(p).Pos - at).Length, Is.LessThan(.01f), "the ship itself stays");
        }

        [Test]
        public void SwitchedOffItComesHomeAndStaysThere()
        {
            var sim = Game(out var p);
            Assert.That(Until(sim, 5, () => Bot(sim, p).Does == RobotDoes.FliesOut), Is.True);
            sim.Send(new Command(RobotFeature.Switch, p)); sim.Step(1);
            Assert.That(Until(sim, 5, () => Bot(sim, p).Does == RobotDoes.Docked), Is.True);
            sim.Step(5 * Rate);
            Assert.That((Bot(sim, p).Does, Ore(sim, p)), Is.EqualTo((RobotDoes.Docked, 0)));
            sim.Send(new Command(RobotFeature.Switch, p)); sim.Step(1);
            Assert.That(Until(sim, 10, () => Ore(sim, p) > 0), Is.True, "on again");
        }

        [Test]
        public void AFullHoldSendsItHomeAndTheRestStaysInTheRock()
        {
            var sim = Game(out var p);
            ref var hold = ref sim.World.Find<Hold>().Get(p);
            hold.Items.Add("quartz", hold.Capacity - hold.Items.Total - 1);
            Assert.That(Until(sim, 10, () => { ref var h = ref sim.World.Find<Hold>().Get(p); return h.Items.Total == h.Capacity; }), Is.True);
            Assert.That(Until(sim, 5, () => Bot(sim, p).Does == RobotDoes.Docked), Is.True);
            sim.Step(5 * Rate);
            Assert.That(Bot(sim, p).Does, Is.EqualTo(RobotDoes.Docked));
            var rock = Enumerable.Range(1, sim.World.NextId - 1).Single(i => sim.World.Find<Rock>().Has(i) && sim.World.Find<Rock>().Get(i).Opened);
            Assert.That(sim.World.Pickups.Get(rock).Taken, Is.Zero, "the rest is in the rock");
            sim.World.Find<Hold>().Get(p).Items.Clear();
            Assert.That(Until(sim, 15, () => !sim.World.Alive(rock) || sim.World.Pickups.Get(rock).Taken != 0), Is.True, "with room again it comes back for the rest");
        }

        [Test]
        public void TheShipAndTheRobotOnOneRockTakeItOnce()
        {
            var sim = Game(out var p);
            Assert.That(Until(sim, 5, () => Bot(sim, p).Does == RobotDoes.FliesOut), Is.True);
            var rock = Bot(sim, p).Target;
            var pieces = sim.World.Find<Rock>().Get(rock).Left;
            sim.World.Bodies.Set(p, Body.At(sim.World.Bodies.Get(rock).Pos));
            sim.Send(new Command(Pickups.Take, rock)); sim.Step(1);
            Assert.That(Until(sim, 5, () => Ore(sim, p) > 0), Is.True);
            var first = Ore(sim, p);
            Assert.That(first, Is.EqualTo(pieces));
            sim.Step(3);
            Assert.That(Ore(sim, p), Is.EqualTo(first));
        }

        [Test]
        public void ItLeavesWrecksAlone()
        {
            var sim = Game(out var p);
            var w = sim.World;
            for (int i = 1; i < w.NextId; i++) if (w.Pickups.Has(i)) w.Pickups.Get(i).IsWreck = true;
            sim.Step(3 * Rate);
            Assert.That((Bot(sim, p).Does, Ore(sim, p)), Is.EqualTo((RobotDoes.Docked, 0)));
        }

        [Test]
        public void ItLeavesFarRocksAlone()
        {
            var sim = Game(out var p);
            var w = sim.World;
            var here = w.Bodies.Get(p).Pos;
            var reach = RobotTuning.Of(Data).Reach;
            for (int i = 1; i < w.NextId; i++) if (w.Pickups.Has(i) && (w.Bodies.Get(i).Pos - here).Length <= reach + 1f) w.Bodies.Set(i, Body.At(here + new Vec2(reach + 2f, 0f)));
            sim.Step(3 * Rate);
            Assert.That((Bot(sim, p).Does, Ore(sim, p)), Is.EqualTo((RobotDoes.Docked, 0)));
        }

        [Test]
        public void AShipPutElsewhereHasItAboard()
        {
            var sim = Game(out var p);
            Until(sim, 5, () => Bot(sim, p).Does == RobotDoes.FliesOut);
            sim.World.Bodies.Set(p, Body.At(sim.World.Bodies.Get(p).Pos + new Vec2(400f, 0f)));
            sim.Step(1);
            Assert.That((Bot(sim, p).Pos - sim.World.Bodies.Get(p).Pos).Length, Is.LessThan(2f));
        }

        [Test]
        public void WithoutTheModuleThereIsNone()
        {
            var sim = Game(out var p, false);
            sim.Step(5 * Rate);
            Assert.That((RobotFeature.Has(sim.World, p), sim.World.Find<MiningBot>().Has(p), Ore(sim, p)), Is.EqualTo((false, false, 0)));
        }

        [Test]
        public void TheSkillGivesTheModule()
        {
            var plan = new SkillPlan(Data);
            var skill = plan.Skills[plan.IndexOf("robot")];
            Assert.That((skill.Gives, skill.Built), Is.EqualTo(("robot", true)));
        }
    }
}
