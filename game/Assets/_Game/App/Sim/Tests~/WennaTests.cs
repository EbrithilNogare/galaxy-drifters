using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Webs.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Wenna in the Kilns on the real game (docs/design/04-combat-death.md → Silk): calm until you shoot, then they shoot from farther than anybody; silk takes the first hits and is spun again after a quiet while; a web holds you, not them.</summary>
    public class WennaTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        Simulation sim;
        int player, sniper;

        void Game()
        {
            sim = NewGame.Create(1, Data, out player, new SaveData { System = "kilns", X = -350, Y = 120, Level = 40, Xp = 220000 }, 0);
            sim.Step(5);
            sniper = Enumerable.Range(1, sim.World.NextId - 1).First(id => sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).FoeId == "wenna_scout");
        }

        ref Fighter F(int id) => ref sim.World.Find<Fighter>().Get(id);

        /// <summary>Steps with both held that far apart, both whole hulls.</summary>
        void Hold(float apart, float seconds)
        {
            for (int i = 0; i < seconds * Simulation.TickRate; i++)
            {
                sim.World.Bodies.Get(player) = Body.At(new Vec2(0, 0)); sim.World.Bodies.Get(sniper) = Body.At(new Vec2(apart, 0));
                F(player).Hp = F(player).HpMax; F(sniper).Hp = F(sniper).HpMax;
                sim.Step();
            }
        }

        [Test]
        public void TheyLeaveYouAloneInTheFrontier()
        {
            Game();
            Hold(15f, 8f);
            Assert.That(F(sniper).Angry, Is.False);
        }

        [Test]
        public void AProvokedSniperHitsFromBeyondEverybodyElsesReach()
        {
            Game();
            sim.Send(new Command(Combat.Fire, sniper));
            Hold(20f, 2f);
            Assert.That(F(sniper).Angry, Is.True);
            sim.Send(new Command(Combat.Fire, sniper));   // stops
            var before = F(player).Hits;
            Hold(42f, 3f);
            Assert.That(F(player).Hits, Is.GreaterThan(before), "42 cells: a level 1 laser reaches 32");
            Hold(47f, 3f);   // a thread that stood still already burns to the end of its lane
            before = F(player).Hits;
            Hold(47f, 12f);
            Assert.That(F(player).Hits, Is.EqualTo(before), "her reach is 45");
        }

        [Test]
        public void SilkTakesTheHitsAndIsSpunAgainOnlyAfterAQuietWhile()
        {
            Game();
            Assert.That((F(sniper).Silk, F(sniper).Shield), Is.EqualTo((true, 120f)));
            F(sniper).Shield = 5f; F(sniper).Quiet = 0;
            Hold(60f, 9f);
            Assert.That(F(sniper).Shield, Is.EqualTo(5f), "a shield would be back");
            Hold(60f, 5f);
            Assert.That(F(sniper).Shield, Is.EqualTo(120f));
        }

        [Test]
        public void AWebHoldsThePlayersShipAndLetsTheWennaPass()
        {
            Game();
            var web = Data.Get(Web.Topic()).First(w => w.System == "kilns");
            float Speed(int id)
            {
                for (int i = 0; i < 20; i++) { sim.World.Bodies.Get(id).Pos = web.At; sim.World.Bodies.Get(id).Vel = new Vec2(8f, 0f); sim.Step(); }
                return sim.World.Bodies.Get(id).Vel.Length;
            }
            Assert.That(Speed(player), Is.LessThan(7.5f));
            Assert.That(Data.Get(Web.Topic()).SelectMany(w => w.Free).Distinct().All(id => Data.Get(Foe.Topic()).Any(f => f.Id == id)), Is.True);
            Assert.That(web.Free, Does.Contain("wenna_scout"));
        }
    }
}
