using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Hush.Sim;
using GD.Features.Missions.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The side thread of the Hush in Shroud (docs/design/08-progress.md): the missing sun is a burned-out star, one of the Hush that falls apart is what "What is left" asks (nobody kills them), and the glass goes to Folio Station.</summary>
    public class HushThreadTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static MainMission Mission(string id) => Data.Get(MainMission.Topic()).Single(m => m.Id == id);
        Simulation sim;
        int player;

        void Game(string current, string system, Vec2 at)
        {
            var kit = new LairKit { Ship = "max", Mark = 3, Inner = new[] { ("generator", 3), ("shield", 9) } };
            sim = kit.Game(Data, 1, at, out player, system, save =>
            {
                save.Missions = new MissionsSave { Track = MissionsFeature.Main };
                foreach (var id in Data.Get(MainMission.Topic()).Select(m => m.Id).TakeWhile(id => id != current)) save.Missions.Done.Add(id);
            });
            sim.Step(3);
        }

        bool Done(string id) => MissionsFeature.Done(sim.World.Find<Orders>().Get(player), id);

        [Test]
        public void TheMissingSunIsTheBurnedOutStarAndLookingIsEnough()
        {
            var goal = Mission("missing-sun").Goal;
            var star = HushFeature.Of(Data, "hollow").Stars.Single(s => (s.At - goal.At).Length < 1f);
            Game("missing-sun", "hollow", star.At + new Vec2(0f, -80f));
            Assert.That(Done("missing-sun"), Is.False);
            sim.World.Bodies.Get(player) = Body.At(star.At + new Vec2(0f, -25f));
            sim.Step(2);
            Assert.That(Done("missing-sun"), Is.True);
        }

        [Test]
        public void OneThatFallsApartCountsAndNoKillDoes()
        {
            var m = Mission("what-is-left");
            Assert.That((m.Objective(), m.Count(0, null), m.Chapter), Is.EqualTo(("drive off one of the Hush", "Drive off 0 / 1 Hush", (string)null)), "a side mission is in no chapter");
            var star = HushFeature.Of(Data, "hollow").Stars[0].At;
            Game("what-is-left", "hollow", star + new Vec2(0f, -38f));
            int One() => Enumerable.Range(1, sim.World.NextId - 1).FirstOrDefault(id => sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).FoeId == "hush_scout" && sim.World.Find<Fighter>().Has(id));
            for (int i = 0; i < 100 * Simulation.TickRate && One() == 0; i++) { ref var f = ref sim.World.Find<Fighter>().Get(player); f.Hp = f.HpMax; sim.Step(); }
            var one = One();
            Assert.That(one, Is.GreaterThan(0));
            sim.Emit(new Event(MissionsFeature.ShipDestroyed, one, 5));
            sim.Step(2);
            Assert.That(Done("what-is-left"), Is.False, "a kill is not what is asked");
            for (int i = 0; i < 20 * Simulation.TickRate && !Done("what-is-left"); i++)
            {
                sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(one).Pos + new Vec2(12f, 0f));
                ref var me = ref sim.World.Find<Fighter>().Get(player);
                me.Hp = me.HpMax; me.Target = one; me.Firing = true;
                sim.World.Find<Fighter>().Get(one).Hp = 1f;
                sim.Step();
            }
            Assert.That((Done("what-is-left"), sim.World.Alive(one)), Is.EqualTo((true, true)), "it lies in pieces and is not dead");
        }

        [Test]
        public void TheGlassGoesToFolioStation()
        {
            var m = Mission("glass-hums");
            Assert.That((m.Resource, m.N, m.Station, m.StationSystem, m.PlaceSystem), Is.EqualTo(("voidglass", 200, "Folio Station", "setik", "hollow")));
            Assert.That(Data.Get(MainMission.Topic()).Where(x => x.Arc == "hush").Select(x => x.Id), Is.EqualTo(new[] { "missing-sun", "what-is-left", "glass-hums" }));
        }
    }
}
