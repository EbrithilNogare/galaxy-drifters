using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Lairs.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>Ullo, the boss of the Oolm in Lohun (docs/design/04-combat-death.md → Species bosses): hull he loses tears pieces off him; they swim back and heal him unless somebody burns them.</summary>
    public class UlloTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly LairPlan Plan = Data.Get(LairPlan.Topic()).Single(p => p.Id == "ullo");
        Simulation sim;
        int player;

        [SetUp]
        public void Game()
        {
            var save = new SaveData { System = "lohun", X = -340, Y = -60, Level = 40, Xp = 220000 };
            sim = NewGame.Create(1, Data, out player, save, 0);
            sim.Step(5);
        }

        ref Lair Nest()
        {
            var lairs = sim.World.Find<Lair>();
            for (int id = 1; id < sim.World.NextId; id++) if (lairs.Has(id) && lairs.Get(id).Id == "ullo") return ref lairs.Get(id);
            throw new System.Exception("no lair");
        }

        ref Fighter Ullo => ref sim.World.Find<Fighter>().Get(Nest().Boss);
        int[] Pieces => Nest().Drones.Where(d => d != 0).ToArray();
        float Away(int piece) => (sim.World.Bodies.Get(piece).Pos - sim.World.Bodies.Get(Nest().Boss).Pos).Length;

        /// <summary>As much hull off him as that, the way a beam takes it.</summary>
        void Cut(float hull) { Ullo.Hp -= hull; Ullo.Quiet = 0; Flesh.Cut(sim.World, Nest().Boss, hull); }
        void Seconds(float s, System.Action each = null) { for (var i = 0; i < s * Simulation.TickRate; i++) { Ullo.Quiet = 0; each?.Invoke(); sim.Step(); } }

        [Test]
        public void EverySoMuchHullTearsAPieceOffThatIsFlungFar()
        {
            Assert.That((Ullo.HpMax, Pieces.Length), Is.EqualTo((18000f, 0)));
            Cut(Plan.Pieces.Per - 1f); Seconds(1f);
            Assert.That(Pieces, Is.Empty);
            Cut(Plan.Pieces.Per + 1f); Seconds(.2f);
            Assert.That(Pieces.Length, Is.EqualTo(2));
            Seconds(2f);
            foreach (var p in Pieces) Assert.That(Away(p), Is.GreaterThan(Plan.Pieces.Fling - 8f));
        }

        [Test]
        public void APieceThatSwimsHomeHealsHimAndABurntOneNeverComesBack()
        {
            Cut(2f * Plan.Pieces.Per); Seconds(.2f);
            var hurt = Ullo.Hp;
            sim.World.Destroy(Pieces[0]);
            var back = 0;
            Seconds(25f, () => { foreach (var e in sim.Events.Items) if (e.Type == LairsFeature.Rejoined) back++; });
            Assert.That((back, Pieces.Length), Is.EqualTo((1, 0)));
            Assert.That(Ullo.Hp - hurt, Is.EqualTo(Plan.Pieces.Heal).Within(1f));
        }

        [Test]
        public void NoMoreThanItsBayHoldsAreOutTheRestWaitsAndWithHisDeathTheyAreGone()
        {
            Flesh.Cut(sim.World, Nest().Boss, (Plan.Drones.Alive + 3f) * Plan.Pieces.Per); Seconds(1f);
            Assert.That(Pieces.Length, Is.EqualTo(Plan.Drones.Alive));
            sim.World.Destroy(Pieces[0]); Seconds(.2f);
            Assert.That(Pieces.Length, Is.EqualTo(Plan.Drones.Alive), "the next comes off");
            sim.World.Destroy(Nest().Boss);
            sim.Step(3);
            Assert.That((Nest().Boss, Pieces.Length), Is.EqualTo((0, 0)));
        }

        [Test]
        public void HeIsFarFromThePacksAndTheArrivalAndNeverHides()
        {
            Assert.That(Cloaked.Is(sim.World, Nest().Boss), Is.False);
            var home = GD.Features.Sol.Sim.StarSystem.Find(Data, "lohun");
            foreach (var at in home.Homes.Select(h => h.At).Append(home.Start)) Assert.That((at - Plan.At).Length, Is.GreaterThan(150f));
        }
    }
}
