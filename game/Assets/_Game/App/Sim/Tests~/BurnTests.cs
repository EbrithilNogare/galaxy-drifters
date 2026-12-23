using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Burn (docs/design/03-universe-zones.md → The Burn; 04-combat-death.md → Two sides): three fronts where the Krett and the Wenna fight each other while a player is near, radiation, no station.</summary>
    public class BurnTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static StarSystem Burn => StarSystem.Find(Data, "burn");
        Simulation sim;
        int player;

        void Game(Vec2 at)
        {
            sim = NewGame.Create(1, Data, out player, new SaveData { System = "burn", X = at.X, Y = at.Y, Level = 25, Xp = 90000 }, 0);
            sim.Step(3);
        }

        int[] All(string pack) => Enumerable.Range(1, sim.World.NextId - 1).Where(id => sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).FoeId.StartsWith(pack, System.StringComparison.Ordinal)).ToArray();
        ref Fighter F(int id) => ref sim.World.Find<Fighter>().Get(id);
        Vec2 Pos(int id) => sim.World.Bodies.Get(id).Pos;

        void Stay(Vec2 at, float seconds)
        {
            for (int i = 0; i < seconds * Simulation.TickRate; i++) { sim.World.Bodies.Get(player) = Body.At(at); F(player).Hp = F(player).HpMax; sim.Step(); }
        }

        [Test]
        public void ItIsABattlefieldBetweenTheSwallowAndWehla()
        {
            Assert.That(DataSet.Check(AppSimTests.RepoFiles(), FeatureList.Topics()), Is.Empty);
            Assert.That((Burn.Zone, Burn.Stationless, Travel.Rule(Data, "burn")), Is.EqualTo(("badlands", true, "radiation")));
            Assert.That(Travel.Gates(Data, "burn").Select(g => g.Target), Does.Contain("swallow"));
            Assert.That(Travel.Gates(Data, "swallow").Select(g => g.Target), Does.Contain("burn"));
            var sight = CombatTuning.Of(Data).SensorRange / Ships.PixelsPerCell;
            foreach (var h in Burn.Homes) Assert.That((h.At - Burn.Start).Length, Is.GreaterThan(sight + h.Radius + 60f), h.Id + ": you arrive in peace");
        }

        [Test]
        public void NobodyFightsWhileNobodyIsThereToSeeIt()
        {
            Game(Burn.Start);
            Stay(Burn.Start, 40f);
            Assert.That(All("krett").Length, Is.EqualTo(9));
            Assert.That(All("wenna").Length, Is.EqualTo(9));
            Assert.That(All("").Any(id => F(id).Angry), Is.False);
        }

        [Test]
        public void TheTwoSidesFightEachOtherWhenYouWatchFromAfar()
        {
            var front = (Burn.Homes.Single(h => h.Id == "krett-north").At + Burn.Homes.Single(h => h.Id == "wenna-north").At) * .5f;
            Game(front + new Vec2(60f, 85f));
            var watch = front * (1f - 90f / front.Length);   // toward the middle, out of everybody's sight
            Stay(watch, 30f);
            var near = All("").Where(id => (Pos(id) - front).Length < 120f).ToArray();
            Assert.That(near.Any(id => F(id).Angry && F(id).Target != player), Is.True, "they fight");
            Assert.That(near.Any(id => F(id).Target == player), Is.False, "and leave you alone");
            var before = All("krett").Length + All("wenna").Length;
            Stay(watch, 150f);
            Assert.That(All("krett").Length + All("wenna").Length, Is.LessThan(before), "ships fall");
            var salvage = sim.World.Find<Wreck>();
            var fallen = Enumerable.Range(1, sim.World.NextId - 1).Where(id => salvage.Has(id)).ToArray();
            Assert.That(fallen, Is.Not.Empty);
            foreach (var w in fallen) { var i = System.Array.FindIndex(salvage.Get(w).Loot, l => l == "teeth" || l == "silk"); Assert.That(i < 0 || salvage.Get(w).Pieces[i] <= 1, Is.True, "half is burnt"); }
        }

        [Test]
        public void WhoYouShootTurnsOnYouAndNoPackIsCalledAgainstTheOtherSide()
        {
            var home = Burn.Homes.Single(h => h.Id == "krett-north").At;
            Game(home * .75f);
            Stay(home * .75f, 25f);
            var calls = 0;
            for (int i = 0; i < 20 * Simulation.TickRate; i++) { Stay(home * .75f, .034f); calls += sim.Events.Items.ToArray().Count(e => e.Type == Combat.Called); }
            Assert.That(calls, Is.LessThanOrEqualTo(1));
            var one = All("").First(id => F(id).Angry && F(id).Target != player);
            F(one).Hp = F(one).HpMax;
            sim.World.Bodies.Get(player) = Body.At(Pos(one) + new Vec2(10f, 0f));
            sim.Send(new Command(Combat.Fire, one));
            for (int i = 0; i < 60 && F(one).Target != player; i++) { F(player).Hp = F(player).HpMax; sim.Step(); }
            Assert.That(F(one).Target, Is.EqualTo(player));
        }
    }
}
